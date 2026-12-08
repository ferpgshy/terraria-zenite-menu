using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using TranscendPlugins.Shared.UI.Game;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// The menu in the look of the Zênite's game screens, the same in both editions: the categories down the side
    /// under the ZÊNITE lettering, and the page in cards beside them. Used in a world while those screens are on.
    /// </summary>
    public partial class Panel
    {
        private const int ZeniteWidth = 1320;
        private const int ZeniteHeight = 860;
        private const int ZeniteSidebar = 300;

        private static void DrawZeniteFrame(Rectangle area)
        {
            Paint.Rect(new Rectangle(0, 0, Main.screenWidth, Main.screenHeight), new Color(10, 6, 22) * 0.45f);
            Paint.Shine(area, new Color(110, 70, 200) * 0.35f, 22);
            Paint.Box(area, Paint.Back * 0.97f, Paint.Edge, 18);
            Paint.Fade(new Rectangle(area.X + 20, area.Y + 1, area.Width - 40, 2), Paint.Gold, Paint.Purple, true);
        }

        private void DrawZenitePage()
        {
            var sidebar = new Rectangle(window.X + 16, window.Y + 16, ZeniteSidebar, window.Height - 32);
            var main = new Rectangle(sidebar.Right + 8, window.Y, window.Right - (sidebar.Right + 8), window.Height);
            pageArea = main;

            DrawZeniteSidebar(sidebar);
            if (IsOpen) DrawZeniteMain(main);
        }

        private void DrawZeniteSidebar(Rectangle area)
        {
            Paint.Box(area, new Color(18, 12, 34), new Color(50, 38, 88), 14);
            var x = area.X + 16;
            var width = area.Width - 32;
            var y = area.Y + 18;

            // The lettering at a whole scale, as every picture of the Zênite is.
            var art = PixelArt.Get("Zenite", 2, true);
            if (art != null && art.Width > width) art = PixelArt.Get("Zenite", 1, true);
            if (art != null)
            {
                Main.spriteBatch.Draw(art, new Vector2(x, y), Color.White);
                y += art.Height + 8;
            }
            else
            {
                Paint.Title("ZÊNITE", x, y + 20, 0.8f);
                y += 48;
            }

            var edition = Edition.Name;
            var chip = new Rectangle(x, y, Paint.ChipWidth(edition, 0.7f, 12), 28);
            Paint.Box(chip, Edition.Legit ? new Color(34, 82, 52) : new Color(70, 46, 120), Edition.Legit ? new Color(120, 220, 140) : Paint.Gold, 14);
            Paint.TextCentered(edition, chip.Center.X, chip.Center.Y, Color.White, 0.7f);
            Paint.Text(Paint.Fit("Terraria " + Main.versionNumber.TrimStart('v'), width - chip.Width - 12, 0.7f), chip.Right + 12, chip.Center.Y, Paint.Dim, 0.7f);
            y += 40;

            // The Full switches to the Legit's rules and back here. The Legit edition goes to the Full only through the
            // launcher.
            if (Edition.CanSwitch)
            {
                var mode = new Rectangle(x, y, width, 34);
                var label = Edition.Legit ? "Voltar ao Absoluto" : "Modo Essencial";
                if (Paint.Button(mode, label, Edition.Legit, 0.74f)) SwitchEdition();
                if (Paint.Over(mode))
                    Gui.Tooltip(Edition.Legit
                        ? "Volta todas as funções do Absoluto, como estavam."
                        : "Só as funções do Essencial, com os limites do Absoluto. As outras ficam guardadas e voltam como estavam.");
                y += 44;
            }

            search.Draw(new Rectangle(x, y, width, 38));
            y += 50;

            var footTop = area.Bottom - 16 - 46 - 8 - 46;
            var ids = new System.Collections.Generic.List<string> { FavoritesTab };
            var names = new System.Collections.Generic.List<string> { "Favoritos" };
            var icons = new System.Collections.Generic.List<string> { "star" };
            var counts = new System.Collections.Generic.List<int> { Favorites.All.Count };
            foreach (var found in FeatureList.Tabs)
            {
                ids.Add(found.Id);
                names.Add(found.Name);
                icons.Add(found.Icon);
                counts.Add(FeatureList.CountActive(found));
            }

            var room = footTop - 12 - y;
            var step = Math.Max(30, Math.Min(46, room / Math.Max(1, ids.Count)));
            for (var i = 0; i < ids.Count; i++)
            {
                var row = new Rectangle(area.X + 10, y + i * step, area.Width - 20, step - 4);
                var selected = tab == ids[i] && search.Text.Length == 0;
                var hot = !selected && Paint.Over(row);
                if (selected)
                {
                    Paint.Box(row, new Color(70, 46, 120), Paint.Gold, 12);
                    Paint.Rect(new Rectangle(row.X + 3, row.Y + 8, 4, row.Height - 16), Paint.Gold);
                }
                else if (hot) Paint.Box(row, Paint.Raised, Paint.Edge, 12);

                var icon = new Rectangle(row.X + 18, row.Y + (row.Height - 24) / 2, 24, 24);
                PixelIcons.Draw(icons[i], icon, 2, selected ? Paint.Gold : Theme.Pillars[i % Theme.Pillars.Length]);
                Paint.Text(Paint.Fit(names[i], row.Width - 110, 0.88f), row.X + 54, row.Center.Y, selected || hot ? Color.White : Paint.Soft, 0.88f);
                if (counts[i] > 0) Paint.TextRight(counts[i].ToString(), row.Right - 14, row.Center.Y, selected ? Paint.Gold : Paint.Dim, 0.72f);
                if (Gui.Click(row)) GoTo(ids[i]);
            }

            Paint.Rect(new Rectangle(x, footTop - 10, width, 2), Paint.Line);
            if (Paint.Button(new Rectangle(x, footTop, width, 46), "Perfil: " + Profiles.Names[Profiles.Current], false, 0.82f))
                GoTo(SettingsTab);

            var off = new Rectangle(x, footTop + 54, width, 46);
            var hotOff = Paint.Over(off);
            Paint.FadeBox(off, hotOff ? new Color(230, 90, 110) : new Color(200, 70, 90), new Color(140, 30, 60), false, 12);
            Paint.Box(off, Color.Transparent, new Color(255, 150, 160), 12);
            Paint.TextCentered("Desligar tudo", off.Center.X, off.Center.Y, Color.White, 0.88f);
            if (Gui.Click(off)) TurnAllOff();
        }

        private void DrawZeniteMain(Rectangle area)
        {
            var left = area.X + 16;
            var right = area.Right - 22;
            var middle = area.Y + 46;

            var title = search.Text.Trim().Length > 0
                ? "Resultados"
                : (tab == FavoritesTab ? "Favoritos" : FeatureList.Tabs.First(found => found.Id == tab).Name);
            Paint.Title(title, left, middle, 0.62f);
            var after = left + (int) Paint.MeasureTitle(title, 0.62f).X + 18;

            var label = CloseLabel();
            var closeWidth = (int) Paint.Measure(label, 0.78f).X + 36;
            var close = new Rectangle(right - closeWidth, middle - 20, closeWidth, 40);
            Paint.Box(close, Gui.Hover(close) ? Paint.Raised : Paint.Back2, Gui.Hover(close) ? Paint.Gold : new Color(80, 62, 136), 20);
            Paint.TextCentered(label, close.Center.X, close.Center.Y, Paint.Soft, 0.78f);
            Paint.Text(Paint.Fit(Status(), close.X - 16 - after, 0.75f), after, middle + 2, Paint.Dim, 0.75f);
            if (Gui.Click(close))
            {
                Close();
                return;
            }

            Paint.Rect(new Rectangle(left, area.Y + 84, right - left, 2), Paint.Line);
            var bodyTop = area.Y + 100;
            DrawBody(new Rectangle(left, bodyTop, right - left, area.Bottom - 20 - bodyTop));
        }

#if !LIGHT
        /// <summary>
        /// The Full's shop window in the look of the Zênite's screens: the price, how to buy in three steps, the
        /// machine's code and the key on the left, the PIX code on the right.
        /// </summary>
        private void DrawZeniteLock()
        {
            Paint.Title("Zênite Absoluto", window.X + 28, window.Y + 42, 0.62f);
            Paint.Text("todas as funções, para sempre neste PC", window.X + 46 + (int) Paint.MeasureTitle("Zênite Absoluto", 0.62f).X, window.Y + 44,
                Paint.Dim, 0.74f);
            var label = CloseLabel();
            var closeWidth = (int) Paint.Measure(label, 0.78f).X + 36;
            if (Paint.Button(new Rectangle(window.Right - 22 - closeWidth, window.Y + 22, closeWidth, 40), label, false, 0.78f))
            {
                Close();
                return;
            }

            Paint.Rect(new Rectangle(window.X + 16, window.Y + 80, window.Width - 32, 2), Paint.Line);

            var codeWidth = Math.Min(480, window.Width / 2 - 60);
            var x = window.X + 28;
            var width = window.Width - 28 * 3 - codeWidth;
            var y = window.Y + 100;

            var price = new Rectangle(x, y, width, 200);
            Paint.Box(price, new Color(40, 30, 70), Paint.Gold, 16);
            Paint.Title(FullLock.PriceInReais, price.X + 26, price.Y + 50, 0.95f);
            Paint.Text("ou " + FullLock.Price + "  ·  pagamento único", price.X + 28, price.Y + 96, Paint.Soft, 0.8f);
            var bullets = new[] { "Todas as funções do Absoluto, com as que vierem", "Atualizações sempre incluídas", "Vale neste computador para sempre" };
            for (var i = 0; i < bullets.Length; i++)
            {
                Main.spriteBatch.Draw(Paint.Dot, new Rectangle(price.X + 28, price.Y + 128 + i * 24, 8, 8), Paint.Gold);
                Paint.Text(bullets[i], price.X + 46, price.Y + 132 + i * 24, Color.White, 0.74f);
            }

            y = price.Bottom + 22;
            Paint.Title("COMO COMPRAR", x, y + 10, 0.42f);
            y += 30;
            var steps = new[]
            {
                "Pague o PIX pelo QR ao lado (" + FullLock.PriceInReais + ").", "Chame no Discord e mande o comprovante e o código da máquina.",
                "Cole a chave que você receber e clique em Ativar."
            };
            for (var i = 0; i < steps.Length; i++)
            {
                var dot = new Rectangle(x, y + i * 46, 36, 36);
                Paint.Box(dot, new Color(70, 46, 120), Paint.Gold, 18);
                Paint.TextCentered((i + 1).ToString(), dot.Center.X, dot.Center.Y, Color.White, 0.85f);
                Paint.Text(Paint.Fit(steps[i], width - 50, 0.78f), dot.Right + 12, dot.Center.Y, Color.White, 0.78f);
            }

            y += 3 * 46 + 10;
            Paint.Text("Código da máquina", x, y + 8, Paint.Dim, 0.72f);
            y += 22;
            var machine = new Rectangle(x, y, width - 140, 42);
            Paint.Box(machine, Paint.Field, new Color(80, 62, 136), 12);
            Paint.Text(FullLock.MachineCode, machine.X + 16, machine.Center.Y, Color.White, 0.85f);
            if (Paint.Button(new Rectangle(machine.Right + 10, y, 130, 42), "Copiar", false, 0.8f))
            {
                lockNoteBad = !FullLock.Copy(FullLock.MachineCode);
                lockNote = lockNoteBad ? "Não deu para copiar. Escreva o código à mão." : "Código da máquina copiado.";
            }

            y += 56;
            if (keyBox.Committed == null)
                keyBox.Committed = typed =>
                {
                    if (Main.inputTextEnter) TryKey();
                };

            if (!lockFocused)
            {
                lockFocused = true;
                keyBox.Focus();
            }

            keyBox.Draw(new Rectangle(x, y, width - 140, 44));
            if (Paint.Button(new Rectangle(x + width - 130, y, 130, 44), "Ativar", true, 0.9f)) TryKey();
            y += 56;

            if (lockNote != null) Paint.Text(Paint.Fit(lockNote, width, 0.78f), x, y + 8, lockNoteBad ? Gui.TextWarn : Paint.Good, 0.78f);

            var bottom = window.Bottom - 22 - 44;
            Paint.Text("Prefere não pagar? O Zênite Essencial é grátis.", x, bottom + 22, Paint.Good, 0.74f);
            if (Paint.Button(new Rectangle(x + width - 200, bottom, 200, 44), "Baixar o Essencial", false, 0.8f))
            {
                lockNoteBad = !FullLock.Open(FullLock.LightDownload);
                lockNote = lockNoteBad ? "Não deu para abrir o navegador." : "O download do Essencial abriu no navegador.";
            }

            var right = new Rectangle(x + width + 28, window.Y + 100, codeWidth, window.Bottom - 22 - (window.Y + 100));
            Paint.Box(right, new Color(18, 12, 34), new Color(50, 38, 88), 16);
            var size = Math.Min(right.Width - 80, right.Height - 170);
            var qr = new Rectangle(right.Center.X - size / 2, right.Y + 30, size, size);
            Paint.Box(new Rectangle(qr.X - 16, qr.Y - 16, qr.Width + 32, qr.Height + 32), Color.White, Paint.Gold, 14);
            FullPix.Draw(qr);
            Paint.TextCentered("PIX  ·  " + FullLock.PriceInReais, right.Center.X, qr.Bottom + 44, Paint.Gold, 0.9f);
            var half = (right.Width - 60) / 2;
            if (Paint.Button(new Rectangle(right.X + 24, right.Bottom - 64, half, 44), "Falar no Discord", false, 0.8f))
            {
                lockNoteBad = !FullLock.Open(FullLock.Discord);
                lockNote = lockNoteBad ? "Não deu para abrir o navegador. Use Copiar link." : "O Discord abriu no navegador.";
            }

            if (Paint.Button(new Rectangle(right.X + 36 + half, right.Bottom - 64, half, 44), "Copiar link", false, 0.8f))
            {
                lockNoteBad = !FullLock.Copy(FullLock.Discord);
                lockNote = lockNoteBad ? "Não deu para copiar." : "Link do Discord copiado.";
            }
        }
#endif
    }
}
