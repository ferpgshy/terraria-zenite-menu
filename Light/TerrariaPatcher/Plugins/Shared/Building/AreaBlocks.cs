using Terraria;
using Terraria.ID;

namespace TranscendPlugins.Shared.Building
{
    /// <summary>
    /// What can be known about a block before doing anything to it.
    /// </summary>
    public static class AreaBlocks
    {
        /// <summary>
        /// How close to the edge of the world is too close. The game does not look after the blocks beside one that
        /// is within five of it.
        /// </summary>
        public const int Edge = 10;

        /// <summary>
        /// Whether a block is there to be read and changed, along with those around it.
        /// </summary>
        public static bool IsKnown(int x, int y)
        {
            return WorldGen.InWorld(x, y, Edge) && IsLoaded(x, y) && Main.tile[x, y] != null;
        }

        /// <summary>
        /// Whether a server has sent everything that a change to a block can reach. A block that is not null does not
        /// say so, since the game itself puts empty ones where nothing has been sent yet.
        /// </summary>
        public static bool IsLoaded(int x, int y)
        {
            if (Main.netMode != 1) return true;

            var sections = Main.sectionManager;

            return sections != null &&
                   sections.TileLoaded(x - 3, y - 3) && sections.TileLoaded(x + 3, y - 3) &&
                   sections.TileLoaded(x - 3, y + 3) && sections.TileLoaded(x + 3, y + 3);
        }

        /// <summary>
        /// Whether there is something that falls without anything under it, such as sand.
        /// </summary>
        public static bool IsFalling(int x, int y)
        {
            var tile = Main.tile[x, y];
            return tile != null && tile.active() && TileID.Sets.Falling[tile.type];
        }

        /// <summary>
        /// Whether a block fills its place, whatever its slope. Platforms do not.
        /// </summary>
        public static bool IsFull(int x, int y)
        {
            var tile = Main.tile[x, y];
            return tile != null && tile.active() && Main.tileSolid[tile.type] && !Main.tileSolidTop[tile.type];
        }
    }
}
