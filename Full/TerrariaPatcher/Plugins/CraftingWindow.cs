using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using Terraria.GameContent.UI;

namespace TranscendPlugins
{
    [PluginDescription("Opens the game's crafting window along with the inventory, instead of the list in a column. " +
                       "Only when the inventory is opened on its own, not for a chest, a shop or a resident.")]
    public class CraftingWindow : PluginBase, IPluginPreUpdate
    {
        /// <summary>
        /// Whether the inventory was open on the last update, so the window opens only as the inventory does, and
        /// stays closed if the player closes it.
        /// </summary>
        private static bool wasOpen;

        /// <summary>
        /// On from the start, as the user asked: it changes nothing the game would not do with one click.
        /// </summary>
        public CraftingWindow() : base(true, Keys.None)
        {
        }

        public void OnPreUpdate()
        {
            if (Main.gameMenu || Main.dedServ)
            {
                wasOpen = false;
                return;
            }

            var open = Main.playerInventory;
            if (open && !wasOpen && ShouldOpen()) NewCraftingUI.Open(true);

            wasOpen = Main.playerInventory;
        }

        private static bool ShouldOpen()
        {
            var player = Main.LocalPlayer;

            // The Zênite's inventory has its own crafting in the same place.
            if (Shared.UI.Game.GameScreensSettings.Inventory) return false;

            // Only the inventory on its own: a chest, a shop, a resident's chat or the Guide have their own windows.
            if (player == null || player.chest != -1 || player.talkNPC != -1 || Main.npcShop != 0) return false;
            if (Main.InGuideCraftMenu || Main.InReforgeMenu || NewCraftingUI.Visible) return false;

            // The player can choose the classic crafting in the game's own settings, which has no such window.
            return Player.Settings.CraftingGridControl == Player.Settings.CraftingGridMode.Modern;
        }
    }
}
