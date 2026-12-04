using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent.Prefixes;
using Terraria.ID;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// The groups a list of ids can be narrowed to: weapons or blocks for items, bosses for creatures, good or bad
    /// effects, and so on, plus the items the player has with them.
    /// </summary>
    public static class Categories
    {
        public const string All = "Tudo";
        public const string Owned = "No inventário";

        private static readonly string[] ItemGroups =
        {
            "Armas", "Munição", "Ferramentas", "Armaduras", "Acessórios", "Consumíveis", "Blocos", "Decorativos",
            "Diversos"
        };

        private static readonly string[] NpcGroups = { "Chefes", "Inimigos", "Criaturas", "Moradores", "Outros" };
        private static readonly string[] BuffGroups = { "Bons", "Ruins" };
        private static readonly string[] TileGroups = { "Minérios", "Outros" };
        private static readonly string[] ProjectileGroups = { "Lacaios e sentinelas", "Outros" };

        private static readonly string[] PrefixGroups =
        {
            "Acessórios", "Corpo a corpo", "À distância", "Mágicas", "Invocação"
        };

        private static readonly string[] None = new string[0];

        /// <summary>
        /// The chips to show for a kind of id, starting with what the player has, for items, and then everything.
        /// Empty for a kind with no groups.
        /// </summary>
        public static string[] ChipsFor(Type idClass)
        {
            var groups = GroupsOf(idClass);
            if (groups.Length == 0) return None;

            var chips = new List<string>();
            if (idClass == typeof(ItemID)) chips.Add(Owned);
            chips.Add(All);
            chips.AddRange(groups);

            return chips.ToArray();
        }

        private static string[] GroupsOf(Type idClass)
        {
            if (idClass == typeof(ItemID)) return ItemGroups;
            if (idClass == typeof(NPCID)) return NpcGroups;
            if (idClass == typeof(BuffID)) return BuffGroups;
            if (idClass == typeof(TileID)) return TileGroups;
            if (idClass == typeof(ProjectileID)) return ProjectileGroups;
            if (idClass == typeof(PrefixID)) return PrefixGroups;

            return None;
        }

        /// <summary>
        /// Whether an id belongs to a chip. <see cref="All"/> takes everything.
        /// </summary>
        public static bool Holds(Type idClass, string chip, int id)
        {
            if (chip == null || chip == All) return true;

            try
            {
                if (chip == Owned) return IsOwned(id);
                if (idClass == typeof(ItemID)) return ItemGroup(id) == chip;
                if (idClass == typeof(NPCID)) return NpcGroup(id) == chip;
                if (idClass == typeof(BuffID)) return (id > 0 && id < Main.debuff.Length && Main.debuff[id]) == (chip == "Ruins");
                if (idClass == typeof(TileID))
                    return (id >= 0 && id < TileID.Sets.Ore.Length && TileID.Sets.Ore[id]) == (chip == "Minérios");
                if (idClass == typeof(ProjectileID)) return IsMinion(id) == (chip == "Lacaios e sentinelas");
                if (idClass == typeof(PrefixID)) return PrefixGroup(chip, id);
            }
            catch (Exception)
            {
                // Something the game has no sample of goes in no group but everything.
            }

            return false;
        }

        #region Items

        private static HashSet<int> owned = new HashSet<int>();
        private static uint ownedAt = uint.MaxValue;

        /// <summary>
        /// Whether the player has the item in the inventory, the coins and ammo included, counted once a tick.
        /// </summary>
        private static bool IsOwned(int type)
        {
            if (ownedAt != Main.GameUpdateCount)
            {
                ownedAt = Main.GameUpdateCount;
                owned = new HashSet<int>();

                var player = Main.LocalPlayer;
                if (player != null && player.inventory != null)
                    foreach (var item in player.inventory)
                        if (item != null && !item.IsAir) owned.Add(item.type);
            }

            return owned.Contains(type);
        }

        /// <summary>
        /// Whether the player has anything at all, so that a list of items can start on what they have.
        /// </summary>
        public static bool OwnsAnything()
        {
            IsOwned(0);
            return owned.Count > 0;
        }

        public static string ItemGroup(int id)
        {
            Item item;
            if (!ContentSamples.ItemsByType.TryGetValue(id, out item) || item.type != id) return null;

            if (item.pick > 0 || item.axe > 0 || item.hammer > 0 || item.fishingPole > 0) return "Ferramentas";
            if (item.vanity) return "Decorativos";
            if (item.accessory) return "Acessórios";
            if (item.headSlot > 0 || item.bodySlot > 0 || item.legSlot > 0) return "Armaduras";
            if (item.createTile >= 0 || item.createWall > 0) return "Blocos";
            if (item.ammo > 0) return "Munição";
            if (item.damage > 0) return "Armas";
            if (item.consumable) return "Consumíveis";

            return "Diversos";
        }

        #endregion

        public static string NpcGroup(int id)
        {
            Terraria.NPC npc;
            if (!ContentSamples.NpcsByNetId.TryGetValue(id, out npc) || npc.type != id) return null;

            if (npc.boss) return "Chefes";
            if (npc.townNPC) return "Moradores";
            if (npc.catchItem > 0) return "Criaturas";
            if (!npc.friendly && npc.damage > 0) return "Inimigos";

            return "Outros";
        }

        private static bool IsMinion(int id)
        {
            Projectile projectile;
            return ContentSamples.ProjectilesByType.TryGetValue(id, out projectile) &&
                   (projectile.minion || projectile.sentry);
        }

        /// <summary>
        /// The first group a prefix is in, or null.
        /// </summary>
        public static string PrefixKind(int id)
        {
            foreach (var chip in PrefixGroups)
                if (PrefixGroup(chip, id)) return chip;

            return null;
        }

        private static bool PrefixGroup(string chip, int id)
        {
            switch (chip)
            {
                case "Acessórios": return Has(PrefixLegacy.Prefixes.PrefixesForAccessories, id);
                case "Corpo a corpo":
                    return Has(PrefixLegacy.Prefixes.PrefixesForSwords, id) ||
                           Has(PrefixLegacy.Prefixes.PrefixesForSpears, id) ||
                           Has(PrefixLegacy.Prefixes.PrefixesForBoomeransAndChakrums, id);
                case "À distância": return Has(PrefixLegacy.Prefixes.PrefixesForGunsBows, id);
                case "Mágicas": return Has(PrefixLegacy.Prefixes.PrefixesForMagic, id);
                case "Invocação": return Has(PrefixLegacy.Prefixes.PrefixesForSummons, id);
                default: return false;
            }
        }

        private static bool Has(int[] list, int id)
        {
            return list != null && Array.IndexOf(list, id) >= 0;
        }
    }
}
