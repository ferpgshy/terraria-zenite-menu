using System;
using PluginLoader;
using Terraria;

namespace TranscendPlugins
{
    [PluginDescription("Makes every resident charge the lowest price happiness allows, however happy they are. Works " +
                       "in multiplayer.")]
    public class HappyResidents : PluginBase, IPluginPlayerUpdate
    {
        /// <summary>
        /// The least that happiness can bring prices down to, see ShopHelper.LimitAndRoundMultiplier.
        /// </summary>
        private const float BestPrice = 0.75f;

        public HappyResidents() : base(enabledByDefault: false)
        { }

        /// <summary>
        /// The price is worked out once, when the conversation starts, and is forgotten when it ends.
        /// </summary>
        public void OnPlayerUpdate(Player player)
        {
            if (player.whoAmI != Main.myPlayer || player.talkNPC < 0) return;

            player.currentShoppingSettings.PriceAdjustment =
                Math.Min(player.currentShoppingSettings.PriceAdjustment, BestPrice);
        }
    }
}
