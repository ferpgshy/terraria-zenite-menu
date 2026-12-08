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
#if !LIGHT
        private const int SidebarWidth = 232;
#endif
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

            // An old version shows only the window to update.
            if (ModUpdate.IsOutdated)
            {
                width = Math.Min(UpdateWidth, width);
                height = Math.Min(UpdateHeight, height);
            }
#if !LIGHT
            // Until the full version is bought, only the window that sells it.
            else if (FullLock.IsLocked)
            {
                width = Math.Min(LockWidth, width);
                height = Math.Min(LockHeight, height);
            }
#endif

            window = new Rectangle((Main.screenWidth - width) / 2, (Main.screenHeight - height) / 2, width, height);

            Gui.BeginFrame();

            DrawFrame(window);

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

            if (ModUpdate.IsOutdated)
            {
                DrawUpdate();

                Gui.EndFrame();
                wheelNotches = 0;
                return;
            }
#if !LIGHT
            if (FullLock.IsLocked)
            {
                DrawLock();

                Gui.EndFrame();
                wheelNotches = 0;
                return;
            }
#endif

#if LIGHT
            pageArea = window;
            DrawLightPage();
#else
            // Below the band of the four pillars.
            var inside = new Rectangle(window.X, window.Y + PillarBand, window.Width, window.Height - PillarBand);
            var sidebar = new Rectangle(inside.X, inside.Y, SidebarWidth, inside.Height);
            var main = new Rectangle(sidebar.Right, inside.Y, inside.Width - SidebarWidth, inside.Height);

            pageArea = main;

            DrawSidebar(sidebar);
            if (IsOpen) DrawMain(main);
#endif
            if (IsOpen) DrawMessage();

            Gui.EndFrame();

            // Spent, so that a frame drawn twice in one tick does not scroll twice.
            wheelNotches = 0;
        }

        /// <summary>
        /// Where the page is, for centring what is said along the bottom.
        /// </summary>
        private Rectangle pageArea;

        #region Frame

