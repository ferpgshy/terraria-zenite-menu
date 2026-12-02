using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;

namespace TranscendPlugins.Shared.Building
{
    /// <summary>
    /// Draws an area over the world as a grid, the way the game draws its own ruler.
    /// </summary>
    /// <remarks>
    /// Only for an interface layer that is scaled along with the world, which is the only place where a block is 16
    /// pixels wide and <see cref="Main.screenPosition"/> is the corner of the screen.
    /// </remarks>
    public static class AreaOverlay
    {
        private const int BlockSize = 16;
        private const int EdgeWidth = 2;

        private static int originX;
        private static int originY;

        /// <summary>
        /// Draws the part of an area that is on the screen. Only the blocks that something will happen to, or that are
        /// to be left alone, are filled in, so that a finished area is left as no more than an outline.
        /// </summary>
        public static void Draw(Area area, Color color, Color keptColor, Func<int, int, Outlook> look)
        {
            // Worked out once, so that neighbouring blocks always meet.
            originX = (int) Math.Floor(Main.screenPosition.X);
            originY = (int) Math.Floor(Main.screenPosition.Y);

            var left = Math.Max(area.Left, originX / BlockSize - 1);
            var top = Math.Max(area.Top, originY / BlockSize - 1);
            var right = Math.Min(area.Left + area.Width, (originX + Main.screenWidth) / BlockSize + 2);
            var bottom = Math.Min(area.Top + area.Height, (originY + Main.screenHeight) / BlockSize + 2);

            if (right <= left || bottom <= top) return;

            var edge = color * 0.9f;

            Grid(area, left, top, right, bottom, color, (x, y) =>
            {
                var outlook = look(x, y);
                return outlook == Outlook.Changes || outlook == Outlook.Unknown;
            });

            Grid(area, left, top, right, bottom, keptColor, (x, y) => look(x, y) == Outlook.Kept);

            for (var y = top; y < bottom; y++)
            {
                var row = y;

                Runs(left, right, x => area.Contains(x, row) && !area.Contains(x, row - 1),
                    (start, length) => Line(start, row, length, true, false, EdgeWidth, edge));

                Runs(left, right, x => area.Contains(x, row) && !area.Contains(x, row + 1),
                    (start, length) => Line(start, row, length, true, true, EdgeWidth, edge));
            }

            for (var x = left; x < right; x++)
            {
                var column = x;

                Runs(top, bottom, y => area.Contains(column, y) && !area.Contains(column - 1, y),
                    (start, length) => Line(column, start, length, false, false, EdgeWidth, edge));

                Runs(top, bottom, y => area.Contains(column, y) && !area.Contains(column + 1, y),
                    (start, length) => Line(column, start, length, false, true, EdgeWidth, edge));
            }
        }

        /// <summary>
        /// Fills in some of the blocks of an area, with lines between them.
        /// </summary>
        private static void Grid(Area area, int left, int top, int right, int bottom, Color color,
            Func<int, int, bool> test)
        {
            var fill = color * 0.22f;
            var line = color * 0.45f;

            for (var y = top; y < bottom; y++)
            {
                var row = y;

                Runs(left, right, x => area.Contains(x, row) && test(x, row), (start, length) =>
                {
                    Fill(start, row, length, 1, 0, 0, fill);
                    Line(start, row, length, true, false, 1, line);
                });
            }

            for (var x = left; x < right; x++)
            {
                var column = x;

                Runs(top, bottom, y => area.Contains(column, y) && test(column, y),
                    (start, length) => Line(column, start, length, false, false, 1, line));
            }
        }

        /// <summary>
        /// Finds every unbroken run of numbers that pass a test, so that each is drawn as one piece.
        /// </summary>
        private static void Runs(int from, int to, Func<int, bool> test, Action<int, int> visit)
        {
            for (var at = from; at < to; at++)
            {
                if (!test(at)) continue;

                var start = at;
                while (at + 1 < to && test(at + 1)) at++;

                visit(start, at - start + 1);
            }
        }

        /// <summary>
        /// Draws a line along a run of blocks, across or down, on the near side of them or on the far one.
        /// </summary>
        private static void Line(int x, int y, int length, bool across, bool far, int thickness, Color color)
        {
            var offset = far ? BlockSize - thickness : 0;

            if (across) Fill(x, y, length, 0, 0, offset, color, 0, thickness);
            else Fill(x, y, 0, length, offset, 0, color, thickness, 0);
        }

        /// <summary>
        /// Fills a box measured in blocks, plus some pixels.
        /// </summary>
        private static void Fill(int x, int y, int width, int height, int offsetX, int offsetY, Color color,
            int moreWidth = 0, int moreHeight = 0)
        {
            var box = new Rectangle(x * BlockSize - originX + offsetX, y * BlockSize - originY + offsetY,
                width * BlockSize + moreWidth, height * BlockSize + moreHeight);

            Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, Main.ReverseGravitySupport(box),
                new Rectangle(0, 0, 1, 1), color);
        }
    }
}
