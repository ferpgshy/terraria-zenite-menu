using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using PluginLoader;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// The names of the plugins and of their settings, in Brazilian Portuguese and using the words Terraria's own
    /// translation uses. Kept apart from the plugins so that they can be updated without losing it.
    /// </summary>
    public static class PtBr
    {
        private static readonly Dictionary<string, string> plugins =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Labels and tooltips, by "Plugin.Setting".
        /// </summary>
        private static readonly Dictionary<string, string[]> settings =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, string> options = new Dictionary<string, string>
        {
            { "Off", "Desligado" },
            { "DemiGod", "Imortal" },
            { "God", "Invencível" },
            { "Home", "Casa" },
            { "LeftOcean", "Oceano esquerdo" },
            { "RightOcean", "Oceano direito" },
            { "Hell", "Submundo" },
            { "Random", "Aleatório" },
            { "Journey", "Jornada" },
            { "Classic", "Clássico" },
            { "Expert", "Perito" },
            { "Master", "Mestre" }
        };

        /// <summary>
        /// Terraria's own controls, by the name the plugin loader reports them under.
        /// </summary>
        private static readonly Dictionary<string, string> controls =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Up", "Para Cima" }, { "Down", "Para Baixo" }, { "Left", "Esquerda" }, { "Right", "Direita" },
            { "Jump", "Pular" }, { "Throw", "Jogar Fora" }, { "Inventory", "Inventário" }, { "Grapple", "Prender" },
            { "Smart Select", "Selecionar Automaticamente" }, { "Smart Cursor", "Cursor Inteligente" },
            { "Quick Mount", "Montaria Rápida" }, { "Quick Heal", "Cura Rápida" }, { "Quick Mana", "Mana Rápida" },
            { "Quick Buff", "Bônus Rápido" }, { "Map Full", "Mapa em tela cheia" }, { "Map Style", "Estilo do mapa" },
            { "Map Zoom In", "Aproximar o mapa" }, { "Map Zoom Out", "Afastar o mapa" },
            { "Map Alpha Up", "Mapa menos transparente" }, { "Map Alpha Down", "Mapa mais transparente" },
            { "View Zoom In", "Aproximar a câmera" }, { "View Zoom Out", "Afastar a câmera" },
            { "Hotbar Plus", "Próximo espaço da barra" }, { "Hotbar Minus", "Espaço anterior da barra" },
            { "Toggle Creative Menu", "Menu do modo Jornada" }, { "Toggle Camera Mode", "Modo câmera" },
            { "Mouse Left", "Botão esquerdo do mouse" }, { "Mouse Right", "Botão direito do mouse" }
        };

        #region Lookup

        public static string Name(PluginBase plugin)
        {
            return Name(plugin.Name);
        }

        private static string Name(string plugin)
        {
            string name;
            return plugins.TryGetValue(plugin, out name) ? name : PluginBase.Prettify(plugin);
        }

        public static string Label(Setting setting)
        {
            var text = TextFor(setting.Section, setting.Name);
            return text == null ? setting.Label : text[0];
        }

        public static string Tip(Setting setting)
        {
            var text = TextFor(setting.Section, setting.Name);
            return text == null ? setting.Description : text[1];
        }

        private static string[] TextFor(string section, string name)
        {
            string[] text;
            if (settings.TryGetValue(section + "." + name, out text)) return text;

            if (name == "Enabled")
                return new[] { "Ligado", "Liga ou desliga o plugin." };

            if (name == "ToggleKey")
                return new[] { "Tecla de ligar/desligar", "Liga e desliga este plugin sem abrir o menu." };

            int number;

            // The second row of the inventory is slots 10 to 19.
            if (name.StartsWith("QuickUseItem") && int.TryParse(name.Substring(12), out number))
                return new[]
                {
                    "Usar item " + (number - 9) + " da 2ª linha",
                    "Usa o item do espaço " + (number - 9) + " da segunda linha do inventário, sem tirar ele de lá."
                };

            if (name.StartsWith("SwapAccessoryVanity") && int.TryParse(name.Substring(19), out number))
                return new[]
                {
                    "Trocar acessório " + number,
                    "Troca o acessório " + number + " com o que está no espaço decorativo ao lado."
                };

            return null;
        }

        /// <summary>
        /// The name of one of the choices a setting offers.
        /// </summary>
        public static string Option(string name)
        {
            string text;
            return options.TryGetValue(name, out text) ? text : PluginBase.Prettify(name);
        }

        public static string Control(string name)
        {
            string text;
            if (controls.TryGetValue(name, out text)) return text;

            return name.StartsWith("Hotbar") ? "Espaço da barra " + name.Substring(6).Trim() : name;
        }

        /// <summary>
        /// What a hotkey does: the plugin and setting it belongs to, or the chat command it runs.
        /// </summary>
        public static string Describe(Hotkey hotkey)
        {
            if (hotkey.Name != null)
            {
                var dot = hotkey.Name.IndexOf('.');
                if (dot > 0)
                {
                    var section = hotkey.Name.Substring(0, dot);
                    var name = hotkey.Name.Substring(dot + 1);

                    if (section == MenuKey.Section)
                    {
                        var feature = FeatureList.Find(name);
                        return feature == null ? name : feature.Name;
                    }

                    var text = TextFor(section, name);

                    return Name(section) + ": " + (text == null ? PluginBase.Prettify(name) : text[0]);
                }
            }

            return hotkey.Tag ?? KeyNames.Describe(hotkey.ToBinding());
        }

        /// <summary>
        /// Text with neither capitals nor accents, so that a search for "zenite" finds "Zênite".
        /// </summary>
        public static string Fold(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";

            var result = new StringBuilder(text.Length);

            foreach (var character in text.Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                    result.Append(char.ToLowerInvariant(character));
            }

            return result.ToString();
        }

        #endregion

        #region Texts

        private static void P(string id, string name)
        {
            plugins[id] = name;
        }

        private static void S(string id, string label, string tip)
        {
            settings[id] = new[] { label, tip };
        }

        static PtBr()
        {
            AddCombat();
            AddItems();
            AddMoving();
            AddPlayer();
            AddWorld();
            AddEnemies();
            AddTools();
        }

        private static void AddCombat()
        {
            P("SafeExplosions", "Explosões sem Estragos");

            P("SandgunTidy", "Arma de Areia sem Sujeira");
            S("SandgunTidy.Sand", "Tiros de areia", "Quais tiros não viram blocos.");
        }

        private static void AddItems()
        {
            P("PortableCraftingGuide", "Guia Portátil");
            S("PortableCraftingGuide.ToggleKey", "Abrir receitas do Guia", "Abre e fecha as receitas do Guia.");

            P("AutoTrash", "Lixo Automático");
            S("AutoTrash.Items", "Itens que vão para o lixo", "Vão direto para o lixo quando você pega do chão.");
            S("AutoTrash.MarkKey", "Pôr na lista o item sob o mouse", "Põe na lista do lixo automático o item sob o mouse, ou tira.");

            P("RecipeBook", "Livro de Receitas");
            P("Quests", "Missões");
            P("Allies", "Aliados");
            P("CraftingWindow", "Janela de criação");
            P("PickupToInventory", "Barra de atalhos limpa");
            P("BaseGuard", "Proteção da base");
            P("TeamMode", "Modo Zênite");
            P("WorldCreator", "Criar mundo");
            P("TitleScreen", "Tela inicial");
            P("GameScreens", "Telas do jogo");
            P("ZeniteCreatures", "Criaturas Zênite");
            P("ZeniteRelics", "Relíquias Zênite");
            S("ZeniteCreatures.SpawnRate", "Frequência", "Com que frequência as criaturas nascem e quantas de uma vez, em % do normal.");
            S("TeamMode.Active", "Modo Zênite", "Entra na sala deste mundo no servidor Zênite.");
            S("TeamMode.FollowProtection", "Seguir a proteção da base", "A proteção da base fica igual à da sala.");
            S("TeamMode.FollowChests", "Seguir os baús da Pilha Rápida", "Os baús de cada categoria ficam iguais aos da sala.");
            S("TeamMode.FollowTrash", "Seguir a lista do Lixo automático", "A lista do lixo fica igual à da sala.");
            S("Allies.DeathKey", "Voltar onde morri", "Vai para perto do lugar da sua última morte.");
            S("BaseGuard.BuildKey", "Modo obra", "Liga e desliga o Modo obra, que deixa os blocos protegidos quebrarem.");

            P("ChestStacker", "Pilha Rápida");
            P("BigChests", "Baús grandes");
            S("Allies.NextAllyKey", "Ir até um aliado", "Vai até alguém do seu time. Cada vez, para o próximo.");
            S("RecipeBook.LookUpKey", "Receita do item sob o mouse", "Abre o livro de receitas no item que está sob o mouse.");

            P("DryadSeeds", "Sementes da Dríade");
        }

        private static void AddMoving()
        {
            P("UseTime", "Construção Rápida");
            S("UseTime.MaxTileSpeed", "Blocos instantâneos", "Coloca blocos e fios na hora. Desligue em servidores com secure=1.");
            S("UseTime.MaxWallSpeed", "Paredes instantâneas", "Coloca paredes na hora. Desligue em servidores com secure=1.");
            S("UseTime.EnableBonusBlockReach", "Alcance extra de blocos", "Liga o alcance extra para minerar e construir.");
            S("UseTime.BonusBlockReach", "Quanto alcance (blocos)", "Quantos blocos a mais você alcança.");
            S("UseTime.EnableBonusItemPickupRange", "Pegar itens de longe", "Puxa itens do chão de mais longe.");
            S("UseTime.BonusItemPickupRange", "Distância dos itens", "Distância extra para puxar itens. 16 equivale a 1 bloco.");

            P("EasyBuild", "Áreas Inteiras");
            S("EasyBuild.Shape", "Forma", "A forma da área marcada.");
            S("EasyBuild.Full", "Forma cheia", "Desligado, marca só a borda.");
            S("EasyBuild.Thickness", "Grossura", "Grossura das bordas, linhas, degraus e andares, e tamanho do pincel.");
            S("EasyBuild.GapHeight", "Altura livre", "Espaço livre entre um andar e outro.");
            S("EasyBuild.GapWidth", "Largura livre", "Espaço livre entre uma parede e outra dos quartos.");
            S("EasyBuild.SmoothCorners", "Cantos lisos", "Corta os cantos dos blocos. Escadas viram rampas.");
            S("EasyBuild.Inverted", "Invertido", "Marca o contrário da forma: o miolo, o vão entre os andares, o dentro dos quartos.");
            S("EasyBuild.OnRelease", "Fazer ao soltar", "Não espera você confirmar. Assim que soltar o botão, já faz.");
            S("EasyBuild.GoAhead", "Confirmar a área marcada", "Faz o mesmo que clicar na área marcada. Só com a ferramenta aberta.");
            S("EasyBuild.TakeBack", "Desfazer a construção", "Tira o que você construiu por último e devolve os itens. Só com a ferramenta aberta.");

            P("VeinMiner", "Minerar o Veio Inteiro");
            S("VeinMiner.MaxBlocks", "Máximo de blocos", "Quantos blocos de um veio são minerados de uma vez.");
            S("VeinMiner.Tiles", "Blocos do veio", "Quais blocos são minerados juntos.");

            P("MapFinder", "Localizar no Mapa");
            S("MapFinder.Targets", "O que mostrar", "No multiplayer, só procura no que o servidor já enviou.");
            S("MapFinder.MaxIcons", "Máximo de ícones", "Com mais do que isso, cada ícone vale por uma área maior.");

            P("SavePosition", "Salvar a Posição");

            P("Flashlight", "Lanterna");
            S("Flashlight.OnCursor", "Lanterna no cursor", "Ilumina em volta do cursor.");
            S("Flashlight.CursorStrength", "Força da lanterna no cursor", "Quanto mais, mais forte a luz.");
            S("Flashlight.CursorSize", "Tamanho da lanterna no cursor", "Até quantos blocos a luz chega.");
        }

        private static void AddPlayer()
        {
        }

        private static void AddEnemies()
        {
        }

        private static void AddWorld()
        {
        }

        private static void AddTools()
        {
            P("SettingsMenu", "Este Menu");
            S("SettingsMenu.ToggleKey", "Abrir e fechar o menu", "Abre e fecha este menu.");

            P("HelpfulHotkeys", "Atalhos Úteis");
            S("HelpfulHotkeys.AutoRecall", "Voltar para casa", "Usa um Espelho Mágico, Telefone Celular, Poção da Lembrança ou item parecido do inventário.");
            S("HelpfulHotkeys.QuickBuffFavoritedOnly", "Usar bônus favoritos", "Usa só os itens de bônus marcados como favoritos no inventário.");
            S("HelpfulHotkeys.SwapArmorVanity", "Trocar armadura decorativa", "Troca a armadura com a que está nos espaços decorativos.");
            S("HelpfulHotkeys.SwapArmorInventory", "Trocar armadura guardada", "Troca a armadura com a que está nos espaços do inventário escolhidos abaixo.");
            S("HelpfulHotkeys.SwapArmorInventorySlot1", "Armadura guardada 1", "Espaço do inventário da primeira peça, de 0 a 49. O primeiro espaço é o 0.");
            S("HelpfulHotkeys.SwapArmorInventorySlot2", "Armadura guardada 2", "Espaço do inventário da segunda peça, de 0 a 49. O primeiro espaço é o 0.");
            S("HelpfulHotkeys.SwapArmorInventorySlot3", "Armadura guardada 3", "Espaço do inventário da terceira peça, de 0 a 49. O primeiro espaço é o 0.");
            S("HelpfulHotkeys.SwapHotbar", "Trocar a barra de itens", "Troca os itens da barra com os da segunda linha do inventário.");
            S("HelpfulHotkeys.CycleAmmo", "Trocar a munição", "Passa para a próxima munição.");
            S("HelpfulHotkeys.AutoCycleAmmo", "Trocar munição ao atirar", "Passa para a próxima munição sempre que você atira.");
            S("HelpfulHotkeys.ToggleAutoCycleAmmo", "Ligar troca ao atirar", "Liga ou desliga a troca de munição ao atirar.");
            S("HelpfulHotkeys.StackToNearbyChests", "Pilha Rápida nos baús", "Guarda itens nos baús próximos que já têm itens iguais.");
            S("HelpfulHotkeys.RulerHotkey", "Régua", "Liga ou desliga a régua.");
            S("HelpfulHotkeys.SwitchFrameSkipMode", "Mudar o Frame Skip", "Passa para o próximo modo de Frame Skip.");
            S("HelpfulHotkeys.ToggleAutoPause", "Pausa automática", "Liga ou desliga a pausa automática.");
            S("HelpfulHotkeys.SwapAccessoryVanityAll", "Trocar todos os acessórios", "Troca todos os acessórios com os dos espaços decorativos.");

            P("FastSplash", "Abertura Rápida");
        }

        #endregion
    }
}
