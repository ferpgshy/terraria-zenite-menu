using System;
using System.Collections.Generic;
using System.Reflection;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.Localization;
using TranscendPlugins.Shared.Recipes;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// Every creature the game's own Bestiary knows: how strong it is, where it lives and what it drops.
    /// </summary>
    public sealed class BestiaryBook : GuideBook
    {
        private static readonly FieldInfo flavorKey =
            typeof(FlavorTextBestiaryInfoElement).GetField("_key", BindingFlags.NonPublic | BindingFlags.Instance);

        protected override string Placeholder
        {
            get { return "Buscar criatura pelo nome"; }
        }

        protected override string[] Groups
        {
            get { return new[] { "Chefes", "Inimigos", "Criaturas", "Moradores", "Outros" }; }
        }

        protected override string[] Intro
        {
            get
            {
                return new[]
                {
                    "Escolha uma criatura para ver a vida, a defesa, onde ela aparece e o que solta.",
                    "Os números são os do modo Clássico. No Perito e no Mestre as criaturas são mais fortes.",
                    "Clique num item que ela solta para ver a receita dele."
                };
            }
        }

        protected override List<GuideEntry> Load()
        {
            var list = new List<GuideEntry>();

            // One line for each page of the game's Bestiary. The pieces of one worm or boss share a page; variants
            // that share a name, such as the many zombies, have pages of their own.
            var seen = new HashSet<BestiaryEntry>();

            foreach (var pair in ContentSamples.NpcsByNetId)
            {
                var npc = pair.Value;
                if (pair.Key == 0 || npc == null) continue;

                var name = Lang.GetNPCNameValue(pair.Key);
                if (string.IsNullOrEmpty(name) || name.StartsWith("NPCName.")) continue;

                BestiaryEntry entry;
                try
                {
                    entry = Main.BestiaryDB == null ? null : Main.BestiaryDB.FindEntryByNPCID(pair.Key);
                }
                catch (Exception)
                {
                    entry = null;
                }

                if (entry == null || entry.Info == null || entry.Info.Count == 0) continue;

                if (!seen.Add(entry)) continue;

                list.Add(new GuideEntry { Id = pair.Key, Npc = pair.Key, Name = name, Group = GroupOf(npc) });
            }

            // Variants with one name are told apart by a number, in the game's own order.
            var named = new Dictionary<string, List<GuideEntry>>();
            foreach (var entry in list)
            {
                List<GuideEntry> same;
                if (!named.TryGetValue(entry.Name, out same)) named[entry.Name] = same = new List<GuideEntry>();
                same.Add(entry);
            }

            foreach (var same in named.Values)
            {
                if (same.Count < 2) continue;

                same.Sort((left, right) => Math.Abs(left.Npc).CompareTo(Math.Abs(right.Npc)));
                for (var i = 0; i < same.Count; i++) same[i].Name += " (" + (i + 1) + ")";
            }

            list.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
            return list;

        }

        private static string GroupOf(Terraria.NPC npc)
        {
            if (npc.boss || NPCID.Sets.ShouldBeCountedAsBossForBestiary[npc.type]) return "Chefes";
            if (npc.townNPC || NPCID.Sets.TownCritter[npc.type]) return "Moradores";
            if (npc.catchItem > 0 || NPCID.Sets.CountsAsCritter[npc.type]) return "Criaturas";
            if (!npc.friendly && npc.damage > 0) return "Inimigos";

            return "Outros";
        }

        protected override string Summary(GuideEntry entry)
        {
            Terraria.NPC npc;
            if (!ContentSamples.NpcsByNetId.TryGetValue(entry.Id, out npc)) return entry.Group;

            return entry.Group + ". Vida " + npc.lifeMax + ", defesa " + npc.defense +
                   (npc.damage > 0 ? ", dano " + npc.damage : "") + ".";
        }

        protected override int PlaceDetails(GuideEntry entry, int x, int y, int width, bool draw)
        {
            var top = y;

            Terraria.NPC npc;
            if (!ContentSamples.NpcsByNetId.TryGetValue(entry.Id, out npc)) return 0;

            y += Block(x, y, width, draw, (left, at, room, now) =>
            {
                var start = at;
                at += Title("Força", left, at, now);
                at += Text("Vida: " + npc.lifeMax + "    Defesa: " + npc.defense +
                           (npc.damage > 0 ? "    Dano: " + npc.damage : ""), left, at, room, now);
                at += Text("Resistência a empurrão: " + (int) Math.Round((1f - Math.Max(0f, Math.Min(1f, npc.knockBackResist))) * 100) +
                           "%" + (npc.value > 0 ? "    Dinheiro: " + Money((int) npc.value) : ""), left, at, room, now);

                var kills = Kills(npc);
                if (kills >= 0) at += Small("Você já derrotou " + kills + (kills == 1 ? " vez." : " vezes."), left, at, room, now);

                return at - start;
            }) + BlockGap;

            var where = Where(entry.Id);
            var flavor = Flavor(entry.Id);

            if (where.Count > 0 || flavor != null)
            {
                y += Block(x, y, width, draw, (left, at, room, now) =>
                {
                    var start = at;
                    at += Title("Onde aparece", left, at, now);

                    if (where.Count > 0) at += Text(string.Join(", ", where) + ".", left, at, room, now);
                    if (flavor != null) at += 6 + Small(flavor, left, at + 6, room, now);

                    return at - start;
                }) + BlockGap;
            }

            var banner = Banner(npc);
            var drops = RecipeIndex.DropsOf(entry.Id);

            y += Block(x, y, width, draw, (left, at, room, now) =>
            {
                var start = at;
                at += Title("O que solta", left, at, now);

                if (drops.Count == 0)
                    at += Text("Nada que o Bestiário registre. Dinheiro, corações e estrelas não entram aqui.", left, at,
                        room, now, Gui.TextDim);

                foreach (var drop in drops) at += ItemLine(drop.Item, drop.Text, left, at, room, now) + 4;

                if (banner > 0)
                {
                    var kills = banner < ItemID.Sets.KillsToBanner.Length ? ItemID.Sets.KillsToBanner[banner] : 50;
                    at += 6 + ItemLine(banner, "Bandeira: " + Lang.GetItemNameValue(banner) + ", a cada " + kills +
                                               " derrotas, na janela de bandeiras.", left, at + 6, room, now);
                }

                return at - start;
            });

            return y - top;
        }

        private static int Kills(Terraria.NPC npc)
        {
            try
            {
                return Main.BestiaryTracker.Kills.GetKillCount(npc);
            }
            catch (Exception)
            {
                return -1;
            }
        }

        private static List<string> Where(int id)
        {
            var places = new List<string>();

            try
            {
                var entry = Main.BestiaryDB.FindEntryByNPCID(id);

                foreach (var info in entry.Info)
                {
                    var spawn = info as SpawnConditionBestiaryInfoElement;
                    if (spawn == null) continue;

                    var text = Language.GetTextValue(spawn.GetDisplayNameKey());
                    if (!string.IsNullOrEmpty(text) && !places.Contains(text)) places.Add(text);
                }
            }
            catch (Exception)
            {
                // Nothing known.
            }

            return places;
        }

        private static string Flavor(int id)
        {
            try
            {
                var entry = Main.BestiaryDB.FindEntryByNPCID(id);

                foreach (var info in entry.Info)
                {
                    var flavor = info as FlavorTextBestiaryInfoElement;
                    if (flavor == null || flavorKey == null) continue;

                    var key = (string) flavorKey.GetValue(flavor);
                    var text = Language.GetTextValue(key);

                    // A text the language files do not have comes back as its own key.
                    if (string.IsNullOrEmpty(text) || text == key) continue;

                    return text;
                }
            }
            catch (Exception)
            {
                // Nothing known.
            }

            return null;
        }

        private static int Banner(Terraria.NPC npc)
        {
            try
            {
                var banner = BannerSystem.NPCtoBanner(npc.BannerID());
                return banner > 0 ? BannerSystem.BannerToItem(banner) : 0;
            }
            catch (Exception)
            {
                return 0;
            }
        }

        /// <summary>
        /// An amount of money in the coins the game counts it in.
        /// </summary>
        public static string Money(int copper)
        {
            var parts = new List<string>();
            var platinum = copper / 1000000;
            var gold = copper / 10000 % 100;
            var silver = copper / 100 % 100;
            var rest = copper % 100;

            if (platinum > 0) parts.Add(platinum + " platina");
            if (gold > 0) parts.Add(gold + " ouro");
            if (silver > 0) parts.Add(silver + " prata");
            if (rest > 0) parts.Add(rest + " cobre");

            return parts.Count == 0 ? "nada" : string.Join(", ", parts);
        }
    }
}