#if LIGHT
        /// <summary>
        /// How wide the wooden frame is, outside the menu.
        /// </summary>
        private const int FrameWidth = 5;

        private const int TabHeight = 40;

        /// <summary>
        /// The colour of the words on a tab that is not chosen: light wood.
        /// </summary>
        private static readonly Color TabText = new Color(232, 211, 168);

        /// <summary>
        /// The game's blue panel in a frame of wood, with a seam along the planks and a brass nail in each corner.
        /// </summary>
        private static void DrawFrame(Rectangle area)
        {
            var outer = area;
            outer.Inflate(FrameWidth + 2, FrameWidth + 2);
            Gui.Fill(outer, Colors.FrameEdge);

            var wood = area;
            wood.Inflate(FrameWidth, FrameWidth);
            Gui.Fill(wood, Colors.Frame);

            var seam = area;
            seam.Inflate(FrameWidth / 2 + 1, FrameWidth / 2 + 1);
            Gui.Border(seam, Colors.Tab);

            Gui.Fill(area, Colors.Back);

            foreach (var corner in Corners(wood, 4))
                Gui.Fill(new Rectangle(corner.X - 1, corner.Y - 1, 3, 3), Colors.ButtonRim);
        }

        /// <summary>
        /// The Light has few tabs, so they go along the top like signs, and the whole width is left to the page.
        /// </summary>
        private void DrawLightPage()
        {
            const int gap = 8;

            var x = window.X + Inset;
            var width = window.Width - Inset * 2;

            // The name, and on the right what is always at hand.
            var top = new Rectangle(x, window.Y + 10, width, Lettering.Brand.Height);
            var middle = top.Y + top.Height / 2;

            Lettering.Brand.DrawOutlined("Zênite", top.X, top.Y, Colors.Text);

            var after = top.X + (int) Lettering.Brand.Measure("Zênite") + 10;
            Lettering.Title.DrawOutlined("Light", after, middle - Lettering.Title.Height / 2 + 2, Colors.Soft);
            after += (int) Lettering.Title.Measure("Light") + 16;

            var close = CloseButton(top.Right, middle);
            if (Gui.Button(close, CloseLabel()))
            {
                Close();
                return;
            }

            const string allOff = "Desligar tudo";
            var offButton = new Rectangle(close.X - gap - ((int) Lettering.Body.Measure(allOff) + 24), close.Y, 0, close.Height);
            offButton.Width = close.X - gap - offButton.X;

            if (Gui.Button(offButton, allOff)) TurnAllOff();

            var profile = "Perfil: " + Profiles.Names[Profiles.Current];
            var profileWidth = Math.Min(220, (int) Lettering.Body.Measure(profile) + 24);
            var profileButton = new Rectangle(offButton.X - gap - profileWidth, close.Y, profileWidth, close.Height);

            if (Gui.Button(profileButton, profile)) GoTo(SettingsTab);

            Gui.TextLeftCentered(Gui.Fit(Status(), profileButton.X - 16 - after, Lettering.Small),
                new Rectangle(after, top.Y + 4, profileButton.X - 16 - after, top.Height), Colors.Dim, Lettering.Small);

            // The tabs, with the search at the end of the row, over a plank.
            var row = top.Bottom + 10;
            var searchWidth = Math.Min(260, width / 4);
            search.Draw(new Rectangle(top.Right - searchWidth, row + (TabHeight - Gui.RowHeight - 2) / 2, searchWidth,
                Gui.RowHeight + 2));

            DrawTopTabs(new Rectangle(x, row, width - searchWidth - 16, TabHeight));
            Gui.Fill(new Rectangle(window.X, row + TabHeight, window.Width, 3), Colors.Frame);

            if (!IsOpen) return;

            var bodyTop = row + TabHeight + 3 + 12;
            DrawBody(new Rectangle(x, bodyTop, width, window.Bottom - 16 - bodyTop));
        }

        private void DrawTopTabs(Rectangle area)
        {
            const int gap = 6, side = 16, icon = 20, iconGap = 8, countGap = 8;

            var ids = new List<string> { FavoritesTab };
            var names = new List<string> { "Favoritos" };
            var icons = new List<string> { "star" };
            var counts = new List<int> { Favorites.All.Count };

            foreach (var found in FeatureList.Tabs)
            {
                ids.Add(found.Id);
                names.Add(found.Name);
                icons.Add(found.Icon);
                counts.Add(FeatureList.CountActive(found));
            }

            var widths = new float[ids.Count];
            var total = 0f;

            for (var i = 0; i < ids.Count; i++)
            {
                widths[i] = (float) Math.Ceiling(side * 2 + icon + iconGap + Lettering.Name.Measure(names[i]) +
                                                 (counts[i] > 0 ? countGap + Lettering.Small.Measure(counts[i].ToString()) : 0));
                total += widths[i];
            }

            // On a small screen every tab gives up the same share, and long names are cut.
            var room = area.Width - gap * (ids.Count - 1);
            var shrink = total > room ? room / total : 1f;

            var tabX = (float) area.X;

            for (var i = 0; i < ids.Count; i++)
            {
                var sign = new Rectangle((int) tabX, area.Y, (int) Math.Ceiling(widths[i] * shrink), area.Height);
                tabX += widths[i] * shrink + gap;

                var selected = tab == ids[i] && search.Text.Length == 0;
                var hovered = !selected && Gui.Hover(sign);

                Gui.Fill(sign, selected ? Colors.Button : (hovered ? Colors.Frame : Colors.Tab));

                // A sign hangs open at the bottom, onto the plank under it.
                var rim = selected ? Colors.ButtonRim : Colors.Frame;
                var thick = selected ? 2 : 1;
                Gui.Fill(new Rectangle(sign.X, sign.Y, sign.Width, thick), rim);
                Gui.Fill(new Rectangle(sign.X, sign.Y, thick, sign.Height), rim);
                Gui.Fill(new Rectangle(sign.Right - thick, sign.Y, thick, sign.Height), rim);

                var color = selected || hovered ? Colors.Text : TabText;

                PixelIcons.Draw(icons[i], new Rectangle(sign.X + side, sign.Y, icon, sign.Height), 2, color);

                var countText = counts[i] > 0 ? counts[i].ToString() : "";
                var countWidth = countText.Length > 0 ? countGap + (int) Lettering.Small.Measure(countText) : 0;
                var nameX = sign.X + side + icon + iconGap;
                // Only cut when the tabs had to give up room: otherwise each one was made to fit its whole name.
                var name = shrink < 1f ? Gui.Fit(names[i], sign.Right - side - countWidth - nameX, Lettering.Name) : names[i];

                Lettering.Name.DrawOutlined(name, nameX, sign.Y + (sign.Height - Lettering.Name.Height) / 2f, color);

                if (countText.Length > 0)
                    Lettering.Small.Draw(countText, nameX + Lettering.Name.Measure(name) + countGap,
                        sign.Y + (sign.Height - Lettering.Small.Height) / 2f, Colors.Soft);

                if (Gui.Click(sign)) GoTo(ids[i]);
            }
        }
