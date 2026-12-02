using System.Collections.Generic;
using System.Reflection;
using Terraria;
using Terraria.ID;

namespace TranscendPlugins.Shared.Building
{
    /// <summary>
    /// Knows whether what is about to drop will fit in the player's inventory, along with what is still on its way.
    /// </summary>
    public sealed class Room
    {
        /// <summary>
        /// Stands for something that does not always drop the same thing.
        /// </summary>
        public const int Anything = -1;

        /// <summary>
        /// How many empty slots are kept for something that does not always drop the same thing.
        /// </summary>
        private const int SlotsForAnything = 3;

        private const int MainSlots = 50;

        private static readonly MethodInfo wallDrop = typeof(WorldGen).GetMethod("KillWall_GetItemDrops",
            BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);

        /// <summary>
        /// How long what a server was asked for is still expected, in updates, when nothing says that it has come.
        /// </summary>
        private const int ArrivalTime = 120;

        private readonly Dictionary<int, int> expected = new Dictionary<int, int>();
        private readonly Queue<KeyValuePair<int, uint>> coming = new Queue<KeyValuePair<int, uint>>();
        private readonly Dictionary<ushort, int> blockDrops = new Dictionary<ushort, int>();
        private readonly Dictionary<ushort, int> wallDrops = new Dictionary<ushort, int>();

        public void Expect(int item)
        {
            int count;
            expected.TryGetValue(item, out count);
            expected[item] = count + 1;
        }

        public void Arrived(int item)
        {
            int count;

            if (expected.TryGetValue(item, out count) && count > 1) expected[item] = count - 1;
            else expected.Remove(item);
        }

        /// <summary>
        /// Expects something for a while, if it is a server that drops it.
        /// </summary>
        public void ExpectForAWhile(int item)
        {
            if (Main.netMode != 1) return;

            Expect(item);
            coming.Enqueue(new KeyValuePair<int, uint>(item, Main.GameUpdateCount));
        }

        /// <summary>
        /// Whether something that is expected for a while may still be on its way.
        /// </summary>
        public bool IsWaiting
        {
            get
            {
                while (coming.Count > 0 && Main.GameUpdateCount - coming.Peek().Value > ArrivalTime)
                    Arrived(coming.Dequeue().Key);

                return coming.Count > 0;
            }
        }

        /// <summary>
        /// Whether everything that is expected would still fit with one more of an item.
        /// </summary>
        public bool Fits(Player player, int item)
        {
            if (item == ItemID.None) return true;

            var slots = 0;
            var counted = false;

            foreach (var entry in expected)
            {
                counted |= entry.Key == item;
                slots += SlotsFor(player, entry.Key, entry.Value + (entry.Key == item ? 1 : 0));
            }

            if (!counted) slots += SlotsFor(player, item, 1);

            return slots == 0 || slots <= EmptySlots(player);
        }

        /// <summary>
        /// How many empty slots some of an item would take up, once it has filled the stacks there are.
        /// </summary>
        private static int SlotsFor(Player player, int item, int count)
        {
            if (item == ItemID.None) return 0;
            if (item == Anything) return SlotsForAnything * count;

            var sample = ContentSamples.ItemsByType[item];

            for (var slot = 0; slot < MainSlots; slot++) count -= RoomIn(player, player.inventory[slot], sample);

            if (player.IsVoidVaultEnabled && player.CanVoidVaultAccept(sample))
                foreach (var held in player.bank4.item) count -= RoomIn(player, held, sample);

            return count <= 0 ? 0 : 1 + (count - 1) / sample.maxStack;
        }

        private static int RoomIn(Player player, Item held, Item sample)
        {
            return held.type != ItemID.None && player.CanItemSlotAcceptPickup(held, sample)
                ? held.maxStack - held.stack
                : 0;
        }

        private static int EmptySlots(Player player)
        {
            var empty = 0;

            for (var slot = 0; slot < MainSlots; slot++)
                if (player.inventory[slot].type == ItemID.None) empty++;

            if (player.IsVoidVaultEnabled)
                foreach (var held in player.bank4.item)
                    if (held.type == ItemID.None) empty++;

            return empty;
        }

        /// <summary>
        /// What a block drops. Asking the game lets bees and honey out of a hive, trims a Christmas tree and sets off
        /// pressure plates, so it is only done for plain blocks, which always drop the same thing.
        /// </summary>
        public int DropOfBlock(int x, int y)
        {
            var tile = Main.tile[x, y];
            var type = tile.type;

            var platform = TileID.Sets.Platforms[type];

            if (!Main.tileSolid[type] || Main.tileFrameImportant[type] && !platform || type == TileID.Hive) return Anything;

            int item;
            if (!platform && blockDrops.TryGetValue(type, out item)) return item;

            int stack, second, secondStack;
            bool noPrefix;
            WorldGen.KillTile_GetItemDrops(x, y, tile, out item, out stack, out second, out secondStack, out noPrefix);

            if (second != ItemID.None || stack != 1) item = Anything;
            if (!platform) blockDrops[type] = item;

            return item;
        }

        /// <summary>
        /// What a wall drops, which only depends on the kind of wall. Asking changes nothing, but the game's method
        /// for it is private.
        /// </summary>
        public int DropOfWall(int x, int y)
        {
            var tile = Main.tile[x, y];

            int item;
            if (wallDrops.TryGetValue(tile.wall, out item)) return item;

            item = wallDrop == null ? Anything : (int) wallDrop.Invoke(null, new object[] { tile });
            wallDrops[tile.wall] = item;

            return item;
        }
    }
}
