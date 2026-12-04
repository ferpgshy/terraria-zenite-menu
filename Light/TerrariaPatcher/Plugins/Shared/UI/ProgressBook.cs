using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent.Events;
using Terraria.ID;
using TranscendPlugins.Shared.Recipes;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// The bosses and events in the order they usually come, which of them this world has seen, how to bring each
    /// one, what it drops and what it opens up.
    /// </summary>
    public sealed class ProgressBook : GuideBook
    {
        private sealed class Step
        {
            /// <summary>
            /// For an event, which has no creature of its own name.
            /// </summary>
            public string Label;
            public string Group;
            public int Npc;
            public Func<bool> Done;
            public int[] Summons;
            public string How;
            public string Opens;

            /// <summary>
            /// Read when shown, as the language may change after the guide is made.
            /// </summary>
            public string Name
            {
                get { return Label ?? Lang.GetNPCNameValue(Npc); }
            }
        }

        private const string Before = "Antes do Modo Difícil";
        private const string Hard = "Modo Difícil";
        private const string Events = "Eventos";
        private const int WorldId = -1;

        private static readonly List<Step> steps = new List<Step>
        {
            Boss(NPCID.KingSlime, Before, () => Terraria.NPC.downedSlimeKing, "Na superfície, na Chuva de Geleias ou com a Coroa de Geleia, de dia ou de noite.", "Nada que o jogo exija.", ItemID.SlimeCrown),
            Boss(NPCID.EyeofCthulhu, Before, () => Terraria.NPC.downedBoss1, "À noite, com o Olho de Aparência Suspeita. Também vem sozinho com mais de 200 de vida e defesa 10.", "Meteoritos podem cair. Solta Minério de Demonita ou de Carmesim.", ItemID.SuspiciousLookingEye),
            Boss(NPCID.EaterofWorldsHead, Before, () => Terraria.NPC.downedBoss2, "Na Corrupção, com Isca de Verme, ou quebrando 3 Orbes das Sombras.", "Meteoritos, o Taberneiro e a Dríade. Pode quebrar os orbes à vontade.", ItemID.WormFood),
            Boss(NPCID.BrainofCthulhu, Before, () => Terraria.NPC.downedBoss2, "No Carmim, com a Coluna Sangrenta, ou quebrando 3 Corações de Carmesim.", "Meteoritos, o Taberneiro e a Dríade.", ItemID.BloodySpine),
            Boss(NPCID.QueenBee, Before, () => Terraria.NPC.downedQueenBee, "Na Selva subterrânea, quebrando uma larva na colmeia ou com a Abeminação.", "O Curandeiro pode morar no mundo.", ItemID.Abeemination),
            Boss(NPCID.SkeletronHead, Before, () => Terraria.NPC.downedBoss3, "À noite, falando com o Ancião na porta da Masmorra. Também com o Boneco Vudu do Alfaiate.", "Entrar na Masmorra, o Mecânico e o Alfaiate.", ItemID.ClothierVoodooDoll),
            Boss(NPCID.Deerclops, Before, () => Terraria.NPC.downedDeerclops, "Na neve, com a Coisa de Cervo. Às vezes vem sozinho à noite, na neve.", "Nada que o jogo exija.", ItemID.DeerThing),
            Boss(NPCID.WallofFlesh, Before, () => Main.hardMode, "No Submundo, jogando um Boneco Vudu do Guia na lava.", "O Modo Difícil: altares dão minérios novos, o Sagrado aparece e as infecções crescem mais rápido.", ItemID.GuideVoodooDoll),
            Boss(NPCID.QueenSlimeBoss, Hard, () => Terraria.NPC.downedQueenSlime, "No Sagrado, com o Cristal Gelatinoso.", "Montaria e asas de geleia.", ItemID.QueenSlimeCrystal),
            Boss(NPCID.Retinazer, Hard, () => Terraria.NPC.downedMechBoss2, "À noite, com o Olho Mecânico.", "Almas da Visão. Os três mecânicos liberam a Plantera.", ItemID.MechanicalEye),
            Boss(NPCID.TheDestroyer, Hard, () => Terraria.NPC.downedMechBoss1, "À noite, com o Verme Mecânico.", "Almas do Poder. O primeiro mecânico traz o Engenheiro.", ItemID.MechanicalWorm),
            Boss(NPCID.SkeletronPrime, Hard, () => Terraria.NPC.downedMechBoss3, "À noite, com o Crânio Mecânico.", "Almas do Pavor.", ItemID.MechanicalSkull),
            Boss(NPCID.Plantera, Hard, () => Terraria.NPC.downedPlantBoss, "Na Selva subterrânea, quebrando o Bulbo da Plantera, que só nasce depois dos três mecânicos.", "A chave do Templo, o Ciborgue, as luas de Abóbora e Gélida e a Masmorra mais forte.", 0),
            Boss(NPCID.Golem, Hard, () => Terraria.NPC.downedGolemBoss, "No Templo, pondo a Célula de Energia Lihzahrd no altar.", "O Cultista Lunático aparece na porta da Masmorra.", ItemID.LihzahrdPowerCell),
            Boss(NPCID.DukeFishron, Hard, () => Terraria.NPC.downedFishron, "Pescando no oceano com a Minhoca de Trufa como isca.", "Nada que o jogo exija.", ItemID.TruffleWorm),
            Boss(NPCID.HallowBoss, Hard, () => Terraria.NPC.downedEmpressOfLight, "À noite, no Sagrado, matando uma Asa-de-Renda Prismática.", "Nada que o jogo exija. De dia ela mata com um golpe.", 0),
            Boss(NPCID.CultistBoss, Hard, () => Terraria.NPC.downedAncientCultist, "Na porta da Masmorra, depois do Golem, matando os cultistas.", "Os quatro pilares celestiais.", 0),
            Boss(NPCID.MoonLordCore, Hard, () => Terraria.NPC.downedMoonlord, "Depois dos quatro pilares, ou com o Sigilo Celestial.", "O fim do jogo: as melhores armas e o Luminita.", ItemID.CelestialSigil),
            Event("Exército de Goblins", NPCID.GoblinWarrior, () => Terraria.NPC.downedGoblins, "Com o Estandarte de Batalha Goblin, ou sozinho depois de quebrar um orbe.", "O Inventor Goblin pode ser resgatado.", ItemID.GoblinBattleStandard),
            Event("Lua de Sangue", NPCID.BloodZombie, null, "Sozinha em algumas noites, ou com a Lágrima Sangrenta.", "Pescar na Lua de Sangue dá criaturas e itens raros.", ItemID.BloodMoonStarter),
            Event("Eclipse Solar", NPCID.Mothron, null, "Sozinho em alguns dias do Modo Difícil, ou com a Tábua Solar.", "Depois dos mecânicos, a Mariposa Gigante aparece.", ItemID.SolarTablet),
            Event("Invasão Pirata", NPCID.PirateCaptain, () => Terraria.NPC.downedPirates, "No Modo Difícil, com o Mapa Pirata, que cai de inimigos no oceano.", "O Pirata pode morar no mundo.", ItemID.PirateMap),
            Event("Legião Gélida", NPCID.SnowmanGangsta, () => Terraria.NPC.downedFrost, "No Modo Difícil, com o Globo de Neve.", "O Papai Noel, no Natal.", ItemID.SnowGlobe),
            Event("Exército do Ancião", NPCID.DD2Betsy, () => DD2Event.DownedInvasionT3, "Com o Cristal de Eternia no suporte do Taberneiro.", "Armas e sentinelas do Taberneiro.", ItemID.DD2ElderCrystal),
            Event("Lua de Abóbora", NPCID.Pumpking, () => Terraria.NPC.downedHalloweenKing, "À noite, depois da Plantera, com o Medalhão da Lua de Abóbora.", "Armas e troféus de Halloween.", ItemID.PumpkinMoonMedallion),
            Event("Lua Gélida", NPCID.IceQueen, () => Terraria.NPC.downedChristmasIceQueen, "À noite, depois da Plantera, com o Presente Malcriado.", "Armas e troféus de Natal.", ItemID.NaughtyPresent),
            Event("Loucura Marciana", NPCID.MartianSaucerCore, () => Terraria.NPC.downedMartians, "Depois do Golem, quando uma Sonda Marciana vê você e foge.", "Armas marcianas e a montaria do disco.", 0),
            Event("Pilares celestiais", NPCID.LunarTowerSolar, () => Terraria.NPC.downedTowerSolar && Terraria.NPC.downedTowerVortex && Terraria.NPC.downedTowerNebula && Terraria.NPC.downedTowerStardust, "Aparecem quando o Cultista Lunático morre. Cada um cai com 100 inimigos dele derrotados.", "O Senhor da Lua.", 0)
        };

        private static Step Boss(int npc, string group, Func<bool> done, string how, string opens, int summon)
        {
            return new Step
            {
                Group = group, Npc = npc, Done = done, How = how, Opens = opens,
                Summons = summon > 0 ? new[] { summon } : new int[0]
            };
        }

        private static Step Event(string name, int npc, Func<bool> done, string how, string opens, int summon)
        {
            var step = Boss(npc, Events, done, how, opens, summon);
            step.Label = name;
            return step;
        }

        protected override string Placeholder
        {
            get { return "Buscar chefe ou evento"; }
        }

        protected override string[] Groups
        {
            get { return new[] { Before, Hard, Events }; }
        }

        protected override string[] Intro
        {
            get
            {
                return new[]
                {
                    "Os chefes e os eventos na ordem em que costumam vir. Os já vencidos neste mundo aparecem apagados.",
                    "Comece pelo Resumo do mundo, no alto da lista, para ver o que falta e o que fazer agora."
                };
            }
        }

        /// <summary>
        /// What has been beaten changes as the game goes on.
        /// </summary>
        private uint loadedAt;

        protected override bool IsOutOfDate
        {
            get { return Main.GameUpdateCount - loadedAt > 300; }
        }

        protected override List<GuideEntry> Load()
        {
            loadedAt = Main.GameUpdateCount;

            var list = new List<GuideEntry>
            {
                new GuideEntry { Id = WorldId, Name = "Resumo do mundo", Group = "", Item = ItemID.WorldGlobe }
            };

            for (var i = 0; i < steps.Count; i++)
            {
                var step = steps[i];
                if (!Fits(step)) continue;

                list.Add(new GuideEntry
                {
                    Id = i, Name = step.Name, Group = step.Group, Npc = step.Npc,
                    Dim = !Main.gameMenu && step.Done != null && IsDone(step)
                });
            }

            return list;
        }

        /// <summary>
        /// A world has only one of the two evil bosses.
        /// </summary>
        private static bool Fits(Step step)
        {
            if (Main.gameMenu) return true;
            if (step.Npc == NPCID.EaterofWorldsHead) return !WorldGen.crimson;
            if (step.Npc == NPCID.BrainofCthulhu) return WorldGen.crimson;

            return true;
        }

        private static bool IsDone(Step step)
        {
            try
            {
                return step.Done != null && step.Done();
            }
            catch (Exception)
            {
                return false;
            }
        }

        protected override string Summary(GuideEntry entry)
        {
            if (entry.Id == WorldId) return "O que este mundo já viu e o que vem depois.";

            var step = steps[entry.Id];
            if (step.Done == null) return step.Group + ". Pode acontecer de novo a qualquer hora.";

            return step.Group + (IsDone(step) ? ". Já vencido neste mundo." : ". Ainda não vencido.");
        }

        protected override int PlaceDetails(GuideEntry entry, int x, int y, int width, bool draw)
        {
            if (entry.Id == WorldId) return PlaceWorld(x, y, width, draw);

            var top = y;
            var step = steps[entry.Id];

            y += Block(x, y, width, draw, (left, at, room, now) =>
            {
                var start = at;
                at += Title("Como chamar", left, at, now);
                at += Text(step.How, left, at, room, now);

                foreach (var item in step.Summons) at += 6 + ItemLine(item, Lang.GetItemNameValue(item), left, at + 6, room, now);

                return at - start;
            }) + BlockGap;

            y += Block(x, y, width, draw, (left, at, room, now) =>
            {
                var start = at;
                at += Title("O que libera", left, at, now);
                at += Text(step.Opens, left, at, room, now);
                return at - start;
            }) + BlockGap;

            var drops = RecipeIndex.DropsOf(step.Npc);

            if (drops.Count > 0)
            {
                y += Block(x, y, width, draw, (left, at, room, now) =>
                {
                    var start = at;
                    at += Title("O que solta", left, at, now);
                    foreach (var drop in drops) at += ItemLine(drop.Item, drop.Text, left, at, room, now) + 4;
                    return at - start;
                });
            }

            return y - top;
        }

        private int PlaceWorld(int x, int y, int width, bool draw)
        {
            var top = y;

            if (Main.gameMenu) return Text("Entre num mundo para ver o resumo dele.", x, y, width, draw, Gui.TextDim);

            var beaten = 0;
            var bosses = 0;
            Step next = null;

            foreach (var step in steps)
            {
                if (step.Group == Events || !Fits(step)) continue;

                bosses++;
                if (IsDone(step)) beaten++;
                else if (next == null) next = step;
            }

            y += Block(x, y, width, draw, (left, at, room, now) =>
            {
                var start = at;
                at += Title("Este mundo", left, at, now);
                at += Text((Main.hardMode ? "Modo Difícil." : "Antes do Modo Difícil.") + " Dificuldade: " + Difficulty() +
                           ". " + (WorldGen.crimson ? "Mundo de Carmim." : "Mundo de Corrupção."), left, at, room, now);
                at += Text("Chefes vencidos: " + beaten + " de " + bosses + "." +
                           (Main.hardMode ? " Altares quebrados: " + WorldGen.altarCount + "." : ""), left, at, room, now);
                return at - start;
            }) + BlockGap;

            y += Block(x, y, width, draw, (left, at, room, now) =>
            {
                var start = at;
                at += Title("Próximo passo", left, at, now);

                if (next == null) at += Text("Todos os chefes foram vencidos. Agora é juntar os melhores itens.", left, at, room, now);
                else
                {
                    at += Text(next.Name + ". " + next.How, left, at, room, now);
                    foreach (var item in next.Summons) at += 6 + ItemLine(item, Lang.GetItemNameValue(item), left, at + 6, room, now);
                }

                return at - start;
            }) + BlockGap;

            var missing = ResidentBook.Missing();

            y += Block(x, y, width, draw, (left, at, room, now) =>
            {
                var start = at;
                at += Title("Moradores", left, at, now);
                at += Text(missing.Count == 0
                    ? "Todos os moradores que vivem no mundo já estão aqui."
                    : "Ainda não vieram: " + string.Join(", ", missing) + ". Veja em Moradores como trazer cada um.", left, at,
                    room, now);
                return at - start;
            });

            return y - top;
        }

        private static string Difficulty()
        {
            if (Main.IsJourneyMode) return "Jornada";
            if (Main.masterMode) return "Mestre";
            return Main.expertMode ? "Perito" : "Clássico";
        }
    }
}
