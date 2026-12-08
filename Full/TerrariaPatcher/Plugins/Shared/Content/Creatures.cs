using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using TranscendPlugins.Shared.UI;

namespace TranscendPlugins.Shared.Content
{
    using NPC = Terraria.NPC;

    /// <summary>
    /// Every creature alive in this game, where and when new ones are born, and what they leave behind.
    /// </summary>
    public static partial class Creatures
    {
        public static readonly List<Creature> All = new List<Creature>();
        private static readonly List<Kind> kinds = new List<Kind>();

        /// <summary>
        /// How often and how many, in percent of the normal: the menu's slider.
        /// </summary>
        public static int Rate = 100;

        public static bool Spawning = true;

        private static int wait = 300;
        private static string lastWorld;

        public static IList<Kind> Kinds
        {
            get
            {
                if (kinds.Count == 0) Register();
                return kinds;
            }
        }

        public static Kind Find(string id)
        {
            return Kinds.FirstOrDefault(kind => kind.Id == id);
        }

        // ---------------------------------------------------------------- Strength

        public static float LifePower = 1f;
        public static float DamagePower = 1f;
        public static int DefensePower;

        /// <summary>
        /// The further the world has gone, the stronger the creatures, as the game's own enemies get in Hardmode.
        /// </summary>
        private static void MeasurePower()
        {
            var progress = 1f;
            if (NPC.downedSlimeKing) progress += 0.05f;
            if (NPC.downedBoss1) progress += 0.1f;
            if (NPC.downedBoss2) progress += 0.15f;
            if (NPC.downedBoss3) progress += 0.15f;
            if (Main.hardMode) progress += 0.9f;
            if (NPC.downedMechBossAny) progress += 0.35f;
            if (NPC.downedPlantBoss) progress += 0.45f;
            if (NPC.downedGolemBoss) progress += 0.3f;
            if (NPC.downedMoonlord) progress += 0.5f;

            var mode = Main.masterMode ? 1.8f : Main.expertMode ? 1.4f : 1f;
            LifePower = progress * mode;
            DamagePower = (0.55f + 0.45f * progress) * (Main.masterMode ? 1.5f : Main.expertMode ? 1.25f : 1f);
            DefensePower = (int) ((progress - 1f) * 12f);
        }

        // ---------------------------------------------------------------- Each update

        /// <summary>
        /// Runs once per update of the world, after the game's own players, enemies and shots.
        /// </summary>
        public static void Update(bool enabled)
        {
            if (Main.dedServ) return;

            var world = Main.worldName + "|" + Main.worldID;
            if (world != lastWorld || Main.gameMenu)
            {
                lastWorld = Main.gameMenu ? null : world;
                All.Clear();
                Shots.Clear();
                Fx.Clear();
                if (Main.gameMenu) return;
            }

            MeasurePower();
            Fx.Update();
            Shots.Update();

            if (!enabled && All.Count > 0) All.Clear();

            var player = Main.LocalPlayer;
            for (var i = 0; i < All.Count; i++)
            {
                var creature = All[i];
                if (creature.Dead) continue;
                try
                {
                    creature.Update();
                    if (!creature.Dead) creature.CheckPlayerHits();
                    if (!creature.Dead) Despawn(creature, player);
                }
                catch (Exception ex)
                {
                    Fx.Report("criatura " + (creature.Kind == null ? "?" : creature.Kind.Id), ex);
                    creature.Vanish();
                }
            }

            All.RemoveAll(creature => creature.Dead);

            if (enabled && Spawning) TrySpawn(player);
        }

        private static void Despawn(Creature creature, Player player)
        {
            var distance = Vector2.Distance(creature.Center, player.Center);
            if (distance > 3600f) creature.Vanish();
            else if (distance > 2000f || player.dead) creature.Far++;
            else creature.Far = 0;

            if (creature.Far > 600) creature.Vanish();
        }

        public static Creature Nearest(Vector2 from, float range, bool needSight)
        {
            Creature found = null;
            var best = range * range;
            foreach (var creature in All)
            {
                if (creature.Dead || !creature.CanBeHit) continue;
                var d = Vector2.DistanceSquared(creature.Center, from);
                if (d >= best) continue;
                if (needSight && !Collision.CanHitLine(from, 1, 1, creature.Position, creature.Width, creature.Height)) continue;
                best = d;
                found = creature;
            }

            return found;
        }

        // ---------------------------------------------------------------- Births

        private static int Most
        {
            get { return Math.Max(1, (int) Math.Round(3 * Math.Max(Rate, 25) / 100f)); }
        }

        private static void TrySpawn(Player player)
        {
            if (Rate <= 0 || player == null || player.dead || !player.active || player.whoAmI != Main.myPlayer) return;
            if (--wait > 0) return;

            wait = (int) (Main.rand.Next(240, 480) * 100f / Math.Max(Rate, 10));

            // Calm in towns and by a Peace Candle, as the game's own enemies; fewer while a boss is near.
            if (player.townNPCs >= 3 || player.ZonePeaceCandle || player.calmed) return;
            var most = Most;
            if (AnyBoss()) most = Math.Max(1, most / 2);
            if (All.Count(creature => !creature.Dead) >= most) return;

            var choices = Kinds.Where(kind => Lives(kind, player)).ToList();
            if (choices.Count == 0) return;

            var total = choices.Sum(kind => kind.Weight);
            var roll = Fx.Next(0f, total);
            var chosen = choices[choices.Count - 1];
            foreach (var kind in choices)
            {
                roll -= kind.Weight;
                if (roll > 0f) continue;
                chosen = kind;
                break;
            }

            Spawn(chosen, player, false);
        }

