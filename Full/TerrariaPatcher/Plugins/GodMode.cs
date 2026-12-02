using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using Terraria.DataStructures;

namespace ZeromaruPlugins
{
    [PluginDescription("Invincibility, on a hotkey. DemiGod stops you dying but still lets you take damage, God keeps your " +
                       "health, mana and breath topped up and ignores damage entirely.")]
    public class GodMode : PluginBase, IPluginUpdate, IPluginPlayerHurt, IPluginPlayerKillMe
    {
        private enum Modes
        {
            Off = 0,
            DemiGod = 1,
            God = 2
        }

        private static readonly Setting<Modes> Mode = Modes.Off;

        private static readonly HotkeySetting GodKey = new Hotkey { Action = () => Switch(Modes.God) };
        private static readonly HotkeySetting DemiGodKey = new Hotkey { Action = () => Switch(Modes.DemiGod) };

        /// <summary>
        /// Switches a mode on, or off if it was already on. Either way the other one is off.
        /// </summary>
        private static void Switch(Modes mode)
        {
            Mode.Value = Mode.Value == mode ? Modes.Off : mode;

            Main.NewText(TranscendPlugins.Shared.UI.PtBr.Option(mode.ToString()) + ": " +
                         (Mode.Value == mode ? "ligado" : "desligado"), 170, 170, 170);
        }

        public void OnUpdate()
        {
            if (Mode.Value != Modes.God) return;

            Player.statLife = Player.statLifeMax2;
            Player.statMana = Player.statManaMax2;
            Player.breath = Player.breathMax + 1;
            Player.noFallDmg = true;
            Player.immune = true;
            Player.immuneTime = 10;
            Player.immuneAlpha = 0;
        }

        public bool OnPlayerHurt(Player player, PlayerDeathReason damageSource, int damage, int hitDirection, bool pvp, bool quiet, bool crit, int cooldownCounter, bool dodgeable, out double result)
        {
            result = 0.0;
            return player.whoAmI == Main.myPlayer && Mode.Value == Modes.God;
        }

        public bool OnPlayerKillMe(Player player, PlayerDeathReason damageSource, double dmg, int hitDirection, bool pvp)
        {
            if (player.whoAmI != Main.myPlayer || Mode.Value == Modes.Off) return false;

            // A server is told how much life the player has, and takes them for dead when there is none.
            if (player.statLife < 1) player.statLife = 1;

            return true;
        }
    }
}
