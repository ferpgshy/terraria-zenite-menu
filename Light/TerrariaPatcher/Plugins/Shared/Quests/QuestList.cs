using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent.Events;
using Terraria.ID;

namespace TranscendPlugins.Shared.Quests
{
    /// <summary>
    /// A goal for the player, worked out from the game as it is, with a reward to pick up once it is reached.
    /// </summary>
    public sealed class Quest
    {
        public string Id;
        public string Group;
        public string Title;
        public string Goal;
        public string Hint;

        /// <summary>
        /// The item drawn beside it.
        /// </summary>
        public int Icon;

        public Func<Player, bool> Reached;

        /// <summary>
        /// How far along, out of Target, for goals that count something. Null for the others.
        /// </summary>
        public Func<Player, int> Count;
        public int Target;

        /// <summary>
        /// Item and amount, in pairs.
        /// </summary>
        public int[] Reward;

        public bool IsStory
        {
            get { return Group == QuestList.Story; }
        }
    }

    /// <summary>
    /// Every quest: the story, from the first day to the Moon Lord, and the side quests.
    /// </summary>
    public static class QuestList
    {
        public const string Story = "História";
        public const string Bosses = "Chefes extras";
        public const string Events = "Eventos";
        public const string Fishing = "Pesca";
        public const string Town = "Moradores";
        public const string Explore = "Exploração";
        public const string Strength = "Força";
        public const string Collection = "Coleção";

        public static readonly string[] SideGroups = { Bosses, Events, Fishing, Town, Explore, Strength, Collection };

        private static List<Quest> all;

        public static List<Quest> All
        {
            get { return all ?? (all = Make()); }
        }

        #region Ways to tell

        private static readonly int[] woods =
        {
            ItemID.Wood, ItemID.BorealWood, ItemID.RichMahogany, ItemID.Ebonwood, ItemID.Shadewood, ItemID.PalmWood,
            ItemID.Pearlwood, ItemID.AshWood
        };

        /// <summary>
        /// Whether the player carries or wears any of these.
        /// </summary>
        private static bool Has(Player player, params int[] types)
        {
            foreach (var list in new[] { player.inventory, player.armor, player.miscEquips })
                foreach (var item in list)
                    if (item != null && !item.IsAir && Array.IndexOf(types, item.type) >= 0) return true;

            return false;
        }

        private static int CountOf(Player player, params int[] types)
        {
            var count = 0;

            foreach (var item in player.inventory)
                if (item != null && !item.IsAir && Array.IndexOf(types, item.type) >= 0) count += item.stack;

            return count;
        }

        /// <summary>
        /// The pickaxe power of the best pickaxe the player carries.
        /// </summary>
        private static int Pick(Player player)
        {
            var best = 0;

            foreach (var item in player.inventory)
                if (item != null && !item.IsAir && item.pick > best) best = item.pick;

            return best;
        }

        /// <summary>
        /// Standing near a crafting station of this kind.
        /// </summary>
        private static bool Near(Player player, int tile)
        {
            return tile < player.adjTile.Length && player.adjTile[tile];
        }

        private static bool Lives(int type)
        {
            for (var i = 0; i < Main.maxNPCs; i++)
                if (Main.npc[i].active && Main.npc[i].type == type) return true;

            return false;
        }

        /// <summary>
        /// Whether the Guide lives in a house the player built. The Old Man at the Dungeon's door is made with a home
        /// of his own there, so counting any resident with a home would finish this before anything is built; and
        /// online a resident arrives looking housed, with no home yet, until the server sends where it lives.
        /// </summary>
        private static bool GuideHoused()
        {
            for (var i = 0; i < Main.maxNPCs; i++)
            {
                var npc = Main.npc[i];
                if (npc.active && npc.type == NPCID.Guide && !npc.homeless && npc.homeTileX > 0 && npc.homeTileY > 0)
                    return true;
            }

            return false;
        }

