using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;

namespace TranscendPlugins
{
    [PluginDescription("Adds a recipe book to the menu, under Receitas: every item, what it is made of, where it is " +
                       "made and what it goes into. A key opens it on the item under the mouse, and /receita looks an " +
                       "item up by name.")]
    public class RecipeBook : PluginBase, IPluginChatCommand
    {
        [SettingDescription("Opens the recipe book on the item under the mouse.")]
        private readonly HotkeySetting LookUpKey = new Hotkey();

        public RecipeBook() : base(true, Keys.None)
        {
            LookUpKey.Value.Action = LookUp;
        }

        private static void LookUp()
        {
            var item = Main.HoverItem;

            if (item == null || item.IsAir)
            {
                Main.NewText("Livro de receitas: deixe o mouse sobre um item e aperte a tecla.", 230, 190, 110);
                return;
            }

            Open("id", item.type.ToString());
        }

        public bool OnChatCommand(string command, string[] args)
        {
            if (command != "receita" && command != "receitas") return false;

            Open("busca", string.Join(" ", args));
            return true;
        }

        /// <summary>
        /// Hands the request to the menu through its chat command. The menu draws its own copy of the book, which is
        /// a different one from this plugin's when the plugins could not be compiled together.
        /// </summary>
        private static void Open(string how, string what)
        {
            var menu = Loader.GetPlugin("SettingsMenu") as IPluginChatCommand;

            if (menu == null || !((PluginBase) menu).Enabled)
            {
                Main.NewText("Livro de receitas: o menu está desligado.", 230, 190, 110);
                return;
            }

            menu.OnChatCommand("menu", new[] { "receitas", how, what });
        }
    }
}
