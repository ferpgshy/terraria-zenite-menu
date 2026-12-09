using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.UI;
using TranscendPlugins.Shared.Recipes;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// Something listed in a book of the guide.
    /// </summary>
    public sealed class GuideEntry
    {
        public int Id;
        public string Name;
        public string Group;

        /// <summary>
        /// The item or the creature drawn beside it, or 0.
        /// </summary>
        public int Item;
        public int Npc;

        /// <summary>
        /// Shown dimmer, for something done or not around.
        /// </summary>
        public bool Dim;

        public string Search;

        /// <summary>
        /// A picture of the Zênite's own, drawn instead of an item or a creature of the game.
        /// </summary>
        public string Sprite;
    }

    /// <summary>
    /// A book of the guide: a list down the left, with a search and groups, and what is known about the one picked
    /// on the right. Each book only says what to list and what to show about it.
    /// </summary>
    public abstract class GuideBook : ITabBody
    {
        private const int PaneGap = 14;
        private const int PaneInset = 14;
        private const int ListRow = 34;
        private const int ListIcon = 26;
        private const int HeaderHeight = 48;
        private const int HeaderIcon = 40;
        protected const int BlockGap = 12;
        private const int BlockInset = 10;
        private const int TileSize = 40;
        private const int CellGap = 6;
        protected const int ChipIcon = 22;
        private const int WheelStep = 70;
        private const int BarWidth = 6;

        private readonly TextBox filter = new TextBox();
        private readonly Scroller listScroll = new Scroller();
        private readonly List<GuideEntry> matches = new List<GuideEntry>();
        private readonly List<GuideEntry> history = new List<GuideEntry>();

        private List<GuideEntry> entries;
        private string[] chips;
        private int chip;
        private bool stale = true;

        protected GuideEntry Selected { get; private set; }

        private float scroll;
        private float scrollTarget;
        private bool barDragging;
        private int barGrab;
        private Rectangle view;

        protected GuideBook()
        {
            filter.Changed = text => stale = true;
        }

        #region What each book says

        protected abstract string Placeholder { get; }

        /// <summary>
        /// The groups, after "Tudo", or none.
        /// </summary>
        protected abstract string[] Groups { get; }

        protected abstract List<GuideEntry> Load();

        /// <summary>
        /// What to say when nothing is picked.
        /// </summary>
        protected abstract string[] Intro { get; }

        /// <summary>
        /// One line under the name of what is picked.
        /// </summary>
        protected abstract string Summary(GuideEntry entry);

        /// <summary>
        /// Measures and, when asked to, draws what is known about an entry. Returns the height.
        /// </summary>
        protected abstract int PlaceDetails(GuideEntry entry, int x, int y, int width, bool draw);

        /// <summary>
        /// Called when the list is about to be shown again, for a book whose entries change as the game goes on.
        /// </summary>
        protected virtual bool IsOutOfDate
        {
            get { return false; }
        }

        #endregion

        #region The list

        public bool Back()
        {
            if (history.Count > 0)
            {
                Selected = history[history.Count - 1];
                history.RemoveAt(history.Count - 1);
                scroll = scrollTarget = 0;
                return true;
            }

            if (filter.Text.Length > 0)
            {
                filter.Text = "";
                stale = true;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Shows the entry with an id, when the book has one.
        /// </summary>
        public bool Show(int id)
        {
            Prepare();

            foreach (var entry in entries)
            {
                if (entry.Id != id) continue;

                Select(entry);
                return true;
            }

            return false;
        }

        private void Select(GuideEntry entry)
        {
            if (entry == null || ReferenceEquals(entry, Selected)) return;

            if (Selected != null)
            {
                history.Add(Selected);
                if (history.Count > 50) history.RemoveAt(0);
            }

            Selected = entry;
            scroll = scrollTarget = 0;
        }

        private void Prepare()
        {
            if (entries != null && !IsOutOfDate) return;

            var before = Selected == null ? int.MinValue : Selected.Id;

            entries = Load();
            foreach (var entry in entries) entry.Search = PtBr.Fold(entry.Name + " " + entry.Group);

            var groups = new List<string> { Categories.All };
            groups.AddRange(Groups);
            chips = groups.Count > 1 ? groups.ToArray() : null;
            if (chips == null || chip >= chips.Length) chip = 0;

            filter.Placeholder = Placeholder;
            stale = true;

            // The same entry, made again.
            if (Selected != null) Selected = entries.Find(entry => entry.Id == before);
            history.Clear();
        }

        private void Match()
        {
            if (!stale) return;
            stale = false;

            var before = matches.Count;
            matches.Clear();

            var typed = PtBr.Fold(filter.Text.Trim());
            var group = chips == null ? Categories.All : chips[chip];

            foreach (var entry in entries)
            {
                if (group != Categories.All && entry.Group != group) continue;
                if (typed.Length > 0 && entry.Search.IndexOf(typed, StringComparison.Ordinal) < 0) continue;

                matches.Add(entry);
            }

            if (matches.Count != before) listScroll.Reset();
        }

        private void DrawList(Rectangle area, int wheelNotches)
        {
            var y = area.Y;

            filter.Draw(new Rectangle(area.X, y, area.Width, Gui.RowHeight));
            y += Gui.RowHeight + 8;

            if (chips != null)
            {
                int height;
                var clicked = Gui.Chips(new Rectangle(area.X, y, area.Width, Gui.ChipHeight), chips, chip, out height);

                if (clicked >= 0 && clicked != chip)
                {
                    chip = clicked;
                    stale = true;
                }

                y += height + 10;
            }

            Match();

            var foot = Lettering.Small.Height;
            var list = new Rectangle(area.X, y, area.Width, area.Bottom - foot - 8 - y);
            var visible = Math.Max(1, list.Height / ListRow);

            listScroll.Wheel(list, matches.Count, visible, wheelNotches);
            listScroll.Clamp(matches.Count, visible);

            if (matches.Count == 0)
                Lettering.Small.Draw("Nada encontrado.", list.X, list.Y + 4, Gui.TextDim);

            for (var line = 0; line < visible && listScroll.Offset + line < matches.Count; line++)
                DrawRow(matches[listScroll.Offset + line],
                    new Rectangle(list.X, list.Y + line * ListRow, list.Width - BarWidth - 6, ListRow - 2));

            listScroll.DrawBar(new Rectangle(list.Right - BarWidth, list.Y, BarWidth, visible * ListRow - 2), matches.Count,
                visible);

            Gui.TextRight(matches.Count == 1 ? "1 resultado" : matches.Count + " resultados", area.Right, area.Bottom - foot,
                Gui.TextDim, Lettering.Small);
        }

        private void DrawRow(GuideEntry entry, Rectangle row)
        {
            var on = ReferenceEquals(entry, Selected);
            var hovered = Gui.Hover(row);

            if (on || hovered) Gui.Fill(row, Theme.Now.Raised);
            if (on) Gui.Border(row, Theme.Now.Accent);

            DrawPicture(entry, new Rectangle(row.X + 6, row.Y + (row.Height - ListIcon) / 2, ListIcon, ListIcon));

            var name = new Rectangle(row.X + ListIcon + 14, row.Y, row.Width - ListIcon - 20, row.Height);
            Gui.TextLeftCentered(Gui.Fit(entry.Name, name.Width), name, entry.Dim ? Gui.TextDim : Gui.TextNormal);

            if (Gui.Click(row)) Select(entry);
        }

        #endregion

        #region Drawing

        public void Draw(Rectangle area, int wheelNotches)
        {
            Prepare();

            var listWidth = Math.Max(250, Math.Min(380, area.Width * 38 / 100));
            var left = new Rectangle(area.X, area.Y, listWidth, area.Height);
            var right = new Rectangle(left.Right + PaneGap, area.Y, area.Width - listWidth - PaneGap, area.Height);

            Gui.Notched(left, Theme.Now.Card);
            Gui.Notched(right, Theme.Now.Card);

            DrawList(Inset(left), wheelNotches);
            DrawDetails(Inset(right), wheelNotches);
        }

        private static Rectangle Inset(Rectangle area)
        {
            return new Rectangle(area.X + PaneInset, area.Y + PaneInset, area.Width - PaneInset * 2,
                area.Height - PaneInset * 2);
        }

        private void DrawDetails(Rectangle area, int wheelNotches)
        {
            if (Selected == null)
            {
                var y = area.Y + 4;

                foreach (var tip in Intro)
                {
                    foreach (var line in Gui.Wrap(tip, area.Width, Lettering.Body))
                    {
                        Lettering.Body.Draw(line, area.X, y, Gui.TextDim);
                        y += Lettering.Body.Height;
                    }

                    y += 8;
                }

                return;
            }

            if (!DrawHeader(new Rectangle(area.X, area.Y, area.Width, HeaderHeight))) return;

            var top = area.Y + HeaderHeight + 12;
            view = new Rectangle(area.X, top, area.Width - BarWidth - 8, area.Bottom - top);

            var entry = Selected;
            var most = Math.Max(0, PlaceDetails(entry, view.X, 0, view.Width, false) - view.Height);

            if (wheelNotches != 0 && Gui.Contains(new Rectangle(area.X, top, area.Width, view.Height)))
                scrollTarget -= wheelNotches * WheelStep;

            scrollTarget = MathHelper.Clamp(scrollTarget, 0, most);
            scroll += (scrollTarget - scroll) * 0.35f;
            if (Math.Abs(scrollTarget - scroll) < 1f) scroll = scrollTarget;

            Gui.BeginClip(view);

            try
            {
                PlaceDetails(entry, view.X, view.Y - (int) scroll, view.Width, true);
            }
            finally
            {
                Gui.EndClip();
            }

            DrawBar(new Rectangle(area.Right - BarWidth, top, BarWidth, view.Height), view.Height, most);
        }

        private bool DrawHeader(Rectangle area)
        {
            var x = area.X;

            if (history.Count > 0)
            {
                var back = new Rectangle(x, area.Y + (area.Height - Gui.RowHeight) / 2, 90, Gui.RowHeight);

                if (Gui.Button(back, Gui.ArrowLeft + " Voltar"))
                {
                    Back();
                    return false;
                }

                x = back.Right + 12;
            }

            var icon = new Rectangle(x, area.Y + (area.Height - HeaderIcon) / 2, HeaderIcon, HeaderIcon);
            Gui.Fill(icon, Theme.Now.Control);
            DrawPicture(Selected, new Rectangle(icon.X + 4, icon.Y + 4, icon.Width - 8, icon.Height - 8));
            if (Selected.Item > 0 && Gui.Hover(icon)) ShowItem(Selected.Item);

            x = icon.Right + 12;

            var width = area.Right - x;
            var nameY = area.Y + (area.Height - Lettering.Name.Height - Lettering.Small.Height - 2) / 2;

            Lettering.Name.Draw(Gui.Fit(Selected.Name, width, Lettering.Name), x, nameY, Gui.TextNormal);
            Lettering.Small.Draw(Gui.Fit(Summary(Selected) ?? "", width, Lettering.Small), x,
                nameY + Lettering.Name.Height + 2, Gui.TextDim);

            return true;
        }

        private void DrawBar(Rectangle track, int visible, int most)
        {
            if (most <= 0)
            {
                barDragging = false;
                return;
            }

            var length = Math.Max(30, track.Height * visible / (visible + most));
            var travel = track.Height - length;
            var thumb = new Rectangle(track.X, track.Y + (int) (travel * scroll / most), track.Width, length);
            var hovered = Gui.Hover(thumb);

            if (!barDragging && Gui.Click(thumb))
            {
                barDragging = true;
                barGrab = Main.mouseY - thumb.Y;
            }

            if (!Main.mouseLeft) barDragging = false;

            if (barDragging && travel > 0)
            {
                Main.LocalPlayer.mouseInterface = true;
                scroll = scrollTarget = MathHelper.Clamp((Main.mouseY - barGrab - track.Y) * most / (float) travel, 0, most);
            }

            Gui.Fill(track, Theme.Now.Control);
            Gui.Fill(thumb, barDragging || hovered ? Theme.Now.Accent : Theme.Now.Line);
        }

        #endregion

        #region Pieces to put together on the right

        protected bool IsSeen(int y, int height)
        {
            return y + height >= view.Y && y <= view.Bottom;
        }

        protected delegate int Placer(int x, int y, int width, bool draw);

        /// <summary>
        /// Something on a background of its own, which has to be measured before it can be drawn.
        /// </summary>
        protected int Block(int x, int y, int width, bool draw, Placer placer)
        {
            var height = placer(x + BlockInset, y + BlockInset, width - BlockInset * 2, false) + BlockInset * 2;

            if (draw && IsSeen(y, height))
            {
                Gui.Fill(new Rectangle(x, y, width, height), Theme.Now.Control);
                placer(x + BlockInset, y + BlockInset, width - BlockInset * 2, true);
            }

            return height;
        }

        protected static int Title(string text, int x, int y, bool draw)
        {
            if (draw) Lettering.Name.Draw(text, x, y, Theme.Now.Soft);
            return Lettering.Name.Height + 6;
        }

        protected static int Text(string text, int x, int y, int width, bool draw, Color? color = null)
        {
            var lines = Gui.Wrap(text ?? "", width, Lettering.Body);

            if (draw)
                for (var i = 0; i < lines.Count; i++)
                    Lettering.Body.Draw(lines[i], x, y + i * Lettering.Body.Height, color ?? Gui.TextNormal);

            return lines.Count * Lettering.Body.Height;
        }

        protected static int Small(string text, int x, int y, int width, bool draw, Color? color = null)
        {
            var lines = Gui.Wrap(text ?? "", width, Lettering.Small);

            if (draw)
                for (var i = 0; i < lines.Count; i++)
                    Lettering.Small.Draw(lines[i], x, y + i * Lettering.Small.Height, color ?? Gui.TextDim);

            return lines.Count * Lettering.Small.Height;
        }

        /// <summary>
        /// A line with an item's picture before it. Clicking it opens the item in the recipe book.
        /// </summary>
        protected int ItemLine(int item, string text, int x, int y, int width, bool draw)
        {
            var textX = x + ChipIcon + 8;
            var lines = Gui.Wrap(text ?? "", x + width - textX, Lettering.Body);
            var height = Math.Max(ChipIcon + 4, lines.Count * Lettering.Body.Height);

            if (draw && IsSeen(y, height))
            {
                var row = new Rectangle(x, y, width, height);
                var hovered = Gui.Hover(row);

                if (hovered) Gui.Fill(row, Theme.Now.Raised);

                DrawItem(item, new Rectangle(x, y + (height - ChipIcon) / 2, ChipIcon, ChipIcon));

                var top = y + (height - lines.Count * Lettering.Body.Height) / 2f;
                for (var i = 0; i < lines.Count; i++)
                    Lettering.Body.Draw(lines[i], textX, top + i * Lettering.Body.Height, Gui.TextNormal);

                if (hovered) ShowItem(item);
                if (Gui.Click(row)) OpenRecipe(item);
            }

            return height;
        }

        /// <summary>
        /// Items as pictures to click, which open them in the recipe book.
        /// </summary>
        protected int ItemGrid(List<int> items, int x, int y, int width, bool draw)
        {
            if (items.Count == 0) return 0;

            var columns = Math.Max(1, (width + CellGap) / (TileSize + CellGap));

            for (var i = 0; i < items.Count && draw; i++)
            {
                var tile = new Rectangle(x + i % columns * (TileSize + CellGap), y + i / columns * (TileSize + CellGap),
                    TileSize, TileSize);

                if (!IsSeen(tile.Y, tile.Height)) continue;

                var hovered = Gui.Hover(tile);

                Gui.Fill(tile, hovered ? Theme.Now.Raised : Theme.Now.Card);
                if (hovered) Gui.Border(tile, Theme.Now.Accent);

                DrawItem(items[i], new Rectangle(tile.X + 5, tile.Y + 5, tile.Width - 10, tile.Height - 10));

                if (hovered) ShowItem(items[i]);
                if (Gui.Click(tile)) OpenRecipe(items[i]);
            }

            return (items.Count + columns - 1) / columns * (TileSize + CellGap) - CellGap;
        }

        /// <summary>
        /// The lines the game writes under an item's name, as one text.
        /// </summary>
        protected static string Tooltip(int type)
        {
            Item item;
            if (!ContentSamples.ItemsByType.TryGetValue(type, out item) || item.ToolTip == null) return "";

            var lines = new List<string>();

            try
            {
                for (var i = 0; i < item.ToolTip.Lines; i++)
                {
                    var line = item.ToolTip.GetLine(i);
                    if (!string.IsNullOrWhiteSpace(line)) lines.Add(line.Trim());
                }
            }
            catch (Exception)
            {
                // Whatever was read is still right.
            }

            return string.Join(" ", lines);
        }

        /// <summary>
        /// A time in updates, the way a player reads it.
        /// </summary>
        protected static string Duration(int ticks)
        {
            var seconds = ticks / 60;
            if (seconds < 60) return seconds + " s";

            var minutes = seconds / 60;
            seconds %= 60;

            return minutes + " min" + (seconds > 0 ? " " + seconds + " s" : "");
        }

        /// <summary>
        /// How an item is made, or where else it comes from, in short. The recipe book has the rest.
        /// </summary>
        protected int HowToGet(int item, int x, int y, int width, bool draw)
        {
            var start = y;
            var recipes = RecipeIndex.MadeBy(item);

            if (recipes.Count > 0)
            {
                var recipe = recipes[0];

                foreach (var ingredient in recipe.Ingredients)
                    y += ItemLine(ingredient.Item, ingredient.Stack + "x " + ingredient.Name, x, y, width, draw) + 2;

                var stations = new List<string>();
                foreach (var station in recipe.Stations) stations.Add(station.Name);

                y += 4 + Small(stations.Count == 0 ? "Feito à mão, sem estação." : "Em: " + string.Join(" ou ", stations) + ".", x,
                    y + 4, width, draw);

                if (recipes.Count > 1) y += Small("Tem mais " + (recipes.Count - 1) + " receita(s) nas Receitas.", x, y, width, draw);
            }
            else
            {
                var sources = RecipeIndex.SourcesOf(item);
                if (sources.Count == 0) y += Text("Não tem receita.", x, y, width, draw, Gui.TextDim);

                for (var i = 0; i < sources.Count && i < 4; i++) y += Text(sources[i].Text, x, y, width, draw) + 2;
            }

            y += 6 + ItemLine(item, "Abrir nas Receitas", x, y + 6, width, draw);

            return y - start;
        }

        /// <summary>
        /// Opens an item in the recipe book, which also says where else it comes from.
        /// </summary>
        protected static void OpenRecipe(int item)
        {
            GuideView.Instance.OpenRecipe(item);
        }

        #endregion

        #region Pictures

        private static void DrawPicture(GuideEntry entry, Rectangle area)
        {
            if (entry.Sprite != null)
            {
                Content.Sprites.Icon(entry.Sprite, area.Center.ToVector2(), Math.Min(area.Width, area.Height), Color.White);
                return;
            }

            if (entry.Item > 0) DrawItem(entry.Item, area);
            else if (entry.Npc != 0) DrawNpc(entry.Npc, area);
        }

        protected static void DrawItem(int type, Rectangle area)
        {
            Item item;

            if (type > 0 && type < TextureAssets.Item.Length && ContentSamples.ItemsByType.TryGetValue(type, out item))
            {
                Main.instance.LoadItem(type);

                if (TextureAssets.Item[type].IsLoaded)
                    ItemSlot.DrawItemIcon(item, ItemSlot.Context.InventoryItem, Main.spriteBatch,
                        new Vector2(area.X + area.Width * 0.5f, area.Y + area.Height * 0.5f), 1f,
                        Math.Min(area.Width, area.Height), Color.White);
            }
        }

        protected static void DrawNpc(int netId, Rectangle area)
        {
            var npcs = IdDomain.For(typeof(NPCID));

            // Variants share the picture of the creature they are a kind of.
            var entry = npcs.ById(netId);
            if (entry == null)
            {
                Terraria.NPC sample;
                if (ContentSamples.NpcsByNetId.TryGetValue(netId, out sample)) entry = npcs.ById(sample.type);
            }

            if (entry != null) npcs.DrawIcon(entry, area);
        }

        protected static void ShowItem(int type)
        {
            Item item;
            if (!ContentSamples.ItemsByType.TryGetValue(type, out item)) return;

            Main.HoverItem = item.Clone();
            Main.hoverItemName = item.Name;
            // With the Zênite's screens on, its own card draws the item from the hovered one; the game's as well made two.
            if (Game.GameTooltip.Wanted(item)) return;
            Main.instance.MouseText(item.Name, item.rare, 0);
        }

        #endregion
    }
}
