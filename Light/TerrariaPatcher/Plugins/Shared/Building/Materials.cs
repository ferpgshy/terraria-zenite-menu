using System;
using PluginLoader;
using Terraria;

namespace TranscendPlugins.Shared.Building
{
    /// <summary>
    /// The items used up by building.
    /// </summary>
    public static class Materials
    {
        /// <summary>
        /// Where a copy of the item on the cursor is kept. Taking from it would duplicate or lose items.
        /// </summary>
        private const int CursorSlot = 58;

        /// <summary>
        /// Whether building uses nothing up, which still takes having one. Item.consumable does not tell, since the
        /// other plugin only changes it for part of each update.
        /// </summary>
        public static bool AreFree
        {
            get
            {
                var endless = Loader.GetPlugin("EndlessItems");
                return endless != null && endless.Enabled;
            }
        }

        /// <summary>
        /// Finds the stack to take from: the one in the player's hand, then the others, then the favourites, and
        /// then the Void Bag while it is open.
        /// </summary>
        public static Item Find(Player player, int type)
        {
            if (CanUse(player, player.selectedItem, type)) return player.inventory[player.selectedItem];

            Item favourite = null;

            for (var slot = 0; slot < CursorSlot; slot++)
            {
                if (!CanUse(player, slot, type)) continue;

                var item = player.inventory[slot];
                if (!item.favorited) return item;

                favourite = favourite ?? item;
            }

            if (favourite != null) return favourite;
            if (!HasVoidBag(player)) return null;

            // The game's own methods that include the Void Bag look at the wrong stacks.
            foreach (var item in player.bank4.item)
                if (item != null && item.type == type && item.stack > 0) return item;

            return null;
        }

        public static int Count(Player player, int type)
        {
            var count = 0;

            for (var slot = 0; slot < CursorSlot; slot++)
                if (CanUse(player, slot, type)) count += player.inventory[slot].stack;

            if (!HasVoidBag(player)) return count;

            foreach (var item in player.bank4.item)
                if (item != null && item.type == type) count += item.stack;

            return count;
        }

        private static bool HasVoidBag(Player player)
        {
            return player.useVoidBag() && player.disableVoidBag < 0;
        }

        private static bool CanUse(Player player, int slot, int type)
        {
            if (slot >= CursorSlot) return false;

            var item = player.inventory[slot];
            return item.type == type && item.stack > 0 && !player.inventoryChestStack[slot];
        }

        /// <summary>
        /// Uses up one of a stack. The game tells the server about every slot that has changed by itself. An item in
        /// the player's hand with none left could still be placed until the swing is over, so it goes at once.
        /// </summary>
        public static void Use(Item item)
        {
            item.stack--;
            if (item.stack <= 0) item.TurnToAir();
        }

        /// <summary>
        /// Goes to the inventory, then to the Void Bag, and what does not fit is dropped at the player's feet.
        /// </summary>
        public static void GiveBack(Player player, int type, int count)
        {
            while (count > 0)
            {
                var item = new Item();
                item.SetDefaults(type);
                item.stack = Math.Min(count, item.maxStack);
                count -= item.stack;

                player.GetOrDropItem(item, GetItemSettings.RefundConsumedItem);
            }
        }
    }
}