        private static int Residents()
        {
            var count = 0;

            for (var i = 0; i < Main.maxNPCs; i++)
            {
                var npc = Main.npc[i];
                if (npc.active && npc.townNPC && !NPCID.Sets.TownCritter[npc.type] && npc.type != NPCID.OldMan &&
                    npc.type != NPCID.TravellingMerchant && npc.type != NPCID.SkeletonMerchant) count++;
            }

            return count;
        }

        private static int Mechs()
        {
            return (Terraria.NPC.downedMechBoss1 ? 1 : 0) + (Terraria.NPC.downedMechBoss2 ? 1 : 0) +
                   (Terraria.NPC.downedMechBoss3 ? 1 : 0);
        }

        private static int Pillars()
        {
            return (Terraria.NPC.downedTowerSolar ? 1 : 0) + (Terraria.NPC.downedTowerVortex ? 1 : 0) +
                   (Terraria.NPC.downedTowerNebula ? 1 : 0) + (Terraria.NPC.downedTowerStardust ? 1 : 0);
        }

        private static int Bestiary()
        {
            try
            {
                return (int) Math.Floor(Main.GetBestiaryProgressReport().CompletionPercent * 100f);
            }
            catch (Exception)
            {
                return 0;
            }
        }

        #endregion

        #region Making them

        private static List<Quest> list;
        private static string group;

        private static Quest Add(string id, int icon, string title, string goal, string hint, Func<Player, bool> reached,
            params int[] reward)
        {
            var quest = new Quest
            {
                Id = id, Group = group, Icon = icon, Title = title, Goal = goal, Hint = hint, Reached = reached,
                Reward = reward
            };

            list.Add(quest);
            return quest;
        }

        private static Quest Counted(string id, int icon, string title, string goal, string hint, Func<Player, int> count,
            int target, params int[] reward)
        {
            var quest = Add(id, icon, title, goal, hint, player => count(player) >= target, reward);
            quest.Count = count;
            quest.Target = target;
            return quest;
        }

