using System.Collections.Generic;
using PluginLoader;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;

namespace TranscendPlugins
{
    [PluginDescription("Gives you the damage and the defense of every enemy banner, as if they were all near you. How " +
                       "much that is stays up to the game and the difficulty of the world. Does nothing while you " +
                       "have PvP on. Works on a server.")]
    public class AllBanners : PluginBase, IPluginPlayerPreUpdate, IPluginUpdate
    {
        /// <summary>
        /// The banners that are not really there.
        /// </summary>
        private readonly List<int> added = new List<int>();

        public AllBanners() : base(enabledByDefault: false)
        { }

        public void OnPlayerPreUpdate(Player player)
        {
            if (player != Main.LocalPlayer || player.hostile) return;

            var nearby = Main.PlayerSceneMetrics.NPCBannerBuff;

            // The first one stands for enemies without a banner.
            for (var banner = 1; banner < nearby.Length; banner++)
            {
                if (nearby[banner] || !HasEffect(banner)) continue;

                nearby[banner] = true;
                added.Add(banner);
            }
        }

        /// <summary>
        /// Takes them away again once every hit of the update has been dealt, so that the icon of a banner that
        /// really is nearby does not list all of them.
        /// </summary>
        public void OnUpdate()
        {
            foreach (var banner in added) Main.PlayerSceneMetrics.NPCBannerBuff[banner] = false;

            added.Clear();
        }

        /// <summary>
        /// Whether a banner does anything. The game itself leaves out the ones that do not.
        /// </summary>
        private static bool HasEffect(int banner)
        {
            var item = BannerSystem.BannerToItem(banner);

            return item > 0 && item < ItemID.Sets.BannerStrength.Length && ItemID.Sets.BannerStrength[item].Enabled;
        }
    }
}
