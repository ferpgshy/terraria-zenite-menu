using Terraria;
using Terraria.GameContent.Creative;

namespace TranscendPlugins.Shared.Places
{
    /// <summary>
    /// Nights for the bosses that need one. It is always night for them in remix worlds, see
    /// <see cref="Main.IsItDay"/>.
    /// </summary>
    public static class Night
    {
        /// <summary>
        /// The clock goes up by one 60 times a second, so a night takes 9 minutes and a day 15. This leaves ten
        /// seconds of it, which is more than the clock can go by in one update however fast time is going.
        /// </summary>
        private const double Last = Main.nightLength - 600.0;

        /// <summary>
        /// Goes straight to dusk, in single player. Having the game go through it, as it does for the Journey mode
        /// power, can also start a Blood Moon or call another boss. The moon, the Angler's quest and everything else
        /// that goes by the day stay as they were.
        /// </summary>
        public static void Start()
        {
            if (Main.netMode != 0) return;

            // A sundial or a moondial only stops at a dawn or a dusk the game goes through.
            if (Main.IsFastForwardingTime())
            {
                Main.fastForwardTimeToDawn = false;
                Main.fastForwardTimeToDusk = false;
                Main.UpdateTimeRate();
            }

            // A boss the game had announced for this night would join the fight.
            WorldGen.spawnEye = false;
            WorldGen.spawnHardBoss = 0;

            // The world can be saved by another thread in between. The start of a day is harmless, and a night that
            // is already longer than it can be would end at once when the world is loaded.
            Main.time = 0.0;
            Main.dayTime = false;
        }

        /// <summary>
        /// Whether there has to be a new night: because it is day, or because there is less of this one left than
        /// there has to be, in updates. Some bosses go by the clock even in remix worlds, where the others never see
        /// the day.
        /// </summary>
        public static bool IsNeeded(bool byTheClock, double least)
        {
            if (byTheClock ? Main.dayTime : Main.IsItDay()) return true;

            return !Main.dayTime && Main.nightLength - Main.time < least && (byTheClock || !Main.remixWorld);
        }

        /// <summary>
        /// Asks the server for dusk, for everyone, through the Journey mode power. It starts whatever comes with a new
        /// night, unless it was night already. Returns false if the server does not allow it. The answer takes a
        /// while, so wait until it is no longer needed.
        /// </summary>
        public static bool AskServer()
        {
            var power = CreativePowerManager.Instance.GetPower<CreativePowers.StartNightImmediately>();

            if (power == null || !CreativePowersHelper.IsAvailableForPlayer(power, Main.myPlayer)) return false;

            power.RequestUse();
            return true;
        }

        /// <summary>
        /// Holds back dawn, in single player, when called at the end of every update of the clock. It goes on by
        /// itself as soon as this is no longer called. The clock is only ever held at this one moment, long after
        /// midnight, when the game does things that should not be repeated.
        /// </summary>
        public static void Hold()
        {
            if (Main.netMode == 0 && !Main.gameMenu && !Main.dayTime && Main.time > Last) Main.time = Last;
        }
    }
}
