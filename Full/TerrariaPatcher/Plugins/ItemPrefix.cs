using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using Terraria.ID;
using Terraria.Utilities;

namespace TranscendPlugins
{
    [PluginDescription("Every item always rolls its best prefix: Legendary, Godly, Unreal, Mythical or Ruthless to suit " +
                       "the weapon, and a prefix of your choosing on accessories. /prefix also sets the prefix of the item " +
                       "you hold. Works in multiplayer.")]
    public class ItemPrefix : PluginBase, IPluginChatCommand, IPluginItemRollAPrefix
    {
        [SettingDescription("Rolls the best prefix for every item instead of a random one.")]
        private static readonly Setting<bool> EnableFixedPrefixes = false;

        [SettingIds(typeof(PrefixID))]
        [SettingDescription("The prefix every accessory will roll.")]
        private static readonly Setting<int> FixedAccessoryPrefix = PrefixID.Warding;

        private bool keepStats;
		
        public ItemPrefix() : base(toggleKey: Keys.None)
        { }

        private bool Correct(Item item, ref int rolledPrefix)
        {
	        float num = 1f;
	        float num2 = 1f;
	        float num3 = 1f;
	        float num4 = 1f;
	        float num5 = 1f;
	        float num6 = 1f;
	        int num7 = 0;
	        int num8 = 0;
	        int num9 = 0;
	        float num10 = 0;
	        if (!item.TryGetPrefixStatMultipliersForItem(rolledPrefix, out num, out num2, out num3, out num4, out num5, out num6, out num7, out num8, out num9, out num10))
            {
		        if (item.knockBack == 0)
			        rolledPrefix = PrefixID.Demonic;
		        else if (item.damage == 0)
			        rolledPrefix = PrefixID.Rapid;
		        else if (item.useAnimation == 0)
			        rolledPrefix = PrefixID.Godly;
		        else if (item.mana == 0)
			        rolledPrefix = PrefixID.Godly;
		        else
			        return false;
	        }
	        return true;
        }

        public bool OnItemRollAPrefix(Item item, UnifiedRandom random, ref int rolledPrefix, out bool result)
        {
			result = false;
			if (!EnableFixedPrefixes || Shared.Content.Relics.Is(item))
				return false;

	        if (Terraria.GameContent.Prefixes.PrefixLegacy.ItemSets.SwordsHammersAxesPicks[item.type])
	        {
		        rolledPrefix = PrefixID.Legendary;
		        if (!Correct(item, ref rolledPrefix)) return false;
		        result = true;
		        return true;
	        }
	        if (Terraria.GameContent.Prefixes.PrefixLegacy.ItemSets.SpearsMacesChainsawsDrillsPunchCannon[item.type])
	        {
		        rolledPrefix = PrefixID.Godly;
		        if (!Correct(item, ref rolledPrefix)) return false;
		        result = true;
		        return true;
	        }
	        if (Terraria.GameContent.Prefixes.PrefixLegacy.ItemSets.GunsBows[item.type])
	        {
		        rolledPrefix = PrefixID.Unreal;
		        if (!Correct(item, ref rolledPrefix)) return false;
		        result = true;
		        return true;
	        }
	        if (Terraria.GameContent.Prefixes.PrefixLegacy.ItemSets.Magic[item.type])
	        {
		        rolledPrefix = PrefixID.Mythical;
		        if (!Correct(item, ref rolledPrefix)) return false;
		        result = true;
		        return true;
	        }
	        if (Terraria.GameContent.Prefixes.PrefixLegacy.ItemSets.Summon[item.type])
	        {
		        rolledPrefix = PrefixID.Ruthless;
		        if (!Correct(item, ref rolledPrefix)) return false;
		        result = true;
		        return true;
	        }
            if (Terraria.GameContent.Prefixes.PrefixLegacy.ItemSets.BoomerangsChakrams[item.type])
	        {
		        rolledPrefix = PrefixID.Godly;
		        if (!Correct(item, ref rolledPrefix)) return false;
		        result = true;
		        return true;
	        }
	        if (Terraria.GameContent.Prefixes.PrefixLegacy.ItemSets.ItemsThatCanHaveLegendary2[item.type])
	        {
		        rolledPrefix = PrefixID.Legendary2;
		        if (!Correct(item, ref rolledPrefix)) return false;
		        result = true;
		        return true;
	        }
	        if (item.IsAPrefixableAccessory())
	        {
		        rolledPrefix = FixedAccessoryPrefix;
		        result = true;
		        return true;
	        }
			
	        return false;
        }

        public bool OnChatCommand(string command, string[] args)
        {
            if (command != "prefix") return false;

            var option = args.Length > 0 ? args[0].ToLower() : "";

            if (args.Length < 1 || option == "help" || option == "ajuda")
            {
                Main.NewText("Como usar:");
                Main.NewText("   /prefix nome");
                Main.NewText("   /prefix ID");
                Main.NewText("   /prefix manter (mantém ou limpa as outras mudanças do item)");
                Main.NewText("   /prefix ajuda");
                Main.NewText("Exemplo:");
                Main.NewText("   /prefix Mítico");
                return true;
            }

            if (option == "keep" || option == "manter")
            {
                keepStats = !keepStats;
                Main.NewText("Trocar o prefixo agora " + (keepStats ? "mantém" : "limpa") + " as outras mudanças do item.");
                return true;
            }

            // get item on cursor, if nothing there, get hotbar item
            var item = Main.mouseItem;
            if (item.type == 0)
            {
                var player = Main.player[Main.myPlayer];
                item = player.inventory[player.selectedItem];
                if (item.type == 0)
                {
                    Main.NewText("Segure um item primeiro.");
                    return true;
                }
            }


            int prefixId;
            if (!int.TryParse(args[0], out prefixId))
            {
                // The game writes some of the names between brackets.
                var wanted = Shared.UI.PtBr.Fold(string.Join(" ", args)).Trim('(', ')');

                for (int i = 1; i < Lang.prefix.Length; i++)
                {
                    if (Shared.UI.PtBr.Fold(Lang.prefix[i].Value).Trim('(', ')') == wanted)
                    {
                        prefixId = i;
                        break;
                    }
                }
                if (prefixId == 0)
                {
                    Main.NewText("Prefixo não encontrado.");
                    return true;
                }
            }

            // A relic of the Zênite is its prefix: changing it would turn it back into the plain item.
            if (Shared.Content.Relics.Is(item))
            {
                Main.NewText("Relíquias Zênite não mudam de prefixo.");
                return true;
            }

            if (!keepStats)
            {
                // Clone item (preserve stack/favorited)
                var stack = item.stack;
                bool favorited = item.favorited;
                item.netDefaults(item.type);
                item.stack = stack;
                item.favorited = favorited;
            }

            if (prefixId != 0 && !item.Prefix(prefixId))
                Main.NewText("Este item não pode ter esse prefixo.");
            else
                Main.NewText("Prefixo do item alterado!");

            return true;
        }
    }
}
