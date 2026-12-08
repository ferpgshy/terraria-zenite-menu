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
            P("GodMode", "Modo Deus");
            S("GodMode.Mode", "Modo", "Desligado, Semideus (não morre) ou Deus (não toma dano).");
            S("GodMode.GodKey", "Invencível", "Liga ou desliga o modo Invencível.");
            S("GodMode.DemiGodKey", "Imortal", "Liga ou desliga o modo Imortal.");

            P("DamageBoost", "Dano");
            S("DamageBoost.MultiplyDamage", "Multiplicar dano", "Seus golpes nos inimigos causam várias vezes o dano.");
            S("DamageBoost.DamageTimes", "Dano (vezes)", "Por quanto o dano é multiplicado, de 2 a 100.");
            S("DamageBoost.AlwaysCritical", "Sempre crítico", "Seus golpes viram críticos, até os de lacaios e sentinelas.");
            S("DamageBoost.IgnoreDefense", "Ignorar defesa", "A defesa dos inimigos não diminui mais o seu dano.");

            P("Shots", "Tiros");
            S("Shots.ExtraShots", "Mais tiros por vez", "Cada tiro vira vários.");
            S("Shots.ShotCount", "Tiros (vezes)", "Quantos tiros cada um vira, de 2 a 10.");
            S("Shots.FasterShots", "Tiros mais rápidos", "Os tiros voam mais rápido, pelo mesmo caminho.");
            S("Shots.ShotSpeed", "Velocidade (vezes)", "Quantas vezes mais rápido, de 2 a 5.");
            S("Shots.ThroughEnemies", "Tiros atravessam inimigos", "O tiro segue depois de acertar.");
            S("Shots.ThroughBlocks", "Tiros atravessam blocos", "Acerte atrás dos blocos.");

            P("BiggerWeapons", "Armas Maiores");
            S("BiggerWeapons.Size", "Tamanho (vezes)", "Quantas vezes maiores elas ficam, de 1.5 a 5.");

            P("SafeExplosions", "Explosões sem Estragos");

            P("HomingBullets", "Tiros Teleguiados");

            P("PermaAmmo", "Munição Infinita");
            S("PermaAmmo.RequiredCount", "Quantidade de munição", "Quanto você precisa ter no mesmo espaço para a munição não acabar.");
            S("PermaAmmo.ThrownRequiredCount", "Quantidade de arremesso", "Quanto você precisa ter no mesmo espaço para a arma de arremesso não acabar.");

            P("InfiniteLifeSteal", "Roubo de Vida sem Limite");

            P("Minions", "Mais Lacaios");
            S("Minions.Bonus", "Lacaios extras", "Quantos lacaios você pode ter a mais.");

            P("Turrets", "Mais Sentinelas");
            S("Turrets.Bonus", "Sentinelas extras", "Quantas sentinelas você pode ter a mais.");

            P("MinionLocalIFrames", "Dano de Todos os Lacaios");
            S("MinionLocalIFrames.AffectedProjectiles", "Lacaios e projéteis", "Quais lacaios e projéteis acertam todos juntos.");

            P("WhipBuffStacking", "Acumular Efeitos de Chicotes");
            S("WhipBuffStacking.MaxTagEffects", "Máximo de efeitos", "Quantos efeitos de chicotes podem ficar ativos juntos, de 1 a 5.");

            P("PermaBuffs", "Bônus com Poções Guardadas");
            S("PermaBuffs.ItemRequiredCount", "Poções necessárias", "Quantas poções iguais você precisa ter.");
            S("PermaBuffs.StationRequiredCount", "Itens de bônus necessários", "Quantos itens como a Bola de Cristal você precisa ter.");
            S("PermaBuffs.CumulativeTotal", "Somar montes separados", "Soma todos os itens que dão o mesmo bônus, em vez de precisar de um monte só.");
            S("PermaBuffs.AllowedItemBuffs", "Bônus de poções", "Quais bônus podem ficar ativos com as poções.");
            S("PermaBuffs.StationBuffs", "Bônus de outros itens", "Avançado. Use o formato \"ID do item: ID do bônus\", separando com vírgulas.");

            P("FreeBuffs", "Bônus sem Poção");
            S("FreeBuffs.Buffs", "Bônus sem poção", "Quais bônus ficam sempre ativos.");

            P("AllBanners", "Todas as Bandeiras");

            P("BuffRates", "Força das Poções");
            S("BuffRates.Wrath", "Ira (dano)", "Dano a mais com a Ira. O normal é 0.1, ou 10%.");
            S("BuffRates.Rage", "Raiva (acerto crítico)", "Chance de acerto crítico a mais com a Raiva. O normal é 0.1, ou 10%.");
            S("BuffRates.Endurance", "Resistência (defesa)", "Quanto dano a Resistência corta. O normal é 0.1, ou 10%.");
            S("BuffRates.IceBarrier", "Barreira de Gelo (defesa)", "Quanto dano a Barreira de Gelo corta. O normal é 0.25, ou 25%.");
            S("BuffRates.Magic", "Poder Mágico (dano)", "Dano mágico a mais com o Poder Mágico. O normal é 0.2, ou 20%.");

            P("BuffImmunity", "Imunidade a Efeitos");
            S("BuffImmunity.Buffs", "Efeitos bloqueados", "Os efeitos que não funcionam em você.");

            P("CoinGun", "Pistola de Moedas Melhorada");
            S("CoinGun.CopperCoinEnemyTracking", "Moeda de Cobre persegue", "Os tiros com Moedas de Cobre perseguem inimigos.");
            S("CoinGun.CopperCoinDamage", "Dano da Moeda de Cobre", "Dano de cada Moeda de Cobre.");
            S("CoinGun.SilverCoinEnemyTracking", "Moeda de Prata persegue", "Os tiros com Moedas de Prata perseguem inimigos.");
            S("CoinGun.SilverCoinDamage", "Dano da Moeda de Prata", "Dano de cada Moeda de Prata.");
            S("CoinGun.GoldCoinEnemyTracking", "Moeda de Ouro persegue", "Os tiros com Moedas de Ouro perseguem inimigos.");
            S("CoinGun.GoldCoinDamage", "Dano da Moeda de Ouro", "Dano de cada Moeda de Ouro.");
            S("CoinGun.PlatinumCoinEnemyTracking", "Moeda de Platina persegue", "Os tiros com Moedas de Platina perseguem inimigos.");
            S("CoinGun.PlatinumCoinDamage", "Dano da Moeda de Platina", "Dano de cada Moeda de Platina.");

            P("DartUnNerfs", "Dardos Mais Fortes");
            S("DartUnNerfs.CrystalDartPenetrate", "Acertos do Dardo de Cristal", "Quantas vezes o Dardo de Cristal pode acertar.");
            S("DartUnNerfs.CrystalDamageDropoff", "Dardo de Cristal perde dano", "Se ligado, o Dardo de Cristal perde dano a cada acerto.");
            S("DartUnNerfs.IchorDartDamage", "Dano do Dardo de Ichor", "Dano do Dardo de Ichor.");
            S("DartUnNerfs.CursedDartPenetrate", "Acertos do Dardo Amaldiçoado", "Quantas vezes o Dardo Amaldiçoado pode acertar.");
            S("DartUnNerfs.CursedDartFlamePenetrate", "Acertos das chamas do dardo", "Quantas vezes as chamas do Dardo Amaldiçoado podem acertar.");

            P("SandgunTidy", "Arma de Areia sem Sujeira");
            S("SandgunTidy.Sand", "Tiros de areia", "Quais tiros não viram blocos.");
        }

        private static void AddItems()
        {
            P("ItemSpawner", "Catálogo de Itens");

            P("EndlessItems", "Itens Infinitos");
            S("EndlessItems.FillStacks", "Completar os montes", "Enche todos os montes do inventário, menos as moedas.");

            P("Loot", "Itens dos Inimigos");
            S("Loot.MoreItems", "Mais itens dos inimigos", "Os inimigos soltam os itens várias vezes.");
            S("Loot.ItemTimes", "Itens (vezes)", "Quantas vezes eles soltam os itens, de 2 a 10.");
            S("Loot.RareItems", "Itens raros garantidos", "Os inimigos soltam um de cada item que só cairia às vezes.");
            S("Loot.MoreMoney", "Mais dinheiro dos inimigos", "Multiplica as moedas que os inimigos soltam.");
            S("Loot.MoneyTimes", "Dinheiro (vezes)", "Por quanto as moedas são multiplicadas, de 2 a 10.");

            P("AnglerQuests", "Pescador sem Limite");

            P("HappyResidents", "Melhor Preço nas Lojas");

            P("ItemReplication", "Duplicar Itens");
            S("ItemReplication.ReplicateKey", "Tecla para duplicar", "Segure esta tecla e clique com o botão direito no item.");

            P("CreativeCrafting", "Criação Livre");

            P("ItemPrefix", "Melhor Prefixo");
            S("ItemPrefix.EnableFixedPrefixes", "Sempre o melhor prefixo", "Usa o melhor prefixo, em vez de sortear.");
            S("ItemPrefix.FixedAccessoryPrefix", "Prefixo dos acessórios", "O prefixo que todos os acessórios vão ganhar.");

            P("ItemConfig", "Editar Itens");

            P("PortableCraftingGuide", "Guia Portátil");
            S("PortableCraftingGuide.ToggleKey", "Abrir receitas do Guia", "Abre e fecha as receitas do Guia.");

            P("LegendaryYoyos", "Ioiôs Lendários");

            P("GunsMinimumKnockback", "Recuo em Armas de Fogo");

            P("TrashRemovesPrefix", "Lixo Tira o Prefixo");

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
            S("ChestStacker.AutoDeposit", "Depósito automático", "O que você pega do chão vai direto para o baú da categoria, de qualquer lugar.");
            S("Allies.NextAllyKey", "Ir até um aliado", "Vai até alguém do seu time. Cada vez, para o próximo.");
            S("RecipeBook.LookUpKey", "Receita do item sob o mouse", "Abre o livro de receitas no item que está sob o mouse.");

            P("DryadSeeds", "Sementes da Dríade");

            P("ShopSellsScalingPotions", "Poções do Comerciante");
        }

        private static void AddMoving()
        {
            P("Teleport", "Teletransporte");
            S("Teleport.CursorAndMap", "Ir até o cursor", "Libera a tecla e o botão direito no mapa.");
            S("Teleport.TeleportKey", "Ir até o cursor", "Teletransporta você para onde o cursor está.");

            P("InfiniteFlight", "Voo Infinito");

            P("UseTime", "Construção Rápida");
            S("UseTime.MaxPickSpeed", "Quebrar instantâneo", "Picaretas, machados e martelos quebram com um golpe o que já podiam quebrar.");
            S("UseTime.MaxTileSpeed", "Blocos instantâneos", "Coloca blocos e fios na hora. Desligue em servidores com secure=1.");
            S("UseTime.MaxWallSpeed", "Paredes instantâneas", "Coloca paredes na hora. Desligue em servidores com secure=1.");
            S("UseTime.EnableBonusBlockReach", "Alcance extra de blocos", "Liga o alcance extra para minerar e construir.");
            S("UseTime.BonusBlockReach", "Quanto alcance (blocos)", "Quantos blocos a mais você alcança.");
            S("UseTime.EnableBonusItemPickupRange", "Pegar itens de longe", "Puxa itens do chão de mais longe.");
            S("UseTime.BonusItemPickupRange", "Distância dos itens", "Distância extra para puxar itens. 16 equivale a 1 bloco.");
            S("UseTime.FasterItems", "Velocidade máxima", "Acelera armas, ferramentas, blocos e paredes.");
            S("UseTime.ItemSpeed", "Velocidade dos itens", "Quantas vezes mais rápido eles ficam.");

            P("EasyBuild", "Áreas Inteiras");
            S("EasyBuild.Shape", "Forma", "A forma da área marcada.");
            S("EasyBuild.Full", "Forma cheia", "Desligado, marca só a borda.");
            S("EasyBuild.Thickness", "Grossura", "Grossura das bordas, linhas, degraus e andares, e tamanho do pincel.");
            S("EasyBuild.GapHeight", "Altura livre", "Espaço livre entre um andar e outro.");
            S("EasyBuild.GapWidth", "Largura livre", "Espaço livre entre uma parede e outra dos quartos.");
            S("EasyBuild.Replace", "Trocar o que já existe", "Troca os blocos ou as paredes que já estão na área.");
            S("EasyBuild.SmoothCorners", "Cantos lisos", "Corta os cantos dos blocos. Escadas viram rampas.");
            S("EasyBuild.Inverted", "Invertido", "Marca o contrário da forma: o miolo, o vão entre os andares, o dentro dos quartos.");
            S("EasyBuild.SameMaterial", "Só um material", "Quebra só o que for do mesmo material do bloco onde você começou.");
            S("EasyBuild.OnlyBase", "Só a base protegida", "Troca só os blocos ou as paredes da base protegida pelo que você segura.");
            S("EasyBuild.Objects", "Móveis e objetos", "Quebra também móveis e outros objetos. Fios e baús sempre ficam.");
            S("EasyBuild.Special", "Blocos protegidos", "Quebra também o Calabouço, o Templo, colmeias, placas, lápides, sensores e o que segura lava.");
            S("EasyBuild.FastOnline", "Rápido neste servidor", "Servidores com secure=1 expulsam quem constrói rápido. Desliga quando você sai.");
            S("EasyBuild.Target", "O que quebrar", "Blocos, paredes ou os dois.");
            S("EasyBuild.OnlyHeld", "Só igual ao da mão", "Quebra só o que for igual ao item que você está segurando.");
            S("EasyBuild.KeepItems", "Guardar o que sai", "Desligado, o que é quebrado ou trocado some em vez de ir para o inventário.");
            S("EasyBuild.OnRelease", "Fazer ao soltar", "Não espera você confirmar. Assim que soltar o botão, já faz.");
            S("EasyBuild.GoAhead", "Confirmar a área marcada", "Faz o mesmo que clicar na área marcada. Só com a ferramenta aberta.");
            S("EasyBuild.TakeBack", "Desfazer a construção", "Tira o que você construiu por último e devolve os itens. Só com a ferramenta aberta.");

            P("VeinMiner", "Minerar o Veio Inteiro");
            S("VeinMiner.MaxBlocks", "Máximo de blocos", "Quantos blocos de um veio são minerados de uma vez.");
            S("VeinMiner.RangeLimit", "Só até o seu alcance", "Minera só os blocos que você conseguiria alcançar.");
            S("VeinMiner.RequireMana", "Gastar mana", "Cada bloco gasta mana. Picaretas melhores gastam menos.");
            S("VeinMiner.Tiles", "Blocos do veio", "Quais blocos são minerados juntos.");

            P("Reveal", "Revelar o Mapa");
            S("Reveal.RevealKey", "Revelar o mapa", "Só funciona com o mapa em tela cheia.");

            P("MapFinder", "Localizar no Mapa");
            S("MapFinder.Targets", "O que mostrar", "No multiplayer, só procura no que o servidor já enviou.");
            S("MapFinder.MaxIcons", "Máximo de ícones", "Com mais do que isso, cada ícone vale por uma área maior.");

            P("SummonBosses", "Invocar Chefes");
            S("SummonBosses.SendAway", "Tirar os chefes", "Tira todos os chefes do mundo. Só no singleplayer.");

            P("EnhancedCellPhone", "Telefone Celular Melhorado");
            S("EnhancedCellPhone.Mode", "Destino", "Para onde o Telefone Celular leva você.");

            P("SavePosition", "Salvar a Posição");

            P("FullBright", "Luz Total");

            P("Flashlight", "Lanterna");
            S("Flashlight.OnCursor", "Lanterna no cursor", "Ilumina em volta do cursor.");
            S("Flashlight.CursorStrength", "Força da lanterna no cursor", "Quanto mais, mais forte a luz.");
            S("Flashlight.CursorSize", "Tamanho da lanterna no cursor", "Até quantos blocos a luz chega.");
            S("Flashlight.OnPlayer", "Lanterna no personagem", "Ilumina em volta de você.");
            S("Flashlight.PlayerStrength", "Força da lanterna no personagem", "Quanto mais, mais forte a luz.");
            S("Flashlight.PlayerSize", "Tamanho da lanterna no personagem", "Até quantos blocos a luz chega.");
        }

        private static void AddPlayer()
        {
            P("Movement", "Movimento");
            S("Movement.FasterMovement", "Movimento mais rápido", "Você anda, corre, nada e cavalga mais rápido.");
            S("Movement.MovementSpeed", "Velocidade (vezes)", "Quantas vezes mais rápido, de 1.5 a 10.");
            S("Movement.FasterFlight", "Voo mais rápido", "Asas, Botas Foguete, Tapete Mágico e montarias voam mais rápido.");
            S("Movement.FlightSpeed", "Voo (vezes)", "Quantas vezes mais rápido, de 1.5 a 5.");
            S("Movement.HigherJumps", "Pulo mais alto", "Segure o botão de pular para subir mais. Cair não machuca.");
            S("Movement.JumpHeight", "Altura do pulo (vezes)", "Quantas vezes mais alto, de 1.5 a 10.");
            S("Movement.InfiniteJumps", "Pulos infinitos", "Pule no ar sem parar.");
            S("Movement.NoFallDamage", "Sem dano de queda", "Você não se machuca ao cair.");
            S("Movement.PassThroughBlocks", "Atravessar blocos", "Voe por dentro de tudo.");
            S("Movement.PassingSpeed", "Blocos por segundo", "A velocidade para atravessar blocos, de 10 a 150.");
            S("Movement.WalkOnLiquids", "Andar sobre líquidos", "Fique em pé na água e até na lava.");
            S("Movement.DashAnytime", "Investida sem acessório", "Toque duas vezes para um lado e faça uma investida.");

            P("Survival", "Sobrevivência");
            S("Survival.FreeMana", "Mana infinita", "Armas e itens mágicos não gastam mana.");
            S("Survival.LessDamage", "Tomar menos dano", "Aumenta sua defesa e corta parte do dano.");
            S("Survival.Defense", "Defesa a mais", "Quanta defesa você ganha.");
            S("Survival.DamageCut", "Dano cortado (%)", "Quanto é cortado do dano que ainda passa pelas outras proteções.");
            S("Survival.Regeneration", "Regeneração de vida", "Você recupera vida o tempo todo.");
            S("Survival.LifePerSecond", "Vida por segundo", "Quanta vida você recupera por segundo.");
            S("Survival.MoreLife", "Vida máxima extra", "Aumenta sua vida máxima, sem mudar o personagem salvo.");
            S("Survival.ExtraLife", "Vida a mais", "Quanto sua vida máxima aumenta.");
            S("Survival.MoreMana", "Mana máxima extra", "Aumenta sua mana máxima, até o limite de 400 do jogo.");
            S("Survival.ExtraMana", "Mana a mais", "Quanto sua mana máxima aumenta.");
            S("Survival.NoKnockback", "Sem recuo", "Os golpes não empurram mais você.");
            S("Survival.SafeSurroundings", "Imune ao ambiente", "Lava, espinhos e armadilhas não machucam, e você não se afoga.");
            S("Survival.PotionsWithoutWait", "Poções de cura sem espera", "Tome uma atrás da outra.");
            S("Survival.LongerInvincibility", "Mais tempo sem dano", "Depois de tomar dano, você fica mais tempo sem tomar outro.");
            S("Survival.InvincibleSeconds", "Duração (segundos)", "Quanto tempo você fica sem tomar dano. O normal é menos de 1 segundo.");
            S("Survival.FastRespawn", "Renascer na hora", "Você volta meio segundo depois de morrer.");
            S("Survival.HealNow", "Curar agora", "Enche sua vida e sua mana e tira os efeitos ruins.");

            P("Perks", "Vantagens");
            S("Perks.Information", "Informações na tela", "Mostra tudo o que o Telefone Celular mostra.");
            S("Perks.HiddenThings", "Ver fios e blocos ocultos", "Mostra os fios e os blocos com Revestimento Eco.");
            S("Perks.MaximumLuck", "Sorte máxima", "Sua sorte fica sempre no máximo.");
            S("Perks.BetterFishing", "Pescaria melhorada", "Os peixes mordem mais rápido, e o fio de pesca não quebra.");
            S("Perks.FishingPower", "Poder de pescaria a mais", "Com cerca de 1000, os peixes mordem quase na hora.");
            S("Perks.LavaFishing", "Pescar na lava", "Permite pescar na lava com qualquer vara.");
        }

        private static void AddEnemies()
        {
            P("EnemyLife", "Matar Inimigos");
            S("EnemyLife.OneHit", "Hit kill", "Tudo que você acertar morre na hora.");
            S("EnemyLife.DeathAura", "Aura da morte", "Mata os inimigos que chegarem perto de você.");
            S("EnemyLife.AuraRadius", "Alcance da aura (blocos)", "Até onde a aura chega, de 5 a 150.");
            S("EnemyLife.KeyRadius", "Alcance dos botões (blocos)", "Até onde os botões de matar e enfraquecer chegam, de 5 a 150.");
            S("EnemyLife.SpareBosses", "Poupar chefes", "Nada disso afeta os chefes.");
            S("EnemyLife.KillKey", "Matar todos em volta", "Mata os inimigos em volta.");
            S("EnemyLife.WeakenKey", "Deixar com 1 de vida", "Deixa os inimigos em volta com só 1 de vida.");

            P("EnemyMaxLife", "Vida dos Inimigos");
            S("EnemyMaxLife.CommonLife", "Inimigos comuns (%)", "A vida deles, em relação ao normal.");
            S("EnemyMaxLife.BossLife", "Chefes (%)", "A vida dos chefes e das partes deles, em relação ao normal.");

            P("SlowEnemies", "Inimigos em Câmera Lenta");
            S("SlowEnemies.Speed", "Velocidade (%)", "A velocidade deles, em relação ao normal. Em 0, eles quase param.");

            P("Townsfolk", "Moradores Imortais");
        }

        private static void AddWorld()
        {
            P("WorldControl", "Controle do Mundo");
            S("WorldControl.StopTime", "Parar o tempo", "O relógio para. O resto do mundo continua.");
            S("WorldControl.ChangeTimeSpeed", "Velocidade do tempo", "Dias e noites passam mais rápido ou mais devagar.");
            S("WorldControl.TimeSpeed", "Velocidade (vezes)", "De 0.5 a 24. Com 0.5, o dia dura o dobro.");
            S("WorldControl.StopInfection", "Parar a infecção", "A Corrupção, o Carmim e o Sagrado não se espalham.");
            S("WorldControl.FasterGrowth", "Plantas crescem rápido", "Acelera plantas, árvores e ervas, sem acelerar a infecção.");
            S("WorldControl.GrowthSpeed", "Crescimento (vezes)", "Quantas vezes mais rápido, de 2 a 24.");
            S("WorldControl.ChangeDifficulty", "Mudar a dificuldade", "Vale na hora para quase tudo, até para o dinheiro perdido ao morrer.");
            S("WorldControl.Difficulty", "Dificuldade", "A dificuldade usada no lugar da do mundo.");
            S("WorldControl.FasterResidents", "Moradores chegam rápido", "De dia, quem falta chega em segundos, se houver casa.");

            P("WorldActions", "Ações no Mundo");
            S("WorldActions.Party", "Festa", "Começa ou para uma festa.");
            S("WorldActions.Lanterns", "Noite das Lanternas", "Começa ou para a Noite das Lanternas.");
            S("WorldActions.Sandstorms", "Tempestade de Areia", "Começa ou para a Tempestade de Areia.");
            S("WorldActions.Stars", "Chuva de estrelas", "Começa ou para a chuva de Estrelas Cadentes.");
            S("WorldActions.MoonPhase", "Mudar a fase da Lua", "Passa para a próxima fase.");
            S("WorldActions.CallMerchant", "Chamar Caixeiro-viajante", "Só vem de dia, antes das 18h.");
            S("WorldActions.NewGoods", "Trocar produtos do Caixeiro", "Sorteia outros produtos para o Caixeiro-viajante.");
            S("WorldActions.BringResidents", "Trazer moradores", "Traz todos os moradores até você.");
            S("WorldActions.ClearItems", "Limpar itens do chão", "Apaga os itens caídos, menos as Bolsas do Tesouro. Use duas vezes.");

            P("Time", "Hora do Dia");
            S("Time.Night", "Meia-noite", "Muda para meia-noite. Com Ctrl, muda para o entardecer.");
            S("Time.Day", "Meio-dia", "Muda para meio-dia. Com Ctrl, muda para o amanhecer.");

            P("Weather", "Clima");
            S("Weather.ToggleRain", "Chuva", "Começa ou para a chuva.");
            S("Weather.ToggleSlimeRain", "Chuva de Geleias", "Começa ou para a Chuva de Geleias.");

            P("Events", "Eventos");
            S("Events.Meteor", "Meteorito", "Faz um meteorito cair no mundo. Só no singleplayer.");
            S("Events.BloodMoon", "Lua de Sangue", "Começa ou para a Lua de Sangue.");
            S("Events.GoblinArmy", "Exército Goblin", "Começa a invasão ou para a que estiver ativa.");
            S("Events.FrostLegion", "Legião Congelada", "Começa a invasão ou para a que estiver ativa.");
            S("Events.PirateInvasion", "Invasão Pirata", "Começa a invasão ou para a que estiver ativa.");
            S("Events.SolarEclipse", "Eclipse", "Começa ou para o eclipse solar.");
            S("Events.PumpkinMoon", "Lua de Abóbora", "Começa ou para a Lua de Abóbora.");
            S("Events.FrostMoon", "Lua Congelada", "Começa ou para a Lua Congelada.");
            S("Events.MartianMadness", "Loucura de Marte", "Começa a invasão ou para a que estiver ativa.");
            S("Events.LunarApocalypse", "Eventos Lunares", "Começa ou para os pilares lunares. Só dá para começar no singleplayer.");
            S("Events.MoonLord", "Senhor da Lua", "Invoca o Senhor da Lua ou para o evento lunar.");

            P("NPC", "Inimigos e NPCs");
            S("NPC.SpawnLimit", "Limite de inimigos", "Limite básico de inimigos ao mesmo tempo. O normal é 5.");
            S("NPC.SpawnRate", "Taxa de surgimento (%)", "Com que frequência os inimigos aparecem. O normal é 100.");
            S("NPC.Toggle", "Parar ou voltar inimigos", "Para o surgimento e remove inimigos e criaturas, ou volta ao que estava antes.");
            S("NPC.Increase", "Aumentar a taxa", "Aumenta a taxa em 20%.");
            S("NPC.IncreaseLimit", "Aumentar o limite", "Aumenta o limite em 1.");
            S("NPC.Decrease", "Diminuir a taxa", "Diminui a taxa em 20%.");
            S("NPC.DecreaseLimit", "Diminuir o limite", "Diminui o limite em 1. Se chegar a 0, remove os inimigos.");

            P("InfiniteSundial", "Relógios sem Espera");

            P("Season", "Natal e Halloween");
            S("Season.Xmas", "Natal", "Ativa o Natal.");
            S("Season.Halloween", "Halloween", "Ativa o Halloween.");

            P("JourneyModeUnlocked", "Menu do Modo Jornada");
            S("JourneyModeUnlocked.ShowChatMessage", "Avisar no chat", "Avisa no chat se o menu foi liberado.");
        }

        private static void AddTools()
        {
            P("SettingsMenu", "Este Menu");
            S("SettingsMenu.ToggleKey", "Abrir e fechar o menu", "Abre e fecha este menu.");

            P("Bind", "Atalhos de Comandos");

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

            P("SlashCommandPrivacy", "Comandos Fora do Chat");

            P("FastSplash", "Abertura Rápida");
        }

        #endregion
    }
}
