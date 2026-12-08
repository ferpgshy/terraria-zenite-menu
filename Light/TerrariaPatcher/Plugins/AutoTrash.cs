using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using Terraria.ID;

namespace TranscendPlugins
{
    [PluginDescription("Sends the items on its list straight to the trash slot when you pick them up from the ground, " +
                       "so they never fill your inventory. A key puts the item under the mouse on the list or takes " +
                       "it off, and the menu can also throw away the ones already in your inventory.")]
    public class AutoTrash : PluginBase, IPluginPlayerGetItem, IPluginChatCommand, IPluginPreUpdate
    {
        /// <summary>
        /// A layer just before the game's inventory, where marking items in it takes the clicks before the game does.
        /// </summary>
        private readonly Terraria.UI.GameInterfaceLayer layer = new Terraria.UI.LegacyGameInterfaceLayer("Zenite: Lixo",
            () =>
            {
                try
                {
                    Shared.UI.TrashPicker.BeforeInventory();
                }
                catch (Exception)
                {
                    // A drawing layer that throws would close the game.
                }

                return true;
            }, Terraria.UI.InterfaceScaleType.UI);

        public void OnPreUpdate()
        {
            var layers = Main.instance._gameInterfaceLayers;
            if (layers == null || layers.Contains(layer)) return;

            var inventory = layers.FindIndex(found => found.Name == "Vanilla: Inventory");
            if (inventory >= 0) layers.Insert(inventory, layer);
        }
        [SettingIds(typeof(ItemID))]
        [SettingDescription("The items that go straight to the trash when you pick them up.")]
        private static readonly Setting<int[]> Items = new int[0];

        [SettingDescription("Puts the item under the mouse on the list, or takes it off.")]
        private readonly HotkeySetting MarkKey = new Hotkey();

        /// <summary>
        /// The slots thrown from: the inventory past the hotbar. The hotbar, the coins and the ammo hold what the
        /// player put there on purpose.
        /// </summary>
        private const int FirstSlot = 10, LastSlot = 49;

        public AutoTrash() : base(false, Keys.None)
        {
            MarkKey.Value.Action = Mark;
        }

        private static bool IsListed(int type)
        {
            var list = Items.Value;
            return type > 0 && list != null && Array.IndexOf(list, type) >= 0;
        }

        /// <summary>
        /// Takes what is picked up from the ground before the game puts it away. Whatever else hands the player an
        /// item, such as a chest, a shop or crafting, is left alone, since the player asked for that one.
        /// </summary>
        public bool OnPlayerGetItem(Player player, Item newItem, GetItemSettings settings, out Item resultItem)
        {
            resultItem = null;

            if (player.whoAmI != Main.myPlayer || newItem == null || newItem.IsAir || newItem.IsACoin) return false;
            if (!IsListed(newItem.type) || !IsOnTheGround(newItem)) return false;

            // A relic of the Zênite only borrows the type of a game's item listed here; it is never trash.
            if (Shared.Content.Relics.Is(newItem)) return false;

            // What the player keeps in the hotbar is in use: more of it fills that stack, and only there. What does not
            // fit, and the same item lying in the rest of the inventory, goes to the trash.
            if (InHotbar(player, newItem.type))
            {
                ClearInventoryOf(player, newItem.type);

                if (HotbarRoom(player, newItem.type) >= newItem.stack) return false;

                var left = newItem.stack;
                for (var slot = 0; slot < FirstSlot && left > 0; slot++)
                {
                    var held = player.inventory[slot];
                    if (held == null || held.IsAir || !Item.CanStack(held, newItem) || held.stack >= held.maxStack) continue;

                    var added = Math.Min(left, held.maxStack - held.stack);
                    held.stack += added;
                    left -= added;
                }

                if (left > 0)
                {
                    var rest = newItem.Clone();
                    rest.stack = left;
                    Throw(player, rest);
                }

                resultItem = new Item();
                return true;
            }

            Throw(player, newItem.Clone());

            // Nothing is left to put on the ground, so the game takes it out of the world, and tells the server so.
            resultItem = new Item();
            return true;
        }

        private static int HotbarRoom(Player player, int type)
        {
            var room = 0;
            for (var slot = 0; slot < FirstSlot; slot++)
            {
                var held = player.inventory[slot];
                if (held != null && !held.IsAir && held.type == type && !Shared.Content.Relics.Is(held)) room += Math.Max(0, held.maxStack - held.stack);
            }

            return room;
        }

