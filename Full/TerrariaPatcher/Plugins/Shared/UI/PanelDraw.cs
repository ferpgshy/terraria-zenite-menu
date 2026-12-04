using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using PluginLoader;
using Terraria;
using Terraria.GameInput;

namespace TranscendPlugins.Shared.UI
{
    public partial class Panel
    {
        private const int FullWidth = 1180;
        private const int FullHeight = 768;
        private const int ScreenMargin = 20;
        private const int SidebarWidth = 232;
        private const int Inset = 24;

        /// <summary>
        /// The narrowest page that still has room for two columns.
        /// </summary>
        private const int TwoColumns = 640;

        private const int SectionGap = 14;
        private const int SectionSide = 16;
        private const int SectionTop = 12;
        private const int SectionBottom = 10;

        private const int Gap = 9;
        private const int RowPadding = 8;
        private const int StarSize = 22;
        private const int ButtonHeight = 34;
        private const int TileHeight = 36;
        private const int SmallSwitchWidth = 40;
        private const int SmallSwitchHeight = 22;
        private const int PictureSize = 46;
        private const int BarWidth = 6;
        private const int WheelStep = 90;

        private Rectangle window;

        /// <summary>
        /// Where the menu is on screen, or an empty rectangle while it is closed.
        /// </summary>
        public Rectangle Area
        {
            get { return IsOpen ? window : Rectangle.Empty; }
        }

        private static Theme Colors
        {
            get { return Theme.Now; }
        }

        /// <summary>
        /// Draws the menu. Called from the draw hook, where the mouse and the screen are measured the same way the
        /// menu is, so the two can be compared without scaling either.
        /// </summary>
        public void Draw()
        {
            if (!IsOpen) return;

            // Terraria only takes typed characters while the IME service is on, and it turns the service off
            // again from its own chat layer whenever WritingText is not set. That layer is drawn just after this
            // one, and PlayerInput clears WritingText at the end of every update, so saying so once a tick is not
            // enough: it has to be said again here, in the draw, or the service spends most of each frame off and
            // the characters typed in that time are dropped.
            PlayerInput.WritingText = true;
            Main.instance.HandleIME();

            var width = Math.Min(FullWidth, Main.screenWidth - ScreenMargin * 2);
            var height = Math.Min(FullHeight, Main.screenHeight - ScreenMargin * 2);

            window = new Rectangle((Main.screenWidth - width) / 2, (Main.screenHeight - height) / 2, width, height);

            var sidebar = new Rectangle(window.X, window.Y, SidebarWidth, window.Height);
            var main = new Rectangle(sidebar.Right, window.Y, window.Width - SidebarWidth, window.Height);

            Gui.BeginFrame();

            Gui.Notched(window, Colors.Back);
            Gui.Notched(sidebar, Colors.Card, true, false);

            // Anywhere inside the menu belongs to it, so a click that misses a control still does not reach the
            // world behind it.
            if (Gui.Contains(window))
            {
                Main.LocalPlayer.mouseInterface = true;

                // The game has already picked the name of whatever is under the mouse out in the world, and draws
                // it after the menu.
                Main.HoverItem = new Item();
                Main.hoverItemName = "";
                Main.instance.MouseText(null, 0, 0);
            }

            DrawSidebar(sidebar);
            if (IsOpen) DrawMain(main);
            if (IsOpen) DrawMessage();

            Gui.EndFrame();

            // Spent, so that a frame drawn twice in one tick does not scroll twice.
            wheelNotches = 0;
        }

        #region Frame

        private void DrawSidebar(Rectangle area)
        {
            const int inset = 14;
            const int footGap = 7;

            var x = area.X + inset;
            var width = area.Width - inset * 2;

            Lettering.Brand.Draw("ZÊNITE", x + 6, area.Y + 12, Colors.Accent);

            var y = area.Y + 12 + Lettering.Brand.Height;
            Lettering.Small.Draw("Terraria " + Main.versionNumber.TrimStart('v'), x + 6, y, Colors.Dim);

            y += Lettering.Small.Height + 12;
            search.Draw(new Rectangle(x, y, width, Gui.RowHeight + 2));
            y += Gui.RowHeight + 14;

            var foot = area.Bottom - 16 - ButtonHeight * 2 - footGap;

            DrawTabs(new Rectangle(x, y, width, foot - 10 - y));

            if (Gui.Button(new Rectangle(x, foot, width, ButtonHeight), "Perfil: " + Profiles.Names[Profiles.Current]))
                GoTo(SettingsTab);

            if (Gui.Button(new Rectangle(x, foot + ButtonHeight + footGap, width, ButtonHeight), "Desligar tudo"))
                TurnAllOff();
        }

