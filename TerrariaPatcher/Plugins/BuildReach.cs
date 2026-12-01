using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;

namespace TranscendPlugins
{
    [PluginDescription("Lets you mine and build from further away, on top of whatever the game already gives you, so " +
                       "the Journey mode Increased Placement Range power and reach accessories still count.")]
    public class BuildReach : PluginBase, IPluginPlayerUpdateBuffs
    {
        [SettingRange(1, 300)]
        [SettingDescription("Additional tiles of block reach.")]
        private static readonly Setting<int> ExtraBlocks = 100;

        public BuildReach() : base(toggleKey: Keys.None)
        { }

        public void OnPlayerUpdateBuffs(Player player)
        {
            if (player.whoAmI != Main.myPlayer) return;

            // Player.ResetEffects has just put the block reach back to its base for this frame, the Journey mode
            // Increased Placement Range power included, and Player.UpdateEquips adds the reach accessories after
            // this runs, so adding here leaves both of them worth what the game says they are worth.
            Player.tileRangeX += ExtraBlocks;
            Player.tileRangeY += ExtraBlocks;
        }
    }
}
