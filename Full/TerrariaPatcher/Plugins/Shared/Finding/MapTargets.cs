using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.Map;

namespace TranscendPlugins.Shared.Finding
{
    /// <summary>
    /// What can be looked for on the map. These numbers are saved in Plugins.ini, so never change or reuse one.
    /// </summary>
    public static class MapTargetID
    {
        public const int Copper = 1, Tin = 2, Iron = 3, Lead = 4, Silver = 5, Tungsten = 6, Gold = 7, Platinum = 8;
        public const int Demonite = 9, Crimtane = 10, Meteorite = 11, Obsidian = 12, Hellstone = 13;
        public const int Silt = 14, Slush = 15, DesertFossil = 16, SturdyFossil = 17;

        public const int Cobalt = 20, Palladium = 21, Mythril = 22, Orichalcum = 23, Adamantite = 24, Titanium = 25;
        public const int Chlorophyte = 26, Luminite = 27;

        public const int Amethyst = 30, Topaz = 31, Sapphire = 32, Emerald = 33, Ruby = 34, Diamond = 35, Amber = 36;
        public const int GemTrees = 37, CrystalShards = 38, GelatinCrystals = 39;

        public const int LifeCrystal = 40, LifeFruit = 41, ManaCrystal = 42, LifeCrystalBoulder = 43;

        public const int StrangePlants = 50, DyePlants = 51, Herbs = 52, JungleSpores = 53, NaturesGift = 54;
        public const int AbigailsFlower = 55, GlowTulip = 56;

        public const int EnchantedSword = 60, FakeSword = 61, WaterBolt = 62, CoinPiles = 63, Digtoise = 64;
        public const int ChilletEgg = 65, HeartStatue = 66, StarStatue = 67, BombStatue = 68, OtherStatues = 69;
        public const int Pots = 70;

        public const int PlanteraBulb = 80, BeeLarva = 81, ShadowOrb = 82, CrimsonHeart = 83;
        public const int DemonAltar = 84, CrimsonAltar = 85, LihzahrdAltar = 86;

        public const int Extractinator = 90, SharpeningStation = 91, BewitchingTable = 92, AlchemyTable = 93;
        public const int Hellforge = 94;

        public const int WoodenChest = 100, GoldChest = 101, LockedGoldChest = 102, ShadowChest = 103, IceChest = 104;
        public const int IvyChest = 105, MahoganyChest = 106, WaterChest = 107, SkywareChest = 108, WebChest = 109;
        public const int LivingWoodChest = 110, MushroomChest = 111, GraniteChest = 112, MarbleChest = 113;
        public const int DesertChest = 114, LihzahrdChest = 115, BiomeChests = 116, DeadMansChest = 117;
        public const int OtherChests = 118, TrappedChests = 119;
    }

    /// <summary>
    /// Something that can be chosen. It has the icon and the name of an item, or the name the map itself uses.
    /// </summary>
    public sealed class MapTarget
    {
        public int Id;
        public string Group;
        public int Item;

        /// <summary>
        /// The tile whose name on the map is the one to use, or -1 for the name of the item.
        /// </summary>
        public int NameTile = -1;
        public int NameOption;

        /// <summary>
        /// Only for what the game has no name for.
        /// </summary>
        public string OwnName;

        /// <summary>
        /// Whether it stands for several things, each with an item of its own, which then names what was found.
        /// </summary>
        public bool ManyKinds;

        /// <summary>
        /// Which of the game's names for chests is the one to use, for one whose item does not say that it is locked,
        /// or -1 for none.
        /// </summary>
        public int ChestName = -1;

        /// <summary>
        /// Which one shows when several share a spot. The higher one wins.
        /// </summary>
        public int Worth;

        public string Name
        {
            get
            {
                if (OwnName != null) return OwnName;
                if (ChestName >= 0) return Lang.chestType[ChestName].Value;

                // Some tiles have no name on the map, such as Hellstone, Obsidian and Luminite.
                if (NameTile >= 0 && NameTile < MapHelper.tileOptionCounts.Length && MapHelper.HasOption(NameTile, NameOption))
                {
                    var name = Lang.GetMapObjectName(MapHelper.TileToLookup(NameTile, NameOption));
                    if (!string.IsNullOrEmpty(name)) return name;
                }

                return Lang.GetItemNameValue(Item);
            }
        }
    }

