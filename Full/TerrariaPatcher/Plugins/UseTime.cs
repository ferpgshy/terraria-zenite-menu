using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;

namespace TranscendPlugins
{
#if LIGHT
    [PluginDescription("Places blocks and walls without any delay, and adds block reach and item pickup range on top " +
                       "of whatever the game already gives you, so the Journey mode Increased Placement Range power " +
                       "and reach accessories still count. The extra reach also goes past the game's own limit of 20 " +
                       "blocks, for chests, doors and residents too. Works on a server, but a server started with " +
                       "secure=1 counts block placements and boots a client that places more than about one a frame " +
                       "for a couple of seconds, so turn MaxTileSpeed and MaxWallSpeed off on one of those.")]
    public class UseTime : PluginBase, IPluginPreUpdate, IPluginPlayerUpdateBuffs, IPluginPlayerUpdateArmorSets,
                           IPluginPlayerUpdate
    {
#else
    [PluginDescription("Removes the delay on building tools: instant mining, block and wall placing, plus block reach " +
                       "and item pickup range added on top of whatever the game already gives you, so the Journey " +
                       "mode Increased Placement Range power and reach accessories still count. The extra reach also " +
                       "goes past the game's own limit of 20 blocks, for chests, doors and residents too. " +
                       "FasterItems makes " +
                       "every weapon, tool, block and wall a number of times faster. /usetime switches that, " +
                       "/autoreuse switches the game's own autofire and /range switches the extra range. " +
                       "Works on a server, but a server started with secure=1 counts block placements and boots a " +
                       "client that places more than about one a frame for a couple of seconds, so turn MaxTileSpeed " +
                       "and MaxWallSpeed off on one of those.")]
    public class UseTime : PluginBase, IPluginPreUpdate, IPluginPlayerUpdateBuffs, IPluginPlayerUpdateArmorSets,
                           IPluginPlayerUpdate, IPluginChatCommand, IPluginPlayerPickTile
    {
        private static readonly Setting<bool> MaxPickSpeed = false; // Pick / Hammer / Axe
#endif
        private static readonly Setting<bool> MaxTileSpeed = false; // Placing blocks / wire
        private static readonly Setting<bool> MaxWallSpeed = false; // Placing wall

#if LIGHT
        // The light version gives no more than the game itself does: reach that stays under the game's 20 blocks, and
        // pickup up to what a Treasure Magnet adds (150 pixels, about 9 blocks).
        private const int MostReach = 10;
        private const int DefaultReach = 3;
        private const int MostPickup = 9 * 16;
        private const int DefaultPickup = 3 * 16;
#else
        private const int MostReach = 1000;
        private const int DefaultReach = 100;
        private const int MostPickup = 10000;
        private const int DefaultPickup = 700;
#endif

#if !LIGHT
        private static bool Picks { get { return MaxPickSpeed && !TranscendPlugins.Shared.Edition.Legit; } }
        private static bool Faster { get { return FasterItems && !TranscendPlugins.Shared.Edition.Legit; } }
#endif

        [SettingDescription("Whether Bonus Block Reach is active.")]
        private static readonly Setting<bool> EnableBonusBlockReach = false;

        [SettingRange(0, MostReach)]
        [SettingDescription("Additional tiles of block reach.")]
        private static readonly Setting<int> BonusBlockReach = DefaultReach;

        [SettingDescription("Whether Bonus Item Pickup Range is active.")]
        private static readonly Setting<bool> EnableBonusItemPickupRange = false;

        [SettingRange(0, MostPickup)]
        [SettingDescription("Additional pixels of item pickup range.")]
        private static readonly Setting<int> BonusItemPickupRange = DefaultPickup;

#if !LIGHT
        [SettingDescription("Whether every weapon, tool, block and wall is used faster.")]
        private static readonly Setting<bool> FasterItems = false;

        [SettingRange(MinimumSpeed, MaximumSpeed)]
        [SettingDescription("How many times faster they are used.")]
        private static readonly Setting<int> ItemSpeed = 3;

        private const int MinimumSpeed = 2;
        private const int MaximumSpeed = 10;

        /// <summary>
        /// The shortest a swing can be and still go through all three of the places a sword hits. The game takes a
        /// frame off a swing as soon as it begins, so one that lasts a single frame is over before anything is hit,
        /// shot or mined.
        /// </summary>
        private const int ShortestSwing = 4;
#endif

        /// <summary>
        /// What the game measures nearly every reach with: mining, placing, chests, doors, residents and more. It
        /// never lets any of them past 20 blocks, however far the player can reach.
        /// </summary>
        private static readonly FieldInfo reachField = typeof(TileReachCheckSettings).GetField("Simple");

        private static readonly int? usualLimit = TileReachCheckSettings.Simple.TileReachLimit;

        /// <summary>
        /// The furthest away something can be and still be kept open, in blocks. It is well off the screen.
        /// </summary>
        private const int FurthestOpen = 120;

        /// <summary>
        /// The parts of an item that decide how fast it is used.
        /// </summary>
        private struct Pace
        {
            public readonly int UseTime;
            public readonly int UseAnimation;
            public readonly int ReuseDelay;

            public Pace(Item item)
            {
                UseTime = item.useTime;
                UseAnimation = item.useAnimation;
                ReuseDelay = item.reuseDelay;
            }

            public bool Matches(Pace other)
            {
                return UseTime == other.UseTime && UseAnimation == other.UseAnimation &&
                       ReuseDelay == other.ReuseDelay;
            }
        }

        /// <summary>
        /// An item sped up for the length of one update, with what to give it back.
        /// </summary>
        private struct Change
        {
            public Item Item;
            public int Type;
            public Pace Before;
            public Pace After;
        }

        /// <summary>
        /// Terraria's own base pickup range, read before anything has changed it, since nothing puts it back.
        /// </summary>
        private readonly int baseItemGrabRange;

        private readonly List<Change> changes = new List<Change>();

        public UseTime() : base(false, Keys.None)
        {
            baseItemGrabRange = Player.defaultItemGrabRange;

            EnabledChanged += OnEnabledChanged;
        }

        private void OnEnabledChanged()
        {
            if (Enabled) return;

            Player.defaultItemGrabRange = baseItemGrabRange;
            LimitReach(usualLimit);
            PutItemsBack();
        }

        /// <summary>
        /// Goes back to the game's own limit for the first part of the player's update, and for all of one that is
        /// paused. That is when the game looks for crafting stations, and for what Smart Cursor should pick, in every
        /// block within reach, which would be hundreds of thousands of them. It is also when it closes a chest that
        /// is too far away, so the limit has to leave room for whatever is open.
        /// </summary>
        public void OnPreUpdate()
        {
            var limit = usualLimit;

            if (EnableBonusBlockReach && limit.HasValue)
                limit = Math.Max(limit.Value, Math.Min(DistanceToWhatIsOpen(), FurthestOpen));

            LimitReach(limit);
        }

        /// <summary>
        /// Sets how far any reach can go, or takes the limit away with null. How far the player can reach still
        /// counts either way.
        /// </summary>
        private static void LimitReach(int? limit)
        {
            var reach = TileReachCheckSettings.Simple;
            if (reach.TileReachLimit == limit) return;

            reach.TileReachLimit = limit;
            reachField.SetValue(null, reach);
        }

        /// <summary>
        /// How far away the chest, mannequin or other container in use is, in blocks, or 0 when there is none. It
        /// leaves some room for its size and for how far the player can go in one update.
        /// </summary>
        private static int DistanceToWhatIsOpen()
        {
            const int room = 5;

            var player = Player;
            var at = player.Center.ToTileCoordinates();
            var furthest = 0;

            if (player.chest != -1)
                furthest = Math.Max(Math.Abs(player.chestX - at.X), Math.Abs(player.chestY - at.Y)) + room;

            var anchor = player.tileEntityAnchor;

            if (anchor.InUse)
                furthest = Math.Max(furthest, Math.Max(Math.Abs(anchor.X - at.X), Math.Abs(anchor.Y - at.Y)) + room);

            return furthest;
        }

        public void OnPlayerUpdateBuffs(Player player)
        {
            if (player.whoAmI != Main.myPlayer) return;

            // Player.ResetEffects has just put the block reach back to its base for this frame, the Journey mode
            // Increased Placement Range power included, and Player.UpdateEquips adds the reach accessories after
            // this runs, so adding here leaves both of them worth what the game says they are worth.
            if (EnableBonusBlockReach)
            {
                Player.tileRangeX += Limit(BonusBlockReach, MostReach);
                Player.tileRangeY += Limit(BonusBlockReach, MostReach);

                // Only what the player does comes after this, along with the check for residents under the mouse,
                // which is done while drawing.
                LimitReach(null);
            }

            // Nothing puts this one back each frame, so it is assigned from the base rather than added to. The
            // magnet accessories and the Journey mode pickup bonus are added to it in Player.GetItemGrabRange and
            // so are unaffected either way.
            Player.defaultItemGrabRange = EnableBonusItemPickupRange
                ? baseItemGrabRange + Limit(BonusItemPickupRange, MostPickup)
                : baseItemGrabRange;
        }

        /// <summary>
        /// Nothing else holds a value read from Plugins.ini to its range.
        /// </summary>
        private static int Limit(int value, int most)
        {
            return Math.Max(0, Math.Min(value, most));
        }

        public void OnPlayerUpdateArmorSets(Player player)
        {
            if (player.whoAmI != Main.myPlayer) return;

            PutItemsBack();

            var held = player.HeldItem;
            SpeedUp(player, held);

#if !LIGHT
            // Swapping one block for another mines it with the best pickaxe in the inventory rather than with the
            // item being held.
            if (Picks || Faster)
            {
                var pickaxe = player.GetBestPickaxe();
                if (!ReferenceEquals(pickaxe, held)) SpeedUp(player, pickaxe);
            }

            if (Picks) ReadyToBreak(player, held);

#endif
            // Player.RollerSkateMovement divides sixteen by the held item's use time scaled by tileSpeed, and a
            // bonus to tileSpeed greater than the use time rounds that divisor to zero. Holding the bonus at the use
            // time keeps the division safe and costs nothing, since that is already enough to place a block every
            // frame. tileSpeed is still the additive form here; Player.Update inverts it afterwards.
            if (held.createTile >= 0 || held.tileWand > 0)
                player.tileSpeed = Math.Min(player.tileSpeed, Math.Max(held.useTime, 1));
        }

        /// <summary>
        /// Gives items back what they had as soon as the player is done with them for the frame, so that nothing
        /// outside the player's own update, such as saving or reforging, sees them changed.
        /// </summary>
        public void OnPlayerUpdate(Player player)
        {
            if (player.whoAmI == Main.myPlayer) PutItemsBack();
        }

        /// <summary>
        /// Makes an item as fast as the settings say until the end of this update. This is not done once and for
        /// all when the item is made because the game checks a modifier against the length of the swing when it
        /// loads an item, and swaps any speed modifier that would not change a short swing for a random one.
        /// </summary>
        private void SpeedUp(Player player, Item item)
        {
            if (item == null || item.type == ItemID.None) return;

            var before = new Pace(item);

#if !LIGHT
            if (Faster && HasSpeed(item)) Multiply(player, item, Math.Max(ItemSpeed.Value, 1));
#endif
            if (ShouldHasten(item)) item.useTime = 1;

            var after = new Pace(item);
            if (!after.Matches(before))
                changes.Add(new Change { Item = item, Type = item.type, Before = before, After = after });
        }

        private void PutItemsBack()
        {
            foreach (var change in changes)
            {
                PutBack(change.Item, change);

                // While an item on the cursor is used, the game copies it, as it was changed, over the one it came
                // from.
                PutBack(Main.mouseItem, change);
            }

            changes.Clear();
        }

        private static void PutBack(Item item, Change change)
        {
            if (item.type != change.Type) return;

            // Whatever no longer has the value it was given has been changed since, by a reforge for one, and that
            // newer value is the one to keep.
            if (item.useTime == change.After.UseTime) item.useTime = change.Before.UseTime;
            if (item.useAnimation == change.After.UseAnimation) item.useAnimation = change.Before.UseAnimation;
            if (item.reuseDelay == change.After.ReuseDelay) item.reuseDelay = change.Before.ReuseDelay;
        }

#if !LIGHT
        /// <summary>
        /// Makes an item a number of times faster. The use time is how often it shoots, mines or places something,
        /// but how often it is swung is all that counts for most swords, so both are shortened.
        /// </summary>
        private static void Multiply(Player player, Item item, int times)
        {
            var shortest = (int) Math.Ceiling(ShortestSwing * AttackSpeed(player, item));
            item.useAnimation = Math.Min(item.useAnimation, Math.Max(Divide(item.useAnimation, times), shortest));

            // Something thrown is used up every time, so it is only thrown once a swing.
            var thrown = item.consumable && !IsPlaced(item);
            item.useTime = Math.Min(item.useTime, Math.Max(Divide(item.useTime, times), thrown ? item.useAnimation : 1));

            item.reuseDelay = Divide(item.reuseDelay, times);
        }

        private static int Divide(int frames, int times)
        {
            return (int) Math.Round(frames / (double) times);
        }

        /// <summary>
        /// How many times faster the player's bonuses make an item. The game only divides the swing by this later in
        /// the update, and never by more than three.
        /// </summary>
        private static float AttackSpeed(Player player, Item item)
        {
            const float most = 3;
            var melee = 1 + (player.meleeSpeed - 1) * ItemID.Sets.BonusMeleeSpeedMultiplier[item.type];

            if (item.melee) return Math.Min(melee, most);

            if (item.summon && ItemID.Sets.SummonerWeaponThatScalesWithAttackSpeed[item.type])
            {
                return Math.Min(melee + player.summonerWeaponSpeedBonus, most) /
                       Math.Max(player.whipUseTimeMultiplier, 0.1f);
            }

            if (item.createTile >= 0) return Math.Min(player.tileSpeed, most);

            return item.createWall >= 0 ? Math.Min(player.wallSpeed, most) : 1;
        }

        /// <summary>
        /// Whether an item can be made faster. Mirrors, conches and some potions only do what they do at one exact
        /// moment of their use time, which a shorter one can skip, so only what fights or builds can.
        /// </summary>
        private static bool HasSpeed(Item item)
        {
            return item.useStyle != 0 && (item.damage > 0 || IsTool(item) || IsPlaced(item));
        }

        private static bool IsTool(Item item)
        {
            return item.axe > 0 || item.pick > 0 || item.hammer > 0;
        }

        private static bool IsPlaced(Item item)
        {
            return item.createTile >= 0 || item.createWall > 0 || item.tileWand > 0 || IsWiring(item);
        }

#endif
        private static bool IsWiring(Item item)
        {
            return item.type == ItemID.Wrench ||
                   item.type == ItemID.BlueWrench ||
                   item.type == ItemID.GreenWrench ||
                   item.type == ItemID.WireCutter ||
                   item.type == ItemID.Actuator;
        }

        private static bool ShouldHasten(Item item)
        {
            // Nothing to gain on an item that is already at one.
            if (item.useTime <= 1) return false;

#if !LIGHT
            if (Picks && IsTool(item)) return true;

#endif
            if (MaxTileSpeed && (item.createTile >= 0 || IsWiring(item))) return true;

            return MaxWallSpeed && item.createWall > 0;
        }
#if !LIGHT

        /// <summary>
        /// Breaks a block with one hit of a pickaxe that can break it. Runs before the game's own hit, which then
        /// finds the block already as good as broken and breaks it the usual way, drops, messages and all. A
        /// pickaxe too weak for it, or a block the game will not let go of yet, does nothing, as before.
        /// </summary>
        /// <summary>
        /// Finds the wall a hammer is about to hit, the way the game does. Private in the game.
        /// </summary>
        private static readonly MethodInfo findWall = typeof(Player).GetMethod(
            "ItemCheck_UseMiningTools_TryFindingWallToHammer", BindingFlags.NonPublic | BindingFlags.Static);

        /// <summary>
        /// Makes an axe or a hammer break what it can break with one hit. The game adds each hit to what was taken
        /// before and breaks it at 100, so whatever is about to be hit starts out one hit short of that. Only what
        /// the game itself would let the tool damage: a hammer still bounces off an altar before hard mode, and
        /// nothing breaks what something standing on it holds.
        /// </summary>
        private static void ReadyToBreak(Player player, Item held)
        {
            if (held == null || held.axe <= 0 && held.hammer <= 0) return;
            if (player.itemAnimation <= 0 && !player.controlUseItem) return;

            var x = Player.tileTargetX;
            var y = Player.tileTargetY;
            if (!WorldGen.InWorld(x, y, 1)) return;

            var tile = Main.tile[x, y];
            if (tile == null) return;

            if (tile.active())
            {
                var axe = held.axe > 0 && Main.tileAxe[tile.type];
                var hammer = held.hammer > 0 && Main.tileHammer[tile.type] &&
                             !(tile.type == TileID.DemonAltar && (held.hammer < 80 || !Main.hardMode));

                if ((axe || hammer) && WorldGen.CanKillTile(x, y)) Fill(player, x, y, 1);

                // A block in front of the wall takes the hit instead.
                if (axe || Main.tileHammer[tile.type]) return;
            }

            if (held.hammer <= 0 || findWall == null) return;

            var where = new object[] { 0, 0 };

            try
            {
                findWall.Invoke(null, where);
            }
            catch (Exception)
            {
                return;
            }

            var wallX = (int) where[0];
            var wallY = (int) where[1];

            if (WorldGen.InWorld(wallX, wallY, 1) && Main.tile[wallX, wallY] != null && Main.tile[wallX, wallY].wall > 0 &&
                Player.CanPlayerSmashWall(wallX, wallY))
                Fill(player, wallX, wallY, 2);
        }

        private static void Fill(Player player, int x, int y, int kind)
        {
            var index = player.hitTile.HitObject(x, y, kind);
            if (player.hitTile.AddDamage(index, 0, false) < 100) player.hitTile.AddDamage(index, 100);
        }
        public void OnPlayerPickTile(Player player, int x, int y, int pickPower)
        {
            if (!Picks || player.whoAmI != Main.myPlayer || !WorldGen.InWorld(x, y, 1)) return;

            var tile = Main.tile[x, y];
            if (tile == null || !tile.active()) return;

            int index, damage;
            player.PickTile_DetermineDamage(x, y, pickPower, tile, true, out index, out damage);

            if (damage > 0) player.hitTile.AddDamage(index, 100);
        }

        public bool OnChatCommand(string command, string[] args)
        {
            // The Full's Legit mode has none of these.
            if (TranscendPlugins.Shared.Edition.Legit) return false;

            if (command != "usetime" && command != "autoreuse" && command != "range") return false;

            if (!(command == "usetime" && args.Length <= 1) &&
                !(command == "autoreuse" && args.Length == 0) &&
                !(command == "range" && args.Length == 0))
            {
                Main.NewText("Como usar:");
                Main.NewText("   /autoreuse");
                Main.NewText("   /usetime [número]");
                Main.NewText("   /range");
                Main.NewText("Exemplo:");
                Main.NewText("   /usetime 3");
                return true;
            }

            if (command == "range")
            {
                EnableBonusBlockReach.Value = !EnableBonusBlockReach;
                EnableBonusItemPickupRange.Value = EnableBonusBlockReach;
                Main.NewText("Alcance extra: " + (EnableBonusBlockReach ? "ligado" : "desligado"));
                return true;
            }

            if (command == "autoreuse")
            {
                Main.SettingsEnabled_AutoReuseAllItems = !Main.SettingsEnabled_AutoReuseAllItems;
                Main.SaveSettings();
                Main.NewText("Uso automático: " + (Main.SettingsEnabled_AutoReuseAllItems ? "ligado" : "desligado"));
                return true;
            }

            if (args.Length == 1)
            {
                int times;
                if (!int.TryParse(args[0], out times) || times < MinimumSpeed || times > MaximumSpeed)
                {
                    Main.NewText("Use um número de " + MinimumSpeed + " a " + MaximumSpeed + ".");
                    return true;
                }

                ItemSpeed.Value = times;
                FasterItems.Value = true;
            }
            else
            {
                FasterItems.Value = !FasterItems;
            }

            Main.NewText("Velocidade máxima: " + (FasterItems ? "ligada em " + ItemSpeed.Value + "x" : "desligada"));
            return true;
        }
#endif
    }
}