        private void DrawTabs(Rectangle area)
        {
            const int gap = 3;

            var count = FeatureList.Tabs.Count + 1;
            var height = Math.Min(42, (area.Height - gap * (count - 1)) / count);
            var row = new Rectangle(area.X, area.Y, area.Width, height);

            DrawTab(row, FavoritesTab, "Favoritos", "star", Favorites.All.Count);

            foreach (var found in FeatureList.Tabs)
            {
                row.Y += height + gap;
                DrawTab(row, found.Id, found.Name, found.Icon, FeatureList.CountActive(found));
            }
        }

        private void DrawTab(Rectangle row, string id, string name, string icon, int count)
        {
            var selected = tab == id && search.Text.Length == 0;
            var hovered = !selected && Gui.Hover(row);

            if (selected) Gui.Fill(row, Colors.Accent);
            else if (hovered) Gui.Fill(row, Colors.Control);

            var color = selected ? Colors.OnAccent : (hovered ? Colors.Text : Colors.Dim);

            PixelIcons.Draw(icon, new Rectangle(row.X + 11, row.Y, 20, row.Height), 2, color);
            Gui.TextLeftCentered(name, new Rectangle(row.X + 43, row.Y, row.Width - 80, row.Height), color, Lettering.Name);

            if (count > 0)
                Gui.TextRight(count.ToString(), row.Right - 12, row.Y + (row.Height - Lettering.Small.Height) / 2f,
                    selected ? Colors.OnAccent : Colors.Soft, Lettering.Small);

            if (Gui.Click(row)) GoTo(id);
        }

        private void DrawMain(Rectangle area)
        {
            var sections = Shown();

            var top = new Rectangle(area.X + Inset, area.Y + 12, area.Width - Inset * 2, Lettering.Title.Height);

            var title = search.Text.Trim().Length > 0
                ? "Resultados"
                : (tab == FavoritesTab ? "Favoritos" : FeatureList.Tabs.First(found => found.Id == tab).Name);

            var close = KeyNames.Describe(ToggleKey == null ? "None" : ToggleKey.ToBinding());
            close = (close == KeyNames.Unbound ? "Esc" : close) + " fecha";

            var closeWidth = (int) Lettering.Body.Measure(close) + 24;
            var closeButton = new Rectangle(top.Right - closeWidth, top.Y + (top.Height - 30) / 2, closeWidth, 30);

            Gui.TextLeftCentered(title, top, Colors.Text, Lettering.Title);

            var active = FeatureList.Active().Count;
            var status = (Main.netMode == 0 ? "Singleplayer, " : "Multiplayer, ") +
                         (active == 1 ? "1 ligado" : active + " ligados");

            var statusX = top.X + (int) Lettering.Title.Measure(title) + 14;
            Gui.TextLeftCentered(status, new Rectangle(statusX, top.Y + 3, closeButton.X - statusX, top.Height), Colors.Dim);

            if (Gui.Button(closeButton, close))
            {
                Close();
                return;
            }

            var bodyTop = top.Bottom + 10;
            var body = new Rectangle(top.X, bodyTop, top.Width, area.Bottom - 16 - bodyTop);

            switch (page)
            {
                case Page.Picker:
                    if (!picker.Draw(body, PtBr.Label(picker.Setting), wheelNotches)) LeavePicker();
                    break;

                case Page.Prefixes:
                    DrawPrefixes(body);
                    break;

                case Page.Keys:
                case Page.Advanced:
                    DrawRows(body);
                    break;

                default:
                    var whole = Body;

                    if (whole != null) whole.Draw(body, wheelNotches);
                    else DrawSections(sections, body);
                    break;
            }
        }