    public static class MapTargets
    {
        public const string Ores = "Minérios", Hardmode = "Modo Difícil", Gems = "Gemas", Life = "Vida e mana";
        public const string Plants = "Plantas", Treasure = "Tesouros", Bosses = "Chefes e altares", Chests = "Baús";
        public const string Stations = "Estações";

        public static readonly List<MapTarget> All = new List<MapTarget>();

        private static readonly List<TileRule> rules = new List<TileRule>();
        private static readonly Dictionary<int, MapTarget> byId = new Dictionary<int, MapTarget>();

        static MapTargets()
        {
            // Blocks go by the name they have on the map ("Ouro"), and by their item's when they have none there.
            Block(MapTargetID.Copper, Ores, TileID.Copper, ItemID.CopperOre, 10);
            Block(MapTargetID.Tin, Ores, TileID.Tin, ItemID.TinOre, 11);
            Block(MapTargetID.Iron, Ores, TileID.Iron, ItemID.IronOre, 12);
            Block(MapTargetID.Lead, Ores, TileID.Lead, ItemID.LeadOre, 13);
            Block(MapTargetID.Silver, Ores, TileID.Silver, ItemID.SilverOre, 14);
            Block(MapTargetID.Tungsten, Ores, TileID.Tungsten, ItemID.TungstenOre, 15);
            Block(MapTargetID.Gold, Ores, TileID.Gold, ItemID.GoldOre, 16);
            Block(MapTargetID.Platinum, Ores, TileID.Platinum, ItemID.PlatinumOre, 17);
            Block(MapTargetID.Demonite, Ores, TileID.Demonite, ItemID.DemoniteOre, 30);
            Block(MapTargetID.Crimtane, Ores, TileID.Crimtane, ItemID.CrimtaneOre, 31);
            Block(MapTargetID.Meteorite, Ores, TileID.Meteorite, ItemID.Meteorite, 40);
            Block(MapTargetID.Obsidian, Ores, TileID.Obsidian, ItemID.Obsidian, 5);
            Block(MapTargetID.Hellstone, Ores, TileID.Hellstone, ItemID.Hellstone, 35);

            // Both fossils are just "Fóssil" on the map, so these go by their items.
            Block(MapTargetID.DesertFossil, Ores, TileID.DesertFossil, ItemID.DesertFossil, 18).NameTile = -1;
            Block(MapTargetID.SturdyFossil, Ores, TileID.FossilOre, ItemID.FossilOre, 19).NameTile = -1;
            Block(MapTargetID.Silt, Ores, TileID.Silt, ItemID.SiltBlock, 2);
            Block(MapTargetID.Slush, Ores, TileID.Slush, ItemID.SlushBlock, 3);

            Block(MapTargetID.Cobalt, Hardmode, TileID.Cobalt, ItemID.CobaltOre, 50);
            Block(MapTargetID.Palladium, Hardmode, TileID.Palladium, ItemID.PalladiumOre, 51);
            Block(MapTargetID.Mythril, Hardmode, TileID.Mythril, ItemID.MythrilOre, 52);
            Block(MapTargetID.Orichalcum, Hardmode, TileID.Orichalcum, ItemID.OrichalcumOre, 53);
            Block(MapTargetID.Adamantite, Hardmode, TileID.Adamantite, ItemID.AdamantiteOre, 54);
            Block(MapTargetID.Titanium, Hardmode, TileID.Titanium, ItemID.TitaniumOre, 55);
            Block(MapTargetID.Chlorophyte, Hardmode, TileID.Chlorophyte, ItemID.ChlorophyteOre, 56);
            Block(MapTargetID.Luminite, Hardmode, TileID.LunarOre, ItemID.LunarOre, 57);

            // In stone, lying exposed (the order there is not the same), and in the small piles.
            Gem(MapTargetID.Amethyst, TileID.Amethyst, 0, 19, ItemID.Amethyst, 20);
            Gem(MapTargetID.Topaz, TileID.Topaz, 1, 20, ItemID.Topaz, 21);
            Gem(MapTargetID.Sapphire, TileID.Sapphire, 2, 21, ItemID.Sapphire, 22);
            Gem(MapTargetID.Emerald, TileID.Emerald, 3, 22, ItemID.Emerald, 23);
            Gem(MapTargetID.Ruby, TileID.Ruby, 4, 23, ItemID.Ruby, 24);
            Gem(MapTargetID.Diamond, TileID.Diamond, 5, 24, ItemID.Diamond, 26);
            Gem(MapTargetID.Amber, TileID.AmberStoneBlock, 6, -1, ItemID.Amber, 25);

            Named(MapTargetID.GemTrees, Gems, ItemID.GemTreeDiamondSeed, "Árvores de joias", 8);
            for (int tile = TileID.TreeTopaz; tile <= TileID.TreeAmber; tile++)
            {
                var seed = ItemID.GemTreeTopazSeed + (tile - TileID.TreeTopaz);
                Rule(MapTargetID.GemTrees, tile, null, (x, y) => seed);
            }

            // Every frame from 324 on is a Gelatin Crystal (SceneMetrics.IsValidForOreFinder, KillTile_GetItemDrops).
            Add(MapTargetID.CrystalShards, Gems, ItemID.CrystalShard, 27);
            Rule(MapTargetID.CrystalShards, TileID.Crystals, (x, y) => x < 324);
            Add(MapTargetID.GelatinCrystals, Gems, ItemID.QueenSlimeCrystal, 58);
            Rule(MapTargetID.GelatinCrystals, TileID.Crystals, (x, y) => x >= 324);

            Thing(MapTargetID.LifeCrystal, Life, TileID.Heart, 2, 2, ItemID.LifeCrystal, 70);
            Thing(MapTargetID.LifeFruit, Life, TileID.LifeFruit, 2, 2, ItemID.LifeFruit, 75);
            Thing(MapTargetID.ManaCrystal, Life, TileID.ManaCrystal, 2, 2, ItemID.ManaCrystal, 60);
            Thing(MapTargetID.LifeCrystalBoulder, Life, TileID.LifeCrystalBoulder, 2, 2, ItemID.LifeCrystalBoulder, 4);

            // 34 pixels each. Kinds 8 to 11 are the Strange Plants.
            Add(MapTargetID.StrangePlants, Plants, ItemID.StrangePlant1, 45);
            Rule(MapTargetID.StrangePlants, TileID.DyePlants, (x, y) => x / 34 >= 8 && x / 34 <= 11,
                (x, y) => ItemID.StrangePlant1 + x / 34 - 8);
            Named(MapTargetID.DyePlants, Plants, ItemID.TealMushroom, "Plantas para corantes", 9);
            Rule(MapTargetID.DyePlants, TileID.DyePlants, (x, y) => x / 34 < 8, (x, y) => ItemID.TealMushroom + x / 34);

            Named(MapTargetID.Herbs, Plants, ItemID.Daybloom, "Ervas", 1);
            Rule(MapTargetID.Herbs, TileID.ImmatureHerbs, null, HerbItem);
            Rule(MapTargetID.Herbs, TileID.MatureHerbs, null, HerbItem);
            Rule(MapTargetID.Herbs, TileID.BloomingHerbs, null, HerbItem);

            Add(MapTargetID.JungleSpores, Plants, ItemID.JungleSpores, 6);
            Rule(MapTargetID.JungleSpores, TileID.JunglePlants, (x, y) => x == 144);
            Add(MapTargetID.NaturesGift, Plants, ItemID.NaturesGift, 46);
            Rule(MapTargetID.NaturesGift, TileID.JunglePlants, (x, y) => x == 162);
            Block(MapTargetID.AbigailsFlower, Plants, TileID.AbigailsFlower, ItemID.AbigailsFlower, 47);
            Block(MapTargetID.GlowTulip, Plants, TileID.GlowTulip, ItemID.GlowTulip, 48);

            // Kind 17 of these 3x2 piles holds the sword (1 in 30 is a Terragrim). Kind 15 of the others only looks
            // like it, and is also a common decoration in caves.
            Thing(MapTargetID.EnchantedSword, Treasure, TileID.LargePiles2, 3, 2, ItemID.EnchantedSword, 90,
                (x, y) => x / 54 == 17 && y < 36);
            Thing(MapTargetID.FakeSword, Treasure, TileID.LargePiles, 3, 2, ItemID.EnchantedSword, 0,
                (x, y) => x / 54 == 15 && y < 36).OwnName = "Espada Encantada falsa";

            Add(MapTargetID.WaterBolt, Treasure, ItemID.WaterBolt, 85);
            Rule(MapTargetID.WaterBolt, TileID.Books, (x, y) => x == 90);

            Named(MapTargetID.CoinPiles, Treasure, ItemID.GoldCoin, "Montes de moedas", 28);
            Object(MapTargetID.CoinPiles, TileID.SmallPiles, 2, 1, (x, y) => y == 18 && x / 36 >= 16 && x / 36 <= 18,
                (x, y) => ItemID.CopperCoin + x / 36 - 16);
            Object(MapTargetID.CoinPiles, TileID.LargePiles, 3, 2, (x, y) => x / 54 >= 16 && x / 54 <= 21,
                (x, y) => ItemID.CopperCoin + (x / 54 - 16) / 2);

            Thing(MapTargetID.Digtoise, Treasure, TileID.PalworldDigtoiseSleeping, 2, 2, ItemID.PalworldDigtoise, 88);
            Thing(MapTargetID.ChilletEgg, Treasure, TileID.PalworldChilletEgg, 2, 2, ItemID.PalworldChilletEgg, 87);

            // These come before the other statues, since the first rule that fits is the one that counts.
            Thing(MapTargetID.HeartStatue, Treasure, TileID.Statues, 2, 3, ItemID.HeartStatue, 66,
                (x, y) => StatueKind(x, y) == 37);
            Thing(MapTargetID.StarStatue, Treasure, TileID.Statues, 2, 3, ItemID.StarStatue, 67,
                (x, y) => StatueKind(x, y) == 2);
            Thing(MapTargetID.BombStatue, Treasure, TileID.Statues, 2, 3, ItemID.BombStatue, 65,
                (x, y) => StatueKind(x, y) == 17);
            Named(MapTargetID.OtherStatues, Treasure, ItemID.AngelStatue, "Outras estátuas", 7);
            Object(MapTargetID.OtherStatues, TileID.Statues, 2, 3, null, (x, y) => WorldGen.StatueStyleToItem(StatueKind(x, y)));
            Object(MapTargetID.OtherStatues, TileID.MushroomStatue, 2, 3, null, (x, y) => ItemID.MushroomStatue);
            Object(MapTargetID.OtherStatues, TileID.CatBast, 2, 3, null, (x, y) => ItemID.CatBast);

            Thing(MapTargetID.Pots, Treasure, TileID.Pots, 2, 2, ItemID.ClayPot, -1).NameTile = TileID.Pots;

            // The game has no item for the bulb or the larva, so these are the nearest ones.
            Thing(MapTargetID.PlanteraBulb, Bosses, TileID.PlanteraBulb, 2, 2, ItemID.PlanteraMask, 95).NameTile = TileID.PlanteraBulb;
            Thing(MapTargetID.BeeLarva, Bosses, TileID.Larva, 3, 3, ItemID.Abeemination, 94).NameTile = TileID.Larva;
            Thing(MapTargetID.ShadowOrb, Bosses, TileID.ShadowOrbs, 2, 2, ItemID.ShadowOrb, 80, (x, y) => x < 36);
            Thing(MapTargetID.CrimsonHeart, Bosses, TileID.ShadowOrbs, 2, 2, ItemID.CrimsonHeart, 81, (x, y) => x >= 36);

            // The icons the game itself shows by the mouse over an altar (Player.TileInteractionsMouseOver).
            Thing(MapTargetID.DemonAltar, Bosses, TileID.DemonAltar, 3, 2, ItemID.DemonAltarIcon, 78, (x, y) => x < 54)
                .NameTile = TileID.DemonAltar;
            var crimson = Thing(MapTargetID.CrimsonAltar, Bosses, TileID.DemonAltar, 3, 2, ItemID.CrimsonAltarIcon, 79,
                (x, y) => x >= 54);
            crimson.NameTile = TileID.DemonAltar;
            crimson.NameOption = 1;

            Thing(MapTargetID.LihzahrdAltar, Bosses, TileID.LihzahrdAltar, 3, 2, ItemID.LihzahrdAltar, 96);

            // Stations that worlds are made with.
            Thing(MapTargetID.Extractinator, Stations, TileID.Extractinator, 3, 3, ItemID.Extractinator, 31);
            Thing(MapTargetID.SharpeningStation, Stations, TileID.SharpeningStation, 3, 2, ItemID.SharpeningStation, 33);
            Thing(MapTargetID.BewitchingTable, Stations, TileID.BewitchingTable, 3, 3, ItemID.BewitchingTable, 34);
            Thing(MapTargetID.AlchemyTable, Stations, TileID.AlchemyTable, 3, 3, ItemID.AlchemyTable, 32);
            Thing(MapTargetID.Hellforge, Stations, TileID.Hellforge, 3, 2, ItemID.Hellforge, 30);

            Chest(MapTargetID.WoodenChest, ItemID.Chest, 29, false, 0);
            Chest(MapTargetID.GoldChest, ItemID.GoldChest, 42, false, 1);
            Chest(MapTargetID.LockedGoldChest, ItemID.GoldChest, 43, false, 2).ChestName = 2;
            Chest(MapTargetID.ShadowChest, ItemID.ShadowChest, 64, false, 3, 4);
            Chest(MapTargetID.IceChest, ItemID.IceChest, 44, false, 11);
            Chest(MapTargetID.IvyChest, ItemID.IvyChest, 49, false, 10);
            Chest(MapTargetID.MahoganyChest, ItemID.RichMahoganyChest, 41, false, 8);
            Chest(MapTargetID.WaterChest, ItemID.WaterChest, 61, false, 17);
            Chest(MapTargetID.SkywareChest, ItemID.SkywareChest, 68, false, 13);
            Chest(MapTargetID.WebChest, ItemID.WebCoveredChest, 62, false, 15);
            Chest(MapTargetID.LivingWoodChest, ItemID.LivingWoodChest, 63, false, 12);
            Chest(MapTargetID.MushroomChest, ItemID.MushroomChest, 59, false, 32);
            Chest(MapTargetID.GraniteChest, ItemID.GraniteChest, 38, false, 50);
            Chest(MapTargetID.MarbleChest, ItemID.MarbleChest, 39, false, 51);
            Chest(MapTargetID.DesertChest, ItemID.DesertChest, 37, true, 10);
            Chest(MapTargetID.LihzahrdChest, ItemID.LihzahrdChest, 69, false, 16);

            // Both the locked ones and the ones already opened. The last two are the desert one, in the other set.
            var biome = Chest(MapTargetID.BiomeChests, ItemID.JungleChest, 92, false, 18, 19, 20, 21, 22, 23, 24, 25, 26, 27);
            biome.OwnName = "Baús de bioma do Calabouço";
            biome.ManyKinds = true;
            ChestRule(MapTargetID.BiomeChests, TileID.Containers2, true, 12, 13);

            // On the map this one passes for a Gold Chest. It is a trap.
            Chest(MapTargetID.DeadMansChest, ItemID.DeadMansChest, 36, true, 4);

            Named(MapTargetID.OtherChests, Chests, ItemID.Chest, "Outros baús", 7);
            ChestRule(MapTargetID.OtherChests, TileID.Containers, false);
            ChestRule(MapTargetID.OtherChests, TileID.Containers2, true);

            Named(MapTargetID.TrappedChests, Chests, ItemID.Fake_Chest, "Baús com armadilha", 3);
            Object(MapTargetID.TrappedChests, TileID.FakeContainers, 2, 2, null, (x, y) => WorldGen.GetItemDrop_FakeChests(x / 36, false));
            Object(MapTargetID.TrappedChests, TileID.FakeContainers2, 2, 2, null, (x, y) => WorldGen.GetItemDrop_FakeChests(x / 36, true));
        }