#else
        /// <summary>
        /// How wide the gold frame is, outside the menu.
        /// </summary>
        private const int FrameWidth = 3;

        /// <summary>
        /// How tall the band of the four pillars is, along the top.
        /// </summary>
        private const int PillarBand = 4;

        /// <summary>
        /// The night sky in a gilded frame, with a star in each corner and the colours of the four celestial pillars
        /// along the top.
        /// </summary>
        private static void DrawFrame(Rectangle area)
        {
            var outer = area;
            outer.Inflate(FrameWidth + 2, FrameWidth + 2);
            Gui.Fill(outer, Colors.FrameEdge);

            var gold = area;
            gold.Inflate(FrameWidth, FrameWidth);
            Gui.Fill(gold, Colors.Frame);

            // The light catching the inner edge of the gold.
            var shine = area;
            shine.Inflate(1, 1);
            Gui.Border(shine, Colors.Soft);

            Gui.Fill(area, Colors.Back);

            var part = area.Width / (float) Theme.Pillars.Length;

            for (var i = 0; i < Theme.Pillars.Length; i++)
            {
                var left = area.X + (int) Math.Round(part * i);
                var right = area.X + (int) Math.Round(part * (i + 1));
                Gui.Fill(new Rectangle(left, area.Y, right - left, PillarBand), Theme.Pillars[i]);
            }

            foreach (var corner in Corners(gold, 1))
                DrawSparkle(corner, Colors.Soft, Colors.Frame);
        }

        /// <summary>
        /// A small four-pointed star, like the ones the game draws around fallen stars and the celestial items.
        /// </summary>
        private static void DrawSparkle(Point at, Color shine, Color middle)
        {
            Gui.Fill(new Rectangle(at.X - 7, at.Y - 1, 15, 3), shine);
            Gui.Fill(new Rectangle(at.X - 1, at.Y - 7, 3, 15), shine);
            Gui.Fill(new Rectangle(at.X - 3, at.Y - 3, 7, 7), shine);
            Gui.Fill(new Rectangle(at.X - 1, at.Y - 1, 3, 3), middle);
        }

        private void DrawSidebar(Rectangle area)
        {
            const int inset = 14;
            const int footGap = 7;

            Gui.Fill(area, Colors.Card);
            Gui.Fill(new Rectangle(area.Right - 2, area.Y, 2, area.Height), Colors.Line);

            var x = area.X + inset;
            var width = area.Width - inset * 2 - 2;

            Lettering.Brand.DrawOutlined("ZÊNITE", x + 4, area.Y + 10, Colors.Soft);

            var y = area.Y + 10 + Lettering.Brand.Height;
            Lettering.Small.Draw("Poder absoluto", x + 6, y, Colors.Text);
            y += Lettering.Small.Height;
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
            const int gap = 4;

            var count = FeatureList.Tabs.Count + 1;
            var height = Math.Min(44, (area.Height - gap * (count - 1)) / count);
            var row = new Rectangle(area.X, area.Y, area.Width, height);

            DrawTab(row, FavoritesTab, "Favoritos", "star", Favorites.All.Count, Colors.Soft);

            var index = 0;

            foreach (var found in FeatureList.Tabs)
            {
                row.Y += height + gap;
                DrawTab(row, found.Id, found.Name, found.Icon, FeatureList.CountActive(found),
                    Theme.Pillars[index++ % Theme.Pillars.Length]);
            }
        }

        /// <summary>
        /// A tab: its picture in a slot like the inventory's, each in the colour of one of the pillars, and gold when
        /// it is the one open.
        /// </summary>
        private void DrawTab(Rectangle row, string id, string name, string icon, int count, Color shade)
        {
            var selected = tab == id && search.Text.Length == 0;
            var hovered = !selected && Gui.Hover(row);

            if (selected) Gui.Fill(row, Colors.Raised);
            else if (hovered) Gui.Fill(row, Colors.Control);

            var size = Math.Max(16, Math.Min(36, row.Height - 6));
            var slot = new Rectangle(row.X + 4, row.Y + (row.Height - size) / 2, size, size);

            Gui.Fill(slot, Colors.Tab);
            Gui.Border(slot, selected ? Colors.Soft : Colors.Line, selected ? 2 : 1);
            PixelIcons.Draw(icon, slot, 2, selected ? Colors.Soft : shade);

            var color = selected ? Colors.Soft : (hovered ? Colors.Text : Colors.Dim);
            var nameX = slot.Right + 10;
            var countWidth = count > 0 ? (int) Lettering.Small.Measure(count.ToString()) + 16 : 0;

            Lettering.Name.DrawOutlined(Gui.Fit(name, row.Right - countWidth - nameX, Lettering.Name), nameX,
                row.Y + (row.Height - Lettering.Name.Height) / 2f, color);

            if (count > 0)
                Gui.TextRight(count.ToString(), row.Right - 10, row.Y + (row.Height - Lettering.Small.Height) / 2f,
                    Colors.Soft, Lettering.Small);

            if (Gui.Click(row)) GoTo(id);
        }

        #region Buying the full version

        private const int LockWidth = 960;
        private const int LockHeight = 600;

        private readonly TextBox keyBox = new TextBox { Placeholder = "Cole aqui a chave que você recebeu" };

        /// <summary>
        /// What the window says after a try or a click, and whether it went wrong.
        /// </summary>
        private string lockNote;
        private bool lockNoteBad;

        /// <summary>
        /// Whether the key box has had the typing since the window opened.
        /// </summary>
        private bool lockFocused;

        /// <summary>
        /// The full version's shop window: the price, the PIX code, how to get the key from the author, and the box for
        /// it. For whoever would rather not pay, the way to the free light version.
        /// </summary>
        private void DrawLock()
        {
            const int side = 34, gap = 10;

            var x = window.X + side;
            var width = window.Width - side * 2;
            var y = window.Y + PillarBand + 20;

            Lettering.Brand.DrawOutlined("ZÊNITE", x, y, Colors.Soft);
            var after = x + (int) Lettering.Brand.Measure("ZÊNITE") + 12;
            Lettering.Title.DrawOutlined("Full", after, y + (Lettering.Brand.Height - Lettering.Title.Height) / 2f + 2, Colors.Text);

            var close = CloseButton(window.Right - 22, y + Lettering.Brand.Height / 2);
            if (Gui.Button(close, CloseLabel()))
            {
                Close();
                return;
            }

            y += Lettering.Brand.Height + 2;
            Lettering.Name.DrawOutlined("Desbloqueie o poder absoluto", x, y, Colors.Text);
            var price = FullLock.Price + "  ·  " + FullLock.PriceInReais;
            Lettering.Title.DrawOutlined(price, x + width - Lettering.Title.Measure(price), y - 8, Colors.Soft);
            y += Lettering.Name.Height + 16;

            // The PIX code on the left, the steps on the right.
            var codeSize = Math.Min(290, window.Bottom - 26 - y);
            var code = new Rectangle(x, y, codeSize, codeSize);
            FullPix.Draw(code);

            var stepsX = code.Right + 26;
            var stepsWidth = x + width - stepsX;
            var sy = y;

            Lettering.Name.DrawOutlined("1. Pague pelo PIX", stepsX, sy, Colors.Soft);
            sy += Lettering.Name.Height;
            sy = DrawParagraph("Leia o QR ao lado com o app do seu banco. O valor é " + FullLock.PriceInReais + ".", stepsX, sy,
                stepsWidth, Colors.Dim);
            sy += 12;

            Lettering.Name.DrawOutlined("2. Chame no Discord", stepsX, sy, Colors.Soft);
            sy += Lettering.Name.Height;
            sy = DrawParagraph("Mande o comprovante e o código desta máquina:", stepsX, sy, stepsWidth, Colors.Dim);
            sy += 4;

            var machine = FullLock.MachineCode;
            Lettering.Title.DrawOutlined(machine, stepsX, sy, Colors.Text);
            var copyX = stepsX + (int) Lettering.Title.Measure(machine) + 14;
            var copyCode = new Rectangle(copyX, sy + (Lettering.Title.Height - ButtonHeight) / 2, 130, ButtonHeight);
            if (Gui.Button(copyCode, "Copiar código"))
            {
                lockNoteBad = !FullLock.Copy(machine);
                lockNote = lockNoteBad ? "Não deu para copiar. Escreva o código à mão." : "Código da máquina copiado.";
            }

            sy += Lettering.Title.Height + 8;

            if (Gui.Button(new Rectangle(stepsX, sy, 220, ButtonHeight + 4), "Falar no Discord"))
            {
                lockNoteBad = !FullLock.Open(FullLock.Discord);
                lockNote = lockNoteBad ? "Não deu para abrir o navegador. Use Copiar link." : "O Discord abriu no navegador.";
            }

            if (Gui.Button(new Rectangle(stepsX + 228, sy, 150, ButtonHeight + 4), "Copiar link"))
            {
                lockNoteBad = !FullLock.Copy(FullLock.Discord);
                lockNote = lockNoteBad ? "Não deu para copiar." : "Link do Discord copiado.";
            }

            sy += ButtonHeight + 18;

            Lettering.Name.DrawOutlined("3. Cole a chave e ative", stepsX, sy, Colors.Soft);
            sy += Lettering.Name.Height + 4;

            if (keyBox.Committed == null)
                keyBox.Committed = typed =>
                {
                    // Only Enter tries it: the box also commits when it loses the typing to a click.
                    if (Main.inputTextEnter) TryKey();
                };

            if (!lockFocused)
            {
                lockFocused = true;
                keyBox.Focus();
            }

            const int goWidth = 130;
            var box = new Rectangle(stepsX, sy, stepsWidth - goWidth - gap, ButtonHeight + 6);
            keyBox.Draw(box);

            if (Gui.Button(new Rectangle(box.Right + gap, sy, goWidth, box.Height), "Ativar")) TryKey();
            sy += box.Height + 8;

            if (lockNote != null)
                Lettering.Name.Draw(Gui.Fit(lockNote, stepsWidth, Lettering.Name), stepsX, sy, lockNoteBad ? Gui.TextWarn : Colors.Soft);

            sy += Lettering.Name.Height + 6;
            DrawParagraph("A chave vale só para este computador, para sempre, inclusive depois de atualizar o mod.", stepsX, sy,
                stepsWidth, Colors.Dim);

            // For whoever would rather not pay.
            var bottom = window.Bottom - 22 - ButtonHeight;
            var light = new Rectangle(x + width - 230, bottom, 230, ButtonHeight);
            Lettering.Body.Draw("Não quer pagar agora? O Zênite Light é grátis.", Math.Max(code.Right + 26, light.X - 380),
                bottom + (ButtonHeight - Lettering.Body.Height) / 2f, Colors.Dim);
            if (Gui.Button(light, "Baixar o Light"))
            {
                lockNoteBad = !FullLock.Open(FullLock.LightDownload);
                lockNote = lockNoteBad ? "Não deu para abrir o navegador." : "O download do Light abriu no navegador.";
            }
        }

        private void TryKey()
        {
            if (keyBox.Text.Trim().Length == 0)
            {
                lockNote = "Cole a chave primeiro.";
                lockNoteBad = true;
                keyBox.Focus();
                return;
            }

            if (FullLock.TryActivate(keyBox.Text))
            {
                keyBox.Text = "";
                TextBox.Unfocus();
                lockNote = null;
                lockFocused = false;
                Say("Zênite Full ativado neste computador. Bom jogo!");
                return;
            }

            lockNote = "Essa chave não é deste computador. Confira se mandou o código certo.";
            lockNoteBad = true;
            keyBox.Focus();
        }

        #endregion

        private void DrawMain(Rectangle area)
        {

            var top = new Rectangle(area.X + Inset, area.Y + 12, area.Width - Inset * 2, Lettering.Title.Height);

            var title = search.Text.Trim().Length > 0
                ? "Resultados"
                : (tab == FavoritesTab ? "Favoritos" : FeatureList.Tabs.First(found => found.Id == tab).Name);

            var closeButton = CloseButton(top.Right, top.Y + top.Height / 2);

            Lettering.Title.DrawOutlined(title, top.X, top.Y, Colors.Text);

            var statusX = top.X + (int) Lettering.Title.Measure(title) + 14;
            Gui.TextLeftCentered(Status(), new Rectangle(statusX, top.Y + 3, closeButton.X - statusX, top.Height), Colors.Dim);

            if (Gui.Button(closeButton, CloseLabel()))
            {
                Close();
                return;
            }

            var bodyTop = top.Bottom + 10;
            DrawBody(new Rectangle(top.X, bodyTop, top.Width, area.Bottom - 16 - bodyTop));
        }