        /// <summary>
        /// Says what was just done, along the bottom of the menu.
        /// </summary>
        private void DrawMessage()
        {
            if (messageTicks <= 0 || string.IsNullOrEmpty(message)) return;

            const int side = 20, edge = 9;

            var lines = Gui.Wrap(message, window.Width - SidebarWidth - 100, Lettering.Name);
            var width = (int) lines.Max(line => Lettering.Name.Measure(line)) + side * 2;
            var height = lines.Count * Lettering.Name.Height + edge * 2;

            var box = new Rectangle(window.X + SidebarWidth + (window.Width - SidebarWidth - width) / 2,
                window.Bottom - 20 - height, width, height);

            Gui.Fill(box, Colors.Accent);

            for (var i = 0; i < lines.Count; i++)
                Gui.TextCentered(lines[i], new Rectangle(box.X, box.Y + edge + i * Lettering.Name.Height, box.Width,
                    Lettering.Name.Height), Colors.OnAccent, Lettering.Name);
        }

        #endregion

        #region Scrolling page

        /// <summary>
        /// How far down the page is, and how far down it is heading.
        /// </summary>
        private float scroll;
        private float scrollTarget;

        private bool barDragging;
        private int barGrab;

        private readonly List<KeyValuePair<Section, Rectangle>> places = new List<KeyValuePair<Section, Rectangle>>();

        private void DrawSections(List<Section> sections, Rectangle body)
        {
            var view = new Rectangle(body.X, body.Y, body.Width - BarWidth - 8, body.Height);
            var most = Math.Max(0, Arrange(sections, view.Width) - view.Height);

            scrollTarget = MathHelper.Clamp(scrollTarget, 0, most);
            scroll += (scrollTarget - scroll) * 0.35f;

            if (Math.Abs(scrollTarget - scroll) < 1f) scroll = scrollTarget;

            overList = false;

            Gui.BeginClip(view);

            try
            {
                foreach (var place in places)
                {
                    var area = place.Value;
                    area.Offset(view.X, view.Y - (int) scroll);

                    if (area.Intersects(view)) PlaceSection(place.Key, area, true);

                    // Something that takes the page's place, or the menu away, leaves nothing to go on drawing.
                    if (!IsOpen || page != Page.None) break;
                }
            }
            finally
            {
                Gui.EndClip();
            }

            if (sections.Count == 0)
                Gui.Text("Nada encontrado. Tente outro nome.", new Vector2(view.X, view.Y + 6), Colors.Dim);
            else if (sections[0].Items.Count == 0)
                Gui.Text("Clique na estrela de uma função para ela aparecer aqui.",
                    new Vector2(view.X + SectionSide, view.Y + SectionTop + Lettering.Name.Height + 14), Colors.Dim);

            // The list of a catalogue scrolls on its own when the mouse is over it.
            if (wheelNotches != 0 && !overList && Gui.Contains(body))
                scrollTarget = MathHelper.Clamp(scrollTarget - wheelNotches * WheelStep, 0, most);

            DrawBar(new Rectangle(body.Right - BarWidth, body.Y, BarWidth, body.Height), view.Height, most);
        }

        /// <summary>
        /// Set while drawing, when the mouse is over something with a scroll of its own.
        /// </summary>
        private bool overList;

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

            Gui.Fill(track, Colors.Card);
            Gui.Fill(thumb, barDragging || hovered ? Colors.Accent : Colors.Line);
        }

        /// <summary>
        /// Works out where every section goes, putting each one in whichever column is shorter. Returns how tall the
        /// page turns out.
        /// </summary>
        private int Arrange(List<Section> sections, int width)
        {
            places.Clear();

            var two = width >= TwoColumns;
            var column = two ? (width - SectionGap) / 2 : width;
            var left = 0;
            var right = 0;

            foreach (var section in sections)
            {
                if (!two || section.Wide)
                {
                    var top = Math.Max(left, right);
                    var height = PlaceSection(section, new Rectangle(0, top, width, 0), false);

                    places.Add(new KeyValuePair<Section, Rectangle>(section, new Rectangle(0, top, width, height)));
                    left = right = top + height + SectionGap;
                }
                else
                {
                    var onLeft = left <= right;
                    var top = onLeft ? left : right;
                    var x = onLeft ? 0 : column + SectionGap;
                    var height = PlaceSection(section, new Rectangle(x, top, column, 0), false);

                    places.Add(new KeyValuePair<Section, Rectangle>(section, new Rectangle(x, top, column, height)));

                    if (onLeft) left = top + height + SectionGap;
                    else right = top + height + SectionGap;
                }
            }

            return Math.Max(0, Math.Max(left, right) - SectionGap);
        }

        #endregion

        #region What is on a page

        // Each of these both measures and draws, so that what is measured can never differ from what is drawn. They
        // return the height, and only draw when they are asked to.

