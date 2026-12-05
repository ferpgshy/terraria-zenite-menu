using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;

namespace TranscendPlugins.Shared.Storage
{
    /// <summary>
    /// One of the kinds of item a chest can be kept for.
    /// </summary>
    public sealed class StorageCategory
    {
        public int Number;
        public string Name;
        public string About;
        public Color Color;

        /// <summary>
        /// The item drawn as its picture.
        /// </summary>
        public int Icon;
    }

    /// <summary>
    /// The fourteen kinds of item, and which one each item is. Everything about sorting items into kinds is here, so
    /// that it can be changed in one place. Every item is in exactly one; one the rules do not place is in Outros.
    /// </summary>
    public static class StorageCategories
    {
        public const int Weapons = 1;
        public const int Armor = 2;
        public const int Vanity = 3;
        public const int Tools = 4;
        public const int Fishing = 5;
        public const int Potions = 6;
        public const int Food = 7;
        public const int Bosses = 8;
        public const int Ores = 9;
        public const int Materials = 10;
        public const int Plants = 11;
        public const int Blocks = 12;
        public const int Furniture = 13;
        public const int Other = 14;

        /// <summary>
        /// For coins, which are never put away.
        /// </summary>
        public const int None = 0;

        public static readonly StorageCategory[] All =
        {
            Make(Weapons, "Armas e munição", "Corpo a corpo, à distância, mágicas, invocação, chicotes e toda munição.",
                new Color(230, 70, 70), ItemID.IronBroadsword),
            Make(Armor, "Armaduras e acessórios", "Capacete, peitoral, calças, acessórios e asas.",
                new Color(120, 150, 255), ItemID.IronHelmet),
            Make(Vanity, "Vaidade", "Roupas, tinturas e itens só de visual.", new Color(255, 130, 210), ItemID.TopHat),
            Make(Tools, "Ferramentas", "Picaretas, machados, martelos, brocas, ganchos, chaves e varinhas.",
                new Color(200, 200, 210), ItemID.IronPickaxe),
            Make(Fishing, "Pesca", "Varas, iscas, peixes (os de missão incluídos) e caixotes.", new Color(70, 200, 230),
                ItemID.WoodFishingPole),
            Make(Potions, "Poções", "Vida, mana, efeitos e frascos.", new Color(240, 60, 130), ItemID.HealingPotion),
            Make(Food, "Comidas", "Tudo que dá Bem Alimentado.", new Color(255, 170, 60), ItemID.CookedFish),
            Make(Bosses, "Chefes e eventos", "Invocadores e bolsas de chefe.", new Color(170, 90, 230),
                ItemID.SuspiciousLookingEye),
            Make(Ores, "Minérios, barras e gemas", "Minérios, barras e gemas.", new Color(255, 215, 60), ItemID.GoldOre),
            Make(Materials, "Materiais", "Gel, lentes, almas, fragmentos, couro e outros de criação.",
                new Color(150, 230, 120), ItemID.Gel),
            Make(Plants, "Plantas", "Ervas, sementes, cogumelos, bolotas, girassóis e abóboras.", new Color(60, 180, 80),
                ItemID.Daybloom),

            Make(Blocks, "Blocos e paredes", "Terra, pedra, areia, madeira, tijolos, paredes e plataformas.",
                new Color(170, 120, 80), ItemID.StoneBlock),
            Make(Furniture, "Móveis e decoração",
                "Mesas, cadeiras, portas, tochas, baús, estações, quadros, troféus, estátuas e bandeiras.",
                new Color(220, 150, 100), ItemID.WoodenChair),
            Make(Other, "Outros",
                "Fiação, mecanismos, montarias, pets, itens de melhoria e o que não couber nas outras.",
                new Color(150, 150, 165), ItemID.Wire)
        };

        private static StorageCategory Make(int number, string name, string about, Color color, int icon)
        {
            return new StorageCategory { Number = number, Name = name, About = about, Color = color, Icon = icon };
        }

        public static StorageCategory Get(int number)
        {
            return number >= 1 && number <= All.Length ? All[number - 1] : null;
        }

        #region Which kind an item is

        private static int[] kinds;

        /// <summary>
        /// The kind of an item, worked out once for every item.
        /// </summary>
        public static int Of(int type)
        {
            if (kinds == null)
            {
                var made = new int[ItemID.Count];
                for (var i = 0; i < made.Length; i++) made[i] = Work(i);
                kinds = made;
            }

            return type > 0 && type < kinds.Length ? kinds[type] : Other;
        }

        private static readonly int[] summons =
        {
            ItemID.SlimeCrown, ItemID.SuspiciousLookingEye, ItemID.WormFood, ItemID.BloodySpine, ItemID.Abeemination,
            ItemID.DeerThing, ItemID.GuideVoodooDoll, ItemID.QueenSlimeCrystal, ItemID.MechanicalEye,
            ItemID.MechanicalWorm, ItemID.MechanicalSkull, ItemID.LihzahrdPowerCell, ItemID.TruffleWorm,
            ItemID.CelestialSigil, ItemID.EmpressButterfly, ItemID.GoblinBattleStandard, ItemID.PirateMap,
            ItemID.SnowGlobe, ItemID.SolarTablet, ItemID.BloodMoonStarter, ItemID.PumpkinMoonMedallion,
            ItemID.NaughtyPresent, ItemID.DD2ElderCrystal, ItemID.ClothierVoodooDoll
        };

