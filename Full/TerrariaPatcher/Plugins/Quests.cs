using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;

namespace TranscendPlugins
{
    [PluginDescription("Adds quests, in a window opened from a slot beside the hotbar: a story from the first day to the Moon Lord and side " +
                       "quests, reached on their own as the game goes, each with a reward to pick up. /missoes opens them.")]
    public class Quests : PluginBase, IPluginChatCommand
    {
        public Quests() : base(true, Keys.None)
        {
        }

        public bool OnChatCommand(string command, string[] args)
        {
            if (command != "missoes" && command != "missao" && command != "missões" && command != "missão") return false;

            // The menu keeps and draws the quests, so it is the one that opens them.
            var menu = Loader.GetPlugin("SettingsMenu") as IPluginChatCommand;

            if (menu == null || !((PluginBase) menu).Enabled)
            {
                Main.NewText("Missões: o menu está desligado.", 230, 190, 110);
                return true;
            }

            menu.OnChatCommand("menu", new[] { "missoes" });
            return true;
        }
    }
}
