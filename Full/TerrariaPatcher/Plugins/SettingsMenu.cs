using System;
using System.IO;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using TranscendPlugins.Shared;
using TranscendPlugins.Shared.Quests;
using TranscendPlugins.Shared.Recipes;
using TranscendPlugins.Shared.UI;

namespace TranscendPlugins
{
    [PluginDescription("Opens a window in game, on pressing ~, for reading and changing every plugin's " +
                       "settings and hotkeys, switching plugins on and off, and putting any of it back to its " +
                       "default.")]
    public class SettingsMenu : PluginBase, IPluginPreUpdate, IPluginPlayerPreUpdate, IPluginPlayerSpawn, IPluginDrawUI,
        IPluginChatCommand, IPluginInitialize, IPluginUpdate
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

            // The loader's updates stop at the title screen; the game's own tick comes there too.
            var tick = typeof(Main).GetEvent("OnTickForThirdPartySoftwareOnly");
            if (tick != null) tick.AddEventHandler(null, new Action(InMenu));
        }

        /// <summary>
        /// At the title screen: looks for a new version, and closes the game for the installer once out of the world.
        /// </summary>
        private void InMenu()
        {
            if (Main.dedServ || ServerLink.IsServer || !Main.gameMenu || Main.showSplash) return;

            try
            {
                ModUpdate.Update();
            }
            catch (Exception ex)
            {
                if (reported) return;
                reported = true;

                try { File.AppendAllText("ZeniteMenu.log", DateTime.Now.ToString("s") + " " + ex + Environment.NewLine); }
                catch { }
            }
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

        /// <summary>
        /// Reads the recipes for the book before any world is entered, while no plugin has changed them.
        /// </summary>
        public void OnInitialize()
        {
            if (ServerLink.IsServer)
            {
                ServerLink.Start();
                return;
            }

            Try(RecipeIndex.Build);
        }

        public void OnPreUpdate()
        {
            // Inside the server there is nobody to show a menu to.
            if (ServerLink.IsServer) return;

            // Left until now because every plugin has been loaded by the first update.
            if (!built)
            {
                built = true;
                Try(FeatureList.Build);
            }

#if !LIGHT
            // The Full's Legit mode, kept from the last game or just switched.
            Try(LegitMode.Update);
#endif

            if (toggleRequested)
            {
                toggleRequested = false;
                panel.Toggle();
            }

            // The button in the Zênite's settings window.
            if (Shared.UI.Game.GameOptions.OpenZeniteMenu)
            {
                Shared.UI.Game.GameOptions.OpenZeniteMenu = false;
                if (!panel.IsOpen) panel.Toggle();
            }

            Pending.Run();
            Try(ModUpdate.Update);
            Try(TellOutdated);
            Try(panel.Update);
            if (QuestsOn) Try(QuestState.Update);


            // Twice a second is soon enough to undo a hotkey.
            if (!Main.gameMenu && IsHeldBack && ++lockTicks % 30 == 0) Try(KeepLockedOff);
        }

        private int lockTicks;
        private bool toldOutdated;

        /// <summary>
        /// Whether the menu's functions stay off: on an old version, until it is updated, and in the full version,
        /// until it is bought.
        /// </summary>
        private static bool IsHeldBack
        {
            get
            {
#if LIGHT
                return ModUpdate.IsOutdated;
#else
                return ModUpdate.IsOutdated || FullLock.IsLocked;
#endif
            }
        }

        /// <summary>
        /// Nothing stays on, whichever way it was turned on: a hotkey, or settings left from before. Only the crafting
        /// window, which the game itself has, is left alone.
        /// </summary>
        private static void KeepLockedOff()
        {
            foreach (var feature in FeatureList.Active())
                if (feature.Blocked == null && (feature.Plugin == null || feature.Plugin.GetType().Name != "CraftingWindow"))
                    feature.Set(false);

            if (StorageView.Automatic) StorageView.Automatic = false;
        }

        /// <summary>
        /// An old version says so on entering a world, and opens the window to update, once each time.
        /// </summary>
        private void TellOutdated()
        {
            if (Main.gameMenu)
            {
                toldOutdated = false;
                return;
            }

            if (toldOutdated || !ModUpdate.IsOutdated || Main.LocalPlayer == null || Main.LocalPlayer.whoAmI != Main.myPlayer) return;

            toldOutdated = true;
            Main.NewText("Zênite: saiu a versão " + ModUpdate.Newest + " (você tem a " + ModUpdate.Version +
                         "). O mod fica desligado até atualizar. Aperte Insert para atualizar com um clique.", 255, 200, 80);
            if (!panel.IsOpen) panel.Toggle();
        }


        /// <summary>
        /// Inside the server, does what the host asks for. The loader skips the earlier update hook there.
        /// </summary>
        public void OnUpdate()
        {
            ServerLink.Serve();
        }

        public bool OnChatCommand(string command, string[] args)
        {
            if (command != "menu") return false;

            // The recipe book's key and command, which open the menu on it.
            if (args.Length >= 2 && args[0] == "receitas")
            {
                var wanted = args.Length > 2 ? string.Join(" ", args, 2, args.Length - 2) : "";

                Try(() =>
                {
                    int type;
                    if (args[1] == "id" && int.TryParse(wanted, out type)) GuideView.Instance.OpenRecipe(type);
                    else GuideView.Instance.FindRecipe(wanted);

                    Panel.Request(RecipeView.TabId);
                });

                return true;
            }

            // The Pilha Rápida's command, which opens its window.
            if (args.Length >= 1 && args[0] == "pilha")
            {
                Try(StorageWindow.Open);
                return true;
            }

            // The base's protection, whose window is kept here.
            if (args.Length >= 1 && args[0] == "protecao")
            {
                Panel.Request("construir");
                return true;
            }

            // The quests' command, which opens the menu on them.
            if (args.Length >= 1 && args[0] == "missoes")
            {
                Try(QuestWindow.Toggle);
                return true;
            }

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
            QuestWindow.TakeScrollWheel();
            StorageWindow.TakeScrollWheel();
        }

        private static bool IsOn(string plugin)
        {
            var found = Loader.GetPlugin(plugin);
            return found != null && found.Enabled;
        }

        /// <summary>
        /// The quests live in this menu's code, but only show while their own plugin is on.
        /// </summary>
        private static bool QuestsOn
        {
            get
            {
                var quests = Loader.GetPlugin("Quests");
                return quests != null && quests.Enabled;
            }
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
                // With the Zênite's HUD the quest goes first, under the minimap, and the list under it. With the menu
                // open, the game behind it is darkened and those cards wait, as the Zênite's other screens do.
                var hud = Shared.UI.Game.GameHud.On;
                if (hud && panel.IsOpen) Gui.Fill(new Microsoft.Xna.Framework.Rectangle(0, 0, Main.screenWidth, Main.screenHeight), new Microsoft.Xna.Framework.Color(10, 6, 22) * 0.6f);
                if (QuestsOn && hud && !panel.IsOpen) QuestTracker.Draw(panel.Area);
                if (!hud || !panel.IsOpen) Hud.Draw(panel.Area);

                if (QuestsOn)
                {
                    if (!Shared.UI.Game.GameHud.On) QuestTracker.Draw(panel.Area);
                    QuestWindow.Draw(panel.IsOpen);
                }

                if (IsOn("ChestStacker")) StorageView.Draw(panel.IsOpen);
                if (IsOn("BaseGuard")) GuardView.Draw(panel.IsOpen);
                if (!panel.IsOpen) TrashPicker.Draw();

                panel.Draw();
            });
        }
    }
}
