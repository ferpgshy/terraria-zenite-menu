using Microsoft.Xna.Framework;
using Terraria;

namespace TranscendPlugins.Shared.Places
{
    /// <summary>
    /// Finds somewhere to appear near something, never inside blocks, in lava or against anything that hurts.
    /// </summary>
    public static class Landing
    {
        /// <summary>
        /// How far to look, in blocks, and how far for ground when there is nothing safe that near, as under the lava
        /// of the Underworld.
        /// </summary>
        private const int Near = 60, Far = 150;

        /// <summary>
        /// The longest fall to take anyone to, in blocks. The game hurts whoever falls more than 25.
        /// </summary>
        private const int LongestFall = 20;

        /// <summary>
        /// Finds where to put the player's top left corner, given the blocks to be near.
        /// </summary>
        public static bool TryFind(Rectangle blocks, Player player, out Vector2 position)
        {
            // Good ground to stand on is worth going further for than a gap in mid air or under water.
            return TryFind(blocks.Center, 0, Near, player, true, out position) ||
                   TryFind(blocks.Center, 0, Near, player, false, out position) ||
                   TryFind(blocks.Center, Near + 1, Far, player, true, out position);
        }

        private static bool TryFind(Point middle, int from, int to, Player player, bool onGround, out Vector2 position)
        {
            for (var away = from; away <= to; away++)
                if (TryFind(middle, away, player, onGround, out position)) return true;

            position = Vector2.Zero;
            return false;
        }

        /// <summary>
        /// Looks along the edge of a square. What is inside it has been looked at already.
        /// </summary>
        private static bool TryFind(Point middle, int away, Player player, bool onGround, out Vector2 position)
        {
            for (var x = middle.X - away; x <= middle.X + away; x++)
            {
                var step = away == 0 || x == middle.X - away || x == middle.X + away ? 1 : away * 2;

                for (var floor = middle.Y - away; floor <= middle.Y + away; floor += step)
                {
                    position = new Vector2(x * 16 + 8 - player.width / 2, floor * 16 - player.height);

                    if (onGround
                        ? Footing.CanStand(x, floor, player.width, player.height, InTemple)
                        : HasRoom(x, floor, position, player)) return true;
                }
            }

            position = Vector2.Zero;
            return false;
        }

        /// <summary>
        /// Nothing in the game takes anyone into the Lihzahrd Temple before Plantera has been beaten.
        /// </summary>
        private static bool InTemple
        {
            get { return Terraria.NPC.downedPlantBoss; }
        }

        private static bool HasRoom(int x, int floor, Vector2 position, Player player)
        {
            if (!WorldGen.InWorld(x, floor, Footing.Edge)) return false;

            // The game takes parts of the world that a server has not sent for empty space.
            for (var i = x - 4; i <= x + 4; i++)
                for (var j = floor - 8; j <= floor + 1; j++)
                    if (!Footing.IsKnown(i, j)) return false;

            return !Collision.SolidCollision(position, player.width, player.height) &&
                   !Collision.LavaCollision(position, player.width, player.height) &&
                   !Collision.AnyHurtingTiles(position, player.width, player.height) &&
                   !Footing.IsOffLimits(x, floor - 2, InTemple) && FallsSafely(x, floor, position, player);
        }

        /// <summary>
        /// Whether whoever drops from here soon comes to a block or to water, with nothing that does harm there or on
        /// the way, not even beside the body. Right over the lava of the Underworld there is room, but nothing to stand
        /// on. Where it ends is checked for the Dungeon Guardian too.
        /// </summary>
        private static bool FallsSafely(int x, int floor, Vector2 position, Player player)
        {
            var left = ((int) position.X >> 4) - 1;
            var right = ((int) (position.X + player.width - 1) >> 4) + 1;
            var isWet = false;

            for (var j = floor - (player.height + 15) / 16; j < floor + LongestFall; j++)
            {
                for (var i = left; i <= right; i++)
                    if (Footing.IsPitfall(i, j)) return false; // also unknown parts, so null tiles are never read

                // Only in the middle, so that it is not the very edge of a block with lava right beside it.
                if (j >= floor && Footing.IsBlock(Main.tile[x, j])) return !Footing.IsOffLimits(x, j - 2, InTemple);

                isWet |= Main.tile[x, j].liquid > 0;
            }

            return isWet && !Footing.IsOffLimits(x, floor + LongestFall - 2, InTemple);
        }
    }
}
