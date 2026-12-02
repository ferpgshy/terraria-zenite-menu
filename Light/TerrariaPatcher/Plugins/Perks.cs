using System;
using PluginLoader;
using Terraria;
using Terraria.ID;

namespace TranscendPlugins
{
    [PluginDescription("Shows without any items what some of them are carried around for. Information shows " +
                       "everything the Cell Phone does, and HiddenThings shows wires and echo blocks.")]
    public class Perks : PluginBase, IPluginPlayerUpdateBuffs, IPluginPlayerUpdateEquips, IPluginDrawInventory
    {
        [SettingDescription("Whether you see everything the Cell Phone shows.")]
        private static readonly Setting<bool> Information = false;

        [SettingDescription("Whether you see wires and echo blocks.")]
        private static readonly Setting<bool> HiddenThings = false;

        public Perks() : base(enabledByDefault: false)
        { }

        /// <summary>
        /// Comes before Player.UpdateEquips, which stops the DPS Meter in any update where the player does not have
        /// one yet.
        /// </summary>
        public void OnPlayerUpdateBuffs(Player player)
        {
            if (Information && player.whoAmI == Main.myPlayer) ShowInformation(player);
        }

        /// <summary>
        /// Everything here is taken away again by Player.ResetEffects at the start of the next update.
        /// </summary>
        public void OnPlayerUpdateEquips(Player player)
        {
            if (player.whoAmI != Main.myPlayer) return;

            // Again because Player.UpdateBuffs can return before its hook while the player rides a Lava Shark in lava.
            if (Information) ShowInformation(player);

            if (HiddenThings)
            {
                player.InfoAccMechShowWires = true;
                player.CanSeeInvisibleBlocks = true;
            }
        }

        /// <summary>
        /// With the inventory open and the game paused, the game looks for the items again in every frame and nothing
        /// else about the player is updated. The inventory is drawn just before the information is.
        /// </summary>
        public void OnDrawInventory()
        {
            if (Information && Main.gamePaused) ShowInformation(Main.LocalPlayer);
        }

        private static void ShowInformation(Player player)
        {
            player.RefreshInfoAccsFromItemType(ItemID.CellPhone);
        }
    }
}
