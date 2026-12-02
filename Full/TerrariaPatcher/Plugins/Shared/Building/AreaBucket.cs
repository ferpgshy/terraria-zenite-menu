using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using TranscendPlugins.Shared.UI;

namespace TranscendPlugins.Shared.Building
{
    /// <summary>
#if LIGHT
    /// Marks the closed space around a block.
#else
    /// Marks everything that is joined to one block: the closed space around it, for building, or whatever is the
    /// same as it, for breaking.
#endif
    /// </summary>
    public static class AreaBucket
    {
        /// <summary>
        /// The largest space that counts as closed.
        /// </summary>
        private const int LargestSpace = 20000;
#if !LIGHT

        /// <summary>
        /// The most blocks marked to be broken. Common ones, such as dirt, are joined together across the world.
        /// </summary>
        private const int MostToBreak = 3000;
#endif

        /// <summary>
        /// Marks from a block outwards. Gives back null, with the reason, when there is nothing to mark.
        /// </summary>
#if LIGHT
        public static Area Spread(Point start, out string problem)
#else
        public static Area Spread(Point start, AreaWork work, BreakTarget target, out string problem)
#endif
        {
            problem = null;

            if (!AreaBlocks.IsKnown(start.X, start.Y))
            {
                problem = "Não dá para marcar aqui.";
                return null;
            }

#if !LIGHT
            if (work == AreaWork.Break) return SpreadSame(start, target, out problem);

#endif
            if (IsClosed(start.X, start.Y))
            {
                problem = "Clique em um espaço vazio, não em um bloco.";
                return null;
            }

            // Corners that only touch are enough to close a space, so this does not go through them. All the floors
            // of a house come together. If that gets out, platforms close a space too, as they do for the game when
            // somebody is to live there.
            var space = Spread(start, (x, y) => !IsClosed(x, y), false, LargestSpace) ??
                        Spread(start, (x, y) => !IsClosed(x, y) && !IsPlatform(x, y), false, LargestSpace);

            if (space == null) problem = "Esse espaço está aberto ou é grande demais.";

            return space;
        }

#if !LIGHT
        /// <summary>
        /// Marks whatever is the same as a block or a wall.
        /// </summary>
        private static Area SpreadSame(Point start, BreakTarget target, out string problem)
        {
            problem = null;

            var tile = Main.tile[start.X, start.Y];

            if (target != BreakTarget.Walls && tile.active())
            {
                var type = tile.type;

                return Spread(start, (x, y) => Main.tile[x, y].active() && Main.tile[x, y].type == type, true, MostToBreak);
            }

            if (target != BreakTarget.Blocks && tile.wall > 0)
            {
                var wall = tile.wall;

                return Spread(start, (x, y) => Main.tile[x, y].wall == wall, true, MostToBreak);
            }

            problem = target == BreakTarget.Walls ? "Clique em uma parede."
                : target == BreakTarget.Blocks ? "Clique em um bloco."
                : "Clique em um bloco ou em uma parede.";

            return null;
        }

#endif
        /// <summary>
        /// Whether a block closes off a space, as the part of an open door that is in its frame does for the game too
        /// (WorldGen.CheckRoom). Platforms are another matter.
        /// </summary>
        private static bool IsClosed(int x, int y)
        {
            var tile = Main.tile[x, y];
            if (!tile.active()) return false;

            switch (tile.type)
            {
                case TileID.OpenDoor:
                    return tile.frameX == 0 || tile.frameX == 54 || tile.frameX == 72 || tile.frameX == 126;
                case TileID.TallGateOpen:
                    return true;
                case TileID.TrapdoorOpen:
                    return tile.frameY == (tile.frameX < 36 ? 18 : 0);
            }

            return Main.tileSolid[tile.type] && !Main.tileSolidTop[tile.type];
        }

        private static bool IsPlatform(int x, int y)
        {
            var tile = Main.tile[x, y];
            return tile.active() && TileID.Sets.Platforms[tile.type];
        }

        /// <summary>
        /// Goes outwards from a block through all that pass a test. When there are more than the most allowed, or
        /// they are spread too far apart, only the nearest ones are marked if that is enough, and nothing is if it is
        /// not.
        /// </summary>
        private static Area Spread(Point start, Func<int, int, bool> test, bool nearestIsEnough, int most)
        {
            // The list is also the queue. A Point makes a poor key, since its hash is only the sum of its parts.
            var found = new List<Point> { start };
            var seen = new HashSet<int> { KeyOf(start.X, start.Y) };
            var box = new Rectangle(start.X, start.Y, 1, 1);

            for (var i = 0; i < found.Count; i++)
            {
                var block = found[i];

                for (var x = block.X - 1; x <= block.X + 1; x++)
                {
                    for (var y = block.Y - 1; y <= block.Y + 1; y++)
                    {
                        // What is broken can be joined by its corners, as veins often are.
                        if (!nearestIsEnough && x != block.X && y != block.Y) continue;
                        if (seen.Contains(KeyOf(x, y))) continue;

                        if (AreaBlocks.IsKnown(x, y))
                        {
                            if (!test(x, y)) continue;
                            if (found.Count >= most) return nearestIsEnough ? Join(found, box) : null;

                            var larger = Rectangle.Union(box, new Rectangle(x, y, 1, 1));

                            if (larger.Width <= Area.LongestSide && larger.Height <= Area.LongestSide &&
                                larger.Width * larger.Height <= Area.MostBlocks)
                            {
                                box = larger;
                                seen.Add(KeyOf(x, y));
                                found.Add(new Point(x, y));
                                continue;
                            }
                        }

                        if (!nearestIsEnough) return null;
                    }
                }
            }

            return Join(found, box);
        }

        private static int KeyOf(int x, int y)
        {
            return x * 10000 + y;
        }

        private static Area Join(List<Point> blocks, Rectangle box)
        {
            var area = new Area(box.X, box.Y, box.Width, box.Height);
            foreach (var block in blocks) area.Add(block.X, block.Y);

            return area;
        }
    }
}
