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
    [PluginDescription("Places blocks and walls without any delay, and adds block reach and item pickup range on top " +
                       "of whatever the game already gives you, so the Journey mode Increased Placement Range power " +
                       "and reach accessories still count. The extra reach also goes past the game's own limit of 20 " +
                       "blocks, for chests, doors and residents too. Works on a server, but a server started with " +
                       "secure=1 counts block placements and boots a client that places more than about one a frame " +
                       "for a couple of seconds, so turn MaxTileSpeed and MaxWallSpeed off on one of those.")]
    public class UseTime : PluginBase, IPluginPreUpdate, IPluginPlayerUpdateBuffs, IPluginPlayerUpdateArmorSets,
                           IPluginPlayerUpdate
    {
        private static readonly Setting<bool> MaxTileSpeed = false; // Placing blocks / wire
        private static readonly Setting<bool> MaxWallSpeed = false; // Placing wall

        // The light version gives no more than the game itself does: reach that stays under the game's 20 blocks, and
        // pickup up to what a Treasure Magnet adds (150 pixels, about 9 blocks).
        private const int MostReach = 10;
        private const int DefaultReach = 3;
        private const int MostPickup = 9 * 16;
        private const int DefaultPickup = 3 * 16;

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

            if (MaxTileSpeed && (item.createTile >= 0 || IsWiring(item))) return true;

            return MaxWallSpeed && item.createWall > 0;
        }
    }
}