#endif

        #region A newer version

        private static int DrawParagraph(string text, int x, int y, int width, Color color)
        {
            foreach (var line in Gui.Wrap(text, width, Lettering.Body))
            {
                Lettering.Body.Draw(line, x, y, color);
                y += Lettering.Body.Height;
            }

            return y;
        }

        private const int UpdateWidth = 760, UpdateHeight = 360;

        private string updateNote;

        /// <summary>
        /// The only window an old version shows: what is new, and the button that updates it all by itself.
        /// </summary>
        private void DrawUpdate()
        {
            const int side = 34;

            var x = window.X + side;
            var width = window.Width - side * 2;
#if LIGHT
            var y = window.Y + 26;
#else
            var y = window.Y + PillarBand + 20;
#endif

            Lettering.Brand.DrawOutlined("ZÊNITE", x, y, Colors.Soft);
            var after = x + (int) Lettering.Brand.Measure("ZÊNITE") + 12;
            Lettering.Title.DrawOutlined(ModUpdate.Edition, after, y + (Lettering.Brand.Height - Lettering.Title.Height) / 2f + 2,
                Colors.Text);

            var close = CloseButton(window.Right - 22, y + Lettering.Brand.Height / 2);
            if (Gui.Button(close, CloseLabel()))
            {
                Close();
                return;
            }

            y += Lettering.Brand.Height + 6;
            Lettering.Name.DrawOutlined("Saiu a versão " + ModUpdate.Newest + "!", x, y, Colors.Text);
            y += Lettering.Name.Height + 4;
            y = DrawParagraph("Você está com a " + ModUpdate.Version + ". Todo mundo precisa estar na mesma versão, então " +
                              "as funções do Zênite ficam desligadas até atualizar. O seu jogo e os seus ajustes não se perdem.",
                x, y, width, Colors.Dim);
            y += 18;

            var button = new Rectangle(x, y, 260, ButtonHeight + 10);

            if (ModUpdate.Downloading)
            {
                Gui.Button(button, "Baixando… " + ModUpdate.Percent + "%", false);
                updateNote = null;
            }
            else if (ModUpdate.Installing)
            {
                Gui.Button(button, "Instalando…", false);
                updateNote = "Salvando e fechando o jogo. Clique em Sim no Windows; o jogo abre de novo sozinho.";
            }
            else if (Gui.Button(button, ModUpdate.Problem == null ? "Atualizar agora" : "Tentar de novo"))
            {
                ModUpdate.Start();
            }

            if (Gui.Button(new Rectangle(button.Right + 12, y, 220, ButtonHeight + 10), "Baixar pelo site"))
                updateNote = ModUpdate.OpenPage()
                    ? "A página da versão nova abriu no navegador."
                    : "Não deu para abrir o navegador. Vá em github.com/ferpgshy/terraria-zenite-menu.";

            y += button.Height + 14;

            var note = ModUpdate.Problem != null ? "Não deu para atualizar: " + ModUpdate.Problem + "." : updateNote;
            if (note != null) y = DrawParagraph(note, x, y, width, ModUpdate.Problem != null ? Gui.TextWarn : Colors.Soft);

            DrawParagraph("Atualizar agora baixa o Zênite " + ModUpdate.Edition + " novo, salva e fecha o jogo, instala e abre o " +
                          "jogo de novo.", x, window.Bottom - 26 - Lettering.Body.Height * 2, width, Colors.Dim);
        }

        #endregion

        /// <summary>
        /// The four corners of a box, moved in by a few pixels.
        /// </summary>
        private static Point[] Corners(Rectangle area, int inset)
        {
            return new[]
            {
                new Point(area.X + inset, area.Y + inset), new Point(area.Right - 1 - inset, area.Y + inset),
                new Point(area.X + inset, area.Bottom - 1 - inset), new Point(area.Right - 1 - inset, area.Bottom - 1 - inset)
            };
        }

        private string CloseLabel()
        {
            var close = KeyNames.Describe(ToggleKey == null ? "None" : ToggleKey.ToBinding());
            return (close == KeyNames.Unbound ? "Esc" : close) + " fecha";
        }

        /// <summary>
        /// Where the button that closes the menu goes, with its right side and its middle where they are given.
        /// </summary>
        private Rectangle CloseButton(int right, int middle)
        {
            var width = (int) Lettering.Body.Measure(CloseLabel()) + 24;
            return new Rectangle(right - width, middle - 15, width, 30);
        }

        private static string Status()
        {
            var active = FeatureList.Active().Count;

            return (Main.netMode == 0 ? "Singleplayer, " : "Multiplayer, ") + (active == 1 ? "1 ligado" : active + " ligados");
        }

        private void DrawBody(Rectangle body)
        {
            switch (page)
            {
                case Page.Picker:
                    body = DrawTrashShare(body);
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
                    else DrawSections(Shown(), body);
                    break;
            }
        }

        #region Sharing the automatic trash's list

        /// <summary>
        /// Above the automatic trash's list: sending it to the others in the game, or what one of them shared. Hands
        /// back what is left of the page for the list.
        /// </summary>
        private Rectangle DrawTrashShare(Rectangle body)
        {
            var trash = Loader.GetPlugin("AutoTrash");
            var setting = trash == null ? null : trash.GetSetting("Items");
            if (setting == null || !ReferenceEquals(picker.Setting, setting)) return body;

            var offer = Shared.Storage.SetupShare.PendingOf(Shared.Storage.SetupShare.Trash);
            if (offer == null && Main.netMode != 1) return body;

            const int height = 40, gap = 8;
            var row = new Rectangle(body.X, body.Y, body.Width, height);

            if (offer != null)
            {
                Gui.Fill(row, Colors.Raised);
                Gui.Border(row, Colors.Soft);

                var ignore = new Rectangle(row.Right - 6 - 110, row.Y + 5, 110, height - 10);
                var add = new Rectangle(ignore.X - 6 - 110, row.Y + 5, 110, height - 10);
                var use = new Rectangle(add.X - 6 - 110, row.Y + 5, 110, height - 10);

                var text = offer.From + " compartilhou a lista do lixo (" +
                           Shared.Storage.SetupShare.Amount(Shared.Storage.SetupShare.Trash, offer.Count) + ").";
                Gui.TextLeftCentered(Gui.Fit(text, use.X - row.X - 24), new Rectangle(row.X + 12, row.Y, use.X - row.X - 24,
                    height), Colors.Soft);

                if (Gui.Button(use, "Usar")) TakeTrashList(setting, false);
                else if (Gui.Button(add, "Juntar")) TakeTrashList(setting, true);
                else if (Gui.Button(ignore, "Ignorar")) Shared.Storage.SetupShare.Ignore(Shared.Storage.SetupShare.Trash);

                if (Gui.Hover(use)) Gui.Tooltip("Troca a sua lista pela que foi enviada.");
                if (Gui.Hover(add)) Gui.Tooltip("Soma os itens enviados aos da sua lista.");
            }
            else
            {
                const string label = "Enviar a lista para a partida";
                var width = (int) Lettering.Body.Measure(label) + 30;
                var send = new Rectangle(row.X, row.Y + 3, width, height - 6);

                if (Gui.Button(send, label, Shared.Storage.SetupShare.CanSend))
                    Shared.Storage.SetupShare.SendTrash(TrashIds(setting));

                Gui.TextLeftCentered("Quem tem o Zênite recebe a sua lista e escolhe se usa.",
                    new Rectangle(send.Right + 14, row.Y, row.Right - send.Right - 14, height), Colors.Dim, Lettering.Small);
            }

            return new Rectangle(body.X, body.Y + height + gap, body.Width, body.Height - height - gap);
        }

        private static int[] TrashIds(Setting setting)
        {
            var items = IdDomain.For(typeof(Terraria.ID.ItemID));
            var ids = new List<int>();

            foreach (var value in SettingEditor.Split(setting.Serialize()))
            {
                int id;
                if (!int.TryParse(value.Trim(), out id))
                {
                    var entry = items.Find(value.Trim());
                    if (entry == null) continue;
                    id = entry.Id;
                }

                if (id > 0 && !ids.Contains(id)) ids.Add(id);
            }

            return ids.ToArray();
        }

        private void TakeTrashList(Setting setting, bool keepMine)
        {
            var shared = Shared.Storage.SetupShare.TakeTrash();
            var ids = keepMine ? new List<int>(TrashIds(setting)) : new List<int>();

            foreach (var id in shared)
                if (!ids.Contains(id)) ids.Add(id);

            setting.SetFrom(string.Join(", ", ids.Select(id => id.ToString()).ToArray()));
            picker.Reload();
            Say(keepMine ? "Itens somados à sua lista" : "Agora a sua lista é a que foi enviada");
        }

        #endregion

        /// <summary>
        /// Says what was just done, along the bottom of the menu.
        /// </summary>
        private void DrawMessage()
        {
            if (messageTicks <= 0 || string.IsNullOrEmpty(message)) return;

            const int side = 20, edge = 9;

            var lines = Gui.Wrap(message, pageArea.Width - 100, Lettering.Name);
            var width = (int) lines.Max(line => Lettering.Name.Measure(line)) + side * 2;
            var height = lines.Count * Lettering.Name.Height + edge * 2;

            var box = new Rectangle(pageArea.X + (pageArea.Width - width) / 2, window.Bottom - 20 - height, width, height);

            Gui.Fill(box, Colors.Accent);
            Gui.Border(box, Colors.Frame, 2);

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
                Lettering.Name.DrawOutlined(section.Name, x, y, Colors.Soft);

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

            var notice = item as Notice;
            if (notice != null) return PlaceNotice(notice, x, y, width, draw);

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

            Gui.Fill(area, waiting ? Colors.Accent : Colors.Tab);
            Gui.Border(area, waiting || hovered ? Colors.Soft : (conflicted ? Gui.TextWarn : Colors.ButtonRim));
            Gui.TextCentered(label, area, waiting ? Colors.OnAccent : (hovered ? Colors.Text : Colors.Soft), Lettering.Small);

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

            // Only the ones that make sense right now.
            var shown = group.Buttons.Where(button => button.IsShown).ToList();
            if (shown.Count == 0) return 0;

            // A button on its own takes the whole row.
            var columns = Math.Min(2, shown.Count);
            var buttonWidth = (width - gap * (columns - 1)) / columns;
            var rows = (shown.Count + columns - 1) / columns;

            if (draw)
            {
                for (var i = 0; i < shown.Count; i++)
                {
                    DrawAction(shown[i], new Rectangle(x + i % columns * (buttonWidth + gap),
                        y + 4 + i / columns * (ButtonHeight + gap), buttonWidth, ButtonHeight));

                    if (!IsOpen || page != Page.None) break;
                }
            }

            return rows * (ButtonHeight + gap) + 2;
        }

        private static int PlaceNotice(Notice notice, int x, int y, int width, bool draw)
        {
            const int dot = 10;
            var lines = notice.Lines() ?? new List<NoticeLine>();
            var top = y + 6;

            foreach (var line in lines)
            {
                var indent = line.Dot.HasValue ? dot + 8 : 0;
                var wrapped = Gui.Wrap(line.Text, width - indent, Lettering.Small);

                if (draw)
                {
                    if (line.Dot.HasValue)
                    {
                        var box = new Rectangle(x + 1, top + (Lettering.Small.Height - dot) / 2, dot, dot);
                        Gui.Fill(box, line.Dot.Value);
                        Gui.Border(box, Color.Black * 0.6f, 1);
                    }

                    for (var i = 0; i < wrapped.Count; i++)
                        Lettering.Small.Draw(wrapped[i], x + indent, top + i * Lettering.Small.Height,
                            line.Dim ? Colors.Dim : Colors.Text);
                }

                top += Math.Max(1, wrapped.Count) * Lettering.Small.Height + 2;
            }

            return top - y + 4;
        }

        private void DrawAction(ActionOption option, Rectangle area)
        {
            var blocked = option.Blocked;

            if (Gui.Hover(area)) Gui.Tooltip(blocked ?? option.Tip);

            var label = option.Label == null ? option.Name : option.Label();
            if (Gui.Button(area, armed == option ? "Certeza? Clique de novo" : label, blocked == null)) Use(option);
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
