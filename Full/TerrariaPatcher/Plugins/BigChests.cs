using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using TranscendPlugins.Shared;

namespace TranscendPlugins
{
    [PluginDescription("Bigger chests by kind: a plain chest keeps its 40 slots, a gold, dungeon or other found chest " +
                       "holds 80, a biome, Shadow, Lihzahrd or Martian chest 120, a Crystal or lunar chest 160. Uses " +
                       "the game's own chest sizes, so the world saves, loads and syncs them as the game does; online " +
                       "it needs the host to play on the Zênite server.")]
    public class BigChests : PluginBase, IPluginPlayerUpdate
    {
        /// <summary>
        /// How often the chests are looked over, in updates.
        /// </summary>
        private const int Every = 60;

        private const int Containers = 21;
        private const int Containers2 = 467;

        private static uint last;

        public BigChests() : base(true, Keys.None)
        {
        }

        /// <summary>
        /// Done by whoever owns the world: the game alone, or the server once an update for everyone playing.
        /// </summary>
        public void OnPlayerUpdate(Player player)
        {
            if (!Enabled || Main.netMode == 1 || !ServerLink.IsTurnOf(player)) return;
            if (Main.GameUpdateCount - last < Every) return;
            last = Main.GameUpdateCount;
            Grow();
        }

        /// <summary>
        /// Each chest grows to the size of its kind, never shrinks. One that somebody has open waits until it is
        /// closed: the game sends a chest's size and slots when it is opened.
        /// </summary>
        private static void Grow()
        {
            for (var i = 0; i < Main.chest.Length; i++)
            {
                var chest = Main.chest[i];
                if (chest == null || chest.bankChest) continue;

                var size = Size(chest.x, chest.y);
                if (size <= chest.maxItems) continue;
                if (Main.netMode == 2 && Chest.UsingChest(i) != -1) continue;
                if (Main.netMode == 0 && Main.LocalPlayer.chest == i) continue;

                chest.Resize(size);
                for (var slot = 0; slot < chest.item.Length; slot++)
                    if (chest.item[slot] == null) chest.item[slot] = new Item();
            }
        }

        /// <summary>
        /// The size of the chest whose top left corner is at x, y, by its kind.
        /// </summary>
        public static int Size(int x, int y)
        {
            if (!WorldGen.InWorld(x, y)) return Chest.DefaultMaxItems;
            var tile = Main.tile[x, y];
            if (tile == null || !tile.active()) return Chest.DefaultMaxItems;

            var style = tile.frameX / 36;
            if (tile.type == Containers) return Containers1Size(style);
            if (tile.type == Containers2) return Containers2Size(style);
            return Chest.DefaultMaxItems;
        }

        private static int Containers1Size(int style)
        {
            switch (style)
            {
                // Shadow, Lihzahrd, the five biome chests and their locked ones, Martian.
                case 3:
                case 4:
                case 16:
                case 18:
                case 19:
                case 20:
                case 21:
                case 22:
                case 23:
                case 24:
                case 25:
                case 26:
                case 27:
                case 48:
                    return 120;

                // Gold and locked Gold, Ivy, Ice, Living Wood, Skyware, Web Covered, Water, the dungeon's three
                // and their locked ones, Meteorite, Granite, Marble.
                case 1:
                case 2:
                case 10:
                case 11:
                case 12:
                case 13:
                case 15:
                case 17:
                case 35:
                case 36:
                case 37:
                case 38:
                case 39:
                case 40:
                case 49:
                case 50:
                case 51:
                    return 80;

                default:
                    return Chest.DefaultMaxItems;
            }
        }

        private static int Containers2Size(int style)
        {
            switch (style)
            {
                // Crystal, Solar, Vortex, Nebula, Stardust.
                case 0:
                case 5:
                case 6:
                case 7:
                case 8:
                    return 160;

                // The Desert chest of the dungeon and its locked one.
                case 12:
                case 13:
                    return 120;

                // Golden, Spider, Lesion, Dead Man's, Demonite, Crimtane.
                case 1:
                case 2:
                case 3:
                case 4:
                case 22:
                case 23:
                    return 80;

                default:
                    return Chest.DefaultMaxItems;
            }
        }
    }
}