        #region Building the table

        private static MapTarget Add(int id, string group, int item, int worth)
        {
            var target = new MapTarget { Id = id, Group = group, Item = item, Worth = worth };

            All.Add(target);
            byId.Add(id, target);

            return target;
        }

        /// <summary>
        /// One entry for things with an item each, which the game has no name for as a whole.
        /// </summary>
        private static void Named(int id, string group, int item, string name, int worth)
        {
            var target = Add(id, group, item, worth);
            target.OwnName = name;
            target.ManyKinds = true;
        }

        private static void Rule(int target, int tile, Func<int, int, bool> frame, Func<int, int, int> itemOf = null)
        {
            rules.Add(new TileRule { Target = target, Tile = tile, Frame = frame, ItemOf = itemOf });
        }

        private static void Object(int target, int tile, int wide, int high, Func<int, int, bool> frame,
            Func<int, int, int> itemOf = null)
        {
            rules.Add(new TileRule
            {
                Target = target, Tile = tile, Wide = wide, High = high, Frame = frame, ItemOf = itemOf
            });
        }

        private static MapTarget Block(int id, string group, int tile, int item, int worth)
        {
            var target = Add(id, group, item, worth);
            target.NameTile = tile;
            Rule(id, tile, null);

            return target;
        }

        private static MapTarget Thing(int id, string group, int tile, int wide, int high, int item, int worth,
            Func<int, int, bool> frame = null)
        {
            Object(id, tile, wide, high, frame);
            return Add(id, group, item, worth);
        }

