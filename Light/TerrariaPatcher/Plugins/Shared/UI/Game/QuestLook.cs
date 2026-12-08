using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using TranscendPlugins.Shared.Quests;

namespace TranscendPlugins.Shared.UI.Game
{
    /// <summary>
    /// The quests window in the look of the Zênite's screens: the same list, choices and buttons as the classic one,
    /// drawn with the purple panels and gold of the game screens. The quests window hands it what it shows.
    /// </summary>
    public static class QuestLook
    {
        private const int RowHeight = 46;
        private const int RowStep = 52;

        public static int Lines(string text, float scale, int width)
        {
            return GameLook.Wrap(text ?? "", width, scale).Count;
        }

        private static int LineHeight(float scale)
        {
            return (int) (Paint.Measure("Ag", scale).Y * 0.82f) + 2;
        }

        /// <summary>
        /// A paragraph, wrapped. Returns its height.
        /// </summary>
        public static int Paragraph(string text, int x, int y, int width, bool draw, Color color, float scale)
        {
            var lines = GameLook.Wrap(text ?? "", width, scale);
            var step = LineHeight(scale);
            if (draw)
                for (var i = 0; i < lines.Count; i++)
                    Paint.Text(lines[i], x, y + i * step + step / 2, color, scale);
            return lines.Count * step;
        }

        public static void Window(Rectangle area)
        {
            Paint.Rect(new Rectangle(0, 0, Main.screenWidth, Main.screenHeight), new Color(10, 6, 22) * 0.5f);
            Paint.Shine(area, new Color(110, 70, 200) * 0.35f, 20);
            Paint.Box(area, Paint.Back * 0.97f, Paint.Edge, 18);
            Paint.Fade(new Rectangle(area.X + 20, area.Y + 1, area.Width - 40, 2), Paint.Gold, Paint.Purple, true);
        }

        public static void Header(Rectangle area, int done, int total, Action close)
        {
            Paint.Title("Missões", area.X + 28, area.Y + 42, 0.62f);
            var titleWidth = (int) Paint.MeasureTitle("Missões", 0.62f).X;
            Paint.Text("Da primeira casa ao Senhor da Lua", area.X + 46 + titleWidth, area.Y + 44, Paint.Dim, 0.72f);

            var closeBox = new Rectangle(area.Right - 70, area.Y + 22, 48, 40);
            if (Paint.Button(closeBox, "X", false, 0.9f)) close();

            var barWidth = Math.Min(420, area.Width / 3);
            var barX = closeBox.X - 30 - barWidth;
            Paint.Text(done + " de " + total + " feitas", barX, area.Y + 32, Color.White, 0.8f);
            Paint.Bar(new Rectangle(barX, area.Y + 48, barWidth, 12), total == 0 ? 0f : done / (float) total, new Color(130, 80, 220), Paint.Gold);
            Paint.Rect(new Rectangle(area.X + 16, area.Y + 80, area.Width - 32, 2), Paint.Line);
        }

        /// <summary>
        /// The ways to show the quests as one choice; returns the one clicked, or -1.
        /// </summary>
        public static int Modes(int x, int y, string[] names, int chosen)
        {
            var widths = names.Select(each => (int) Paint.Measure(each, 0.75f).X + 32).ToArray();
            var whole = new Rectangle(x, y, widths.Sum() + 8, 40);
            Paint.Box(whole, Paint.Field, new Color(80, 62, 136), 20);
            var cx = whole.X + 4;
            var clicked = -1;
            for (var i = 0; i < names.Length; i++)
            {
                var part = new Rectangle(cx, y + 4, widths[i], 32);
                var on = i == chosen;
                if (on) Paint.Box(part, Paint.Purple, Paint.Gold, 16);
                else if (Paint.Over(part)) Paint.Box(part, Paint.Raised, Color.Transparent, 16, 0);
                Paint.TextCentered(names[i], part.Center.X, part.Center.Y, on ? Color.White : Paint.Soft, 0.75f);
                if (!on && Paint.Clicked(part)) clicked = i;
                cx += widths[i];
            }

            return clicked;
        }

        public static int RowsThatFit(int height)
        {
            return Math.Max(1, (height - 16 + (RowStep - RowHeight)) / RowStep);
        }

        public static void ListBack(Rectangle area)
        {
            Paint.Box(area, new Color(18, 12, 34), new Color(50, 38, 88), 14);
        }

        /// <summary>
        /// One quest in the list. Returns true when it is clicked.
        /// </summary>
        public static bool Row(Rectangle row, Quest quest, string name, string status, bool chosen, bool claim, bool done, bool locked)
        {
            var hot = Paint.Over(row);
            Paint.Box(row, chosen ? new Color(70, 46, 120) : hot ? Paint.Raised : new Color(30, 22, 56), chosen ? Paint.Gold : hot ? Paint.Edge : new Color(44, 34, 78), 12);
            if (chosen) Paint.Rect(new Rectangle(row.X + 3, row.Y + 10, 4, row.Height - 20), Paint.Gold);

            GameLook.Icon(quest.Icon, new Rectangle(row.X + 14, row.Y + (row.Height - 30) / 2, 30, 30), locked ? Color.White * 0.5f : Color.White);

            var right = row.Right - 12;
            if (claim)
            {
                var width = (int) Paint.Measure("Recompensa!", 0.66f).X + 22;
                var pill = new Rectangle(right - width, row.Center.Y - 12, width, 24);
                Paint.FadeBox(pill, new Color(255, 214, 96), Paint.GoldDark, false, 12);
                Paint.Plain("Recompensa!", pill.Center.X, pill.Center.Y, new Color(50, 26, 0), 0.66f);
                right = pill.X - 8;
            }
            else if (done)
            {
                var width = (int) Paint.Measure(status, 0.68f).X + 22;
                var pill = new Rectangle(right - width, row.Center.Y - 12, width, 24);
                Paint.Box(pill, new Color(24, 50, 34), new Color(90, 200, 110), 12);
                Paint.TextCentered(status, pill.Center.X, pill.Center.Y, Paint.Good, 0.68f);
                right = pill.X - 8;
            }
            else if (status.Length > 0)
            {
                Paint.TextRight(status, right - 4, row.Center.Y, locked ? Paint.Dim : Paint.Soft, 0.68f);
                right -= (int) Paint.Measure(status, 0.68f).X + 12;
            }

            var nameX = row.X + 54;
            Paint.Text(Paint.Fit(name, right - nameX - 6, 0.82f), nameX, row.Center.Y, locked ? Paint.Dim : chosen || claim ? Color.White : Paint.Soft, 0.82f);
            return Paint.Clicked(row);
        }

        public static void Scrollbar(Rectangle track, int first, int visible, int total)
        {
            if (total <= visible) return;
            Paint.Box(track, new Color(30, 22, 56), Color.Transparent, 4, 0);
            var length = Math.Max(30, track.Height * visible / total);
            var at = (track.Height - length) * first / Math.Max(1, total - visible);
            Paint.Box(new Rectangle(track.X, track.Y + at, track.Width, length), new Color(110, 80, 180), Color.Transparent, 4, 0);
        }

        public static int Heading(string text, int x, int y, int width, bool draw)
        {
            if (draw)
            {
                Paint.Title(text.ToUpperInvariant(), x, y + 12, 0.42f);
                Paint.Rect(new Rectangle(x, y + 28, width, 1), Paint.Line);
            }

            return 38;
        }
    }
}
