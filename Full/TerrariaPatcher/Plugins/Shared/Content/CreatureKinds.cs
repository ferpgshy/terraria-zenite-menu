using System;
using Terraria;
using Terraria.ID;

namespace TranscendPlugins.Shared.Content
{
    using NPC = Terraria.NPC;

    public static partial class Creatures
    {
        private static bool Special(Player p)
        {
            return p.ZoneDesert || p.ZoneSnow || p.ZoneJungle || p.ZoneCorrupt || p.ZoneCrimson || p.ZoneHallow || p.ZoneBeach ||
                   p.ZoneGlowshroom || p.ZoneMeteor || p.ZoneDungeon || p.ZoneGraveyard;
        }

        private static bool Forest(Player p)
        {
            return p.ZoneOverworldHeight && !Special(p);
        }

        private static bool Underground(Player p)
        {
            return p.ZoneDirtLayerHeight || p.ZoneRockLayerHeight;
        }

        private static int[] L(int type, int least, int most, int oneIn)
        {
            return new[] { type, least, most, oneIn };
        }

        private static void K(string id, string name, string where, string about, Habitat habitat, Func<Player, bool> lives,
            Func<Creature> make, int relic, int coins, params int[][] loot)
        {
            kinds.Add(new Kind
            {
                Id = id, Name = name, Where = where, About = about, Icon = id + "_a", Habitat = habitat, Lives = lives, Make = make,
                Relic = relic, RelicChance = relic > 0 ? 9 : 0, Coins = coins, Loot = loot
            });
        }

