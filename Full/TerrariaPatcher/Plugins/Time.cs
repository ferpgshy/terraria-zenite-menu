using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using Terraria.GameContent.Creative;

namespace TranscendPlugins
{
    [PluginDescription("Sets the time of day from a hotkey or /time. The Night and Day hotkeys jump to midnight and noon, " +
                       "or to dusk and dawn while holding Control. In multiplayer only /time works, because it changes the " +
                       "time for everyone. It goes through the Journey mode powers, which a server can lock with a " +
                       "journeypermission_ line in serverconfig.txt.")]
    public class Time : PluginBase, IPluginChatCommand
    {
        public Time() : base(enabledByDefault: false)
        { }

        private static readonly HotkeySetting Night = new Hotkey
        {
            Key = Keys.OemComma,
            IgnoreModifierKeys = true,
            Action = () => PressKey(Loader.IsControlModifierKeyDown() ? "dusk" : "midnight")
        };

        private static readonly HotkeySetting Day = new Hotkey
        {
            Key = Keys.OemPeriod,
            IgnoreModifierKeys = true,
            Action = () => PressKey(Loader.IsControlModifierKeyDown() ? "dawn" : "noon")
        };

        /// <summary>
        /// On a server the time changes for everyone, so a key pressed by accident does not do it there.
        /// </summary>
        private static void PressKey(string time)
        {
            if (Main.netMode == 0) ChangeTime(time);
            else Main.NewText("No multiplayer, mude a hora pelos botões do menu.");
        }

        private static void ChangeTime(string time)
        {
            if (Main.netMode != 0)
            {
                AskServer(time);
                return;
            }

            switch (time.ToLower())
            {
                case "dusk":
                case "entardecer":
                    Main.dayTime = true;
                    Main.time = 54001.0; // 7:30 PM (dusk), triggers all night time events
                    Main.NewText("A hora mudou para o entardecer.");
                    break;
                case "midnight":
                case "meia-noite":
                    Main.dayTime = false;
                    Main.time = 16200.0; // 12:00 AM (midnight)
                    Main.NewText("A hora mudou para meia-noite.");
                    break;
                case "dawn":
                case "amanhecer":
                    Main.dayTime = false;
                    Main.time = 32401.0; // 4:30 AM (dawn), triggers all day time events
                    Main.NewText("A hora mudou para o amanhecer.");
                    break;
                case "noon":
                case "meio-dia":
                    Main.dayTime = true;
                    Main.time = 27000.0; // 12:00 PM (noon)
                    Main.NewText("A hora mudou para meio-dia.");
                    break;
            }
        }

        /// <summary>
        /// Asks through the Journey mode powers, which a server takes from anyone in any kind of world unless its
        /// settings say otherwise. It goes through dawn or dusk on the way, so nothing that starts with them is
        /// skipped.
        /// </summary>
        private static void AskServer(string time)
        {
            var powers = CreativePowerManager.Instance;
            CreativePowers.ASharedButtonPower power;

            switch (time.ToLower())
            {
                case "dusk":
                case "entardecer":
                    power = powers.GetPower<CreativePowers.StartNightImmediately>();
                    break;
                case "midnight":
                case "meia-noite":
                    power = powers.GetPower<CreativePowers.StartMidnightImmediately>();
                    break;
                case "dawn":
                case "amanhecer":
                    power = powers.GetPower<CreativePowers.StartDayImmediately>();
                    break;
                case "noon":
                case "meio-dia":
                    power = powers.GetPower<CreativePowers.StartNoonImmediately>();
                    break;
                default:
                    return;
            }

            if (power == null || !CreativePowersHelper.IsAvailableForPlayer(power, Main.myPlayer))
            {
                Main.NewText("O servidor não deixa mudar a hora.");
                return;
            }

            power.RequestUse();
            Main.NewText("Pedido para mudar a hora enviado ao servidor.");
        }

        public bool OnChatCommand(string command, string[] args)
        {
            if (command != "time") return false;

            if (args.Length != 1 || args[0].ToLower() == "help" || args[0].ToLower() == "ajuda")
            {
                Main.NewText("Como usar:");
                Main.NewText("   /time amanhecer");
                Main.NewText("   /time meio-dia");
                Main.NewText("   /time meia-noite");
                Main.NewText("   /time entardecer");
                Main.NewText("   /time ajuda");
                return true;
            }

            ChangeTime(args[0]);
            return true;
        }
    }
}
