using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;

namespace TranscendPlugins.Shared.Places
{
    /// <summary>
    /// Whether a place is safe to stand in. A place is the column under the middle of the feet and the row of the
    /// block they are on. All of this only reads the world.
    /// </summary>
    public static class Footing
    {
        /// <summary>
        /// The game keeps players 40 blocks away from the edges, and its collisions end as far above the bottom.
        /// </summary>
        public const int Edge = 50;

        /// <summary>
        /// How far each of the lines of <see cref="Openness"/> goes, and how many there are.
        /// </summary>
        private const int Sight = 45, Lines = 13;

        /// <summary>
        /// How many blocks to each side <see cref="Safety"/> looks at, and how many can be jumped over and fallen down.
        /// Falls only hurt after 25.
        /// </summary>
        private const int Steps = 20, Jump = 6, Fall = 22;

        /// <summary>
        /// How many rows to keep above where the Dungeon Guardian can come.
        /// </summary>
        private const int GuardianMargin = 5;

        /// <summary>
        /// Whether there is anything to read. A server only sends the parts of the world a player has been near, and
        /// the game's own collisions take the rest for empty space.
        /// </summary>
        public static bool IsKnown(int x, int y)
        {
            if (!WorldGen.InWorld(x, y, 1) || Main.tile[x, y] == null) return false;

            return Main.netMode != 1 || Main.sectionManager != null && Main.sectionManager.TileLoaded(x, y);
        }

        /// <summary>
        /// Whether a block stops players from every side, as platforms, tables and the like do not. Slopes and half
        /// blocks count as whole ones.
        /// </summary>
        public static bool IsBlock(Tile tile)
        {
            return tile.nactive() && Main.tileSolid[tile.type] && !Main.tileSolidTop[tile.type];
        }

        /// <summary>
        /// Sand and the like only hurt whoever is inside them. Nobody's equipment is taken into account.
        /// </summary>
        private static bool Hurts(Tile tile, int x, int y)
        {
            return tile.nactive() && !TileID.Sets.Suffocate[tile.type] &&
                   Collision.CanTileHurt(tile.type, x, y, null);
        }

        private static bool IsTrigger(Tile tile)
        {
            return tile.active() && (TileID.Sets.IsAPressurePlate[tile.type] || tile.type == TileID.LandMine ||
                                     tile.type == TileID.GeyserTrap);
        }

        /// <summary>
        /// Whether a place is fit for the body: no blocks, liquids, webs, traps or anything that hurts.
        /// </summary>
        private static bool IsClear(int x, int y)
        {
            if (!IsKnown(x, y)) return false;

            var tile = Main.tile[x, y];
            if (tile.liquid > 0) return false;

            return !tile.active() ||
                   !IsBlock(tile) && tile.type != TileID.Cobweb && !IsTrigger(tile) && !Hurts(tile, x, y);
        }

        /// <summary>
        /// Whether a block can be stood on. Whoever is put above a slope or a half block just comes down to it. Doors,
        /// trapdoors, bubbles and conveyor belts are no place to stand.
        /// </summary>
        private static bool IsFloor(int x, int y)
        {
            if (!IsKnown(x, y)) return false;

            var tile = Main.tile[x, y];
            if (!tile.nactive() || tile.liquid > 0) return false;

            var type = tile.type;
            if (type == TileID.Bubble || TileID.Sets.NotReallySolid[type] || TileID.Sets.ConveyorDirection[type] != 0 ||
                TileID.Sets.CrackedBricks[type])
                return false;

            var holds = IsBlock(tile) || type == TileID.PlanterBox ||
                        TileID.Sets.Platforms[type] && WorldGen.PlatformProperTopFrame(tile.frameX);

            return holds && !IsTrigger(tile) && !Hurts(tile, x, y);
        }

        /// <summary>
        /// Whether a tile would do harm to someone who takes a single step, or who falls past it. The cracked bricks of
        /// the Dungeon break under whoever walks or falls on them, and there are spikes below.
        /// </summary>
        public static bool IsPitfall(int x, int y)
        {
            if (!IsKnown(x, y)) return true;

            var tile = Main.tile[x, y];
            return tile.liquid > 0 && (tile.lava() || tile.shimmer()) || IsTrigger(tile) || Hurts(tile, x, y) ||
                   tile.nactive() && TileID.Sets.CrackedBricks[tile.type];
        }