        /// <summary>
        /// Whether the block being drawn already says that it only works in single player.
        /// </summary>
        private bool soloSection;

        private int PlaceSection(Section section, Rectangle area, bool draw)
        {
            var x = area.X + SectionSide;
            var y = area.Y + SectionTop;
            var width = area.Width - SectionSide * 2;

            if (draw)
            {
                Gui.Notched(area, Colors.Card);
                Lettering.Name.Draw(section.Name, x, y, Colors.Soft);

                if (section.Solo)
                    DrawTag("só solo", x + (int) Lettering.Name.Measure(section.Name) + 8, y, Lettering.Name.Height,
                        Gui.TextWarn);
            }

            y += Lettering.Name.Height + 6;
            soloSection = section.Solo;

            foreach (var item in section.Items)
            {
                y += PlaceItem(item, x, y, width, draw);

                if (draw && (!IsOpen || page != Page.None)) break;
            }

            return y + SectionBottom - area.Y;
        }

        private int PlaceItem(object item, int x, int y, int width, bool draw)
        {
            var feature = item as Feature;
            if (feature != null) return PlaceFeature(feature, x, y, width, draw);

            var card = item as Card;
            if (card != null) return PlaceCard(card, x, y, width, draw);

            var tiles = item as TileGroup;
            if (tiles != null) return PlaceTiles(tiles, x, y, width, draw);

            var buttons = item as ButtonGroup;
            if (buttons != null) return PlaceButtons(buttons, x, y, width, draw);

            var option = item as Option;
            if (option != null) return PlaceOption(option, x, y + 4, width, draw) + 12;

            var catalog = item as Catalog;
            if (catalog == null) return 0;

            var height = catalog.Height(width);

            if (draw && catalog.Draw(new Rectangle(x, y + 2, width, height), wheelNotches)) overList = true;

            return height + 6;
        }

        private int PlaceFeature(Feature feature, int x, int y, int width, bool draw)
        {
            var key = KeyLabel(feature);
            var keyWidth = feature.HasKey ? KeyWidth(key) : 0;
            var controls = StarSize + Gap + (keyWidth == 0 ? 0 : keyWidth + Gap) + ToggleWidth(feature);
            var textWidth = width - controls - Gap;

            var about = Gui.Wrap(feature.About, textWidth, Lettering.Small);
            var restart = NeedsRestart(feature.Plugin);
            var textHeight = Lettering.Name.Height + (about.Count + (restart ? 1 : 0)) * Lettering.Small.Height;
            var height = Math.Max(textHeight, Gui.SwitchHeight) + RowPadding * 2;

            if (draw)
            {
                Gui.HorizontalLine(x, y, width, Colors.Control);

                DrawFeatureText(feature, about, restart, new Rectangle(x, y + RowPadding, textWidth, textHeight));
                DrawFeatureControls(feature, key, keyWidth, new Rectangle(x, y, width, height));
            }

            if (feature.Options.Count == 0) return height;

            // What is only ever done is never on, so its options are always there.
            var id = "open." + feature.Id;
            var wanted = feature.On || feature.Once != null;
            var open = draw ? Gui.Moved(id, wanted) : Gui.Move(id, wanted);

            if (open <= 0f) return height;

            // Only shown once there is room for all of them.
            var shown = draw && open >= 1f;
            var optionsHeight = 0;

            foreach (var option in feature.Options)
            {
                optionsHeight += PlaceOption(option, x, y + height + optionsHeight, width, shown) + 8;

                if (shown && (!IsOpen || page != Page.None)) break;
            }

            return height + (int) Math.Round((optionsHeight + 4) * open);
        }

        private void DrawFeatureText(Feature feature, List<string> about, bool restart, Rectangle area)
        {
            var blocked = feature.Blocked;
            var tag = soloSection && feature.Note == Note.Solo ? null : TagOf(feature.Note);
            var tagWidth = tag == null ? 0 : TagWidth(tag) + 8;

            var name = Gui.Fit(feature.Name, area.Width - tagWidth, Lettering.Name);
            var color = blocked != null ? Gui.Faded(Colors.Dim) : (feature.On ? Colors.Soft : Colors.Text);

            Lettering.Name.Draw(name, area.X, area.Y, color);

            if (tag != null)
                DrawTag(tag, area.X + (int) Lettering.Name.Measure(name) + 8, area.Y, Lettering.Name.Height, Gui.TextWarn);

            var y = area.Y + Lettering.Name.Height;

            foreach (var line in about)
            {
                Lettering.Small.Draw(line, area.X, y, Colors.Dim);
                y += Lettering.Small.Height;
            }

            if (restart) Lettering.Small.Draw("Reinicie o jogo para aplicar.", area.X, y, Gui.TextWarn);

            if (blocked != null && Gui.Hover(area)) Gui.Tooltip(blocked);
        }

