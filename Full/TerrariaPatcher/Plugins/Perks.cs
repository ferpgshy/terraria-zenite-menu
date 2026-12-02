using System;
using PluginLoader;
using Terraria;
using Terraria.ID;

namespace TranscendPlugins
{
#if LIGHT
    [PluginDescription("Shows without any items what some of them are carried around for. Information shows " +
                       "everything the Cell Phone does, and HiddenThings shows wires and echo blocks.")]
#else
    [PluginDescription("Gives you without any items what some of them are carried around for. Information shows " +
                       "everything the Cell Phone does, HiddenThings shows wires and echo blocks, MaximumLuck keeps " +
                       "your luck as high as it goes and BetterFishing adds fishing power, which makes fish bite " +
                       "sooner and better ones bite more, on a line that never breaks. Works on a server, which is " +
                       "told about the luck. Luck also changes damage, so it is left alone while you have PvP on.")]
#endif
    public class Perks : PluginBase, IPluginPlayerUpdateBuffs, IPluginPlayerUpdateEquips, IPluginDrawInventory
    {
        [SettingDescription("Whether you see everything the Cell Phone shows.")]
        private static readonly Setting<bool> Information = false;

        [SettingDescription("Whether you see wires and echo blocks.")]
        private static readonly Setting<bool> HiddenThings = false;

#if !LIGHT
        [SettingDescription("Whether your luck is always as high as it goes.")]
        private static readonly Setting<bool> MaximumLuck = false;

        [SettingDescription("Whether you have more fishing power and a line that never breaks.")]
        private static readonly Setting<bool> BetterFishing = false;

        [SettingRange(10, MostFishingPower)]
        [SettingDescription("How much fishing power is added. About 1000 gets a bite almost at once.")]
        private static readonly Setting<int> FishingPower = 100;

        [SettingDescription("Whether BetterFishing also lets you fish in lava with any fishing pole.")]
        private static readonly Setting<bool> LavaFishing = false;

        /// <summary>
        /// The game rolls for good luck against this and never needs more than 1. All the bad luck there is adds up
        /// to a little over 1, so this is enough on top of any of it.
        /// </summary>
        private const float ExtraLuck = 3f;

        private const int MostFishingPower = 1000;

        /// <summary>
        /// The player whose luck the server was last told is raised, or null when it is not. Kept as the player
        /// rather than as a flag because every time a world is entered it is with a new one.
        /// </summary>
        private Player lucky;

        public Perks() : base(enabledByDefault: false)
        {
            EnabledChanged += OnEnabledChanged;
        }

        private void OnEnabledChanged()
        {
            if (!Enabled) TellServer(null);
        }
#else
        public Perks() : base(enabledByDefault: false)
        { }
#endif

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
#if !LIGHT

            if (BetterFishing)
            {
                player.fishingSkill += Math.Max(0, Math.Min(FishingPower.Value, MostFishingPower));
                player.accFishingLine = true;
                if (LavaFishing) player.accLavaFishing = true;
            }

            var raised = MaximumLuck && !player.hostile;
            if (raised) player.equipmentBasedLuckBonus += ExtraLuck;

            TellServer(raised ? player : null);
#endif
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
#if !LIGHT

        /// <summary>
        /// Has the game tell the server about the player's luck, which it does soon after the hook for equipment, when
        /// that is not what the server was last told. The server is the one that rolls for drops and spawns, and it
        /// only knows about luck from equipment what it is told.
        /// </summary>
        private void TellServer(Player raised)
        {
            if (ReferenceEquals(raised, lucky)) return;

            var told = raised ?? lucky;
            lucky = raised;

            told.luckNeedsSync = true;
        }
#endif
    }
}