        /// <summary>
        /// Sends a listed item lying past the hotbar to the trash, apart from favourites.
        /// </summary>
        private static void ClearInventoryOf(Player player, int type)
        {
            if (player.HasLockedInventory()) return;

            for (var slot = FirstSlot; slot <= LastSlot && slot < player.inventory.Length; slot++)
            {
                var item = player.inventory[slot];
                if (item == null || item.IsAir || item.favorited || item.type != type || Shared.Content.Relics.Is(item)) continue;

                Throw(player, item.Clone());
                player.inventory[slot] = new Item();
            }
        }

        private static bool InHotbar(Player player, int type)
        {
            for (var slot = 0; slot < FirstSlot; slot++)
                if (player.inventory[slot] != null && !player.inventory[slot].IsAir && player.inventory[slot].type == type &&
                    !Shared.Content.Relics.Is(player.inventory[slot]))
                    return true;

            return false;
        }

        /// <summary>
        /// Whether the item is one lying in the world. Picking one up hands the game's own copy over, which nothing
        /// else does.
        /// </summary>
        private static bool IsOnTheGround(Item item)
        {
            for (var i = 0; i < Main.item.Length; i++)
            {
                var found = Main.item[i];
                if (found != null && ReferenceEquals(found.inner, item)) return true;
            }

            return false;
        }

        /// <summary>
        /// Puts an item in the trash slot. More of what is already there joins it, as far as the stack goes, and
        /// anything else takes its place, as it does when the player trashes something by hand. The game sends the
        /// slot to the server by itself.
        /// </summary>
        private static void Throw(Player player, Item item)
        {
            var trash = player.trashItem;

            if (trash != null && !trash.IsAir && Item.CanStack(trash, item))
            {
                trash.stack = Math.Min(trash.maxStack, trash.stack + item.stack);
                return;
            }

            item.favorited = false;
            item.newAndShiny = false;
            player.trashItem = item;
        }

        #region The list

        private void Mark()
        {
            var item = Main.HoverItem;

            if (item == null || item.IsAir)
            {
                Main.NewText("Lixo automático: deixe o mouse sobre um item e aperte a tecla.", 230, 190, 110);
                return;
            }

            if (item.IsACoin)
            {
                Main.NewText("Lixo automático: moedas não vão para o lixo.", 230, 190, 110);
                return;
            }

            var list = new List<int>(Items.Value ?? new int[0]);
            var name = Lang.GetItemNameValue(item.type);
            var added = !list.Remove(item.type);

            if (added) list.Add(item.type);
            Items.Value = list.ToArray();

            Main.NewText("Lixo automático: " + name + (added ? " entrou na lista." : " saiu da lista.") +
                         (added && !Enabled ? " Ligue o Lixo automático no menu." : ""), 170, 170, 170);
        }

        #endregion

        #region Throwing away what is already there

        public bool OnChatCommand(string command, string[] args)
        {
            if (command != "autolixo") return false;

            if (args.Length > 0 && args[0] == "agora")
            {
                ThrowAway(Main.LocalPlayer);
                return true;
            }

            Main.NewText("Escolha os itens no menu, em Itens > Lixo automático. /autolixo agora joga fora os que você já tem.",
                170, 170, 170);
            return true;
        }

        /// <summary>
        /// Sends the listed items in the inventory to the trash, apart from favourites and what is in the hotbar.
        /// </summary>
        private static void ThrowAway(Player player)
        {
            if (Main.gameMenu || player == null) return;

            // The server is still putting things away in chests, and would send those stacks back over whatever was
            // done to them meanwhile.
            if (player.HasLockedInventory())
            {
                Main.NewText("Lixo automático: espere os itens acabarem de ir para os baús.", 230, 190, 110);
                return;
            }

            var thrown = 0;

            for (var i = FirstSlot; i <= LastSlot && i < player.inventory.Length; i++)
            {
                var item = player.inventory[i];
                if (item == null || item.IsAir || item.favorited || item.IsACoin || !IsListed(item.type)) continue;

                Throw(player, item.Clone());
                player.inventory[i] = new Item();
                thrown++;
            }

            Main.NewText(thrown == 0
                ? "Lixo automático: nenhum item da lista no inventário. A barra de atalhos e os favoritos ficam."

                : "Lixo automático: " + thrown + (thrown == 1 ? " monte foi" : " montes foram") +
                  " para o lixo. O último ainda está lá.", 170, 170, 170);
        }

        #endregion
    }
}