        private void DrawFeatureControls(Feature feature, string key, int keyWidth, Rectangle row)
        {
            var middle = row.Y + row.Height / 2;
            var blocked = feature.Blocked;

            var width = ToggleWidth(feature);
            var toggle = new Rectangle(row.Right - width, middle - Gui.SwitchHeight / 2, width, Gui.SwitchHeight);

            var clicked = feature.Once != null
                ? Gui.Button(toggle, feature.UseLabel, blocked == null)
                : Gui.Switch(toggle, feature.Id, feature.On, blocked == null);

            if (clicked) Turn(feature);
            if (blocked != null && Gui.Hover(toggle)) Gui.Tooltip(blocked);

            var right = toggle.X - Gap;

            if (keyWidth > 0)
            {
                DrawKey(feature, key, new Rectangle(right - keyWidth, middle - 12, keyWidth, 24));
                right -= keyWidth + Gap;
            }

            DrawStar(feature, new Rectangle(right - StarSize, middle - StarSize / 2, StarSize, StarSize));
        }

        private static void DrawStar(Feature feature, Rectangle area)
        {
            var starred = Favorites.Contains(feature);
            var pointed = Gui.Hover(area);

            PixelIcons.Draw("star", area, 2, starred ? Gui.TextWarn : (pointed ? Colors.Dim : Colors.Line));

            if (pointed) Gui.Tooltip(starred ? "Tirar dos favoritos" : "Adicionar aos favoritos");
            if (Gui.Click(area)) Pending.Add(() => Favorites.Toggle(feature));
        }

        /// <summary>
        /// How much room the switch takes, or the button there is in its place.
        /// </summary>
        private static int ToggleWidth(Feature feature)
        {
            return feature.Once == null
                ? Gui.SwitchWidth
                : Math.Max(Gui.SwitchWidth, (int) Math.Ceiling(Lettering.Body.Measure(feature.UseLabel)) + 16);
        }

        /// <summary>
        /// A picture with the name, the text and the star beside it, and the two buttons underneath.
        /// </summary>
        private int PlaceCard(Card card, int x, int y, int width, bool draw)
        {
            const int gap = 7;

            var feature = card.Feature;
            var textX = x + PictureSize + 12;
            var textWidth = width - PictureSize - 12;
            var nameWidth = textWidth - StarSize - Gap;

            var about = Gui.Wrap(feature.About, textWidth, Lettering.Small);
            var textHeight = Lettering.Name.Height + 2 + about.Count * Lettering.Small.Height;
            var top = y + RowPadding;
            var buttonsTop = top + Math.Max(textHeight, PictureSize) + gap;
            var height = buttonsTop + ButtonHeight + RowPadding + 2 - y;

            if (!draw) return height;

            var blocked = feature.Blocked;

            Gui.HorizontalLine(x, y, width, Colors.Control);

            var picture = new Rectangle(x, top + (buttonsTop - gap - top - PictureSize) / 2, PictureSize, PictureSize);
            Gui.Fill(picture, Colors.Control);
            card.Picture(new Rectangle(picture.X + 4, picture.Y + 4, picture.Width - 8, picture.Height - 8));

            var state = card.State == null ? null : card.State();
            var stateWidth = state == null ? 0 : TagWidth(state) + 8;
            var name = Gui.Fit(feature.Name, nameWidth - stateWidth, Lettering.Name);

            Lettering.Name.Draw(name, textX, top, Colors.Text);

            if (state != null)
                DrawTag(state, textX + (int) Lettering.Name.Measure(name) + 8, top, Lettering.Name.Height, Colors.Soft);

            for (var i = 0; i < about.Count; i++)
                Lettering.Small.Draw(about[i], textX, top + Lettering.Name.Height + 2 + i * Lettering.Small.Height, Colors.Dim);

            DrawStar(feature, new Rectangle(x + width - StarSize, top, StarSize, StarSize));

            var half = (width - gap) / 2;
            var summon = new Rectangle(x + half + gap, buttonsTop, width - half - gap, ButtonHeight);

            DrawAction(card.Other, new Rectangle(x, buttonsTop, half, ButtonHeight));
            if (!IsOpen) return height;

            if (blocked != null && Gui.Hover(summon)) Gui.Tooltip(blocked);
            if (Gui.Button(summon, feature.UseLabel, blocked == null)) Turn(feature);

            return height;
        }