        private static void Register()
        {
            kinds.Clear();

            K("brotolho", "Brotolho", "Floresta, de dia",
                "Semente andante de um olho só. Ferida, se enterra e brota atrás de você.",
                Habitat.Ground, p => Forest(p) && Main.dayTime, () => new Brotolho(), 1, 120,
                L(ItemID.Acorn, 1, 3, 2), L(ItemID.Wood, 2, 5, 3));

            K("lampejo", "Lampejo", "Floresta, à noite",
                "Espírito-lanterna que pisca. Aceso, avança; apagado, quase some e não fere.",
                Habitat.Air, p => Forest(p) && !Main.dayTime, () => new Lampejo(), 2, 150,
                L(ItemID.FallenStar, 1, 1, 4));

            K("corvo", "Corvo-Relógio", "Superfície, à noite",
                "Corvo de latão e molas. Circula no alto e solta bombas de engrenagem que viram dentes.",
                Habitat.Air, p => p.ZoneOverworldHeight && !Main.dayTime && !p.ZoneBeach && !p.ZoneDungeon, () => new CorvoRelogio(), 3, 200,
                L(ItemID.Feather, 1, 2, 2), L(ItemID.IronBar, 1, 2, 4));

            K("escaravelho", "Escaravelho Solar", "Deserto, de dia",
                "Besouro que empurra um pequeno sol. Alinhado com você, dispara e deixa fogo no rastro.",
                Habitat.Ground, p => p.ZoneDesert && p.ZoneOverworldHeight && Main.dayTime, () => new EscaravelhoSolar(), 4, 180,
                L(ItemID.AntlionMandible, 1, 1, 3), L(ItemID.SandBlock, 3, 6, 2));

            K("miragem", "Miragem", "Deserto, em cima e embaixo",
                "Brilho de calor com forma de gente. Vira três imagens; só uma é de verdade e lança ondas de calor.",
                Habitat.Air, p => p.ZoneDesert || p.ZoneUndergroundDesert, () => new Miragem(), 5, 200,
                L(ItemID.AncientCloth, 1, 1, 12));

            K("geadeiro", "Geadeiro", "Neve",
                "Caranguejo-eremita com concha de gelo. De frente, a concha segura o golpe: acerte por trás.",
                Habitat.Ground, p => p.ZoneSnow, () => new Geadeiro(), 6, 160,
                L(ItemID.IceBlock, 3, 6, 2));

            K("floco", "Floco Errante", "Neve, à noite ou no subsolo",
                "Floco de neve do tamanho de uma mão. Gira, orbita você e lança seis lascas de uma vez.",
                Habitat.Air, p => p.ZoneSnow && (!Main.dayTime || !p.ZoneOverworldHeight), () => new FlocoErrante(), 7, 170,
                L(ItemID.SnowBlock, 3, 8, 2));

            K("cipo", "Cipó-Laço", "Selva subterrânea, no teto",
                "Cipó pendurado no teto. Joga um laço que puxa você até ele.",
                Habitat.Ceiling, p => p.ZoneJungle && Underground(p), () => new CipoLaco(), 8, 180,
                L(ItemID.Vine, 1, 1, 3), L(ItemID.JungleSpores, 1, 2, 2));

            K("sapo", "Sapo-Trovão", "Selva na superfície (mais na chuva)",
                "Sapo carregado de tempestade. Salta alto e cai com um trovão que corre pelo chão.",
                Habitat.Ground, p => p.ZoneJungle && p.ZoneOverworldHeight, () => new SapoTrovao(), 9, 200,
                L(ItemID.JungleSpores, 1, 3, 2));

            K("orquidea", "Orquídea Mordaz", "Selva",
                "Flor enraizada. Fechada de longe; perto, abre e cospe sementes venenosas em arco.",
                Habitat.Ground, p => p.ZoneJungle, () => new OrquideaMordaz(), 10, 200,
                L(ItemID.JungleSpores, 1, 3, 2), L(ItemID.JungleRose, 1, 1, 40));

            K("farol", "Caranguejo-Farol", "Praia",
                "Caranguejo com um farol nas costas. Se o facho te pega, ele investe de lado.",
                Habitat.Ground, p => p.ZoneBeach && p.ZoneOverworldHeight, () => new CaranguejoFarol(), 11, 200,
                L(ItemID.Seashell, 1, 1, 3), L(ItemID.Coral, 1, 1, 4));

            K("polvo", "Polvo Tinteiro", "Mar",
                "Polvo com tinteiro na cabeça. Dá arrancadas na água e borrifa tinta que escurece a vista.",
                Habitat.Water, p => p.ZoneBeach, () => new PolvoTinteiro(), 12, 200,
                L(ItemID.BlackInk, 1, 1, 2));

            K("toupeira", "Toupeira-Broca", "Subsolo e cavernas",
                "Toupeira com broca no focinho. Nada pela terra debaixo de você e salta para morder.",
                Habitat.Inside, p => Underground(p) && !p.ZoneDungeon && !p.ZoneUnderworldHeight, () => new ToupeiraBroca(), 13, 180,
                L(ItemID.CopperOre, 2, 5, 3), L(ItemID.IronOre, 2, 5, 3), L(ItemID.SilverOre, 2, 4, 5));

            K("esporangio", "Esporângio", "Cogumelos brilhantes",
                "Bolsa de esporos que flutua. Perto de você, incha e estoura numa nuvem que deixa lento.",
                Habitat.Air, p => p.ZoneGlowshroom, () => new Esporangio(), 14, 150,
                L(ItemID.GlowingMushroom, 2, 5, 1));

            K("geodo", "Geodo Vivo", "Cavernas",
                "Pedra que anda. Fechado é duríssimo; aberto, mostra os cristais e atira lascas.",
                Habitat.Ground, p => p.ZoneRockLayerHeight && !p.ZoneUnderworldHeight, () => new GeodoVivo(), 15, 250,
                L(ItemID.Amethyst, 1, 2, 3), L(ItemID.Topaz, 1, 2, 4), L(ItemID.Sapphire, 1, 1, 5), L(ItemID.Ruby, 1, 1, 7),
                L(ItemID.Diamond, 1, 1, 10));

            K("eco", "Eco Sombrio", "Cavernas",
                "Escuridão que voa. Só aparece quando chama, e o chamado confunde.",
                Habitat.Air, p => p.ZoneRockLayerHeight && !p.ZoneUnderworldHeight, () => new EcoSombrio(), 16, 200);

            K("tecela", "Tecelã de Vidro", "Cavernas, no teto",
                "Aranha de vidro. Estica fios cortantes entre o teto e o chão.",
                Habitat.Ceiling, p => p.ZoneRockLayerHeight && !p.ZoneUnderworldHeight, () => new TecelaDeVidro(), 17, 220,
                L(ItemID.Glass, 3, 8, 2), L(ItemID.Cobweb, 2, 6, 2));

            K("vazio", "Vazio Rastejante", "Corrupção",
                "Buraco que rasteja. Puxa tudo para a boca dele.",
                Habitat.Ground, p => p.ZoneCorrupt, () => new VazioRastejante(), 18, 220,
                L(ItemID.RottenChunk, 1, 2, 2));

            K("larva", "Larva Eclipsada", "Corrupção e Carmim",
                "Casulo escuro. Cada golpe acorda uma mariposa que voa em você.",
                Habitat.Ground, p => p.ZoneCorrupt || p.ZoneCrimson, () => new LarvaEclipsada(), 19, 220,
                L(ItemID.VilePowder, 2, 4, 2));

            K("coracao", "Coração Errante", "Carmim",
                "Coração que saiu do corpo. Cada batida é uma onda de choque e cura as criaturas perto.",
                Habitat.Air, p => p.ZoneCrimson, () => new CoracaoErrante(), 20, 220,
                L(ItemID.Vertebrae, 1, 2, 2));

            K("sanguessuga", "Sanguessuga Cantora", "Carmim",
                "Sanguessuga que canta. As notas abrem feridas e a mordida a cura.",
                Habitat.Ground, p => p.ZoneCrimson, () => new SanguessugaCantora(), 21, 200,
                L(ItemID.Vertebrae, 1, 2, 2), L(ItemID.ViciousPowder, 2, 4, 3));

            K("prisma", "Prisma Andante", "Sagrado",
                "Prisma que anda. Lança um leque de três luzes; um tiro nele pode voltar refletido.",
                Habitat.Ground, p => p.ZoneHallow, () => new PrismaAndante(), 22, 400,
                L(ItemID.CrystalShard, 2, 4, 2), L(ItemID.PixieDust, 1, 3, 3));

            K("bolha", "Bolha Sonhadora", "Sagrado",
                "Bolha de sonho. Encostar nela prende você num sonho por um instante.",
                Habitat.Air, p => p.ZoneHallow, () => new BolhaSonhadora(), 23, 300,
                L(ItemID.PixieDust, 2, 4, 2));

            K("grimorio", "Grimório Voador", "Masmorra",
                "Livro de feitiços que voa batendo as páginas. Lança runas de fogo, gelo e arcanas, uma de cada vez.",
                Habitat.Air, p => p.ZoneDungeon, () => new GrimorioVoador(), 24, 350,
                L(ItemID.Book, 1, 1, 2), L(ItemID.Bone, 1, 3, 2));

            K("castical", "Castiçal Assombrado", "Masmorra",
                "Castiçal que flutua. As três chamas se soltam uma a uma e caçam você.",
                Habitat.Air, p => p.ZoneDungeon, () => new CasticalAssombrado(), 25, 350,
                L(ItemID.Bone, 1, 3, 2));

            K("salamandra", "Salamandra de Brasa", "Submundo",
                "Salamandra de brasa viva. Salta em arcos sobre as cinzas e cospe faíscas.",
                Habitat.Ground, p => p.ZoneUnderworldHeight, () => new SalamandraDeBrasa(), 26, 400,
                L(ItemID.AshBlock, 3, 6, 2), L(ItemID.Hellstone, 1, 3, 3));

            K("golem", "Golem de Escória", "Submundo",
                "Golem de escória das forjas. A pisada manda ondas pelo chão; morto, vira dois montinhos vivos.",
                Habitat.Ground, p => p.ZoneUnderworldHeight, () => new GolemDeEscoria(), 27, 500,
                L(ItemID.Hellstone, 2, 4, 2), L(ItemID.Obsidian, 2, 5, 2));

            K("arraia", "Arraia Celeste", "Céu (ilhas flutuantes e espaço)",
                "Arraia do céu alto. Plana em ondas e chama raios sobre quem estiver embaixo.",
                Habitat.Air, p => p.ZoneSkyHeight, () => new ArraiaCeleste(), 28, 300,
                L(ItemID.Feather, 1, 3, 2), L(ItemID.FallenStar, 1, 1, 3));

            K("astrolarva", "Astrolarva", "Meteorito",
                "Larva de estrela cadente, enrolada como pedra em brasa. Rola até você e cospe pedaços de meteoro.",
                Habitat.Ground, p => p.ZoneMeteor, () => new Astrolarva(), 29, 300,
                L(ItemID.Meteorite, 2, 5, 2));

            K("lamentador", "Lamentador", "Cemitério ou Lua de Sangue",
                "Vulto com lanterna fria. Atravessa paredes, o lamento pesa as pernas e, ferido, some e volta noutro lugar.",
                Habitat.Air, p => p.ZoneGraveyard || Main.bloodMoon && p.ZoneOverworldHeight, () => new Lamentador(), 30, 300,
                L(ItemID.Bone, 1, 2, 2));

            // Born only of others.
            K("mariposinha", "Mariposinha", "Sai da Larva Eclipsada", "Mariposa rápida e frágil.", Habitat.Air, p => false,
                () => new Mariposinha(), 0, 10);
            kinds[kinds.Count - 1].Icon = "mariposa_a";
            K("escorinha", "Escorinha", "Sai do Golem de Escória", "Montinho de escória quente que pula.", Habitat.Ground, p => false,
                () => new Escorinha(), 0, 40);
        }
    }
}