        private static void Gem(int id, int stone, int exposed, int pile, int item, int worth)
        {
            Add(id, Gems, item, worth);

            Rule(id, stone, null);
            Rule(id, TileID.ExposedGems, (x, y) => x / 18 == exposed);

            if (pile >= 0) Object(id, TileID.SmallPiles, 2, 1, (x, y) => y == 18 && x / 36 == pile);
        }

        private static MapTarget Chest(int id, int item, int worth, bool second, params int[] kinds)
        {
            ChestRule(id, second ? TileID.Containers2 : TileID.Containers, second, kinds);
            return Add(id, Chests, item, worth);
        }

        private static void ChestRule(int target, int tile, bool second, params int[] kinds)
        {
            Func<int, int, bool> frame = null;
            if (kinds.Length > 0) frame = (x, y) => Array.IndexOf(kinds, x / 36) >= 0;

            Object(target, tile, 2, 2, frame, (x, y) => WorldGen.GetItemDrop_Chests(x / 36, second));
        }

        private static int HerbItem(int x, int y)
        {
            return x / 18 == 6 ? ItemID.Shiverthorn : ItemID.Daybloom + x / 18;
        }

        /// <summary>
        /// The sheet has rows of 55 kinds: three rows for one direction and three more for the other (Check2xX).
        /// </summary>
        private static int StatueKind(int x, int y)
        {
            return x / 36 + y / 54 % 3 * 55;
        }