        private string KeyLabel(Feature feature)
        {
            if (ReferenceEquals(feature, capturing)) return "aperte";

            var name = KeyNames.Describe(feature.Binding);
            return name == KeyNames.Unbound ? "+" : name;
        }

        private static int KeyWidth(string label)
        {
            return Math.Max(30, (int) Lettering.Small.Measure(label) + 16);
        }

        private void DrawKey(Feature feature, string label, Rectangle area)
        {
            var waiting = ReferenceEquals(feature, capturing);
            var hovered = Gui.Hover(area);
            var hotkey = feature.Hotkey;

            var conflicted = !waiting && hotkey != null && (Loader.HasConflicts(hotkey) || Loader.HasGameConflicts(hotkey));

            Gui.Fill(area, waiting ? Colors.Accent : Colors.Back);
            Gui.Border(area, waiting || hovered ? Colors.Accent : (conflicted ? Gui.TextWarn : Colors.Line));
            Gui.TextCentered(label, area, waiting ? Colors.OnAccent : (hovered ? Colors.Text : Colors.Dim), Lettering.Small);

            if (hovered)
                Gui.Tooltip((conflicted ? SettingEditor.DescribeConflicts(hotkey) + "\n" : "") +
                            (waiting ? "Aperte a nova tecla. Esc remove." : "Clique para trocar a tecla."));

            if (!Gui.Click(area)) return;

            TextBox.Unfocus();
            editor.Capturing = null;
            capturing = waiting ? null : feature;
        }

        private int PlaceTiles(TileGroup group, int x, int y, int width, bool draw)
        {
            const int gap = 6;

            var tileWidth = (width - gap) / 2;
            var rows = (group.Features.Count + 1) / 2;

            if (draw)
            {
                for (var i = 0; i < group.Features.Count; i++)
                    DrawTile(group.Features[i], new Rectangle(x + i % 2 * (tileWidth + gap),
                        y + 2 + i / 2 * (TileHeight + gap), tileWidth, TileHeight));
            }

            return rows * (TileHeight + gap) + 2;
        }

        private void DrawTile(Feature feature, Rectangle area)
        {
            var on = feature.On;
            var blocked = feature.Blocked;
            var hovered = Gui.Hover(area);

            Gui.Fill(area, Colors.Control);
            Gui.Border(area, on || (hovered && blocked == null) ? Colors.Accent : Colors.Line);

            var toggle = new Rectangle(area.Right - SmallSwitchWidth - 8, area.Y + (area.Height - SmallSwitchHeight) / 2,
                SmallSwitchWidth, SmallSwitchHeight);

            var clicked = Gui.Switch(toggle, feature.Id, on, blocked == null);

            var name = new Rectangle(area.X + 11, area.Y, toggle.X - area.X - 17, area.Height);
            Gui.TextLeftCentered(Gui.Fit(feature.Name, name.Width), name,
                blocked != null ? Gui.Faded(Colors.Dim) : (on ? Colors.Soft : Colors.Text));

            if (hovered) Gui.Tooltip(blocked ?? feature.About);

            if (clicked || (blocked == null && Gui.Click(area))) Turn(feature);
        }

        private int PlaceButtons(ButtonGroup group, int x, int y, int width, bool draw)
        {
            const int gap = 7;

            // A button on its own takes the whole row.
            var columns = Math.Min(2, group.Buttons.Count);
            var buttonWidth = (width - gap * (columns - 1)) / columns;
            var rows = (group.Buttons.Count + columns - 1) / columns;

            if (draw)
            {
                for (var i = 0; i < group.Buttons.Count; i++)
                {
                    DrawAction(group.Buttons[i], new Rectangle(x + i % columns * (buttonWidth + gap),
                        y + 4 + i / columns * (ButtonHeight + gap), buttonWidth, ButtonHeight));

                    if (!IsOpen || page != Page.None) break;
                }
            }

            return rows * (ButtonHeight + gap) + 2;
        }