        private static readonly int[] keys =
        {
            ItemID.GoldenKey, ItemID.ShadowKey, ItemID.TempleKey, ItemID.JungleKey, ItemID.CorruptionKey,
            ItemID.CrimsonKey, ItemID.HallowedKey, ItemID.FrozenKey, ItemID.DungeonDesertKey, ItemID.LightKey,
            ItemID.NightKey
        };

        private static readonly int[] herbs =
        {
            ItemID.Daybloom, ItemID.Moonglow, ItemID.Blinkroot, ItemID.Deathweed, ItemID.Waterleaf,
            ItemID.Fireblossom, ItemID.Shiverthorn, ItemID.Mushroom, ItemID.GlowingMushroom, ItemID.VileMushroom,
            ItemID.ViciousMushroom, ItemID.Acorn,

            // Flowers and plants that stand in the world, which would otherwise count as decoration.
            ItemID.Sunflower, ItemID.Pumpkin, ItemID.StrangePlant1, ItemID.StrangePlant2, ItemID.StrangePlant3,
            ItemID.StrangePlant4
        };

        /// <summary>
        /// What the player uses once to grow for good.
        /// </summary>
        private static readonly int[] upgrades =
        {
            ItemID.LifeCrystal, ItemID.LifeFruit, ItemID.ManaCrystal, ItemID.AegisCrystal, ItemID.AegisFruit,
            ItemID.ArcaneCrystal, ItemID.Ambrosia, ItemID.GummyWorm, ItemID.GalaxyPearl, ItemID.PeddlersSatchel,
            ItemID.CombatBook, ItemID.CombatBookVolumeTwo, ItemID.ArtisanLoaf, ItemID.TorchGodsFavor,
            ItemID.MinecartPowerup
        };

        private static bool In(int[] set, int type)
        {
            return set != null && type >= 0 && type < set.Length && set[type] > -1;
        }

        private static bool In(bool[] set, int type)
        {
            return set != null && type >= 0 && type < set.Length && set[type];
        }

        /// <summary>
        /// The rules, in order: the first that fits decides.
        /// </summary>
        private static int Work(int type)
        {
            Item item;
            if (type <= 0 || !ContentSamples.ItemsByType.TryGetValue(type, out item)) return Other;

            try
            {
                return Decide(type, item);
            }
            catch (Exception)
            {
                return Other;
            }
        }

        private static int Decide(int type, Item item)
        {
            if (item.IsACoin) return None;

            if (In(ItemID.Sets.IsQuestFish, type) || In(ItemID.Sets.IsBasicFish, type) || In(ItemID.Sets.IsFishingCrate, type) ||
                In(ItemID.Sets.SortingPriorityToolsFishing, type) || item.fishingPole > 0 || item.bait > 0 || item.questItem)
                return Fishing;

            if (Array.IndexOf(summons, type) >= 0 || In(ItemID.Sets.BossBag, type) ||
                In(ItemID.Sets.SortingPriorityMiscBossBags, type))
                return Bosses;

            if (Array.IndexOf(upgrades, type) >= 0) return Other;
            if (item.mech || In(ItemID.Sets.SortingPriorityWiring, type)) return Other;
            if (item.mountType >= 0) return Other;
            if (item.buffType > 0 && item.buffType < Main.vanityPet.Length &&
                (Main.vanityPet[item.buffType] || Main.lightPet[item.buffType])) return Other;

            if (item.vanity || item.dye > 0 || item.hairDye >= 0) return Vanity;
            if (item.accessory || item.headSlot >= 0 || item.bodySlot >= 0 || item.legSlot >= 0) return Armor;

            if (item.pick > 0 || item.axe > 0 || item.hammer > 0 || item.tileWand > 0 || Array.IndexOf(keys, type) >= 0 ||
                In(ItemID.Sets.IsDrill, type) || In(ItemID.Sets.IsChainsaw, type) || In(ItemID.Sets.SortingPriorityToolsKeys, type) ||
                In(ItemID.Sets.SortingPriorityTerraforming, type) ||
                item.shoot > 0 && item.shoot < Main.projHook.Length && Main.projHook[item.shoot])
                return Tools;

            if (item.ammo > 0 || item.damage > 0 && !item.consumable || item.damage > 0 && item.createTile < 0 && item.buffType <= 0)
                return Weapons;

            if (In(ItemID.Sets.IsFood, type)) return Food;
            if (item.healLife > 0 || item.healMana > 0 || item.consumable && item.buffType > 0 && item.buffTime > 0)
                return Potions;

            var tile = item.createTile;

            if (tile >= 0 && tile < TileID.Sets.Ore.Length && TileID.Sets.Ore[tile] || tile == TileID.MetalBars ||
                tile == TileID.ExposedGems || In(ItemID.Sets.SortingPriorityMiscGems, type))
                return Ores;

            if (Array.IndexOf(herbs, type) >= 0 || In(ItemID.Sets.SortingPriorityMiscHerbsAndSeeds, type) ||
                In(ItemID.Sets.SortingPriorityMiscAcorns, type) || In(ItemID.Sets.GrassSeeds, type) ||
                tile == TileID.ImmatureHerbs || tile == TileID.Saplings)
                return Plants;

            if (item.createWall > 0) return Blocks;
            if (tile >= 0 && tile < TileID.Sets.Platforms.Length && TileID.Sets.Platforms[tile]) return Blocks;
            if (tile >= 0 && tile < Main.tileFrameImportant.Length && !Main.tileFrameImportant[tile]) return Blocks;
            if (tile >= 0) return Furniture;

            if (item.material || In(ItemID.Sets.SortingPriorityMaterials, type)) return Materials;

            return Other;
        }

        #endregion
    }
}