        #endregion

        /// <summary>
        /// What to call something that was found, given the item that stands for it.
        /// </summary>
        public static string NameOf(int id, int item)
        {
            var target = Find(id);
            if (target == null) return "";

            return target.ManyKinds ? Lang.GetItemNameValue(item) : target.Name;
        }

        public static MapTarget Find(int id)
        {
            MapTarget target;
            return byId.TryGetValue(id, out target) ? target : null;
        }

        /// <summary>
        /// The rules of each tile in which something wanted can be, indexed by the tile, and null for the others.
        /// They keep the order of the table, with the unwanted ones as well: the first that fits says what a tile is.
        /// </summary>
        public static TileRule[][] RulesFor(ICollection<int> wanted)
        {
            var found = new List<TileRule>[TileID.Count];

            foreach (var rule in rules)
                if (wanted.Contains(rule.Target) && found[rule.Tile] == null) found[rule.Tile] = new List<TileRule>();

            foreach (var rule in rules)
                if (found[rule.Tile] != null) found[rule.Tile].Add(rule);

            var result = new TileRule[found.Length][];
            for (var i = 0; i < found.Length; i++)
                if (found[i] != null) result[i] = found[i].ToArray();

            return result;
        }

        public static int[] InGroup(params string[] groups)
        {
            var ids = new List<int>();

            foreach (var target in All)
                if (Array.IndexOf(groups, target.Group) >= 0) ids.Add(target.Id);

            return ids.ToArray();
        }
    }
}