        private void DrawAction(ActionOption option, Rectangle area)
        {
            var blocked = option.Blocked;

            if (Gui.Hover(area)) Gui.Tooltip(blocked ?? option.Tip);

            if (Gui.Button(area, armed == option ? "Certeza? Clique de novo" : option.Name, blocked == null)) Use(option);
        }

        private int PlaceOption(Option option, int x, int y, int width, bool draw)
        {
            var range = option as RangeOption;
            if (range != null) return PlaceRange(range, x, y, width, draw);

            var choice = option as ChoiceOption;
            if (choice != null) return PlaceChoice(choice, x, y, width, draw);

            var flag = option as SwitchOption;

            if (flag != null)
            {
                var toggle = new Rectangle(x + width - SmallSwitchWidth, y, SmallSwitchWidth, SmallSwitchHeight);

                if (draw)
                {
                    Gui.TextLeftCentered(Gui.Fit(flag.Name, toggle.X - x - Gap, Lettering.Small),
                        new Rectangle(x, y, toggle.X - x, SmallSwitchHeight), Colors.Dim, Lettering.Small);

                    if (Gui.Switch(toggle, IdOf(flag), flag.On))
                    {
                        var on = !flag.On;
                        Pending.Add(() => flag.Turn(on));
                    }
                }

                return SmallSwitchHeight;
            }

            var action = option as ActionOption;
            if (action != null && draw) DrawAction(action, new Rectangle(x, y, width, ButtonHeight - 2));

            return ButtonHeight - 2;
        }

        private static int PlaceRange(RangeOption range, int x, int y, int width, bool draw)
        {
            var height = Lettering.Small.Height + 4;

            if (draw)
            {
                var bar = new Rectangle(x, y + height, width, Gui.SliderHeight);
                var blocked = range.Blocked;

                double shown;
                if (Gui.Slider(bar, IdOf(range), range.Value, range.Minimum, range.Maximum, range.Step, blocked == null, out shown))
                {
                    var value = shown;
                    Pending.Add(() => range.Apply(value));
                }

                var text = range.Show(shown);
                var textWidth = Lettering.Small.Measure(text);

                Lettering.Small.Draw(Gui.Fit(range.Name, width - textWidth - Gap, Lettering.Small), x, y, Colors.Dim);
                Lettering.Small.Draw(text, x + width - textWidth, y, blocked == null ? Colors.Soft : Gui.Faded(Colors.Dim));

                if (blocked != null && Gui.Hover(bar)) Gui.Tooltip(blocked);
            }

            return height + Gui.SliderHeight;
        }

        private static int PlaceChoice(ChoiceOption choice, int x, int y, int width, bool draw)
        {
            var top = string.IsNullOrEmpty(choice.Name) ? 0 : Lettering.Small.Height + 4;

            if (draw)
            {
                if (top > 0) Lettering.Small.Draw(choice.Name, x, y, Colors.Dim);

                int height;
                var picked = Gui.Chips(new Rectangle(x, y + top, width, Gui.ChipHeight), choice.Labels, choice.Get(), out height);

                if (picked >= 0) Pending.Add(() => choice.Set(picked));
            }

            return top + Gui.ChipsHeight(width, choice.Labels);
        }

        /// <summary>
        /// Something to tell one option apart from every other by, for as long as the menu exists.
        /// </summary>
        private static string IdOf(Option option)
        {
            return "option." + RuntimeHelpers.GetHashCode(option);
        }

        private static string TagOf(Note note)
        {
            switch (note)
            {
                case Note.Solo: return "só solo";
                case Note.Partial: return "parcial";
                case Note.Careful: return "cuidado";
                default: return null;
            }
        }

        private static int TagWidth(string tag)
        {
            return (int) Lettering.Small.Measure(tag) + 12;
        }

        private static void DrawTag(string tag, int x, int y, int lineHeight, Color color)
        {
            var height = Lettering.Small.Height;
            var area = new Rectangle(x, y + (lineHeight - height) / 2, TagWidth(tag), height);

            Gui.Border(area, color);
            Gui.TextCentered(tag, area, color, Lettering.Small);
        }

        #endregion

        #region Other pages

        /// <summary>
        /// One row of the pages for keys and for a plugin's other settings: a heading, a setting or a line of text.
        /// </summary>
        private class Row
        {
            public string Heading;
            public Setting Setting;
            public string Text;
        }

        private readonly List<Row> rows = new List<Row>();
        private readonly Scroller rowScroll = new Scroller();

