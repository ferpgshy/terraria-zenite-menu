using System;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// Armor and accessories: defense, what each one does, the set it belongs to and the bonus of that set.
    /// </summary>
    public sealed class EquipmentBook : GuideBook
    {
        private sealed class SetBonus
        {
            public string Text;
            public readonly List<int> Heads = new List<int>();
            public readonly List<int> Bodies = new List<int>();
            public readonly List<int> Legs = new List<int>();
        }

        private const string Heads = "Cabeça";
        private const string Bodies = "Peito";
        private const string Legs = "Pernas";
        private const string Wings = "Asas";
        private const string Accessories = "Acessórios";

        protected override string Placeholder
        {
            get { return "Buscar armadura ou acessório"; }
        }

        protected override string[] Groups
        {
            get { return new[] { Heads, Bodies, Legs, Wings, Accessories }; }
        }

        protected override string[] Intro
        {
            get
            {
                return new[]
                {
                    "Escolha uma peça para ver a defesa, o que ela faz e o bônus do conjunto completo.",
                    "As peças de enfeite (vaidade) não entram aqui: não dão defesa nem efeito.",
                    "Clique numa peça do conjunto para ver a receita dela."
                };
            }
        }

        protected override List<GuideEntry> Load()
        {
            var list = new List<GuideEntry>();
            var seen = new HashSet<string>();

            for (var type = 1; type < ItemID.Count; type++)
            {
                Item item;
                if (!ContentSamples.ItemsByType.TryGetValue(type, out item) || item.type != type) continue;
                if (type < ItemID.Sets.Deprecated.Length && ItemID.Sets.Deprecated[type]) continue;

                var group = GroupOf(item);
                if (group == null) continue;

                var name = Lang.GetItemNameValue(type);
                if (string.IsNullOrEmpty(name) || !seen.Add(group + "|" + name)) continue;

                list.Add(new GuideEntry { Id = type, Item = type, Name = name, Group = group });
            }

            list.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
            return list;
        }

        private static string GroupOf(Item item)
        {
            if (item.vanity) return null;

            if (item.wingSlot > 0) return Wings;
            if (item.accessory) return Accessories;

            // Vanity without the flag has no defense and no set.
            var counts = item.defense > 0 || IsInSet(item.type);

            if (item.headSlot >= 0 && counts) return Heads;
            if (item.bodySlot >= 0 && counts) return Bodies;
            if (item.legSlot >= 0 && counts) return Legs;

            return null;
        }

        protected override string Summary(GuideEntry entry)
        {
            Item item;
            if (!ContentSamples.ItemsByType.TryGetValue(entry.Id, out item)) return entry.Group;

            return entry.Group + (item.defense > 0 ? ". Defesa " + item.defense + "." : ".");
        }

        protected override int PlaceDetails(GuideEntry entry, int x, int y, int width, bool draw)
        {
            var top = y;

            Item item;
            if (!ContentSamples.ItemsByType.TryGetValue(entry.Id, out item)) return 0;

            var tip = Tooltip(item.type);

            y += Block(x, y, width, draw, (left, at, room, now) =>
            {
                var start = at;
                at += Title("O que faz", left, at, now);

                if (item.defense > 0) at += Text("Defesa: " + item.defense + ".", left, at, room, now, Theme.Now.Soft);
                if (tip.Length > 0) at += Text(tip, left, at, room, now);
                if (item.defense <= 0 && tip.Length == 0) at += Text("Nada além do visual e do conjunto.", left, at, room, now, Gui.TextDim);

                if (item.accessory)
                    at += 6 + Small("Acessórios iguais não somam: só um de cada vale.", left, at + 6, room, now);

                return at - start;
            }) + BlockGap;

            foreach (var set in SetsWith(item.type))
            {
                var bonus = set;

                y += Block(x, y, width, draw, (left, at, room, now) =>
                {
                    var start = at;
                    at += Title("Bônus do conjunto", left, at, now);
                    at += Text(bonus.Text, left, at, room, now, Theme.Now.Soft);
                    at += 8;

                    at += Pieces("Cabeça", bonus.Heads, item.type, left, at, room, now);
                    at += Pieces("Peito", bonus.Bodies, item.type, left, at, room, now);
                    at += Pieces("Pernas", bonus.Legs, item.type, left, at, room, now);

                    return at - start;
                }) + BlockGap;
            }

            y += Block(x, y, width, draw, (left, at, room, now) =>
            {
                var start = at;
                at += Title("Como conseguir", left, at, now);
                at += HowToGet(item.type, left, at, room, now);
                return at - start;
            });

            return y - top;
        }

        private int Pieces(string part, List<int> pieces, int self, int x, int y, int width, bool draw)
        {
            if (pieces.Count == 0) return 0;

            var start = y;
            var choice = pieces.Count > 1 ? " (qualquer uma)" : "";

            y += Small(part + choice, x, y, width, draw);

            foreach (var piece in pieces)
                y += ItemLine(piece, Lang.GetItemNameValue(piece) + (piece == self ? " (esta)" : ""), x, y, width, draw) + 2;

            return y - start + 6;
        }

        #region Sets

        private static List<SetBonus> sets;

        private static bool IsInSet(int type)
        {
            return SetsWith(type).Count > 0;
        }

        /// <summary>
        /// The sets an item is part of, with every piece that can stand in each part. Sets the game lists one by
        /// one with the same bonus, such as a hat that goes with any robe, are shown as one.
        /// </summary>
        private static List<SetBonus> SetsWith(int type)
        {
            Read();

            var found = new List<SetBonus>();
            foreach (var set in sets)
                if (set.Heads.Contains(type) || set.Bodies.Contains(type) || set.Legs.Contains(type)) found.Add(set);

            return found;
        }

        private static void Read()
        {
            if (sets != null) return;

            sets = new List<SetBonus>();

            try
            {
                if (ArmorSetBonuses.All == null) return;

                foreach (var bonus in ArmorSetBonuses.All)
                {
                    if (bonus == null) continue;

                    var set = new SetBonus { Text = bonus.Description == null ? "" : bonus.Description.Value };
                    AddPiece(set.Heads, bonus.Head);
                    AddPiece(set.Bodies, bonus.Body);
                    AddPiece(set.Legs, bonus.Legs);
                    sets.Add(set);
                }

                // The game lists a hat that goes with any robe once per robe. Sets with the same bonus that differ
                // in one part only become one set with a choice in that part.
                var merged = true;
                while (merged)
                {
                    merged = false;

                    for (var i = 0; i < sets.Count && !merged; i++)
                    for (var j = i + 1; j < sets.Count && !merged; j++)
                        merged = Merge(sets[i], sets[j]);

                    if (merged) sets.RemoveAll(set => set.Text == null);
                }
            }
            catch (Exception)
            {
                // Whatever was read is still right.
            }
        }

        /// <summary>
        /// Moves the pieces of the second set into the first when only one part differs, and marks it as gone.
        /// </summary>
        private static bool Merge(SetBonus into, SetBonus from)
        {
            if (into.Text != from.Text) return false;

            var heads = Same(into.Heads, from.Heads);
            var bodies = Same(into.Bodies, from.Bodies);
            var legs = Same(into.Legs, from.Legs);

            List<int> target, source;
            if (heads && bodies)
            {
                target = into.Legs;
                source = from.Legs;
            }
            else if (heads && legs)
            {
                target = into.Bodies;
                source = from.Bodies;
            }
            else if (bodies && legs)
            {
                target = into.Heads;
                source = from.Heads;
            }
            else return false;

            foreach (var piece in source) AddPiece(target, piece);
            from.Text = null;

            return true;
        }

        private static bool Same(List<int> left, List<int> right)
        {
            if (left.Count != right.Count) return false;

            foreach (var piece in left)
                if (!right.Contains(piece)) return false;

            return true;
        }

        private static void AddPiece(List<int> list, int type)
        {
            if (type > 0 && !list.Contains(type)) list.Add(type);
        }

        #endregion
    }
}
