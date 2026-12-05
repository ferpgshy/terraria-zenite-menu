using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// A searchable list of the game's items, NPCs or prefixes, where clicking one uses it.
    /// </summary>
    public class Catalog
    {
        public enum Kind
        {
            Items,
            Npcs,
            Prefixes
        }

        private const string All = "Tudo";

        private const int FullStack = 0;

        private const int Gap = 9;
        private const int CellGap = 5;
        private const int ItemCell = 52;
        private const int ItemLines = 5;
        private const int CardWidth = 200;
        private const int CardHeight = 46;
        private const int CardLines = 7;
        private const int BarRoom = 12;

        private static readonly string[] ItemGroups =
        {
            All, "Armas", "Munição", "Ferramentas", "Armaduras", "Acessórios", "Consumíveis", "Blocos",
            "Roupas Decorativas", "Diversos"
        };

        private static readonly string[] NpcGroups = { All, "Chefes", "Inimigos", "Criaturas", "Moradores", "Outros" };
        private static readonly string[] NoGroups = new string[0];

        private static readonly int[] ItemAmounts = { 1, 10, 100, FullStack };
        private static readonly int[] NpcAmounts = { 1, 5, 10 };
        private static readonly int[] NoAmounts = new int[0];

        private class Entry
        {
            public IdDomain.Entry Content;
            public string Group;
        }

        private readonly Kind kind;
        private readonly string[] groups;
        private readonly int[] amounts;
        private readonly string[] amountLabels;

        /// <summary>
        /// Everything there is to list, sorted into groups the first time it is shown, since there are several
        /// thousand items.
        /// </summary>
        private List<Entry> entries;

        private int group;
        private int amount;

        private readonly List<Entry> matches = new List<Entry>();
        private bool stale = true;

        /// <summary>
        /// The entry under the mouse this frame, named with its id under the list.
        /// </summary>
        private IdDomain.Entry pointed;

        private readonly TextBox filter = new TextBox();
        private readonly Scroller scroller = new Scroller();

        public Catalog(Kind kind)
        {
            this.kind = kind;

            groups = kind == Kind.Items ? ItemGroups : (kind == Kind.Npcs ? NpcGroups : Categories.ChipsFor(typeof(PrefixID)));
            amounts = kind == Kind.Items ? ItemAmounts : (kind == Kind.Npcs ? NpcAmounts : NoAmounts);

            amountLabels = new string[amounts.Length];
            for (var i = 0; i < amounts.Length; i++)
                amountLabels[i] = amounts[i] == FullStack ? "Monte cheio" : amounts[i].ToString();

            filter.Placeholder = kind == Kind.Items
                ? "Buscar item por nome ou ID"
                : (kind == Kind.Npcs ? "Buscar inimigo, chefe ou morador" : "Buscar prefixo");

            filter.Changed = text => stale = true;
        }

        #region What is listed

        private IdDomain Domain
        {
            get
            {
                return IdDomain.For(kind == Kind.Items
                    ? typeof(ItemID)
                    : (kind == Kind.Npcs ? typeof(NPCID) : typeof(PrefixID)));
            }
        }

        private string Hint
        {
            get
            {
                if (pointed != null) return pointed.Display + " (ID " + pointed.Id + ")";

                switch (kind)
                {
                    case Kind.Items: return "Clique em um item para pegar.";
                    case Kind.Npcs: return "Clique para invocar perto de você. Cuidado com os chefes!";
                    default: return "Clique em um prefixo para aplicar. O resultado aparece no chat.";
                }
            }
        }

        /// <summary>
        /// Why clicking would do nothing right now, or null when it would work.
        /// </summary>
        private string Blocked
        {
            get { return kind == Kind.Npcs && Main.netMode != 0 && !ServerLink.Active ? "Só dá para invocar no singleplayer." : null; }
        }

        private void Load()
        {
            if (entries != null) return;

            entries = new List<Entry>();

            foreach (var content in Domain.Entries)
            {
                // Zero is "nothing" in all three.
                if (content.Id <= 0) continue;

                var found = GroupOf(content.Id);
                if (found != null) entries.Add(new Entry { Content = content, Group = found });
            }

            // The game keeps colour and size variants of some creatures under negative ids, which have no constant:
            // the green, purple and red slimes, Pinky, the many zombies, skeletons and hornets.
            if (kind != Kind.Npcs) return;

            foreach (var pair in ContentSamples.NpcsByNetId)
            {
                if (pair.Key >= 0) continue;

                var name = Lang.GetNPCNameValue(pair.Key);
                if (string.IsNullOrEmpty(name) || name.StartsWith("NPCName.")) continue;

                var found = GroupOfNpc(pair.Key);
                if (found == null) continue;

                var content = new IdDomain.Entry { Id = pair.Key, Constant = pair.Key.ToString(), Display = name };
                content.Search = PtBr.Fold(name);
                entries.Add(new Entry { Content = content, Group = found });
            }
        }

        /// <summary>
        /// The group something belongs to, or null for something the game does not really have.
        /// </summary>
        private string GroupOf(int id)
        {
            if (kind == Kind.Items) return GroupOfItem(id);
            if (kind == Kind.Npcs) return GroupOfNpc(id);

            return All;
        }

        private static string GroupOfItem(int id)
        {
            if (id < ItemID.Sets.Deprecated.Length && ItemID.Sets.Deprecated[id]) return null;

            Item item;
            if (!ContentSamples.ItemsByType.TryGetValue(id, out item) || item.type != id) return null;

            if (item.pick > 0 || item.axe > 0 || item.hammer > 0 || item.fishingPole > 0) return "Ferramentas";
            if (item.vanity) return "Roupas Decorativas";
            if (item.accessory) return "Acessórios";
            if (item.headSlot > 0 || item.bodySlot > 0 || item.legSlot > 0) return "Armaduras";
            if (item.createTile >= 0 || item.createWall > 0) return "Blocos";
            if (item.ammo > 0) return "Munição";
            if (item.damage > 0) return "Armas";
            if (item.consumable) return "Consumíveis";

            return "Diversos";
        }

        private static string GroupOfNpc(int id)
        {
            Terraria.NPC npc;
            if (!ContentSamples.NpcsByNetId.TryGetValue(id, out npc) || npc.netID != id) return null;


            if (npc.boss) return "Chefes";
            if (npc.townNPC) return "Moradores";
            if (npc.catchItem > 0) return "Criaturas";
            if (!npc.friendly && npc.damage > 0) return "Inimigos";

            return "Outros";
        }

        private void Match()
        {
            if (!stale) return;

            Load();

            stale = false;
            matches.Clear();

            var typed = filter.Text.Trim();
            var search = PtBr.Fold(typed);
            var wanted = group == 0 ? null : groups[group];

            foreach (var entry in entries)
            {
                if (wanted != null && (kind == Kind.Prefixes
                    ? !Categories.Holds(typeof(PrefixID), wanted, entry.Content.Id)
                    : entry.Group != wanted)) continue;

                if (search.Length > 0 && entry.Content.Search.IndexOf(search, StringComparison.Ordinal) < 0 &&
                    entry.Content.Id.ToString() != typed) continue;

                matches.Add(entry);
            }

            scroller.Reset();
        }

        #endregion

        #region Drawing

        private static int Columns(int width, int cell)
        {
            return Math.Max(1, (width - BarRoom + CellGap) / (cell + CellGap));
        }

        /// <summary>
        /// How tall the catalogue is at a width, with as many rows as it shows on a tab.
        /// </summary>
        public int Height(int width)
        {
            var list = kind == Kind.Items
                ? ItemLines * (CellSize(width) + CellGap) - CellGap
                : CardLines * (CardHeight + CellGap) - CellGap;

            return Gui.RowHeight + Gap + (groups.Length == 0 ? 0 : Gui.ChipsHeight(width, groups) + Gap) + list + 6 +
                   Lettering.Small.Height;
        }

        /// <summary>
        /// The size of an item's box, stretched so that a whole number of them fills the width.
        /// </summary>
        private static int CellSize(int width)
        {
            var columns = Columns(width, ItemCell);
            return (width - BarRoom - CellGap * (columns - 1)) / columns;
        }

        /// <summary>
        /// Draws the catalogue. Returns whether the mouse wheel was over the list, which then scrolls instead of the
        /// page it is on.
        /// </summary>
        public bool Draw(Rectangle area, int wheelNotches)
        {
            Match();
            pointed = null;

            var y = area.Y;
            var amountsWidth = amounts.Length == 0 ? 0 : Gui.ChipsWidth(amountLabels);

            filter.Draw(new Rectangle(area.X, y, area.Width - (amountsWidth == 0 ? 0 : amountsWidth + 10), Gui.RowHeight));

            int height;

            if (amountsWidth > 0)
            {
                var row = new Rectangle(area.Right - amountsWidth, y + (Gui.RowHeight - Gui.ChipHeight) / 2,
                    amountsWidth, Gui.ChipHeight);

                var picked = Gui.Chips(row, amountLabels, amount, out height);
                if (picked >= 0) amount = picked;
            }

            y += Gui.RowHeight + Gap;

            if (groups.Length > 0)
            {
                var picked = Gui.Chips(new Rectangle(area.X, y, area.Width, Gui.ChipHeight), groups, group, out height);

                if (picked >= 0 && picked != group)
                {
                    group = picked;
                    stale = true;
                    Match();
                }

                y += height + Gap;
            }

            var hintHeight = Lettering.Small.Height;
            var list = new Rectangle(area.X, y, area.Width, area.Bottom - hintHeight - 6 - y);

            if (matches.Count == 0)
                Gui.Text("Nada encontrado. Tente outro nome ou outra categoria.", new Vector2(list.X, list.Y + 4), Gui.TextDim);
            else if (kind == Kind.Items)
                DrawGrid(list, CellSize(area.Width), CellSize(area.Width), Columns(area.Width, ItemCell), wheelNotches);
            else
            {
                var columns = Columns(area.Width, CardWidth);
                DrawGrid(list, (area.Width - BarRoom - CellGap * (columns - 1)) / columns, CardHeight, columns, wheelNotches);
            }

            var blocked = Blocked;
            var hint = new Rectangle(area.X, area.Bottom - hintHeight, area.Width, hintHeight);

            Gui.TextLeftCentered(Gui.Fit(blocked ?? Hint, hint.Width - 120, Lettering.Small), hint,
                blocked == null ? Gui.TextDim : Gui.TextWarn, Lettering.Small);
            Gui.TextRight(matches.Count == 1 ? "1 resultado" : matches.Count + " resultados", hint.Right, hint.Y,
                Gui.TextDim, Lettering.Small);

            return Gui.Contains(list);
        }

        private void DrawGrid(Rectangle list, int cellWidth, int cellHeight, int columns, int wheelNotches)
        {
            var lines = (matches.Count + columns - 1) / columns;
            var visible = Math.Max(1, (list.Height + CellGap) / (cellHeight + CellGap));

            scroller.Wheel(list, lines, visible, wheelNotches);
            scroller.Clamp(lines, visible);

            for (var i = 0; i < visible * columns; i++)
            {
                var index = scroller.Offset * columns + i;
                if (index >= matches.Count) break;

                var cell = new Rectangle(list.X + i % columns * (cellWidth + CellGap),
                    list.Y + i / columns * (cellHeight + CellGap), cellWidth, cellHeight);

                DrawCell(matches[index].Content, cell);
            }

            scroller.DrawBar(new Rectangle(list.Right - 6, list.Y, 6, list.Height), lines, visible);
        }

        private void DrawCell(IdDomain.Entry entry, Rectangle cell)
        {
            var enabled = Blocked == null;
            var hovered = Gui.Hover(cell);

            Gui.Fill(cell, hovered && enabled ? Gui.RowHover : Gui.PanelInner);
            if (hovered && enabled) Gui.Border(cell, Gui.RowSelected, 2);

            if (hovered) pointed = entry;

            if (kind == Kind.Items)
            {
                var icon = new Rectangle(cell.X + 7, cell.Y + 7, cell.Width - 14, cell.Height - 14);

                // Something whose artwork cannot be shown is still told apart by its number.
                if (!Domain.DrawIcon(entry, icon))
                    Gui.TextCentered(entry.Id.ToString(), cell, Gui.TextDim, Lettering.Small);

                if (hovered) ShowItem(entry.Id);
            }
            else
            {
                var x = cell.X + 10;

                if (Domain.HasIcons)
                {
                    Domain.DrawIcon(entry, new Rectangle(cell.X + 6, cell.Y + 4, 40, cell.Height - 8));
                    x = cell.X + 54;
                }

                var name = new Rectangle(x, cell.Y, cell.Right - x - 8, cell.Height);
                Gui.TextLeftCentered(Gui.Fit(entry.Display, name.Width), name,
                    enabled ? Gui.TextNormal : Gui.Faded(Gui.TextDim));
            }

            if (enabled && Gui.Click(cell)) Use(entry);
        }

        /// <summary>
        /// Shows the item's own description, the same one the inventory shows.
        /// </summary>
        private static void ShowItem(int id)
        {
            Item item;
            if (!ContentSamples.ItemsByType.TryGetValue(id, out item)) return;

            Main.HoverItem = item.Clone();
            Main.hoverItemName = item.Name;
            Main.instance.MouseText(item.Name, item.rare, 0);
        }

        #endregion

        /// <summary>
        /// Uses what was clicked, through the plugin's own chat command.
        /// </summary>
        private void Use(IdDomain.Entry entry)
        {
            var id = entry.Id.ToString();

            switch (kind)
            {
                case Kind.Items:
                    var count = AmountOf(entry.Id).ToString();
                    Pending.Add(() => FeatureList.Command("ItemSpawner", "item", id, count));
                    Panel.Say(count + "x " + entry.Display);
                    break;

                case Kind.Npcs:
                    var npcs = NpcAmounts[amount].ToString();
                    Pending.Add(() => FeatureList.Command("NPC", "npc", id, npcs));
                    Panel.Say("Invocou " + npcs + "x " + entry.Display);
                    break;

                default:
                    Pending.Add(() => FeatureList.Command("ItemPrefix", "prefix", id));
                    break;
            }
        }

        /// <summary>
        /// How many of an item to hand over, never more than fit in one stack of it.
        /// </summary>
        private int AmountOf(int id)
        {
            Item item;
            var most = ContentSamples.ItemsByType.TryGetValue(id, out item) ? Math.Max(1, item.maxStack) : 1;
            var wanted = ItemAmounts[amount];

            return wanted == FullStack ? most : Math.Min(wanted, most);
        }
    }
}
