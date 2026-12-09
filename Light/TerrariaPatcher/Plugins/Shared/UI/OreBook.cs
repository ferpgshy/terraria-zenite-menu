using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// Every ore of the game: where it is, the pickaxe it takes, how it comes into the world, the bar it makes, and
    /// whether this world has it.
    /// </summary>
    public sealed class OreBook : GuideBook
    {
        private const string Early = "Antes do Hardmode";
        private const string Hard = "Hardmode";

        private sealed class Ore
        {
            public int Item, Tile, Bar, Power;
            public string Group, Where, How;

            /// <summary>
            /// Which of the world's draws it is in: 0 to 3 the pairs of the start, 4 to 6 the pairs of the Hardmode,
            /// 7 the infection's ore, or -1 for none.
            /// </summary>
            public int Draw = -1;
        }

        private const string Altars =
            "Depois de vencer a Parede de Carne, quebre os Altares Demoníacos ou Carmesins com o Martelo de Pwn, que ela " +
            "deixa cair. Cada altar quebrado espalha minério pelo subterrâneo: o 1º Cobalto ou Paládio, o 2º Mithril ou " +
            "Oricalco, o 3º Adamantita ou Titânio, e depois repete, com menos minério a cada volta.";

        private static readonly Ore[] Ores =
        {
            new Ore { Item = ItemID.CopperOre, Tile = TileID.Copper, Bar = ItemID.CopperBar, Power = 35, Group = Early, Draw = 0,
                Where = "Logo abaixo da superfície, no Subsolo e nas Cavernas. É o mais comum." },
            new Ore { Item = ItemID.TinOre, Tile = TileID.Tin, Bar = ItemID.TinBar, Power = 35, Group = Early, Draw = 0,
                Where = "Logo abaixo da superfície, no Subsolo e nas Cavernas. É o mais comum." },
            new Ore { Item = ItemID.IronOre, Tile = TileID.Iron, Bar = ItemID.IronBar, Power = 35, Group = Early, Draw = 1,
                Where = "Do pé da superfície até as Cavernas, mais no Subsolo." },
            new Ore { Item = ItemID.LeadOre, Tile = TileID.Lead, Bar = ItemID.LeadBar, Power = 35, Group = Early, Draw = 1,
                Where = "Do pé da superfície até as Cavernas, mais no Subsolo." },
            new Ore { Item = ItemID.SilverOre, Tile = TileID.Silver, Bar = ItemID.SilverBar, Power = 35, Group = Early, Draw = 2,
                Where = "No Subsolo e, mais ainda, nas Cavernas." },
            new Ore { Item = ItemID.TungstenOre, Tile = TileID.Tungsten, Bar = ItemID.TungstenBar, Power = 35, Group = Early, Draw = 2,
                Where = "No Subsolo e, mais ainda, nas Cavernas." },
            new Ore { Item = ItemID.GoldOre, Tile = TileID.Gold, Bar = ItemID.GoldBar, Power = 35, Group = Early, Draw = 3,
                Where = "Nas Cavernas, a parte mais funda antes do Submundo, onde o fundo fica cinza e escuro." },
            new Ore { Item = ItemID.PlatinumOre, Tile = TileID.Platinum, Bar = ItemID.PlatinumBar, Power = 35, Group = Early, Draw = 3,
                Where = "Nas Cavernas, a parte mais funda antes do Submundo, onde o fundo fica cinza e escuro." },
            new Ore { Item = ItemID.Meteorite, Tile = TileID.Meteorite, Bar = ItemID.MeteoriteBar, Power = 50, Group = Early,
                Where = "Na cratera onde um meteoro cair, na superfície.",
                How = "Depois que você quebra uma Esfera Sombria ou um Coração Carmesim, ou vence o Devorador de Mundos ou o " +
                      "Cérebro de Cthulhu, um meteoro pode cair à noite. O jogo avisa no chat. No Absoluto, dá para fazer " +
                      "um cair em Mundo, Eventos." },
            new Ore { Item = ItemID.DemoniteOre, Tile = TileID.Demonite, Bar = ItemID.DemoniteBar, Power = 55, Group = Early, Draw = 7,
                Where = "No fundo dos abismos da Corrupção, perto das Esferas Sombrias.",
                How = "Num mundo com Corrupção. O Olho de Cthulhu e o Devorador de Mundos também deixam cair." },
            new Ore { Item = ItemID.CrimtaneOre, Tile = TileID.Crimtane, Bar = ItemID.CrimtaneBar, Power = 55, Group = Early, Draw = 7,
                Where = "No fundo das fendas do Carmim, perto dos Corações Carmesins.",
                How = "Num mundo com Carmim. O Olho de Cthulhu e o Cérebro de Cthulhu também deixam cair." },
            new Ore { Item = ItemID.Hellstone, Tile = TileID.Hellstone, Bar = ItemID.HellstoneBar, Power = 65, Group = Early,
                Where = "No Submundo, no fundo do mundo, entre a cinza e a lava.",
                How = "Leve uma Poção de Pele de Obsidiana: a lava fica perto. A barra também pede Obsidiana." },
            new Ore { Item = ItemID.CobaltOre, Tile = TileID.Cobalt, Bar = ItemID.CobaltBar, Power = 100, Group = Hard, Draw = 4,
                Where = "Espalhado pelo Subsolo e pelas Cavernas.", How = Altars },
            new Ore { Item = ItemID.PalladiumOre, Tile = TileID.Palladium, Bar = ItemID.PalladiumBar, Power = 100, Group = Hard, Draw = 4,
                Where = "Espalhado pelo Subsolo e pelas Cavernas.", How = Altars },
            new Ore { Item = ItemID.MythrilOre, Tile = TileID.Mythril, Bar = ItemID.MythrilBar, Power = 110, Group = Hard, Draw = 5,
                Where = "Nas Cavernas, mais fundo que o Cobalto.", How = Altars },
            new Ore { Item = ItemID.OrichalcumOre, Tile = TileID.Orichalcum, Bar = ItemID.OrichalcumBar, Power = 110, Group = Hard, Draw = 5,
                Where = "Nas Cavernas, mais fundo que o Paládio.", How = Altars },
            new Ore { Item = ItemID.AdamantiteOre, Tile = TileID.Adamantite, Bar = ItemID.AdamantiteBar, Power = 150, Group = Hard, Draw = 6,
                Where = "Nas Cavernas mais fundas, perto do Submundo.", How = Altars },
            new Ore { Item = ItemID.TitaniumOre, Tile = TileID.Titanium, Bar = ItemID.TitaniumBar, Power = 150, Group = Hard, Draw = 6,
                Where = "Nas Cavernas mais fundas, perto do Submundo.", How = Altars },
            new Ore { Item = ItemID.ChlorophyteOre, Tile = TileID.Chlorophyte, Bar = ItemID.ChlorophyteBar, Power = 200, Group = Hard,
                Where = "Na lama da Selva subterrânea.",
                How = "Aparece no Hardmode e cresce aos poucos na lama da Selva. Para minerar, precisa da Picareta-Machado " +
                      "ou do Drax, feitos com Barras Consagradas, que os chefes mecânicos deixam cair." },
            new Ore { Item = ItemID.LunarOre, Tile = TileID.LunarOre, Bar = ItemID.LunarBar, Power = 225, Group = Hard,
                Where = "Não nasce no mundo.",
                How = "O Senhor da Lua deixa cair. Colocada no mundo, só sai com as picaretas feitas de fragmentos lunares." }
        };

        protected override string Placeholder
        {
            get { return "Buscar minério"; }
        }

        protected override string[] Groups
        {
            get { return new[] { Early, Hard }; }
        }

        protected override string[] Intro
        {
            get
            {
                return new[]
                {
                    "Escolha um minério para ver onde ele fica, a picareta que precisa e como ele aparece.",
                    "Os que este mundo não tem ficam mais apagados na lista.",
                    "Na superfície quase não há minério: desça. E mundos maiores têm mais, porque a quantidade acompanha o tamanho."
                };
            }
        }

        protected override bool IsOutOfDate
        {
            get { return true; }
        }

        protected override List<GuideEntry> Load()
        {
            var list = new List<GuideEntry>();

            foreach (var ore in Ores)
            {
                var name = Lang.GetItemNameValue(ore.Item);
                list.Add(new GuideEntry { Id = ore.Item, Item = ore.Item, Name = name, Group = ore.Group, Dim = InWorld(ore) == false });
            }

            return list;
        }

        protected override string Summary(GuideEntry entry)
        {
            var ore = Find(entry.Id);
            return ore == null ? entry.Group : entry.Group + ". Picareta com poder " + ore.Power + " ou mais.";
        }

        protected override int PlaceDetails(GuideEntry entry, int x, int y, int width, bool draw)
        {
            var ore = Find(entry.Id);
            if (ore == null) return 0;

            var top = y;

            y += Block(x, y, width, draw, (left, at, room, now) =>
            {
                var start = at;
                at += Title("Onde fica", left, at, now);
                at += Text(ore.Where, left, at, room, now);
                if (ore.How != null) at += 6 + Small(ore.How, left, at + 6, room, now);
                return at - start;
            }) + BlockGap;

            y += Block(x, y, width, draw, (left, at, room, now) =>
            {
                var start = at;
                at += Title("Para minerar", left, at, now);
                at += Text("Picareta (ou broca) com poder " + ore.Power + " ou mais. " + Pickaxes(ore.Power), left, at, room, now);

                var mine = Mine();
                if (mine != null) at += 6 + Small(mine.Name + ", a sua melhor, tem poder " + mine.pick + (mine.pick >= ore.Power ? ": dá para minerar." : ": ainda não dá."),
                    left, at + 6, room, now, mine.pick >= ore.Power ? Gui.TextNormal : Gui.TextWarn);
                return at - start;
            }) + BlockGap;

            var world = WorldLine(ore);
            if (world != null)
            {
                y += Block(x, y, width, draw, (left, at, room, now) =>
                {
                    var start = at;
                    at += Title("Neste mundo", left, at, now);
                    at += Text(world, left, at, room, now);
                    return at - start;
                }) + BlockGap;
            }

            y += Block(x, y, width, draw, (left, at, room, now) =>
            {
                var start = at;
                at += Title("Vira barra", left, at, now);
                var needed = OresPerBar(ore);
                at += ItemLine(ore.Bar, Lang.GetItemNameValue(ore.Bar) + (needed > 0 ? ": " + needed + " minérios por barra, numa fornalha." : "."),
                    left, at, room, now);
                return at - start;
            });

            return y - top;
        }

        private static Ore Find(int item)
        {
            foreach (var ore in Ores)
                if (ore.Item == item) return ore;
            return null;
        }

        private static string Pickaxes(int power)
        {
            if (power <= 35) return "Qualquer picareta serve, até a de Cobre.";
            if (power <= 50) return "A de Tungstênio, a de Ouro, a de Platina ou melhor.";
            if (power <= 55) return "A de Ouro, a de Platina ou melhor.";
            if (power <= 65) return "A Picareta do Pesadelo (Demonita) ou a Morte (Carmesita).";
            if (power <= 100) return "A Picareta Derretida, feita com Pedra Infernal, ou melhor.";
            if (power <= 110) return "A picareta ou a broca de Cobalto ou de Paládio.";
            if (power <= 150) return "A picareta ou a broca de Mithril ou de Oricalco.";
            if (power <= 200) return "A Picareta-Machado ou o Drax.";
            return "As picaretas feitas de fragmentos lunares.";
        }

        private static Item Mine()
        {
            if (Main.gameMenu) return null;

            var best = Main.LocalPlayer.GetBestPickaxe();
            return best == null || best.IsAir || best.pick <= 0 ? null : best;
        }

        /// <summary>
        /// Whether the world in play has it: true, false, or null when that is not known (no world, or the draw not made
        /// yet).
        /// </summary>
        private static bool? InWorld(Ore ore)
        {
            if (Main.gameMenu || ore.Draw < 0) return null;

            if (ore.Draw == 7) return Main.drunkWorld || (WorldGen.crimson ? ore.Tile == TileID.Crimtane : ore.Tile == TileID.Demonite);

            var drawn = Drawn(ore.Draw);
            if (drawn <= 0) return null;
            return drawn == ore.Tile;
        }

        private static int Drawn(int draw)
        {
            switch (draw)
            {
                case 0: return WorldGen.SavedOreTiers.Copper;
                case 1: return WorldGen.SavedOreTiers.Iron;
                case 2: return WorldGen.SavedOreTiers.Silver;
                case 3: return WorldGen.SavedOreTiers.Gold;
                case 4: return WorldGen.SavedOreTiers.Cobalt;
                case 5: return WorldGen.SavedOreTiers.Mythril;
                default: return WorldGen.SavedOreTiers.Adamantite;
            }
        }

        private static string WorldLine(Ore ore)
        {
            if (Main.gameMenu || ore.Draw < 0) return null;

            var has = InWorld(ore);
            if (has == null)
                return ore.Draw >= 4
                    ? "O jogo ainda não sorteou este par: ele escolhe quando você quebra o primeiro altar no Hardmode."
                    : null;

            if (ore.Draw == 7)
                return has.Value
                    ? "Este mundo tem " + Lang.GetItemNameValue(ore.Item) + "."
                    : "Este mundo não tem: ele tem a outra infecção. Na Forja de Mundos, a infecção Mesclada traz as duas.";

            if (has.Value) return "O jogo sorteou este para o seu mundo.";

            return ore.Draw >= 4
                ? "O jogo sorteou o outro do par para o seu mundo."
                : "O jogo sorteou o outro do par para o seu mundo. Num mundo criado na Forja de Mundos com Os dois, há os dois.";
        }

        /// <summary>
        /// How many ores the game's recipe for the bar takes.
        /// </summary>
        private static int OresPerBar(Ore ore)
        {
            for (var i = 0; i < Recipe.numRecipes; i++)
            {
                var recipe = Main.recipe[i];
                if (recipe == null || recipe.createItem == null || recipe.createItem.type != ore.Bar) continue;

                foreach (var needed in recipe.requiredItem)
                    if (needed != null && needed.type == ore.Item) return needed.stack;
            }

            return 0;
        }
    }
}
