using PluginLoader;
using Terraria;
using Terraria.ID;
using TranscendPlugins.Shared;

namespace Ruffi123456789Plugins
{
    [PluginDescription("Spawns any item with /item by id or name, with an optional count, and finds an item's id with " +
                       "/item search.")]
    public class ItemSpawner : PluginBase, IPluginChatCommand
    {
        private static IdLookup items;

        private static IdLookup Items
        {
            get { return items ?? (items = new IdLookup(typeof(ItemID))); }
        }

        public bool OnChatCommand(string command, string[] args)
        {
            if (command != "item") return false;

            var option = args.Length > 0 ? args[0].ToLower() : "";

            if (args.Length < 1 || option == "help" || option == "ajuda")
            {
                Main.NewText("Como usar:");
                Main.NewText("  /item ID [quantidade]");
                Main.NewText("  /item nome [quantidade]");
                Main.NewText("  /item buscar nome");
                Main.NewText("Exemplos:");
                Main.NewText("  /item 123");
                Main.NewText("  /item 85 5");
                Main.NewText("  /item Flecha de Madeira 100");
                Main.NewText("  /item buscar flecha");
                return true;
            }

            if (option == "search" || option == "buscar")
            {
                if (args.Length < 2)
                {
                    Main.NewText("Como usar: /item buscar nome");
                    return true;
                }

                IdLookup.Report(Items.Search(string.Join(" ", args, 1, args.Length - 1)), "itens");
                return true;
            }

            string name;
            int count;
            if (!IdLookup.TryReadNameAndCount(args, out name, out count))
            {
                Main.NewText("Quantidade inválida.");
                return true;
            }

            int itemId;
            if (!int.TryParse(name, out itemId) && !Items.TryGetId(name, out itemId))
            {
                Main.NewText("Item não encontrado. Para procurar, use /item buscar nome");
                return true;
            }

            Main.player[Main.myPlayer].QuickSpawnItem(null, itemId, count);
            return true;
        }
    }
}
