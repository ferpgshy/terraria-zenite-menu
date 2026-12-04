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

    public class ChestStacker : PluginBase, IPluginChatCommand, IPluginPreUpdate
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
