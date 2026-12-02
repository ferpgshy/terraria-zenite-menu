using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace TranscendPlugins.Shared.Building
{
    /// <summary>
    /// A set of blocks of the world, kept as one flag for every block of the box around them.
    /// </summary>
    public sealed class Area
    {
        /// <summary>
        /// The longest side a box should have, and how many blocks there should be in it. Arrays with more than this
        /// are kept apart in memory, where making a new one for every step of a drag would cause trouble.
        /// </summary>
        public const int LongestSide = 2000;
        public const int MostBlocks = 84000;

        public readonly int Left;
        public readonly int Top;
        public readonly int Width;
        public readonly int Height;

        private readonly bool[] cells;

        /// <summary>
        /// How many blocks it has.
        /// </summary>
        public int Count { get; private set; }

        public Area(int left, int top, int width, int height)
        {
            Left = left;
            Top = top;
            Width = width;
            Height = height;

            cells = new bool[width * height];
        }

        /// <summary>
        /// An empty one with as much room as possible around a block, for one that is put together bit by bit.
        /// </summary>
        public static Area Around(Point middle)
        {
            var side = (int) Math.Sqrt(MostBlocks);
            return new Area(middle.X - side / 2, middle.Y - side / 2, side, side);
        }

        public bool IsInBox(int x, int y)
        {
            return x >= Left && y >= Top && x < Left + Width && y < Top + Height;
        }

        public bool Contains(int x, int y)
        {
            return IsInBox(x, y) && cells[(y - Top) * Width + x - Left];
        }

        /// <summary>
        /// Adds a block, unless it is outside the box.
        /// </summary>
        public void Add(int x, int y)
        {
            if (!IsInBox(x, y)) return;

            var index = (y - Top) * Width + x - Left;
            if (cells[index]) return;

            cells[index] = true;
            Count++;
        }

        /// <summary>
        /// The box around the blocks there really are, or an empty one when there are none.
        /// </summary>
        public Rectangle Bounds()
        {
            int left = int.MaxValue, top = int.MaxValue, right = int.MinValue, bottom = int.MinValue;

            foreach (var block in All())
            {
                left = Math.Min(left, block.X);
                right = Math.Max(right, block.X);
                top = Math.Min(top, block.Y);
                bottom = Math.Max(bottom, block.Y);
            }

            return right < left ? Rectangle.Empty : new Rectangle(left, top, right - left + 1, bottom - top + 1);
        }

        /// <summary>
        /// Every block, row by row, from the top down or from the bottom up.
        /// </summary>
        public IEnumerable<Point> All(bool bottomUp = false)
        {
            for (var row = 0; row < Height; row++)
            {
                var y = bottomUp ? Height - 1 - row : row;

                for (var x = 0; x < Width; x++)
                    if (cells[y * Width + x]) yield return new Point(Left + x, Top + y);
            }
        }
    }
}