        private static List<Quest> Make()
        {
            list = new List<Quest>();

            group = Story;

            Counted("madeira", ItemID.Wood, "Junte madeira", "Tenha 50 de madeira no inventário.",
                "Corte árvores com o machado. Qualquer madeira vale.", player => CountOf(player, woods), 50,
                ItemID.Torch, 30, ItemID.SilverCoin, 20);
            Add("bancada", ItemID.WorkBench, "Bancada de Trabalho", "Faça uma Bancada de Trabalho e fique perto dela.",
                "Ela é feita à mão com 10 de madeira. Quase tudo do começo é feito nela.",
                player => Near(player, TileID.WorkBenches) || Has(player, ItemID.WorkBench),
                ItemID.LesserHealingPotion, 5);
            Add("casa", ItemID.WoodenDoor, "Uma casa para o Guia",
                "Construa uma casa que sirva para morador e deixe o Guia morar nela.",
                "A casa precisa de paredes de fundo, uma porta, uma mesa ou bancada, uma cadeira e uma luz. Veja se serve " +
                "pelo ícone de casas, no inventário.", player => GuideHoused(), ItemID.SilverCoin, 50, ItemID.Torch, 20);

            Add("fornalha", ItemID.Furnace, "Fornalha", "Faça uma Fornalha e fique perto dela.",
                "Na Bancada: 20 de pedra, 4 de madeira e 3 tochas. Na fornalha você transforma minério em barras.",
                player => Near(player, TileID.Furnaces) || Has(player, ItemID.Furnace), ItemID.Rope, 50);
            Add("bigorna", ItemID.IronAnvil, "Bigorna", "Faça uma Bigorna de Ferro ou de Chumbo e fique perto dela.",
                "Na Bancada, com 5 barras de ferro ou de chumbo. Na bigorna saem as armas e armaduras de metal.",
                player => Near(player, TileID.Anvils) || Near(player, TileID.MythrilAnvil) ||
                          Has(player, ItemID.IronAnvil, ItemID.LeadAnvil), ItemID.SilverCoin, 75);
            Counted("picareta1", ItemID.IronPickaxe, "Picareta melhor", "Tenha uma picareta com 40% de poder ou mais.",
                "As de ferro ou chumbo já servem. Com ela, dá para minerar Meteorito e minérios melhores.", Pick, 40,
                ItemID.MiningPotion, 3);
            Add("armadura", ItemID.IronHelmet, "Armadura completa", "Use capacete, peitoral e calças ao mesmo tempo.",
                "Armaduras de metal saem na Bigorna. Peças do mesmo conjunto dão um bônus extra.",
                player => !player.armor[0].IsAir && !player.armor[1].IsAir && !player.armor[2].IsAir,
                ItemID.IronskinPotion, 3);
            Counted("vida200", ItemID.LifeCrystal, "Mais vida", "Chegue a 200 de vida máxima.",
                "Cristais de Vida são corações vermelhos nas cavernas. Quebre com a picareta e use: cada um dá 20 de vida.",
                player => player.statLifeMax, 200, ItemID.HealingPotion, 5);
            Add("mercador", ItemID.PiggyBank, "O Mercador", "Traga o Mercador para o seu mundo.",
                "Ele chega quando você junta 50 moedas de prata e tem uma casa livre.", player => Lives(NPCID.Merchant),
                ItemID.GoldCoin, 1);
            Add("olho", ItemID.SuspiciousLookingEye, "O Olho de Cthulhu", "Derrote o Olho de Cthulhu.",
                "Use o Olho de Aparência Suspeita à noite: 6 lentes num Altar Demoníaco ou Carmesim. Lute num lugar aberto, " +
                "com plataformas.", player => Terraria.NPC.downedBoss1, ItemID.GoldCoin, 3, ItemID.SwiftnessPotion, 3);
            Add("mal", ItemID.WormFood, "O coração do mal", "Derrote o Devorador de Mundos ou o Cérebro de Cthulhu.",
                "Quebre 3 Orbes das Sombras (Corrupção) ou Corações de Carmesim (Carmim), ou use a Isca de Verme ou a " +
                "Coluna Sangrenta lá dentro.", player => Terraria.NPC.downedBoss2, ItemID.GoldCoin, 5,
                ItemID.RegenerationPotion, 3);
            Counted("picareta2", ItemID.NightmarePickaxe, "Picareta do mal", "Tenha uma picareta com 65% de poder ou mais.",
                "A Picareta do Pesadelo ou a Mortal, feitas com o que o chefe do mal solta. Ela minera a Pedra Infernal.",
                Pick, 65, ItemID.SpelunkerPotion, 3);
            Add("submundo", ItemID.Hellstone, "O Submundo", "Chegue ao Submundo, no fundo do mundo.",
                "Cave reto para baixo. Leve Poções de Pele de Obsidiana para andar na lava.",
                player => player.ZoneUnderworldHeight, ItemID.ObsidianSkinPotion, 3);
            Add("esqueletron", ItemID.ClothierVoodooDoll, "O Esqueletron", "Derrote o Esqueletron.",
                "À noite, fale com o Ancião na porta da Masmorra. Cuidado: ao amanhecer ele mata com um golpe.",
                player => Terraria.NPC.downedBoss3, ItemID.GoldCoin, 8, ItemID.EndurancePotion, 3);
            Add("masmorra", ItemID.GoldenKey, "A Masmorra", "Entre na Masmorra depois de derrotar o Esqueletron.",
                "Dentro tem baús trancados com Chaves de Ouro, livros e armas fortes.",
                player => Terraria.NPC.downedBoss3 && player.ZoneDungeon, ItemID.ShinePotion, 3);
            Counted("picareta3", ItemID.MoltenPickaxe, "Picareta de Fogo Infernal",
                "Tenha uma picareta com 100% de poder ou mais.",
                "A Picareta Derretida sai na Bigorna com barras de Pedra Infernal. Ela quebra os altares no Modo Difícil.",
                Pick, 100, ItemID.ObsidianSkinPotion, 5);
            Add("parede", ItemID.GuideVoodooDoll, "A Parede de Carne", "Derrote a Parede de Carne e comece o Modo Difícil.",
                "Jogue um Boneco Vudu do Guia na lava do Submundo. Faça antes uma ponte longa. Isso muda o mundo para sempre.",
                player => Main.hardMode, ItemID.GoldCoin, 15, ItemID.GreaterHealingPotion, 5);
            Counted("altares", ItemID.Pwnhammer, "Minérios novos", "Quebre 3 altares com o Martelo.",
                "O Martelo solta da Parede de Carne. Cada altar quebrado espalha minérios novos pelo mundo.",
                player => WorldGen.altarCount, 3, ItemID.GoldCoin, 5);
            Counted("picareta4", ItemID.CobaltPickaxe, "Picareta do Modo Difícil",
                "Tenha uma picareta com 110% de poder ou mais.",
                "As de Cobalto ou Paládio. Com elas, dá para minerar Mithril e Oricalco.", Pick, 110,
                ItemID.MiningPotion, 5);
            Counted("mecanicos", ItemID.MechanicalSkull, "Os três mecânicos",
                "Derrote o Destruidor, os Gêmeos e o Esqueletron Alfa.",
                "Cada um tem um item para chamar, feito com almas da noite e da luz. Lute à noite, numa arena longa.",
                player => Mechs(), 3, ItemID.GoldCoin, 20, ItemID.GreaterHealingPotion, 10);
            Counted("picareta5", ItemID.Drax, "Picareta da Clorofita", "Tenha uma picareta com 200% de poder ou mais.",
                "A Picareta-Machado ou a Drax, com Barras Consagradas. Elas mineram a Clorofita da Selva.", Pick, 200,
                ItemID.GoldCoin, 5);
            Add("plantera", ItemID.JungleKey, "A Plantera", "Derrote a Plantera.",
                "Depois dos três mecânicos, Bulbos rosas nascem na Selva subterrânea. Quebre um.",
                player => Terraria.NPC.downedPlantBoss, ItemID.GoldCoin, 25, ItemID.RagePotion, 3, ItemID.WrathPotion, 3);
            Add("templo", ItemID.TempleKey, "O Templo", "Entre no Templo da Selva.",
                "A Chave do Templo solta da Plantera. O templo fica na Selva subterrânea.",
                player => player.ZoneLihzhardTemple, ItemID.GoldCoin, 5);
            Add("golem", ItemID.LihzahrdPowerCell, "O Golem", "Derrote o Golem.",
                "Ponha a Célula de Energia Lihzahrd no altar do fundo do Templo.", player => Terraria.NPC.downedGolemBoss,
                ItemID.GoldCoin, 30, ItemID.GreaterHealingPotion, 15);
            Add("cultista", ItemID.AncientCultistTrophy, "O Cultista Lunático", "Derrote o Cultista Lunático.",
                "Depois do Golem, ele fica na porta da Masmorra com seus seguidores.",
                player => Terraria.NPC.downedAncientCultist, ItemID.GoldCoin, 40);
            Counted("pilares", ItemID.FragmentSolar, "Os pilares celestiais", "Derrube os quatro pilares celestiais.",
                "Cada pilar cai depois de você derrotar 100 inimigos perto dele.", player => Pillars(), 4,
                ItemID.SuperHealingPotion, 10);
            Add("lua", ItemID.CelestialSigil, "O Senhor da Lua", "Derrote o Senhor da Lua.",
                "Ele chega 1 minuto depois do último pilar. Use a melhor armadura e muita cura.",
                player => Terraria.NPC.downedMoonlord, ItemID.PlatinumCoin, 1);

            group = Bosses;

            Add("reigeleia", ItemID.SlimeCrown, "O Rei Geleia", "Derrote o Rei Geleia.",
                "Use a Coroa de Geleia, ou espere ele vir na Chuva de Geleias.", player => Terraria.NPC.downedSlimeKing,
                ItemID.GoldCoin, 2);
            Add("abelha", ItemID.Abeemination, "A Abelha Rainha", "Derrote a Abelha Rainha.",
                "Quebre a larva numa colmeia da Selva subterrânea, ou use a Abeminação lá.",
                player => Terraria.NPC.downedQueenBee, ItemID.GoldCoin, 4, ItemID.BottledHoney, 10);
            Add("cervo", ItemID.DeerThing, "O Deerclops", "Derrote o Deerclops.", "Use a Coisa de Cervo na neve.",
                player => Terraria.NPC.downedDeerclops, ItemID.GoldCoin, 4, ItemID.WarmthPotion, 3);
            Add("rainhageleia", ItemID.QueenSlimeCrystal, "A Rainha Geleia", "Derrote a Rainha Geleia.",
                "No Modo Difícil, use o Cristal Gelatinoso no Sagrado.", player => Terraria.NPC.downedQueenSlime,
                ItemID.GoldCoin, 10);
            Add("duque", ItemID.TruffleWorm, "O Duque Fishron", "Derrote o Duque Fishron.",
                "Pesque no oceano com a Minhoca de Trufa como isca.", player => Terraria.NPC.downedFishron,
                ItemID.GoldCoin, 20);
            Add("imperatriz", ItemID.EmpressButterfly, "A Imperatriz da Luz", "Derrote a Imperatriz da Luz.",
                "À noite, no Sagrado, mate uma Asa-de-Renda Prismática. Nunca lute de dia.",
                player => Terraria.NPC.downedEmpressOfLight, ItemID.GoldCoin, 25);

            group = Events;

            Add("goblins", ItemID.GoblinBattleStandard, "Exército de Goblins", "Vença o Exército de Goblins.",
                "Use o Estandarte de Batalha Goblin, ou espere eles virem depois de quebrar um orbe.",
                player => Terraria.NPC.downedGoblins, ItemID.GoldCoin, 3);
            Add("ancioes", ItemID.DD2ElderCrystal, "Exército do Ancião", "Vença a primeira onda do Exército do Ancião.",
                "Ponha o Cristal de Eternia no suporte do Taberneiro e defenda o cristal.",
                player => DD2Event.DownedInvasionT1, ItemID.DefenderMedal, 10);
            Add("piratas", ItemID.PirateMap, "Invasão Pirata", "Vença a Invasão Pirata.",
                "No Modo Difícil, use o Mapa Pirata, que cai de inimigos do oceano.", player => Terraria.NPC.downedPirates,
                ItemID.GoldCoin, 10);
            Add("gelida", ItemID.SnowGlobe, "Legião Gélida", "Vença a Legião Gélida.",
                "No Modo Difícil, use o Globo de Neve.", player => Terraria.NPC.downedFrost, ItemID.GoldCoin, 10);
            Add("abobora", ItemID.PumpkinMoonMedallion, "Lua de Abóbora", "Derrote o Rei Abóbora na Lua de Abóbora.",
                "Depois da Plantera, use o Medalhão da Lua de Abóbora à noite.",
                player => Terraria.NPC.downedHalloweenKing, ItemID.GoldCoin, 15);
            Add("luagelida", ItemID.NaughtyPresent, "Lua Gélida", "Derrote a Rainha do Gelo na Lua Gélida.",
                "Depois da Plantera, use o Presente Malcriado à noite.", player => Terraria.NPC.downedChristmasIceQueen,
                ItemID.GoldCoin, 15);
            Add("marcianos", ItemID.MartianConduitPlating, "Loucura Marciana", "Vença a Loucura Marciana.",
                "Depois do Golem, deixe uma Sonda Marciana ver você e fugir.", player => Terraria.NPC.downedMartians,
                ItemID.GoldCoin, 20);

            group = Fishing;

            Counted("pesca1", ItemID.WoodFishingPole, "Primeira missão do Pescador",
                "Entregue um peixe de missão ao Pescador.",
                "Acorde o Pescador na praia. Ele pede um peixe por dia: veja qual na aba Guia, em Pesca.",
                player => player.anglerQuestsFinished, 1, ItemID.FishingPotion, 3);
            Counted("pesca5", ItemID.FishingPotion, "Pescador dedicado", "Entregue 5 peixes de missão.",
                "Um por dia. O dia muda às 4h30 da manhã do jogo.", player => player.anglerQuestsFinished, 5,
                ItemID.CratePotion, 3);
            Counted("pesca10", ItemID.SonarPotion, "Pescador experiente", "Entregue 10 peixes de missão.",
                "O Pescador dá equipamentos de pesca de vez em quando.", player => player.anglerQuestsFinished, 10,
                ItemID.SonarPotion, 3, ItemID.MasterBait, 5);
            Counted("pesca25", ItemID.GoldenFishingRod, "Mestre da pesca", "Entregue 25 peixes de missão.",
                "Com mais missões, ele dá coisas mais raras.", player => player.anglerQuestsFinished, 25,
                ItemID.GoldCoin, 10, ItemID.MasterBait, 10);

            group = Town;

            Counted("moradores5", ItemID.WoodenDoor, "Vilarejo", "Tenha 5 moradores no mundo.",
                "Cada morador precisa de uma casa. Veja como trazer cada um na aba Guia, em Moradores.",
                player => Residents(), 5, ItemID.GoldCoin, 2);
            Counted("moradores10", ItemID.Sign, "Cidade", "Tenha 10 moradores no mundo.",
                "Moradores felizes vendem mais barato. Ninguém gosta de muita gente perto.", player => Residents(), 10,
                ItemID.GoldCoin, 5);
            Counted("moradores15", ItemID.TeleportationPylonPurity, "Cidade grande", "Tenha 15 moradores no mundo.",
                "Moradores felizes vendem Pilones, que levam você de um lugar ao outro.", player => Residents(), 15,
                ItemID.GoldCoin, 10);
            Counted("moradores20", ItemID.Chest, "Capital", "Tenha 20 moradores no mundo.",
                "Alguns só chegam no Modo Difícil ou depois de chefes.", player => Residents(), 20, ItemID.GoldCoin, 15);

            group = Explore;

            Add("cavernas", ItemID.Torch, "Nas cavernas", "Desça até a camada das cavernas.",
                "Leve tochas e cordas. Lá embaixo os minérios e baús são melhores.",
                player => player.ZoneRockLayerHeight, ItemID.SpelunkerPotion, 2, ItemID.SilverCoin, 50);
            Add("selva", ItemID.JungleSpores, "A Selva", "Entre na Selva.", "É verde, com lama e muitas plantas.",
                player => player.ZoneJungle, ItemID.RegenerationPotion, 2, ItemID.SilverCoin, 50);
            Add("deserto", ItemID.SandBlock, "O Deserto", "Entre no Deserto.", "Muita areia e cactos.",
                player => player.ZoneDesert, ItemID.ThornsPotion, 2, ItemID.SilverCoin, 50);
            Add("neve", ItemID.SnowBlock, "A Neve", "Entre no bioma de Neve.", "Muito branco e gelo.",
                player => player.ZoneSnow, ItemID.WarmthPotion, 2, ItemID.SilverCoin, 50);
            Add("oceano", ItemID.Seashell, "O Oceano", "Chegue à praia do oceano.", "Fica nas duas pontas do mundo.",
                player => player.ZoneBeach, ItemID.GillsPotion, 3, ItemID.SilverCoin, 50);
            Add("mal2", ItemID.VilePowder, "Terras do mal", "Entre na Corrupção ou no Carmim.",
                "Roxo ou vermelho. Cuidado: as criaturas lá são mais fortes.",
                player => player.ZoneCorrupt || player.ZoneCrimson, ItemID.HunterPotion, 2, ItemID.SilverCoin, 50);
            Add("ceu", ItemID.Cloud, "O céu", "Suba até o espaço, acima das nuvens.",
                "Ilhas flutuantes têm baús com itens bons. Leve Poções de Queda de Pena.",
                player => player.ZoneSkyHeight, ItemID.FeatherfallPotion, 3, ItemID.SilverCoin, 50);
            Add("cogumelos", ItemID.GlowingMushroom, "Cogumelos brilhantes", "Entre num bioma de cogumelos brilhantes.",
                "Azul e brilhante, nas cavernas ou na superfície.", player => player.ZoneGlowshroom,
                ItemID.GlowingMushroom, 20, ItemID.SilverCoin, 50);
            Add("sagrado", ItemID.PixieDust, "O Sagrado", "Entre no Sagrado.",
                "Aparece no Modo Difícil, colorido e brilhante.", player => player.ZoneHallow, ItemID.HolyWater, 10,
                ItemID.GoldCoin, 1);

            group = Strength;

            Counted("vida300", ItemID.LifeCrystal, "Coração forte", "Chegue a 300 de vida máxima.",
                "Mais Cristais de Vida, nas cavernas.", player => player.statLifeMax, 300, ItemID.HealingPotion, 5);
            Counted("vida400", ItemID.LifeCrystal, "Coração cheio", "Chegue a 400 de vida máxima.",
                "É o máximo com Cristais de Vida.", player => player.statLifeMax, 400, ItemID.GoldCoin, 5);
            Counted("vida500", ItemID.LifeFruit, "Fruta da Vida", "Chegue a 500 de vida máxima.",
                "As Frutas da Vida crescem na Selva subterrânea, depois de um chefe mecânico.",
                player => player.statLifeMax, 500, ItemID.GreaterHealingPotion, 5);
            Counted("mana200", ItemID.ManaCrystal, "Magia", "Chegue a 200 de mana máxima.",
                "Estrelas caem à noite. Com 5 delas, faça um Cristal de Mana.", player => player.statManaMax, 200,
                ItemID.ManaRegenerationPotion, 3);
            Counted("defesa30", ItemID.IronskinPotion, "Bem protegido", "Chegue a 30 de defesa.",
                "Armaduras e acessórios dão defesa. Veja as melhores na aba Guia, em Equipamentos.",
                player => player.statDefense, 30, ItemID.IronskinPotion, 3);
            Counted("defesa60", ItemID.EndurancePotion, "Muralha", "Chegue a 60 de defesa.",
                "Armaduras do Modo Difícil passam disso.", player => player.statDefense, 60, ItemID.EndurancePotion, 3);

            group = Collection;

            Counted("bestiario10", ItemID.Book, "Pesquisador", "Preencha 10% do Bestiário.",
                "Derrote ou chegue perto de criaturas diferentes. A Zoóloga chega com 10%.", player => Bestiary(), 10,
                ItemID.GoldCoin, 1);
            Counted("bestiario25", ItemID.Book, "Naturalista", "Preencha 25% do Bestiário.",
                "Explore biomas diferentes, de dia e de noite.", player => Bestiary(), 25, ItemID.GoldCoin, 5);
            Counted("bestiario50", ItemID.Book, "Sábio da natureza", "Preencha 50% do Bestiário.",
                "Eventos e chefes contam muito.", player => Bestiary(), 50, ItemID.GoldCoin, 10);
            Counted("bestiario100", ItemID.Book, "Enciclopédia viva", "Preencha 100% do Bestiário.",
                "Precisa de tudo, até os eventos raros.", player => Bestiary(), 100, ItemID.PlatinumCoin, 1);

            var made = list;
            list = null;
            return made;
        }

        #endregion
    }
}