        /// <summary>
        /// Whether someone of this size can stand somewhere: with the middle and most of their width on level ground,
        /// and nothing in the way of the body or within a block of it, other than a single block to step up beside
        /// the feet. Mounts change the height, and some of them the width. The Lihzahrd Temple only counts when it is
        /// where to go.
        /// </summary>
        public static bool CanStand(int x, int floor, int width, int height, bool inTemple = false)
        {
            // Almost everything there is fails here, which is what makes going through a lot of places fast.
            if (!WorldGen.InWorld(x, floor, Edge) || !IsFloor(x, floor) || !IsClear(x, floor - 1)) return false;

            var left = ((x * 16 + 8 - width / 2) >> 4) - 1;
            var right = ((x * 16 + 8 + (width - 1) / 2) >> 4) + 1;
            var top = floor - (height + 15) / 16 - 1;

            if (top < Edge) return false;

            var held = 0;

            for (var i = left; i <= right; i++)
            {
                var beside = i == left || i == right;

                if (IsPitfall(i, floor)) return false;
                if (!beside && IsFloor(i, floor)) held++;

                for (var j = top; j < floor; j++)
                {
                    if (beside && j == floor - 1 ? IsPitfall(i, j) : !IsClear(i, j)) return false;
                }
            }

            if (held * 2 < right - left) return false;

            var middle = (floor * 16 - height / 2) >> 4;

            return !IsOffLimits(x, middle, inTemple) &&
                   !(Main.dualDungeonsSeed && UnbreakableWallScan.InsideUnbreakableWalls(new Point(x, middle)));
        }

        /// <summary>
        /// Before Skeletron is beaten, the Dungeon Guardian comes for anyone the game takes to be in the Dungeon,
        /// which goes by the wall behind their middle and how deep it is.
        /// </summary>
        public static bool IsOffLimits(int x, int middle, bool inTemple)
        {
            if (!IsKnown(x, middle)) return true;

            var wall = Main.tile[x, middle].wall;
            if (wall == WallID.LihzahrdBrickUnsafe) return !inTemple;

            if (!Main.wallDungeon[wall] || Terraria.NPC.downedBoss3 || SpecialSeedFeatures.NoDungeonGuardian)
                return false;

            var line = Main.worldSurface;
            if (Main.drunkWorld || !Main.isThereAWorldSurface) line = Math.Max(line, Main.dungeonY + 40);

            return middle + GuardianMargin > line;
        }

        /// <summary>
        /// How much room there is for a fight, from 0 to 1. It is how far one can see, on average, to the sides and
        /// up, so caves on the other side of a wall do not count, and water does not count as room.
        /// </summary>
        public static float Openness(int x, int floor)
        {
            var seen = 0;

            for (var line = 0; line < Lines; line++)
            {
                var angle = Math.PI * line / (Lines - 1);
                var across = Math.Cos(angle);
                var down = -Math.Sin(angle);

                for (var distance = 1; distance <= Sight; distance++)
                {
                    var i = x + (int) Math.Round(across * distance);
                    var j = floor - 2 + (int) Math.Round(down * distance);

                    if (!IsKnown(i, j) || Main.tile[i, j].liquid > 0 || IsBlock(Main.tile[i, j])) break;
                    seen++;
                }
            }

            return seen / (float) (Lines * Sight);
        }

        /// <summary>
        /// How far one can go to each side in a fight before lava, Shimmer, a trap or a fall that hurts, from 0 to 1.
        /// It goes by the worse side. Nothing counts past what is too high to jump over, and water breaks a fall.
        /// </summary>
        public static float Safety(int x, int floor)
        {
            return Math.Min(CountSafe(x, floor, -1), CountSafe(x, floor, 1)) / (float) Steps;
        }

        private static int CountSafe(int x, int floor, int direction)
        {
            for (var i = 1; i <= Steps; i++)
            {
                var column = x + i * direction;
                var top = floor;

                while (IsKnown(column, top - 1) && IsBlock(Main.tile[column, top - 1]))
                    if (--top < floor - Jump) return Steps;

                // Lava can also lie on the ground.
                if (IsPitfall(column, top - 1) || IsPitfall(column, top - 2)) return i - 1;

                for (floor = top;; floor++)
                {
                    if (floor > top + Fall || IsPitfall(column, floor)) return i - 1;

                    var tile = Main.tile[column, floor];
                    if (tile.liquid > 0 || tile.nactive() && Main.tileSolid[tile.type]) break;
                }
            }

            return Steps;
        }

        /// <summary>
        /// Whether there is lava or Shimmer a few steps away.
        /// </summary>
        public static bool IsNearLava(int x, int floor)
        {
            for (var i = x - 6; i <= x + 6; i++)
            {
                for (var j = floor - 3; j <= floor + 1; j++)
                {
                    if (!IsKnown(i, j)) continue;

                    var tile = Main.tile[i, j];
                    if (tile.liquid > 0 && (tile.lava() || tile.shimmer())) return true;
                }
            }

            return false;
        }
    }
}
