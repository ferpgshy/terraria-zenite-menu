using System;
using System.IO;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using TranscendPlugins.Shared.UI;

namespace TranscendPlugins
{
    [PluginDescription("Opens a window in game, on pressing ~, for reading and changing every plugin's " +
                       "settings and hotkeys, switching plugins on and off, and putting any of it back to its " +
                       "default.")]
    public class SettingsMenu : PluginBase, IPluginPreUpdate, IPluginPlayerPreUpdate, IPluginPlayerSpawn, IPluginDrawUI,
        IPluginChatCommand
    {
        [SettingDescription("Opens and closes the settings window.")]
        private readonly HotkeySetting ToggleKey = new Hotkey { Key = Keys.Insert };

        private readonly Panel panel = new Panel();

        /// <summary>
        /// Set by /menu and acted on in the next update, once the game is done closing the chat the command was
        /// typed in.
        /// </summary>
        private bool toggleRequested;

        private bool built;
        private bool reported;

        public SettingsMenu()
        {
            ToggleKey.Value.Action = panel.Toggle;

            panel.ToggleKey = ToggleKey.Value;

            EnabledSetting.Changed += () => { if (!Enabled) panel.Close(); };
        }

        /// <summary>
        /// Runs part of the menu, closing it if something goes wrong. The plugin loader would otherwise switch the
        /// whole menu off until the game was restarted.
        /// </summary>
        private void Try(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                panel.Close();

                if (reported) return;
                reported = true;

                File.AppendAllText("ZeniteMenu.log", DateTime.Now.ToString("s") + " " + ex + Environment.NewLine);
                Main.NewText("O menu teve um erro e foi fechado. Detalhes em ZeniteMenu.log, na pasta do jogo.", 230, 130, 130);
            }
        }

        public void OnPreUpdate()
        {
            // Left until now because every plugin has been loaded by the first update.
            if (!built)
            {
                built = true;
                Try(FeatureList.Build);
            }

            if (toggleRequested)
            {
                toggleRequested = false;
                panel.Toggle();
            }

            Pending.Run();
            Try(panel.Update);
        }

        public bool OnChatCommand(string command, string[] args)
        {
            if (command != "menu") return false;

            toggleRequested = true;
            return true;
        }

        /// <summary>
        /// Runs at the start of the player's own update, which is early enough to take the wheel before the game
        /// spends it on changing the selected item.
        /// </summary>
        public void OnPlayerPreUpdate(Player player)
        {
            if (player.whoAmI != Main.myPlayer) return;

            panel.TakeScrollWheel();
        }

        /// <summary>
        /// Closes the window on the way into a world, for one left open on the way out to the main menu, where the
        /// update hook that would otherwise have closed it is not raised.
        /// </summary>
        public void OnPlayerSpawn(Player player)
        {
            if (player.whoAmI != Main.myPlayer) return;

            panel.Close();
        }

        public void OnDrawUI()
        {
            Try(() =>
            {
                Hud.Draw(panel.Area);
                panel.Draw();
            });
        }
    }
}
