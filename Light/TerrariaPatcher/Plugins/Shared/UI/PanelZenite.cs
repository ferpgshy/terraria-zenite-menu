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
    }
}
