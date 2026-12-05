using System.Collections.Generic;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;

namespace TranscendPlugins
{
    [PluginDescription("Items picked up never take an empty slot of the hotbar: they go into the inventory, as the game " +
                       "already does with everything that cannot be used. The hotbar keeps only what the player put there.")]
    public class PickupToInventory : PluginBase, IPluginPlayerGetItem, IPluginPlayerPreUpdate
    {
        private const int Hotbar = 10;
        private const int LastSlot = 49;

        /// <summary>
        /// Which slots of the hotbar were empty before the first pickup since the last update.
        /// </summary>
        private static readonly bool[] wasEmpty = new bool[Hotbar];

        /// <summary>
        /// The kinds of item picked up since the last update.
        /// </summary>
        private static readonly HashSet<int> picked = new HashSet<int>();

        /// <summary>
        /// On from the start, as the user asked: an untidy hotbar is never what anyone wants.
        /// </summary>
        public PickupToInventory() : base(true, Keys.None)
        {
        }

        /// <summary>
        /// Only takes note. The game, the automatic trash and the Pilha Rápida all see every item picked up, so the
        /// item is left to them, and moved afterwards if it landed in the hotbar.
        /// </summary>
        public bool OnPlayerGetItem(Player player, Item newItem, GetItemSettings settings, out Item resultItem)
        {
            resultItem = null;

            if (player.whoAmI != Main.myPlayer || newItem == null || newItem.IsAir || newItem.IsACoin) return false;

            // The game only puts usable items straight into the hotbar; the rest fill the inventory from the bottom.
            if (newItem.useStyle == 0) return false;

            if (picked.Count == 0)
                for (var slot = 0; slot < Hotbar; slot++) wasEmpty[slot] = player.inventory[slot].IsAir;

            picked.Add(newItem.type);
            return false;
        }

        /// <summary>
        /// At the start of the next update, moves what landed in a slot of the hotbar that was empty into the last empty
        /// slot of the inventory, where the game would have put it.
        /// </summary>
        public void OnPlayerPreUpdate(Player player)
        {
            if (picked.Count == 0 || player.whoAmI != Main.myPlayer) return;

            try
            {
                // Online, a quick stack being answered must not be disturbed.
                if (Main.gameMenu || player.HasLockedInventory()) return;

                for (var slot = 0; slot < Hotbar; slot++)
                {
                    var item = player.inventory[slot];
                    if (!wasEmpty[slot] || item == null || item.IsAir || item.favorited || !picked.Contains(item.type)) continue;

                    var free = FreeSlot(player);
                    if (free < 0) return;

                    player.inventory[free] = item;
                    player.inventory[slot] = new Item();
                }
            }
            finally
            {
                picked.Clear();
            }
        }

        private static int FreeSlot(Player player)
        {
            for (var slot = LastSlot; slot >= Hotbar; slot--)
                if (player.inventory[slot] == null || player.inventory[slot].IsAir) return slot;

            return -1;
        }
    }
}