        /// <summary>
        /// Lists the keys that have no place beside a feature.
        /// </summary>
        private void ListKeys()
        {
            rows.Clear();

            var shown = new HashSet<Setting>(FeatureList.All.Select(feature => feature.KeySetting)
                .Where(setting => setting != null));

            foreach (var plugin in Loader.GetPlugins().OrderBy(PtBr.Name, StringComparer.CurrentCultureIgnoreCase))
            {
                var keys = plugin.Settings.Where(setting => setting.ValueType == typeof(Hotkey) &&
                    !ReferenceEquals(setting, plugin.ToggleKeySetting) && !shown.Contains(setting)).ToList();

                if (keys.Count == 0) continue;

                rows.Add(new Row { Heading = PtBr.Name(plugin) });
                foreach (var key in keys) rows.Add(new Row { Setting = key });
            }

            if (Loader.GetPlugin("Bind") == null) return;

            rows.Add(new Row { Heading = "Atalhos de comandos" });

            var commands = Loader.GetHotkeys().Where(hotkey => !string.IsNullOrEmpty(hotkey.Tag)).ToList();

            foreach (var hotkey in commands)
                rows.Add(new Row { Text = KeyNames.Describe(hotkey.ToBinding()) + ": " + hotkey.Tag });

            rows.Add(new Row { Text = "Para criar, digite no chat: /bind Control,T /time meio-dia" });
            rows.Add(new Row { Text = "Para remover: /unbind Control,T" });
        }

        /// <summary>
        /// Lists a plugin's settings, other than its keys.
        /// </summary>
        private void ListSettings(PluginBase plugin)
        {
            rows.Clear();

            foreach (var setting in plugin.ConfigurableSettings)
                if (setting.ValueType != typeof(Hotkey)) rows.Add(new Row { Setting = setting });
        }

        /// <summary>
        /// The way back from a page, with its name. Returns false once it has been clicked.
        /// </summary>
        private static bool DrawPageTop(Rectangle area, string title)
        {
            var back = new Rectangle(area.X, area.Y, 90, Gui.RowHeight);
            var clicked = Gui.Button(back, Gui.ArrowLeft + " Voltar");

            Gui.TextLeftCentered(title, new Rectangle(back.Right + 12, area.Y, area.Width - back.Width - 12, back.Height),
                Colors.Text, Lettering.Name);

            return !clicked;
        }

        private void DrawPrefixes(Rectangle body)
        {
            if (!DrawPageTop(body, "Prefixo do item na mão"))
            {
                Leave();
                return;
            }

            var top = body.Y + Gui.RowHeight + 12;
            prefixes.Draw(new Rectangle(body.X, top, body.Width, body.Bottom - top), wheelNotches);
        }

        private void DrawRows(Rectangle body)
        {
            var title = page == Page.Keys ? "Teclas e atalhos" : "Mais opções: " + PtBr.Name(opener.Plugin);

            if (!DrawPageTop(body, title))
            {
                Leave();
                return;
            }

            var top = body.Y + Gui.RowHeight + 12;
            var list = new Rectangle(body.X, top, body.Width - BarWidth - 8, body.Bottom - top);
            var height = Gui.RowHeight + 6;
            var visible = Math.Max(1, list.Height / height);

            rowScroll.Wheel(list, rows.Count, visible, wheelNotches);
            rowScroll.Clamp(rows.Count, visible);

            for (var line = 0; line < visible && rowScroll.Offset + line < rows.Count; line++)
            {
                var row = rows[rowScroll.Offset + line];
                var area = new Rectangle(list.X, list.Y + line * height, list.Width, height);

                if (row.Heading != null)
                    Gui.TextLeftCentered(row.Heading, area, Colors.Soft, Lettering.Name);
                else if (row.Text != null)
                    Gui.TextLeftCentered(row.Text, area, Colors.Dim);
                else if (editor.Draw(row.Setting, area) == SettingEditor.Request.OpenPicker)
                {
                    TextBox.Unfocus();

                    picker.Open(row.Setting);
                    pickerReturn = page;
                    page = Page.Picker;
                    return;
                }
            }

            // A row waiting for a key takes over from a feature that was.
            if (editor.Capturing != null) capturing = null;

            rowScroll.DrawBar(new Rectangle(body.Right - BarWidth, list.Y, BarWidth, list.Height), rows.Count, visible);
        }

        #endregion
    }
}
