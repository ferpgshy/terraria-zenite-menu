using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// Small icons drawn out of squares, so that they need no image files and stay sharp at any size.
    /// </summary>
    public static class PixelIcons
    {
        /// <summary>
        /// How many squares wide every icon is.
        /// </summary>
        public const int Width = 9;

        private static readonly Dictionary<string, string[]> drawings = new Dictionary<string, string[]>
        {
            { "star", new[] { "....#....", "....#....", "...###...", "#########", ".#######.", "..#####..", "..#####..", ".##...##.", "#.......#" } },
            { "heart", new[] { ".##...##.", "####.####", "#########", "#########", ".#######.", "..#####..", "...###...", "....#...." } },
            { "sword", new[] { ".......##", "......###", ".....###.", "....###..", "#..###...", ".####....", "..##.....", ".#.##....", "#...#...." } },
            { "chest", new[] { ".#######.", "#########", "#.......#", "#########", "#...#...#", "#..###..#", "#...#...#", "#########" } },
            { "pick", new[] { "..#####..", ".#...###.", "......##.", ".....#.##", "....#...#", "...#....#", "..#......", ".#.......", "#........" } },
            { "moon", new[] { "...####..", "..###....", ".###.....", ".###.....", ".###.....", ".####...#", "..######.", "...####.." } },
            { "skull", new[] { "..#####..", ".#######.", "##..#..##", "##..#..##", "#########", ".###.###.", "..#.#.#..", "..#.#.#.." } },
            { "gate", new[] { "...###...", "..#...#..", ".#..#..#.", "#..###..#", "#.#####.#", "#..###..#", ".#..#..#.", "..#...#..", "...###..." } },
            { "sliders", new[] { ".#..#..#.", ".#..#..#.", "###.#..#.", ".#..#.###", ".#.###.#.", ".#..#..#.", ".#..#..#." } },
            { "undo", new[] { "...#.....", "..##.....", ".######..", "..##...#.", "...#...#.", ".......#.", "......#..", "..####..." } }
        };

        /// <summary>
        /// Draws an icon in the middle of an area, with squares of a given size.
        /// </summary>
        public static void Draw(string name, Rectangle area, int square, Color color)
        {
            string[] rows;
            if (!drawings.TryGetValue(name, out rows)) return;

            var left = area.X + (area.Width - Width * square) / 2;
            var top = area.Y + (area.Height - rows.Length * square) / 2;

            for (var y = 0; y < rows.Length; y++)
            {
                var row = rows[y];

                // Squares side by side are drawn as a single bar.
                for (var x = 0; x < row.Length; x++)
                {
                    if (row[x] != '#') continue;

                    var start = x;
                    while (x + 1 < row.Length && row[x + 1] == '#') x++;

                    Gui.Fill(new Rectangle(left + start * square, top + y * square, (x - start + 1) * square, square), color);
                }
            }
        }
    }
}
