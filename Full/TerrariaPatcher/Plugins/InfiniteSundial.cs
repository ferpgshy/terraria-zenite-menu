using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;

namespace TranscendPlugins
{
    [PluginDescription("Removes the Enchanted Sundial's and Enchanted Moondial's cooldowns, so you can skip to the next " +
                       "day or night as often as you like. Single player only.")]
    public class InfiniteSundial : PluginBase, IPluginUpdate
    {
        public InfiniteSundial() : base(false, Keys.None)
        { }

        public void OnUpdate()
        {
            if (Main.netMode == 1) return;

            var waited = Main.sundialCooldown != 0 || Main.moondialCooldown != 0;

            Main.sundialCooldown = 0;
            Main.moondialCooldown = 0;

            // The players only find out with the rest of the world.
            if (waited && Main.netMode == 2) NetMessage.SendData(7);
        }
    }
}
