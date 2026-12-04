using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using TranscendPlugins.Shared;
using Terraria.GameContent.Creative;
using Terraria.GameContent.NetModules;
using Terraria.Net;

namespace TranscendPlugins
{
    [PluginDescription("Starts and stops rain and slime rain on demand with a hotkey. In multiplayer only /chuva works " +
                       "for rain, because it changes for everyone. It goes through the Journey mode power, which a " +
                       "server can lock with a journeypermission_ line in serverconfig.txt. Slime rain can be started " +
                       "there, as a request to the server, but not stopped.")]
    public class Weather : PluginBase, IPluginChatCommand
    {
        private static readonly HotkeySetting ToggleRain = new Hotkey { Action = PressRainKey };
        private static readonly HotkeySetting ToggleSlimeRain = new Hotkey { Action = ToggleSlimeRaining };

        /// <summary>
        /// What asks the server to start slime rain, through message 61. There is no request for stopping it.
        /// </summary>
        private const int RequestSlimeRain = -19;

        /// <summary>
        /// On a server it rains for everyone, so a key pressed by accident does not change that there.
        /// </summary>
        private static void PressRainKey()
        {
            if (Main.netMode == 0) ToggleRaining();
            else Main.NewText("No multiplayer, mude a chuva pelo menu.");
        }

        public bool OnChatCommand(string command, string[] args)
        {
            if (command != "chuva") return false;

            ToggleRaining();
            return true;
        }

        private static void ToggleRaining()
        {
            if (Main.netMode != 0)
            {
                AskForRain(Main.raining ? 0f : 0.6f);
                return;
            }

            if (Main.raining)
            {
                Main.StopRain();
                Main.NewText("A chuva parou.");
            }
            else
            {
                Main.StartRain();
                Main.NewText("A chuva começou.");
            }
        }

        /// <summary>
        /// Asks through the Journey mode power, where none at all stops the rain. A server takes it from anyone in any
        /// kind of world unless its settings say otherwise, and does not save it.
        /// </summary>
        private static void AskForRain(float strength)
        {
            var power = CreativePowerManager.Instance.GetPower<CreativePowers.ModifyRainPower>();

            if (power == null || !CreativePowersHelper.IsAvailableForPlayer(power, Main.myPlayer))
            {
                Main.NewText("O servidor não deixa mudar o clima.");
                return;
            }

            var packet = NetCreativePowersModule.PreparePacket(power.PowerId, sizeof(float));
            packet.Writer.Write(strength);
            NetManager.Instance.SendToServerOrLoopback(packet);

            Main.NewText("Pedido para mudar a chuva enviado ao servidor.");
        }

        private static void ToggleSlimeRaining()
        {
            if (ServerLink.Forward("Weather", "ToggleSlimeRain")) return;

            if (Main.netMode == 1)
            {
                if (Main.slimeRain)
                {
                    Main.NewText("Só o servidor pode parar a Chuva de Geleias.");
                    return;
                }

                NetMessage.SendData(61, -1, -1, null, Main.myPlayer, RequestSlimeRain, 0f, 0f, 0, 0, 0);
                return;
            }

            if (Main.slimeRain)
            {
                Main.StopSlimeRain();
                Main.NewText("A Chuva de Geleias parou.");
            }
            else
            {
                Main.StartSlimeRain();
                Main.NewText("A Chuva de Geleias começou.");
            }
        }
    }
}
