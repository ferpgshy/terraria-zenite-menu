using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace TranscendPlugins.Shared.Finding
{
    /// <summary>
    /// Joins what would overlap on the map at its current zoom, so that there is one icon for each spot.
    /// </summary>
    /// <remarks>
    /// The grid is fixed to the world and not to the screen, so icons do not jump about while the map moves.
    /// </remarks>
    public sealed class VeinGroups
    {
        public struct Group
        {
            /// <summary>
            /// The one the icon is for, and where it goes.
            /// </summary>
            public Vein Vein;

            /// <summary>
            /// How many there are in this spot, and which spot of the grid it is.
            /// </summary>
            public int Count, CellX, CellY;
        }

        /// <summary>
        /// A marker can have moved a few tiles out of the section it is kept with.
        /// </summary>
        private const int Margin = 16;

        public readonly List<Group> All = new List<Group>();

        /// <summary>
        /// The size of a cell of the grid, in tiles.
        /// </summary>
        public float Cell { get; private set; }

        private int[] grid = new int[4096];

        /// <summary>
        /// What the groups were made from. While the map stays still there is nothing to do again.
        /// </summary>
        private Vector4 builtArea;
        private float builtCell;
        private int builtMost, builtVersion = -1;
        private List<Vein>[] builtFrom;

        /// <summary>
        /// Groups everything inside an area of the world.
        /// </summary>
        /// <param name="cell">The size of an icon, in tiles.</param>
        /// <param name="most">The most icons there can be. With more than that, each one takes in a larger area.</param>
        /// <param name="worth">What each target is worth, by its id. The highest one gives the icon.</param>
        public void Build(VeinSearch search, float left, float top, float right, float bottom, float cell, int most,
            int[] worth)
        {
            var lists = search.Found;

            left = Math.Max(0f, left);
            top = Math.Max(0f, top);
            right = Math.Min(search.Columns * VeinSearch.SectionWide, right);
            bottom = Math.Min(search.Rows * VeinSearch.SectionHigh, bottom);

            var area = new Vector4(left, top, right, bottom);

            if (builtVersion == search.Version && builtFrom == lists && builtArea == area && builtCell == cell &&
                builtMost == most) return;

            builtVersion = search.Version;
            builtFrom = lists;
            builtArea = area;
            builtCell = cell;
            builtMost = most;

            All.Clear();

            if (lists == null || right <= left || bottom <= top) return;

            // An icon is never asked to be so small that the grid would need more cells than there are tiles.
            Cell = Math.Max(1f, cell);

            // Nothing is ever left out. The cells get larger every time, so this soon ends, with a single one at the
            // latest.
            most = Math.Max(1, most);

            while (true)
            {
                Fill(search, lists, left, top, right, bottom, worth);

                if (All.Count <= most) return;

                Cell *= Math.Max(1.15f, (float) Math.Sqrt(All.Count / (float) most) * 1.1f);
            }
        }

        private void Fill(VeinSearch search, List<Vein>[] lists, float left, float top, float right, float bottom,
            int[] worth)
        {
            All.Clear();

            var firstX = (int) (left / Cell);
            var firstY = (int) (top / Cell);
            var wide = (int) (right / Cell) - firstX + 1;
            var high = (int) (bottom / Cell) - firstY + 1;

            if (grid.Length < wide * high) grid = new int[wide * high];
            Array.Clear(grid, 0, wide * high);

            var leftSection = Math.Max(0, ((int) left - Margin) / VeinSearch.SectionWide);
            var rightSection = Math.Min(search.Columns - 1, ((int) right + Margin) / VeinSearch.SectionWide);
            var topSection = Math.Max(0, ((int) top - Margin) / VeinSearch.SectionHigh);
            var bottomSection = Math.Min(search.Rows - 1, ((int) bottom + Margin) / VeinSearch.SectionHigh);

            for (var row = topSection; row <= bottomSection; row++)
            {
                for (var column = leftSection; column <= rightSection; column++)
                {
                    var veins = lists[row * search.Columns + column];
                    if (veins == null) continue;

                    for (var i = 0; i < veins.Count; i++)
                    {
                        var vein = veins[i];
                        var middle = MiddleOf(vein);

                        if (middle.X < left || middle.X >= right || middle.Y < top || middle.Y >= bottom) continue;

                        var cellX = (int) (middle.X / Cell);
                        var cellY = (int) (middle.Y / Cell);
                        var spot = (cellY - firstY) * wide + cellX - firstX;

                        if (grid[spot] == 0)
                        {
                            All.Add(new Group { Vein = vein, Count = 1, CellX = cellX, CellY = cellY });
                            grid[spot] = All.Count;
                            continue;
                        }

                        var group = All[grid[spot] - 1];
                        group.Count++;

                        var better = worth[vein.Target] - worth[group.Vein.Target];
                        if (better > 0 || better == 0 && vein.Size > group.Vein.Size) group.Vein = vein;

                        All[grid[spot] - 1] = group;
                    }
                }
            }
        }

        /// <summary>
        /// Everything in the spot of one of the groups.
        /// </summary>
        public void Members(VeinSearch search, Group group, List<Vein> members)
        {
            members.Clear();

            var lists = search.Found;
            if (lists == null) return;

            var leftSection = Math.Max(0, ((int) (group.CellX * Cell) - Margin) / VeinSearch.SectionWide);
            var rightSection = Math.Min(search.Columns - 1, ((int) ((group.CellX + 1) * Cell) + Margin) / VeinSearch.SectionWide);
            var topSection = Math.Max(0, ((int) (group.CellY * Cell) - Margin) / VeinSearch.SectionHigh);
            var bottomSection = Math.Min(search.Rows - 1, ((int) ((group.CellY + 1) * Cell) + Margin) / VeinSearch.SectionHigh);

            for (var row = topSection; row <= bottomSection; row++)
            {
                for (var column = leftSection; column <= rightSection; column++)
                {
                    var veins = lists[row * search.Columns + column];
                    if (veins == null) continue;

                    foreach (var vein in veins)
                    {
                        var middle = MiddleOf(vein);

                        if ((int) (middle.X / Cell) == group.CellX && (int) (middle.Y / Cell) == group.CellY)
                            members.Add(vein);
                    }
                }
            }
        }

        /// <summary>
        /// The middle of an object, or of the tile a vein is marked by, in tiles.
        /// </summary>
        public static Vector2 MiddleOf(Vein vein)
        {
            return new Vector2(vein.X + vein.Wide / 2f, vein.Y + vein.High / 2f);
        }
    }
}