        private static bool Lives(Kind kind, Player player)
        {
            try
            {
                return kind.Lives(player);
            }
            catch
            {
                return false;
            }
        }

        private static bool AnyBoss()
        {
            for (var i = 0; i < Main.maxNPCs; i++)
                if (Main.npc[i].active && Main.npc[i].boss) return true;
            return false;
        }

        /// <summary>
        /// Makes one of a kind somewhere fit for it, out of sight, or near the player when <paramref name="near"/>
        /// (for the guide's test button). Returns null if no place was found.
        /// </summary>
        public static Creature Spawn(Kind kind, Player player, bool near)
        {
            var creature = kind.Make();
            creature.Kind = kind;
            creature.Death = "foi derrotado por " + Article(kind.Name) + ".";

            Vector2 spot;
            if (!FindSpot(kind.Habitat, creature, player, near, out spot)) return null;

            creature.Position = spot;
            creature.Direction = spot.X < player.Center.X ? 1 : -1;
            All.Add(creature);
            return creature;
        }

        /// <summary>
        /// Calls one up near the player on purpose (the menu and /criatura): where it lives if there is such a place
        /// nearby, otherwise in the air beside the player. Returns null only when not even that works.
        /// </summary>
        public static Creature Summon(Kind kind, Player player)
        {
            var made = Spawn(kind, player, true);
            if (made != null || kind.Habitat == Habitat.Air) return made;

            var creature = kind.Make();
            creature.Kind = kind;
            creature.Death = "foi derrotado por " + Article(kind.Name) + ".";
            creature.Center = player.Center + new Vector2(player.direction * 160f, -40f);
            All.Add(creature);
            return creature;
        }

        private static string Article(string name)
        {
            var feminine = name.EndsWith("a") || name.StartsWith("Arraia") || name.StartsWith("Orquídea") || name.StartsWith("Bolha") ||
                           name.StartsWith("Larva") || name.StartsWith("Tecelã") || name.StartsWith("Sanguessuga") ||
                           name.StartsWith("Salamandra") || name.StartsWith("Toupeira") || name.StartsWith("Coluna") ||
                           name.StartsWith("Miragem") || name.StartsWith("Sentinela") || name.StartsWith("Medusa");
            return (feminine ? "uma " : "um ") + name;
        }

        private static bool FindSpot(Habitat habitat, Creature creature, Player player, bool near, out Vector2 spot)
        {
            spot = Vector2.Zero;
            var px = (int) (player.Center.X / 16f);
            var py = (int) (player.Center.Y / 16f);
            var screen = new Rectangle((int) Main.screenPosition.X - 64, (int) Main.screenPosition.Y - 64, Main.screenWidth + 128,
                Main.screenHeight + 128);
            var w = (creature.Width + 15) / 16;
            var h = (creature.Height + 15) / 16;

            for (var attempt = 0; attempt < 60; attempt++)
            {
                var side = Main.rand.Next(2) == 0 ? -1 : 1;
                var x = near ? px + side * Main.rand.Next(6, 14) : px + side * Main.rand.Next(42, 76);
                var y = near ? py + Main.rand.Next(-8, 6) : py + Main.rand.Next(-34, 34);
                if (habitat == Habitat.Air && !near) y = py + Main.rand.Next(-30, 8);
                if (!WorldGen.InWorld(x, y, 20) || !Loaded(x, y)) continue;

                Vector2 found;
                if (!Fits(habitat, x, y, w, h, out found)) continue;

                var box = new Rectangle((int) found.X, (int) found.Y, creature.Width, creature.Height);
                if (!near && box.Intersects(screen)) continue;

                // Not inside the player's house.
                if (habitat != Habitat.Inside && Main.tile[x, y] != null && Main.tile[x, y].wall > 0 && player.ZoneOverworldHeight &&
                    Main.wallHouse[Main.tile[x, y].wall])
                    continue;

                spot = found;
                return true;
            }

            return false;
        }

        private static bool Loaded(int x, int y)
        {
            if (Main.tile[x, y] == null) return false;
            return Main.netMode != 1 || Main.sectionManager == null || Main.sectionManager.TileLoaded(x, y);
        }

        private static bool Air(int x, int y)
        {
            var tile = Main.tile[x, y];
            if (tile == null) return false;
            if (tile.liquid > 0) return false;
            return !tile.nactive() || !Main.tileSolid[tile.type] || Main.tileSolidTop[tile.type];
        }

        private static bool Solid(int x, int y)
        {
            var tile = Main.tile[x, y];
            return tile != null && tile.nactive() && Main.tileSolid[tile.type] && !Main.tileSolidTop[tile.type];
        }

