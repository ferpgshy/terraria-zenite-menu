using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using TranscendPlugins.Shared.Storage;

namespace TranscendPlugins
{
    [PluginDescription("Keeps chests for kinds of item and puts the inventory away in them with one button, into " +
                       "the chests nearby, as far as the game's own button for nearby chests reaches. Set up from the " +
                       "open inventory.")]

    public class ChestStacker : PluginBase, IPluginChatCommand, IPluginPreUpdate, IPluginPlayerPreUpdate, IPluginPlaySound
    {
        private static uint lastPrune;

        public ChestStacker() : base(true, Keys.None)
        {
        }

        public bool OnChatCommand(string command, string[] args)
        {
            if (command != "pilharapida" && command != "pilha") return false;

            if (args.Length > 0 && args[0] == "depositar")
            {
                Depositor.DepositAll(Main.LocalPlayer, true);
                return true;
            }

            // The menu keeps the window, so it is the one that opens it.
            var menu = Loader.GetPlugin("SettingsMenu") as IPluginChatCommand;
            if (menu != null) menu.OnChatCommand("menu", new[] { "pilha" });
            return true;
        }

        /// <summary>
        /// Online, a chest asked for is filled here, between the game reading it and the game closing it for being
        /// out of reach.
        /// </summary>
        public void OnPlayerPreUpdate(Player player)
        {
            if (player.whoAmI == Main.myPlayer && !Main.gameMenu) Depositor.OnLocalPlayerPreUpdate(player);
        }

        /// <summary>
        /// Chests opened only to be filled make no sound, as the game's own button for nearby chests makes none.
        /// </summary>
        public bool OnPlaySound(int type, int x, int y, int style)
        {
            return Depositor.IsOpening && (type == 10 || type == 11 || type == 12);
        }

        public void OnPreUpdate()
        {
            if (Main.gameMenu || Main.dedServ) return;

            Depositor.Update();

            // A chest that was broken stops being kept for its kind.
            if (Main.GameUpdateCount - lastPrune > 120)
            {
                lastPrune = Main.GameUpdateCount;
                ChestLinks.Prune();
            }
        }
    }
}
