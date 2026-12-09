using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using PluginLoader;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.UI;
using TranscendPlugins.Shared.Recipes;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// The recipe book: the items down the left, and on the right what the one picked is made of, where it is made,
    /// what else gives it and what it goes into.
    /// </summary>
    public sealed class RecipeView : ITabBody
    {
        public const string TabId = "receitas";

        public static readonly RecipeView Instance = new RecipeView();

        private const int PaneGap = 14;
        private const int PaneInset = 14;
        private const int ListRow = 34;
        private const int ListIcon = 26;
        private const int HeaderHeight = 48;
        private const int HeaderIcon = 40;
        private const int BlockGap = 12;
        private const int BlockInset = 10;
        private const int CellWidth = 232;
        private const int CellHeight = 46;
        private const int CellGap = 6;
        private const int CellIcon = 32;
        private const int TileSize = 40;
        private const int ChipIcon = 22;
        private const int WheelStep = 70;
        private const int BarWidth = 6;
        private const int MostHistory = 50;

        private static readonly string[] Modes = { "Com receita", "Todos os itens" };

        /// <summary>
        /// The place of "Todos os itens" in Modes. A constant, because Instance is made before Modes is filled in.
        /// </summary>
        private const int EveryItem = 1;

        private readonly TextBox filter = new TextBox { Placeholder = "Buscar item pelo nome" };
        private readonly Scroller listScroll = new Scroller();

        /// <summary>
        /// Every item there is to look up, in the order of their names. Made the first time the book is opened.
        /// </summary>
        private List<IdDomain.Entry> entries;

        private readonly List<IdDomain.Entry> matches = new List<IdDomain.Entry>();
        private bool stale = true;
        /// <summary>
        /// Starts on every item, so that nothing seems to be missing: one that is found, bought or dropped, and not
        /// made, shows where it comes from instead of a recipe.
        /// </summary>
        private int mode = EveryItem;



        /// <summary>
        /// The groups the list can be narrowed to, and the one picked, which starts on everything.
        /// </summary>
        private readonly string[] chips = Categories.ChipsFor(typeof(ItemID));
        private int chip = 1;
        private uint matchedAt;

        /// <summary>
        /// The item shown on the right, or 0 for none, and the ones shown before it, to go back to.
        /// </summary>
        private int selected;
        private readonly List<int> history = new List<int>();

        /// <summary>
        /// How far down the right side is, and how far down it is heading.
        /// </summary>
        private float scroll;
        private float scrollTarget;
        private bool barDragging;
        private int barGrab;

        /// <summary>
        /// The part of the right side that is on screen while it is drawn, to leave out whatever is not.
        /// </summary>
        private Rectangle view;

        private RecipeView()
        {
            filter.Changed = text => stale = true;
        }

        private static IdDomain Items
        {
            get { return IdDomain.For(typeof(ItemID)); }
        }

        #region Asked from outside

        /// <summary>
        /// Shows an item, for the key that looks up the item under the mouse.
        /// </summary>
        public void Show(int type)
        {
            if (IsItem(type)) Select(type);
        }

        /// <summary>
        /// Searches for an item by name, and shows it when the name leaves no doubt which one it is.
        /// </summary>
        public void Find(string text)
        {
            filter.Text = (text ?? "").Trim();
            chip = Array.IndexOf(chips, Categories.All);
            stale = true;

            if (filter.Text.Length == 0) return;

            var wanted = PtBr.Fold(filter.Text);

            // An item with no recipe is only in the full list.
            for (var tried = 0; tried < Modes.Length; tried++)
            {
                Match();

                IdDomain.Entry found = null;
                foreach (var entry in matches)
                {
                    if (PtBr.Fold(entry.Display) != wanted) continue;

                    found = entry;
                    break;
                }

                if (found == null && matches.Count == 1) found = matches[0];

                if (found != null)
                {
                    Select(found.Id);
                    return;
                }

                if (matches.Count > 0 || mode == Modes.Length - 1) return;

                mode = Modes.Length - 1;
                stale = true;
            }
        }

        public bool Back()
        {
            if (history.Count > 0)
            {
                selected = history[history.Count - 1];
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

        #endregion

        #region The list

        private static bool IsItem(int type)
        {
            if (type <= 0 || type >= ItemID.Count) return false;
            if (type < ItemID.Sets.Deprecated.Length && ItemID.Sets.Deprecated[type]) return false;

            Item item;
            if (!ContentSamples.ItemsByType.TryGetValue(type, out item) || item.type != type) return false;

            // A few leftover items have no name at all, only the key it would be under.
            var name = Lang.GetItemNameValue(type);
            return !string.IsNullOrEmpty(name) && !name.StartsWith("ItemName.");
        }

        private void Select(int type)
        {
            if (type == selected || !IsItem(type)) return;

            if (selected > 0)
            {
                history.Add(selected);
                if (history.Count > MostHistory) history.RemoveAt(0);
            }

            selected = type;
            scroll = scrollTarget = 0;
        }

        private void Match()
        {
            if (!stale) return;
            stale = false;

            if (entries == null)
            {
                entries = new List<IdDomain.Entry>();

                foreach (var entry in Items.Entries)
                    if (IsItem(entry.Id)) entries.Add(entry);
            }

            var before = matches.Count;
            matches.Clear();

            var typed = filter.Text.Trim();
            var search = PtBr.Fold(typed);

            matchedAt = Main.GameUpdateCount;
            var group = chip >= 0 && chip < chips.Length ? chips[chip] : Categories.All;

            foreach (var entry in entries)
            {
                if (mode == 0 && !RecipeIndex.IsMade(entry.Id)) continue;
                if (!Categories.Holds(typeof(ItemID), group, entry.Id)) continue;

                if (search.Length > 0 && entry.Search.IndexOf(search, StringComparison.Ordinal) < 0 &&
                    entry.Id.ToString() != typed) continue;

                matches.Add(entry);
            }

            if (matches.Count != before) listScroll.Reset();
        }

        private void DrawList(Rectangle area, int wheelNotches)
        {
            var y = area.Y;

            filter.Draw(new Rectangle(area.X, y, area.Width, Gui.RowHeight));
            y += Gui.RowHeight + 8;

            int chipsHeight;
            var picked = Gui.Chips(new Rectangle(area.X, y, area.Width, Gui.ChipHeight), Modes, mode, out chipsHeight);

            if (picked >= 0 && picked != mode)
            {
                mode = picked;
                stale = true;
            }

            y += chipsHeight + 6;

            var clicked = Gui.Chips(new Rectangle(area.X, y, area.Width, Gui.ChipHeight), chips, chip, out chipsHeight);

            if (clicked >= 0 && clicked != chip)
            {
                chip = clicked;
                stale = true;
            }

            y += chipsHeight + 10;

            // What the player has changes as they play, so that list is looked at again every second.
            if (chips[chip] == Categories.Owned && Main.GameUpdateCount - matchedAt > 60) stale = true;

            Match();

            var foot = Lettering.Small.Height;
            var list = new Rectangle(area.X, y, area.Width, area.Bottom - foot - 8 - y);
            var visible = Math.Max(1, list.Height / ListRow);

            listScroll.Wheel(list, matches.Count, visible, wheelNotches);
            listScroll.Clamp(matches.Count, visible);

            if (matches.Count == 0)
            {
                var none = mode == 0 && filter.Text.Trim().Length > 0
                    ? "Nenhum item com receita tem esse nome. Veja em Todos os itens."
                    : "Nada encontrado. Tente outro nome.";

                var lines = Gui.Wrap(none, list.Width, Lettering.Small);
                for (var i = 0; i < lines.Count; i++)
                    Lettering.Small.Draw(lines[i], list.X, list.Y + 4 + i * Lettering.Small.Height, Gui.TextDim);
            }

            for (var line = 0; line < visible && listScroll.Offset + line < matches.Count; line++)
                DrawRow(matches[listScroll.Offset + line],
                    new Rectangle(list.X, list.Y + line * ListRow, list.Width - BarWidth - 6, ListRow - 2));

            listScroll.DrawBar(new Rectangle(list.Right - BarWidth, list.Y, BarWidth, visible * ListRow - 2), matches.Count,
                visible);

            var count = matches.Count == 1 ? "1 item" : matches.Count + " itens";
            Gui.TextRight(count, area.Right, area.Bottom - foot, Gui.TextDim, Lettering.Small);
            Lettering.Small.Draw(Gui.Fit("Clique para ver a receita.", area.Width - Lettering.Small.Measure(count) - 12,
                Lettering.Small), area.X, area.Bottom - foot, Gui.TextDim);
        }

        private void DrawRow(IdDomain.Entry entry, Rectangle row)
        {
            var on = entry.Id == selected;
            var hovered = Gui.Hover(row);

            if (on || hovered) Gui.Fill(row, Theme.Now.Raised);
            if (on) Gui.Border(row, Theme.Now.Accent);

            DrawItem(entry.Id, new Rectangle(row.X + 6, row.Y + (row.Height - ListIcon) / 2, ListIcon, ListIcon));

            var name = new Rectangle(row.X + ListIcon + 14, row.Y, row.Width - ListIcon - 20, row.Height);
            var made = RecipeIndex.IsMade(entry.Id);

            Gui.TextLeftCentered(Gui.Fit(entry.Display, name.Width), name, made ? Gui.TextNormal : Gui.TextDim);

            if (hovered) ShowItem(entry.Id);
            if (Gui.Click(row)) Select(entry.Id);
        }

        #endregion

        #region Drawing

        public void Draw(Rectangle area, int wheelNotches)
        {
            RecipeIndex.Build();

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

        /// <summary>
        /// Shows the game's own description of an item beside the mouse, the same one the inventory shows.
        /// </summary>
        private static void ShowItem(int type)
        {
            Item item;
            if (!ContentSamples.ItemsByType.TryGetValue(type, out item)) return;

            Main.HoverItem = item.Clone();
            Main.hoverItemName = item.Name;
            // With the Zênite's screens on, its own card draws the item from the hovered one; the game's as well made two.
            if (Game.GameTooltip.Wanted(item)) return;
            Main.instance.MouseText(item.Name, item.rare, 0);
        }

        /// <summary>
        /// Draws an item the way the inventory does, with its tint, glow and animation, as large as fits.
        /// </summary>
        private static void DrawItem(int type, Rectangle area)
        {
            Item item;

            if (type > 0 && type < TextureAssets.Item.Length && ContentSamples.ItemsByType.TryGetValue(type, out item))
            {
                Main.instance.LoadItem(type);

                if (TextureAssets.Item[type].IsLoaded)
                {
                    ItemSlot.DrawItemIcon(item, ItemSlot.Context.InventoryItem, Main.spriteBatch,
                        new Vector2(area.X + area.Width * 0.5f, area.Y + area.Height * 0.5f), 1f,
                        Math.Min(area.Width, area.Height), Color.White);
                    return;
                }
            }

            Gui.TextCentered("?", area, Gui.TextDim, Lettering.Small);
        }

        private static string NameOf(int type)
        {
            var entry = Items.ById(type);
            return entry == null ? "#" + type : entry.Display;
        }

        private void DrawDetails(Rectangle area, int wheelNotches)
        {
            if (!IsItem(selected))
            {
                selected = 0;
                DrawIntro(area);
                return;
            }

            if (!DrawHeader(new Rectangle(area.X, area.Y, area.Width, HeaderHeight))) return;

            var top = area.Y + HeaderHeight + 12;
            view = new Rectangle(area.X, top, area.Width - BarWidth - 8, area.Bottom - top);

            var most = Math.Max(0, Place(view.X, 0, view.Width, false) - view.Height);

            if (wheelNotches != 0 && Gui.Contains(new Rectangle(area.X, top, area.Width, view.Height)))
                scrollTarget -= wheelNotches * WheelStep;

            scrollTarget = MathHelper.Clamp(scrollTarget, 0, most);
            scroll += (scrollTarget - scroll) * 0.35f;
            if (Math.Abs(scrollTarget - scroll) < 1f) scroll = scrollTarget;

            Gui.BeginClip(view);

            try
            {
                Place(view.X, view.Y - (int) scroll, view.Width, true);
            }
            finally
            {
                Gui.EndClip();
            }

            DrawBar(new Rectangle(area.Right - BarWidth, top, BarWidth, view.Height), view.Height, most);
        }

        private void DrawIntro(Rectangle area)
        {
            var y = area.Y + 4;

            Lettering.Name.Draw("Livro de receitas", area.X, y, Theme.Now.Soft);
            y += Lettering.Name.Height + 10;

            var tips = new[]
            {
                "Escolha um item na lista para ver do que ele é feito, onde se faz e no que ele é usado.",
                "Clique num material para ver a receita dele. Esc ou Voltar levam de volta ao item anterior.",
                "Em Ajustes, Teclas e atalhos, dá para escolher uma tecla que abre aqui a receita do item sob o mouse.",
                "No chat, digite /receita e o nome do item."
            };

            foreach (var tip in tips)
            {
                foreach (var line in Gui.Wrap(tip, area.Width, Lettering.Body))
                {
                    Lettering.Body.Draw(line, area.X, y, Gui.TextDim);
                    y += Lettering.Body.Height;
                }

                y += 8;
            }
        }

        /// <summary>
        /// The item's picture, name and what there is to know about it at a glance, with the way back and, where the
        /// item catalogue is installed, buttons to take it. Returns false when it went back to another item.
        /// </summary>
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
            DrawItem(selected, new Rectangle(icon.X + 4, icon.Y + 4, icon.Width - 8, icon.Height - 8));
            if (Gui.Hover(icon)) ShowItem(selected);

            x = icon.Right + 12;

            var right = area.Right;

            if (Loader.GetPlugin("ItemSpawner") != null)
            {
                Item sample;
                var most = ContentSamples.ItemsByType.TryGetValue(selected, out sample) ? Math.Max(1, sample.maxStack) : 1;

                if (most > 1)
                {
                    var stack = new Rectangle(right - 120, area.Y + (area.Height - Gui.RowHeight) / 2, 120, Gui.RowHeight);
                    if (Gui.Button(stack, "Pegar " + most)) Take(selected, most);
                    right = stack.X - 6;
                }

                var one = new Rectangle(right - 80, area.Y + (area.Height - Gui.RowHeight) / 2, 80, Gui.RowHeight);
                if (Gui.Button(one, "Pegar 1")) Take(selected, 1);
                right = one.X - 10;
            }

            var width = right - x;
            var nameY = area.Y + (area.Height - Lettering.Name.Height - Lettering.Small.Height - 2) / 2;

            Lettering.Name.Draw(Gui.Fit(NameOf(selected), width, Lettering.Name), x, nameY, Gui.TextNormal);
            Lettering.Small.Draw(Gui.Fit(Summary(), width, Lettering.Small), x, nameY + Lettering.Name.Height + 2,
                Gui.TextDim);

            return true;
        }

        private static void Take(int type, int count)
        {
            var id = type.ToString();
            var amount = count.ToString();

            Pending.Add(() => FeatureList.Command("ItemSpawner", "item", id, amount));
            Panel.Say(count + "x " + NameOf(type));
        }

        private string Summary()
        {
            var made = RecipeIndex.MadeBy(selected).Count;
            var used = RecipeIndex.UsedFor(selected).Count;

            var text = made == 0 ? "Não tem receita" : (made == 1 ? "1 receita" : made + " receitas");
            if (used > 0) text += used == 1 ? ", usado em 1 item" : ", usado em " + used + " itens";

            return text + ".";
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

        #region What is on the right

        // Each of these both measures and draws, so that what is measured can never differ from what is drawn. They
        // return the height, and only draw when they are asked to.

        private bool IsSeen(int y, int height)
        {
            return y + height >= view.Y && y <= view.Bottom;
        }

        private int Place(int x, int y, int width, bool draw)
        {
            var top = y;
            var recipes = RecipeIndex.MadeBy(selected);

            for (var i = 0; i < recipes.Count; i++)
                y += PlaceBlock(x, y, width, draw, (left, at, room, now) => PlaceRecipe(recipes[i], i, recipes.Count, left, at, room, now)) +
                     BlockGap;

            var sources = RecipeIndex.SourcesOf(selected);

            if (recipes.Count == 0 || sources.Count > 0)
                y += PlaceBlock(x, y, width, draw, (left, at, room, now) => PlaceSources(sources, recipes.Count == 0, left, at, room, now)) +
                     BlockGap;

            var used = RecipeIndex.UsedFor(selected);

            if (used.Count > 0)
                y += PlaceBlock(x, y, width, draw, (left, at, room, now) => PlaceUsedIn(used, left, at, room, now)) + BlockGap;

            return y - top - BlockGap;
        }

        private delegate int Placer(int x, int y, int width, bool draw);

        /// <summary>
        /// Something on a background of its own, which has to be measured before it can be drawn.
        /// </summary>
        private int PlaceBlock(int x, int y, int width, bool draw, Placer placer)
        {
            var height = placer(x + BlockInset, y + BlockInset, width - BlockInset * 2, false) + BlockInset * 2;

            if (draw && IsSeen(y, height))
            {
                Gui.Fill(new Rectangle(x, y, width, height), Theme.Now.Control);
                placer(x + BlockInset, y + BlockInset, width - BlockInset * 2, true);
            }

            return height;
        }

        private int PlaceRecipe(RecipeEntry recipe, int index, int count, int x, int y, int width, bool draw)
        {
            var top = y;

            var title = count > 1 ? "Receita " + (index + 1) + " de " + count : "Receita";
            if (recipe.Stack > 1) title += ", faz " + recipe.Stack;

            if (draw) Lettering.Name.Draw(title, x, y, Theme.Now.Soft);
            y += Lettering.Name.Height + 6;

            y += PlaceStations(recipe, x, y, width, draw) + 6;

            foreach (var need in recipe.Needs)
            {
                foreach (var line in Gui.Wrap(need, width, Lettering.Small))
                {
                    if (draw) Lettering.Small.Draw(line, x, y, Gui.TextWarn);
                    y += Lettering.Small.Height;
                }
            }

            foreach (var also in recipe.Also)
            {
                foreach (var line in Gui.Wrap(also, width, Lettering.Small))
                {
                    if (draw) Lettering.Small.Draw(line, x, y, Gui.TextDim);
                    y += Lettering.Small.Height;
                }
            }

            if (recipe.Needs.Count + recipe.Also.Count > 0) y += 6;

            var columns = Math.Max(1, (width + CellGap) / (CellWidth + CellGap));
            var cellWidth = (width - CellGap * (columns - 1)) / columns;

            for (var i = 0; i < recipe.Ingredients.Count; i++)
            {
                var cell = new Rectangle(x + i % columns * (cellWidth + CellGap), y + i / columns * (CellHeight + CellGap),
                    cellWidth, CellHeight);

                if (draw && IsSeen(cell.Y, cell.Height)) DrawIngredient(recipe.Ingredients[i], cell);
            }

            var rows = (recipe.Ingredients.Count + columns - 1) / columns;
            y += rows * (CellHeight + CellGap) - CellGap;

            return y - top;
        }

        /// <summary>
        /// Where the recipe is made, each station with its picture.
        /// </summary>
        private int PlaceStations(RecipeEntry recipe, int x, int y, int width, bool draw)
        {
            const string label = "Onde: ";

            var labelWidth = (int) Math.Ceiling(Lettering.Body.Measure(label));
            var height = Math.Max(Lettering.Body.Height, ChipIcon + 4);

            if (draw) Lettering.Body.Draw(label, x, y + (height - Lettering.Body.Height) / 2f, Gui.TextDim);

            var left = x + labelWidth;
            var at = left;
            var row = y;

            if (recipe.Stations.Count == 0)
            {
                if (draw) Lettering.Body.Draw("à mão, sem estação de trabalho", at, y + (height - Lettering.Body.Height) / 2f,
                    Gui.TextNormal);

                return height;
            }

            for (var i = 0; i < recipe.Stations.Count; i++)
            {
                var station = recipe.Stations[i];
                var text = station.Name + (i < recipe.Stations.Count - 1 ? " e" : "");
                var chip = ChipIcon + 6 + (int) Math.Ceiling(Lettering.Body.Measure(text)) + 14;

                if (at > left && at + chip > x + width)
                {
                    at = left;
                    row += height + 4;
                }

                if (draw)
                {
                    var picture = new Rectangle(at, row + (height - ChipIcon) / 2, ChipIcon, ChipIcon);
                    var nameWidth = (int) Math.Ceiling(Lettering.Body.Measure(station.Name));

                    // The picture and the name together are a link to the station's own recipe.
                    var link = new Rectangle(at - 3, row, ChipIcon + 6 + nameWidth + 6, height);
                    var pointed = station.Item > 0 && Gui.Hover(link);

                    if (pointed) Gui.Fill(link, Theme.Now.Raised);
                    if (station.Item > 0) DrawItem(station.Item, picture);

                    var textY = row + (height - Lettering.Body.Height) / 2f;
                    Lettering.Body.Draw(text, at + ChipIcon + 6, textY, pointed ? Theme.Now.Soft : Gui.TextNormal);

                    if (pointed)
                    {
                        Gui.Fill(new Rectangle(at + ChipIcon + 6, (int) textY + Lettering.Body.Height - 1, nameWidth, 1), Theme.Now.Soft);
                        ShowItem(station.Item);
                    }

                    if (station.Item > 0 && Gui.Click(link)) Select(station.Item);
                }


                at += chip;
            }

            return row + height - y;
        }

        private void DrawIngredient(Ingredient ingredient, Rectangle cell)
        {
            var hovered = Gui.Hover(cell);

            Gui.Fill(cell, hovered ? Theme.Now.Raised : Theme.Now.Card);
            if (hovered) Gui.Border(cell, Theme.Now.Accent);

            DrawItem(ingredient.Item, new Rectangle(cell.X + 7, cell.Y + (cell.Height - CellIcon) / 2, CellIcon, CellIcon));

            var textX = cell.X + CellIcon + 16;
            var textWidth = cell.Right - textX - 6;

            var have = RecipeIndex.CountOwned(Main.LocalPlayer, ingredient);
            var enough = have >= ingredient.Stack;
            var amount = ingredient.Stack + "x";
            var owned = "você tem " + have;

            Lettering.Body.Draw(Gui.Fit(ingredient.Name, textWidth, Lettering.Body), textX, cell.Y + 5, Gui.TextNormal);
            Lettering.Small.Draw(amount, textX, cell.Y + 5 + Lettering.Body.Height, Gui.TextNormal);
            Lettering.Small.Draw(Gui.Fit(owned, textWidth - Lettering.Small.Measure(amount) - 10, Lettering.Small),
                textX + Lettering.Small.Measure(amount) + 10, cell.Y + 5 + Lettering.Body.Height,
                enough ? Theme.Now.Soft : Gui.TextWarn);

            if (hovered)
            {
                if (ingredient.Accepts.Length > 1) Gui.Tooltip(AnyOf(ingredient));
                else ShowItem(ingredient.Item);
            }

            if (Gui.Click(cell)) Select(ingredient.Item);
        }

        /// <summary>
        /// The items that count for an ingredient that takes any of a group.
        /// </summary>
        private static string AnyOf(Ingredient ingredient)
        {
            const int shown = 12;

            var names = new List<string>();
            for (var i = 0; i < ingredient.Accepts.Length && i < shown; i++) names.Add(NameOf(ingredient.Accepts[i]));

            var rest = ingredient.Accepts.Length - names.Count;

            return ingredient.Name + ". Serve qualquer um destes:\n" + string.Join(", ", names) +
                   (rest > 0 ? " e mais " + rest + "." : ".") + "\nClique para ver o primeiro.";
        }

        /// <summary>
        /// What else gives the item, such as Shimmer, and whether it has no recipe at all.
        /// </summary>
        private int PlaceSources(List<Source> sources, bool noRecipe, int x, int y, int width, bool draw)
        {
            var top = y;

            if (draw) Lettering.Name.Draw(noRecipe ? "Sem receita" : "Também vem de", x, y, Theme.Now.Soft);
            y += Lettering.Name.Height + 6;

            if (noRecipe)
            {
                var text = sources.Count == 0
                    ? "Este item não é feito em nenhuma estação. Ele vem de inimigos, baús, lojas, pescaria ou do mundo."
                    : "Este item não é feito em nenhuma estação, mas dá para conseguir assim:";

                foreach (var line in Gui.Wrap(text, width, Lettering.Body))
                {
                    if (draw) Lettering.Body.Draw(line, x, y, Gui.TextDim);
                    y += Lettering.Body.Height;
                }

                y += sources.Count > 0 ? 6 : 0;
            }

            foreach (var source in sources) y += PlaceSource(source, x, y, width, draw) + 4;

            return y - top - (sources.Count > 0 ? 4 : 0);
        }

        private int PlaceSource(Source source, int x, int y, int width, bool draw)
        {
            var height = Math.Max(Lettering.Body.Height, ChipIcon + 4);
            var textX = x;

            if (source.Item > 0)
            {
                if (draw)
                {
                    var picture = new Rectangle(x, y + (height - ChipIcon) / 2, ChipIcon, ChipIcon);
                    var row = new Rectangle(x, y, width, height);

                    DrawItem(source.Item, picture);

                    if (Gui.Hover(row)) ShowItem(source.Item);
                    if (Gui.Click(row)) Select(source.Item);
                }

                textX += ChipIcon + 8;
            }

            var lines = Gui.Wrap(source.Text, x + width - textX, Lettering.Body);

            for (var i = 0; i < lines.Count; i++)
                if (draw) Lettering.Body.Draw(lines[i], textX, y + i * Lettering.Body.Height + (lines.Count == 1 ? (height - Lettering.Body.Height) / 2f : 0f), Gui.TextNormal);

            return Math.Max(height, lines.Count * Lettering.Body.Height);
        }

        /// <summary>
        /// The items made with this one, as pictures to click.
        /// </summary>
        private int PlaceUsedIn(List<int> used, int x, int y, int width, bool draw)
        {
            var top = y;

            if (draw) Lettering.Name.Draw("Usado para fazer (" + used.Count + ")", x, y, Theme.Now.Soft);
            y += Lettering.Name.Height + 6;

            var columns = Math.Max(1, (width + CellGap) / (TileSize + CellGap));

            for (var i = 0; i < used.Count; i++)
            {
                var tile = new Rectangle(x + i % columns * (TileSize + CellGap), y + i / columns * (TileSize + CellGap),
                    TileSize, TileSize);

                if (!draw || !IsSeen(tile.Y, tile.Height)) continue;

                var hovered = Gui.Hover(tile);

                Gui.Fill(tile, hovered ? Theme.Now.Raised : Theme.Now.Card);
                if (hovered) Gui.Border(tile, Theme.Now.Accent);

                DrawItem(used[i], new Rectangle(tile.X + 5, tile.Y + 5, tile.Width - 10, tile.Height - 10));

                if (hovered) ShowItem(used[i]);
                if (Gui.Click(tile)) Select(used[i]);
            }

            var rows = (used.Count + columns - 1) / columns;
            y += rows * (TileSize + CellGap) - CellGap;

            return y - top;
        }

        #endregion
    }
}