        private static bool Box(int x, int y, int w, int h, Func<int, int, bool> test)
        {
            for (var i = x; i < x + w; i++)
                for (var j = y; j < y + h; j++)
                    if (!WorldGen.InWorld(i, j, 5) || Main.tile[i, j] == null || !test(i, j)) return false;
            return true;
        }

        private static bool Fits(Habitat habitat, int x, int y, int w, int h, out Vector2 spot)
        {
            spot = Vector2.Zero;
            switch (habitat)
            {
                case Habitat.Ground:
                    // Down to the first floor with room above it.
                    for (var j = y; j < y + 30; j++)
                    {
                        if (!WorldGen.InWorld(x, j + 1, 10)) return false;
                        if (!Solid(x, j + 1) || !Box(x, j - h, w, h + 1, Air) || !Box(x, j + 1, w, 1, Solid)) continue;
                        spot = new Vector2(x * 16, (j + 1) * 16 - h * 16);
                        return true;
                    }

                    return false;

                case Habitat.Air:
                    if (!Box(x, y, w + 1, h + 1, Air)) return false;
                    spot = new Vector2(x * 16, y * 16);
                    return true;

                case Habitat.Ceiling:
                    for (var j = y; j > y - 30; j--)
                    {
                        if (!WorldGen.InWorld(x, j - 1, 10)) return false;
                        if (!Solid(x, j - 1) || !Box(x, j, w, h + 2, Air)) continue;
                        spot = new Vector2(x * 16, j * 16);
                        return true;
                    }

                    return false;

                case Habitat.Water:
                case Habitat.Lava:
                    var lava = habitat == Habitat.Lava;
                    if (!Box(x, y, w + 1, h + 1, (i, j) =>
                        {
                            var tile = Main.tile[i, j];
                            return tile.liquid > 200 && tile.lava() == lava && !tile.honey() && !tile.shimmer() && !Solid(i, j);
                        }))
                        return false;
                    spot = new Vector2(x * 16, y * 16);
                    return true;

                case Habitat.Inside:
                    if (!Box(x, y, w, h, Solid)) return false;
                    spot = new Vector2(x * 16, y * 16);
                    return true;
            }

            return false;
        }

        // ---------------------------------------------------------------- Deaths

        private static IEntitySource Source
        {
            get { return Main.LocalPlayer.GetItemSource_Misc(0); }
        }

        /// <summary>
        /// What a creature leaves: coins, some of the game's items, and maybe its relic. Online the server is told of
        /// each, so everyone sees them on the ground.
        /// </summary>
        internal static void Killed(Creature creature)
        {
            var kind = creature.Kind;
            if (kind == null) return;

            Bestiary.Count(kind.Id);

            var at = creature.Center;
            DropCoins(at, (int) (kind.Coins * Math.Max(1f, LifePower * 0.8f)));

            foreach (var loot in kind.Loot)
            {
                if (loot.Length < 4 || Main.rand.Next(Math.Max(1, loot[3])) != 0) continue;
                Drop(at, loot[0], Main.rand.Next(loot[1], loot[2] + 1), 0);
            }

            if (kind.Relic > 0)
            {
                var chance = kind.RelicChance;
                if (Main.expertMode) chance = Math.Max(1, chance * 4 / 5);
                if (Main.rand.Next(Math.Max(1, chance)) == 0)
                {
                    var relic = Relics.Get(kind.Relic);
                    if (relic != null) Drop(at, relic.Carrier, 1, relic.Prefix);
                }
            }
        }

        public static void Drop(Vector2 at, int type, int stack, int prefix)
        {
            if (type <= 0 || stack <= 0) return;
            // As the game's own RequestNewItem does, but the relic gets its name and look before anyone can pick it up.
            var index = Item.NewItem(Source, at, type, stack, prefix, NewItemOwnership.None, null, null, false);
            if (index >= 0 && index < Main.item.Length && Main.item[index] != null) Relics.Apply(Main.item[index].inner);
            if (Main.netMode == 1) NetMessage.SendData(21, -1, -1, null, index, 0f, 0f, 0f, 0, 0, 0);
        }

        private static void DropCoins(Vector2 at, int copper)
        {
            if (copper <= 0) return;
            var gold = copper / 10000;
            var silver = copper / 100 % 100;
            var rest = copper % 100;
            if (gold > 0) Drop(at, ItemID.GoldCoin, gold, 0);
            if (silver > 0) Drop(at, ItemID.SilverCoin, silver, 0);
            if (rest > 0) Drop(at, ItemID.CopperCoin, rest, 0);
        }
    }

    /// <summary>
    /// How many of each kind this computer has seen fall, for the guide's book.
    /// </summary>
    public static class Bestiary
    {
        private const string Section = "ZeniteBestiario";

        public static int Kills(string id)
        {
            int count;
            return int.TryParse(MenuStore.Read(Section, id, "0"), out count) ? count : 0;
        }

        public static void Count(string id)
        {
            MenuStore.Write(Section, id, (Kills(id) + 1).ToString());
        }
    }
}
