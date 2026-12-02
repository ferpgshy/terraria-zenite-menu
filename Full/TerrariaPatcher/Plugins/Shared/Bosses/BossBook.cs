using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PluginLoader;
using Terraria;
using Terraria.Audio;
using Terraria.Chat;
using Terraria.GameContent;
using Terraria.GameContent.Events;
using Terraria.ID;
using Terraria.Localization;
using TranscendPlugins.Shared.Places;
using Npc = Terraria.NPC;

namespace TranscendPlugins.Shared.Bosses
{
    /// <summary>
    /// Every boss that can be summoned, what each one needs and how it comes.
    /// </summary>
    public static class BossBook
    {
        private const string Early = "Antes do Modo Difícil";
        private const string Late = "Modo Difícil";
        private const string Extra = "Extras e chefes de eventos";

        /// <summary>
        /// How near whoever turns into Skeletron the player has to be, in pixels. It leaves for good from 2000 on.
        /// </summary>
        private const float CursedReach = 1600f;

        // What message 17 does. The server breaks the block and tells everyone whether it is gone.
        private const int ActionTryKillTile = 20;

        // What message 61 asks for besides creatures.
        private const int AskForMoonLord = -8;
        private const int AskForMechdusa = -16;

        /// <summary>
        /// The whole list, in the order of the game's own Bestiary.
        /// </summary>
        public static readonly List<Boss> All = Build();

        private static int Me
        {
            get { return Main.myPlayer; }
        }

        private static Player Player
        {
            get { return Main.LocalPlayer; }
        }

        #region The list

        private static List<Boss> Build()
        {
            return new List<Boss>
            {
                Common(NPCID.KingSlime, 7, "geleiarei", "Em qualquer lugar, a qualquer hora.", BossHour.Any,
                    BossPlace.Anywhere, () => Npc.downedSlimeKing),

                Common(NPCID.EyeofCthulhu, 0, "olho", "À noite, em qualquer lugar.", BossHour.Night,
                    BossPlace.Anywhere, () => Npc.downedBoss1),

                With(Common(NPCID.EaterofWorldsHead, 2, "devorador",
                    "Na Corrupção ou no Carmim. Some fora de lá. A vitória pode trazer um meteorito.",
                    BossHour.Any, BossPlace.Evil, () => Npc.downedBoss2), boss =>
                {
                    boss.Slots = 75;
                    boss.Parts = new int[]
                    {
                        NPCID.EaterofWorldsHead, NPCID.EaterofWorldsBody, NPCID.EaterofWorldsTail
                    };
                }),

                With(Common(NPCID.BrainofCthulhu, 23, "cerebro",
                    "No Carmim. Some fora de lá. A vitória pode trazer um meteorito.", BossHour.Any,
                    BossPlace.Crimson, () => Npc.downedBoss2), boss => boss.Slots = 45),

                With(Common(NPCID.QueenBee, 14, "abelha", "Na Selva Subterrânea. Fica furiosa fora dela.",
                    BossHour.Any, BossPlace.Jungle, () => Npc.downedQueenBee), boss => boss.Cry = Buzz),

                new Boss
                {
                    Id = "esqueletron", Group = Early, Type = NPCID.SkeletronHead, Head = 19,
                    Parts = new int[] { NPCID.SkeletronHead },
                    About = "À noite, com o Velho, na entrada do Calabouço.",
                    Hour = BossHour.Night, Place = BossPlace.Cursed, Beaten = () => Npc.downedBoss3,
                    Summon = () => SummonSkeletron(false),
                    Ask = () => NetMessage.SendData(MessageID.MiscDataSync, -1, -1, null, Me, 1f),
                    Warning = () => Main.netMode != 0 && FindCursed() >= 0 &&
                                    Main.npc[FindCursed()].type == NPCID.Clothier
                        ? "Ele vai aparecer perto do Alfaiate e pode matar moradores." : null
                },

                Common(NPCID.Deerclops, 39, "cervoclope", "Na Neve. De longe, ele não toma dano.", BossHour.Any,
                    BossPlace.Snow, () => Npc.downedDeerclops),

                new Boss
                {
                    Id = "parede", Group = Early, Type = NPCID.WallofFlesh, Head = 22,
                    Parts = new int[] { NPCID.WallofFlesh },
                    About = "No Submundo, com uma ponte longa. Teletransporte na luta mata na hora.",
                    Hour = BossHour.Any, Place = BossPlace.Underworld, Beaten = () => Main.hardMode,
                    Summon = SummonWall,
                    Warning = () => "Ela nunca para, e tem lava por todo lado: tenha uma ponte longa." +
                                    (Main.hardMode
                                        ? "" : " Vencer a Parede de Carne começa o Modo Difícil neste mundo, para sempre.")
                },

                In(Late, Common(NPCID.QueenSlimeBoss, 38, "geleiarainha", "Em qualquer lugar. O normal é no Sagrado.",
                    BossHour.Any, BossPlace.Hallow, () => Npc.downedQueenSlime)),

                With(Mechanical(NPCID.TheDestroyer, 25, "destruidor", () => Npc.downedMechBoss1),
                    boss =>
                    {
                        boss.Slots = 105;
                        boss.Parts = new int[]
                        {
                            NPCID.TheDestroyer, NPCID.TheDestroyerBody, NPCID.TheDestroyerTail
                        };
                    }),

                With(Mechanical(NPCID.Retinazer, 15, "gemeos", () => Npc.downedMechBoss2), boss =>
                {
                    boss.Parts = new int[] { NPCID.Retinazer, NPCID.Spazmatism };
                    boss.GetName = () => Language.GetTextValue("Enemies.TheTwins");
                    boss.Summon = () => SpawnNear(NPCID.Retinazer) & SpawnNear(NPCID.Spazmatism);
                    boss.Ask = () =>
                    {
                        AskFor(NPCID.Retinazer);
                        AskFor(NPCID.Spazmatism);
                    };
                }),

                Mechanical(NPCID.SkeletronPrime, 18, "alfa", () => Npc.downedMechBoss3),

                new Boss
                {
                    Id = "plantera", Group = Late, Type = NPCID.Plantera, Head = 11,
                    Parts = new int[] { NPCID.Plantera },
                    About = "Na Selva Subterrânea. Fica furiosa fora dela.",
                    Hour = BossHour.Any, Place = BossPlace.Jungle, Beaten = () => Npc.downedPlantBoss,
                    Summon = () => SpawnNear(NPCID.Plantera), Ask = BreakBulb,
                    Refusal = () => Main.netMode != 0 && FindBulb() == null
                        ? "No multiplayer, precisa ter um Bulbo da Plantera perto." : null,
                    Warning = () => Npc.downedPlantBoss || Main.hardMode && Npc.downedMechBoss1 &&
                                    Npc.downedMechBoss2 && Npc.downedMechBoss3
                        ? null : "Ela vem depois dos três chefes mecânicos. Vencer agora fica salvo no mundo."
                },

                new Boss
                {
                    Id = "golem", Group = Late, Type = NPCID.Golem, Head = 5, Parts = new int[] { NPCID.Golem },
                    About = "No Templo da Selva, perto do Altar Lagharto.",
                    Hour = BossHour.Any, Place = BossPlace.Temple, Beaten = () => Npc.downedGolemBoss,
                    Summon = () =>
                    {
                        Npc.SpawnOnPlayer(Me, NPCID.Golem);
                        return Npc.AnyNPCs(NPCID.Golem);
                    },
                    Ask = () => AskFor(NPCID.Golem), Cry = Roar,
                    Warning = () => Npc.downedGolemBoss || Main.hardMode && Npc.downedPlantBoss
                        ? null : "Ele vem depois da Plantera. Vencer agora fica salvo no mundo."
                },

                new Boss
                {
                    Id = "duque", Group = Late, Type = NPCID.DukeFishron, Head = 4,
                    Parts = new int[] { NPCID.DukeFishron },
                    About = "No Oceano. Fica furioso longe dele.",
                    Hour = BossHour.Any, Place = BossPlace.Ocean, Beaten = () => Npc.downedFishron,
                    Summon = SummonDuke, Ask = AskForDuke, Tries = 3
                },

                new Boss
                {
                    Id = "imperatriz", Group = Late, Type = NPCID.HallowBoss, Head = 37,
                    Parts = new int[] { NPCID.HallowBoss },
                    About = "À noite. De dia, qualquer golpe dela mata.",
                    Hour = BossHour.RealNight, Place = BossPlace.Hallow, Beaten = () => Npc.downedEmpressOfLight,
                    Summon = SummonEmpress, Ask = LacewingTrap.Start,

                    // In a remix world it is her own depth that counts, not the hour, and once angry she stays that
                    // way. She goes up to 500 pixels above the player, and further while charging.
                    Refusal = () => Main.remixWorld && Player.Center.Y - 1000f < Main.worldSurface * 16.0
                        ? "Neste mundo, ela fica furiosa perto da superfície. Vá mais fundo." : null
                },

                new Boss
                {
                    Id = "cultista", Group = Late, Type = NPCID.CultistBoss, Head = 24,
                    Parts = new int[] { NPCID.CultistBoss },
                    About = "Em qualquer lugar. O normal é na entrada do Calabouço.",
                    Hour = BossHour.Any, Place = BossPlace.Dungeon, Beaten = () => Npc.downedAncientCultist,
                    Summon = SummonCultist, Refusal = LunarRefusal,
                    Warning = () => "Vencer o Cultista traz as quatro colunas dos Eventos Lunares."
                },

                new Boss
                {
                    Id = "senhor", Group = Late, Type = NPCID.MoonLordCore, Head = 8,
                    Parts = new int[] { NPCID.MoonLordCore, NPCID.MoonLordHead, NPCID.MoonLordHand },
                    About = "Em qualquer lugar, a qualquer hora.",
                    Hour = BossHour.Any, Place = BossPlace.Anywhere, Beaten = () => Npc.downedMoonlord,
                    GetName = () => Language.GetTextValue("Enemies.MoonLord"),
                    Summon = SummonMoonLord, Ask = () => AskFor(AskForMoonLord), Cry = Roar,
                    Refusal = () => LunarRefusal() ?? (Npc.AnyNPCs(NPCID.CultistBoss)
                        ? "Termine a luta com o Cultista primeiro." : null) ?? MoonLordRefusal(),
                    Warning = () => Npc.downedMoonlord || Main.hardMode && Npc.downedGolemBoss
                        ? null : "Ele costuma ser o último chefe. Vencer agora fica salvo no mundo."
                },

                new Boss
                {
                    // With ai[3] at 1 it is stronger and always drops the Chippy set.
                    Id = "chapeu", Group = Extra, Type = NPCID.SkeletronHead, Head = 19,
                    Parts = new int[] { NPCID.SkeletronHead },
                    About = "À noite, no Calabouço. É mais forte e sempre solta os itens do Chippy.",
                    Hour = BossHour.Night, Place = BossPlace.Cursed,
                    GetName = () => "Esqueletron Chapéu Vermelho",
                    Summon = () => SummonSkeletron(true)
                },

                new Boss
                {
                    // Nothing in how it fights depends on the world. Only what it drops, and whether a server brings
                    // it, do.
                    Id = "mechdusa", Group = Extra, Type = NPCID.SkeletronPrime, Head = 18, Slots = 115,
                    Parts = new int[]
                    {
                        NPCID.SkeletronPrime, NPCID.TheDestroyer, NPCID.Retinazer, NPCID.Spazmatism
                    },
                    About = "À noite. São os três chefes mecânicos em um só.",
                    Hour = BossHour.Night, Place = BossPlace.Anywhere, GetName = () => "Mechdusa",
                    Summon = SummonMechdusa, Ask = () => AskFor(AskForMechdusa), Cry = Roar,
                    Refusal = () => Main.netMode != 0 && !SpecialSeedFeatures.Mechdusa
                        ? "No multiplayer, ela só aparece em mundos da semente dela." : null,
                    Warning = () => Npc.downedMechBoss1 && Npc.downedMechBoss2 && Npc.downedMechBoss3
                        ? null : "Vencer a Mechdusa conta como vencer os três chefes mecânicos."
                },

                // None of these needs its event to be going on. For the Old One's Army, the pirates and the Martians
                // the game only keeps whether the event was beaten. For the two moons it keeps each of these, but
                // only when they die with their moon up, which is also when they drop their things. Without a crystal
                // the first two only look for players within 200 pixels, so they need the target they are given.
                Event(NPCID.DD2DarkMageT1, 32, "magosombrio", "Do Exército do Ancião, sem precisar do evento.",
                    BossHour.Any, () => DD2Event.DownedInvasionT1, NPCID.DD2DarkMageT1, NPCID.DD2DarkMageT3),
                Event(NPCID.DD2OgreT2, 33, "ogro", "Do Exército do Ancião, sem precisar do evento.",
                    BossHour.Any, () => DD2Event.DownedInvasionT2, NPCID.DD2OgreT2, NPCID.DD2OgreT3),
                Event(NPCID.DD2Betsy, 34, "betsy", "Do Exército do Ancião, sem precisar do evento.",
                    BossHour.Any, () => DD2Event.DownedInvasionT3, NPCID.DD2Betsy),

                With(Event(NPCID.PirateShip, 26, "holandes", "Da Invasão Pirata. Precisa de muito espaço aberto.",
                    BossHour.Any, () => Npc.downedPirates, NPCID.PirateShip), boss =>
                {
                    boss.Place = BossPlace.Sky;
                    boss.Summon = SummonShip;
                }),

                Event(NPCID.MartianSaucerCore, 9, "disco", "Da Loucura de Marte, sem precisar do evento.",
                    BossHour.Any, () => Npc.downedMartians, NPCID.MartianSaucerCore),
                Event(NPCID.MourningWood, 10, "arvore", "À noite. Fora da Lua de Abóbora, quase não solta itens.",
                    BossHour.RealNight, () => Npc.downedHalloweenTree, NPCID.MourningWood),
                Event(NPCID.Pumpking, 13, "reibobora", "À noite. Fora da Lua de Abóbora, não solta os itens dele.",
                    BossHour.RealNight, () => Npc.downedHalloweenKing, NPCID.Pumpking),
                Event(NPCID.Everscream, 3, "everscream", "À noite. Fora da Lua Congelada, não solta os itens dele.",
                    BossHour.RealNight, () => Npc.downedChristmasTree, NPCID.Everscream),
                Event(NPCID.SantaNK1, 17, "papainoel", "À noite. Fora da Lua Congelada, não solta os itens dele.",
                    BossHour.RealNight, () => Npc.downedChristmasSantank, NPCID.SantaNK1),
                Event(NPCID.IceQueen, 6, "rainhagelo", "À noite. Fora da Lua Congelada, não solta os itens dela.",
                    BossHour.RealNight, () => Npc.downedChristmasIceQueen, NPCID.IceQueen)
            };
        }

        private static Boss With(Boss boss, Action<Boss> change)
        {
            change(boss);
            return boss;
        }

        private static Boss In(string group, Boss boss)
        {
            boss.Group = group;
            return boss;
        }

        /// <summary>
        /// One that is summoned with an item, which a server takes for an answer from anyone.
        /// </summary>
        private static Boss Common(int type, int head, string id, string about, BossHour hour, BossPlace place,
            Func<bool> beaten)
        {
            return new Boss
            {
                Id = id, About = about, Group = Early, Type = type, Parts = new[] { type }, Head = head, Hour = hour,
                Place = place, Beaten = beaten, Summon = () => SpawnNear(type), Ask = () => AskFor(type), Cry = Roar
            };
        }

        private static Boss Mechanical(int type, int head, string id, Func<bool> beaten)
        {
            var boss = In(Late, Common(type, head, id, "À noite, em qualquer lugar.", BossHour.Night,
                BossPlace.Anywhere, beaten));

            boss.Warning = () => beaten() || Main.hardMode
                ? null : "Vencer um chefe mecânico antes do Modo Difícil fica salvo no mundo.";

            return boss;
        }

        private static Boss Event(int type, int head, string id, string about, BossHour hour, Func<bool> beaten,
            params int[] parts)
        {
            return new Boss
            {
                Id = id, About = about, Group = Extra, Type = type, Parts = parts, Head = head, Hour = hour,
                Place = BossPlace.Anywhere, Beaten = beaten, Summon = () => SpawnNear(type)
            };
        }

        #endregion

        #region What to check first

        /// <summary>
        /// Why a boss cannot be summoned where the player is now, at this hour, or null when it can.
        /// </summary>
        public static string Refusal(Boss boss)
        {
            if (!Player.active || Player.dead || Player.ghost) return "Espere voltar à vida.";
            if (boss.IsHere) return boss.Name + " já está aqui.";

            switch (boss.Hour)
            {
                case BossHour.Night:
                    if (Main.IsItDay()) return boss.Name + " só vem à noite.";
                    break;
                case BossHour.RealNight:
                    if (Main.dayTime) return boss.Name + " só vem à noite.";
                    break;
            }

            if (Main.netMode == 0 && CountFreeSlots() < boss.Slots)
                return "Tem criaturas demais no mundo. Mate algumas e tente de novo.";

            return (boss.Refusal == null ? null : boss.Refusal()) ?? PlaceRefusal(boss.Place);
        }

        private static int CountFreeSlots()
        {
            var free = 0;

            for (var i = 0; i < Main.maxNPCs; i++)
                if (!Main.npc[i].active) free++;

            return free;
        }

        /// <summary>
        /// Why somewhere cannot be fought in where the player is now, or null when it can. These are the same
        /// conditions the bosses themselves go by.
        /// </summary>
        public static string PlaceRefusal(BossPlace place)
        {
            var player = Player;
            var surface = Main.worldSurface * 16.0;

            switch (place)
            {
                case BossPlace.Cursed:
                    var cursed = CursedPlace();

                    return cursed != null && Math.Abs(cursed.Value.X - player.Center.X) < CursedReach &&
                           Math.Abs(cursed.Value.Y - player.Center.Y) < CursedReach
                        ? null : "Fique perto de onde ele aparece.";

                case BossPlace.Evil:
                    return player.ZoneCorrupt || player.ZoneCrimson ? null : "Só na Corrupção ou no Carmim.";

                case BossPlace.Crimson:
                    return player.ZoneCrimson ? null : "Só no Carmim.";

                case BossPlace.Jungle:
                    return player.ZoneJungle && player.position.Y >= surface &&
                           player.position.Y <= Main.UnderworldLayer * 16 ? null : "Só na Selva Subterrânea.";

                case BossPlace.Temple:
                    return (player.ZoneLihzhardTemple || player.ZoneJungle) && player.Center.Y >= surface &&
                           HasAltar() ? null : "Só perto do Altar Lagharto.";

                case BossPlace.Ocean:
                    return player.position.Y >= 800f && player.position.Y <= surface &&
                           (player.position.X <= 6400f || player.position.X >= Main.maxTilesX * 16 - 6400)
                        ? null : "Só no Oceano.";

                case BossPlace.Snow:
                    return player.ZoneSnow ? null : "Só na Neve.";

                case BossPlace.Underworld:
                    var x = player.Center.X / 16f;

                    // The game asks for five rows less, but its tongue catches anyone above this one at once.
                    return player.position.Y < Main.UnderworldLayer * 16 ? "Só no Submundo."
                        : PlaceFinder.IsNearEnd(x) ? "Você está perto demais da borda do mundo."
                        : null;

                default:
                    return null;
            }
        }

        /// <summary>
        /// Whether the death aura would kill a boss as soon as it appears, with all that beating it does to the world.
        /// It is in another plugin, which can only be reached through the loader.
        /// </summary>
        public static bool WouldDie(Boss boss)
        {
            var plugin = Loader.GetPlugin("EnemyLife");
            if (plugin == null || !plugin.Enabled || !IsOn(plugin, "DeathAura") || Player.hostile) return false;

            return !IsOn(plugin, "SpareBosses") ||
                   !ContentSamples.NpcsByNetId[boss.Type].TreatedAsABossForRainbowBoulders;
        }

        private static bool IsOn(PluginBase plugin, string name)
        {
            var setting = plugin.GetSetting(name);
            return setting != null && setting.Serialize() == "true";
        }

        /// <summary>
        /// Beating the Cultist always brings four more pillars, even with the ones from before still up, and beating
        /// the Moon Lord ends the event with them still there. The flag for the event never reaches a client, so this
        /// goes by the pillars themselves as well.
        /// </summary>
        private static string LunarRefusal()
        {
            if (Npc.MoonLordCountdown > 0 || Npc.AnyNPCs(NPCID.MoonLordCore)) return "O Senhor da Lua já está vindo.";

            return Npc.LunarApocalypseIsUp || Npc.AnyNPCs(NPCID.LunarTowerSolar) ||
                   Npc.AnyNPCs(NPCID.LunarTowerVortex) || Npc.AnyNPCs(NPCID.LunarTowerNebula) ||
                   Npc.AnyNPCs(NPCID.LunarTowerStardust) ? "Termine os Eventos Lunares primeiro." : null;
        }

        /// <summary>
        /// What a server checks before it starts the countdown. It says nothing when it refuses.
        /// </summary>
        private static string MoonLordRefusal()
        {
            if (Main.netMode == 0) return null;
            if (!Main.hardMode || !Npc.downedGolemBoss) return "O servidor só invoca ele depois do Golem.";
            if (Npc.AnyDanger()) return "O servidor não invoca ele durante outro chefe ou invasão.";

            return Npc.AnyoneNearCultists() ? "Tem alguém perto dos cultistas do Calabouço." : null;
        }

        /// <summary>
        /// Whether a boss came after a server was asked for it. The Moon Lord only does when a countdown is over.
        /// </summary>
        public static bool HasCome(Boss boss)
        {
            return boss.IsHere || boss.Type == NPCID.MoonLordCore && Npc.MoonLordCountdown > 0;
        }

        #endregion

        #region Summoning in single player

        /// <summary>
        /// What the game does for most of them, announcement included. It looks for ground within 84 blocks to the
        /// sides and 52 up or down, and gives up without a word when there is none, as in the sky. Those that go
        /// through blocks can then be put anywhere, since all that is left to do is done by SpawnBoss.
        /// </summary>
        private static bool SpawnNear(int type)
        {
            Npc.SpawnOnPlayer(Me, type);

            if (!Npc.AnyNPCs(type) && ContentSamples.NpcsByNetId[type].noTileCollide)
                Npc.SpawnBoss((int) Player.Center.X - 900 * Player.direction, (int) Player.Center.Y - 500, type, Me);

            // The game may have announced one for this night, which would come as well.
            if (type == NPCID.EyeofCthulhu) WorldGen.spawnEye = false;

            return Npc.AnyNPCs(type);
        }

        private static void Announce(int type)
        {
            ChatHelper.BroadcastChatMessage(NetworkText.FromKey("Announcement.HasAwoken",
                NetworkText.FromKey(Lang.GetNPCName(type).Key)), ChatColors.BossOrEvent);
        }

        private static void Roar()
        {
            SoundEngine.PlaySound(SoundID.Roar, (int) Player.position.X, (int) Player.position.Y, 0);
        }

        private static void Buzz()
        {
            SoundEngine.PlaySound(SoundID.Item173, (int) Player.position.X, (int) Player.position.Y);
        }

        /// <summary>
        /// Finds whoever turns into Skeletron, or gives -1. A server takes the last of the Old Man and the Clothier it
        /// comes across, and here it is always the Old Man.
        /// </summary>
        public static int FindCursed()
        {
            if (Main.netMode == 0) return Npc.FindFirstNPC(NPCID.OldMan);

            for (var i = Main.maxNPCs - 1; i >= 0; i--)
            {
                var npc = Main.npc[i];
                if (npc.active && (npc.type == NPCID.OldMan || npc.type == NPCID.Clothier)) return i;
            }

            return -1;
        }

        /// <summary>
        /// Where Skeletron comes from, or null when it cannot. In single player the Old Man can be brought back for
        /// it, so without him that is the entrance of the Dungeon.
        /// </summary>
        public static Vector2? CursedPlace()
        {
            var cursed = FindCursed();

            if (cursed >= 0) return Main.npc[cursed].Center;
            if (Main.netMode != 0 || !WorldGen.InWorld(Main.dungeonX, Main.dungeonY, 10)) return null;

            return new Vector2(Main.dungeonX * 16 + 8, Main.dungeonY * 16 - 20);
        }

        /// <summary>
        /// Brings the Old Man back to the entrance of the Dungeon, as the game does by day, or gives -1.
        /// </summary>
        public static int BringOldMan()
        {
            if (Main.netMode != 0 || !WorldGen.InWorld(Main.dungeonX, Main.dungeonY, 10)) return -1;

            var index = Npc.NewNPC(Npc.GetSpawnSourceForTownSpawn(), Main.dungeonX * 16 + 8, Main.dungeonY * 16,
                NPCID.OldMan);

            if (index >= Main.maxNPCs) return -1;

            var old = Main.npc[index];
            old.homeless = false;
            old.homeTileX = Main.dungeonX;
            old.homeTileY = Main.dungeonY;

            return index;
        }

        /// <summary>
        /// Does by hand what NPC.SpawnSkeletron does. That one also takes the Clothier, and whichever of the two comes
        /// last decides the place, which can be far away. Once Skeletron has been beaten, an Old Man is only there for
        /// two updates, so he is brought back and cursed in the same one.
        /// </summary>
        private static bool SummonSkeletron(bool redHat)
        {
            var index = Npc.FindFirstNPC(NPCID.OldMan);

            if (index < 0) index = BringOldMan();
            if (index < 0) return false;

            var old = Main.npc[index];
            var head = Npc.NewNPC(Npc.GetBossSpawnSource(Me), (int) old.position.X + old.width / 2,
                (int) old.position.Y + old.height / 2, NPCID.SkeletronHead);

            if (head >= Main.maxNPCs) return false;

            // He roars and is gone in his next update.
            old.ai[3] = 1f;
            if (redHat) Main.npc[head].ai[3] = 1f;

            Announce(NPCID.SkeletronHead);
            return true;
        }

        /// <summary>
        /// It is put at least 1200 pixels away from every player, on the side of the nearest end of the world, and
        /// crosses the world from there.
        /// </summary>
        private static bool SummonWall()
        {
            Npc.SpawnWOF(Player.position);
            return Npc.AnyNPCs(NPCID.WallofFlesh);
        }

        /// <summary>
        /// What NPC.SpawnMechQueen does, for any world. The game's own takes for granted that SpawnOnPlayer works, and
        /// reads Main.npc[-1] when it does not.
        /// </summary>
        private static bool SummonMechdusa()
        {
            // -2 is what makes this one the body of the others, and has it announced as the Mechdusa.
            Npc.mechQueen = -2;

            var found = SpawnNear(NPCID.SkeletronPrime) ? Npc.FindFirstNPC(NPCID.SkeletronPrime) : -1;

            Npc.mechQueen = found;
            if (found < 0) return false;

            var source = Npc.GetBossSpawnSource(Me);
            var x = (int) Main.npc[found].Center.X;
            var y = (int) Main.npc[found].Center.Y;

            Npc.NewNPC(source, x, y, NPCID.Retinazer, 1);
            Npc.NewNPC(source, x, y, NPCID.Spazmatism, 1);

            var worm = Npc.NewNPC(source, x, y, NPCID.TheDestroyer, 1);
            Npc.NewNPC(source, x, y, NPCID.Probe, 1, 0f, 0f, worm, -1f);
            Npc.NewNPC(source, x, y, NPCID.Probe, 1, 0f, 0f, worm, 1f);

            return true;
        }

        /// <summary>
        /// SpawnOnPlayer brings it 100 pixels below one of the player's bobbers, and only there.
        /// </summary>
        private static bool SummonDuke()
        {
            var index = Npc.NewNPC(Npc.GetBossSpawnSource(Me), (int) Player.Center.X + 300 * Player.direction,
                (int) Player.Center.Y + 100, NPCID.DukeFishron);

            if (index >= Main.maxNPCs) return false;

            Announce(NPCID.DukeFishron);
            return true;
        }

        /// <summary>
        /// What happens when a Prismatic Lacewing dies, with the player in its place.
        /// </summary>
        private static bool SummonEmpress()
        {
            Npc.SpawnBoss((int) Player.Center.X, (int) Player.Center.Y - 200, NPCID.HallowBoss, Me);
            return Npc.AnyNPCs(NPCID.HallowBoss);
        }

        /// <summary>
        /// Takes the ritual away and brings who it was for. The next ritual is as far off as if this one had been seen
        /// through.
        /// </summary>
        private static bool SummonCultist()
        {
            WorldGen.GetRidOfCultists();

            var index = Npc.NewNPC(Npc.GetBossSpawnSource(Me), (int) Player.Center.X + 176 * Player.direction,
                (int) Player.Bottom.Y - 2, NPCID.CultistBoss);

            if (index >= Main.maxNPCs) return false;

            Main.npc[index].direction = Main.npc[index].spriteDirection = -Player.direction;
            CultistRitual.TabletDestroyed();

            return true;
        }

        /// <summary>
        /// What is left to do when the countdown ends.
        /// </summary>
        private static bool SummonMoonLord()
        {
            WorldGen.GetRidOfCultists();
            Npc.SpawnOnPlayer(Me, NPCID.MoonLordCore);

            return Npc.AnyNPCs(NPCID.MoonLordCore);
        }

        /// <summary>
        /// It runs into blocks, so it needs as much open space as the game asks for.
        /// </summary>
        private static bool SummonShip()
        {
            for (var distance = 60; distance >= -60; distance -= 10)
            {
                var x = (int) Player.Center.X / 16 + distance * Player.direction;
                var y = (int) Player.Center.Y / 16;

                if (Math.Abs(distance) < 20 || !WorldGen.InWorld(x, y, 60) ||
                    Collision.SolidTiles(x - 20, x + 20, y - 40, y - 10)) continue;

                if (Npc.NewNPC(Npc.GetBossSpawnSource(Me), x * 16 + 8, (y - 10) * 16, NPCID.PirateShip) >= Main.maxNPCs)
                    return false;

                Announce(NPCID.PirateShip);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Turns the Dark Mage and the Ogre to the player, in single player. Without a crystal they only do it
        /// themselves within 200 pixels, so one would not move at all and the other would always walk to the right.
        /// </summary>
        public static void TurnArmy()
        {
            if (Main.netMode != 0 || DD2Event.Ongoing) return;

            for (var i = 0; i < Main.maxNPCs; i++)
            {
                var npc = Main.npc[i];

                if (npc.active && npc.ai[0] <= 0f && (npc.type == NPCID.DD2DarkMageT1 ||
                    npc.type == NPCID.DD2DarkMageT3 || npc.type == NPCID.DD2OgreT2 || npc.type == NPCID.DD2OgreT3))
                    npc.TargetClosest();
            }
        }

        /// <summary>
        /// Whether something is one of the bosses of the moon that is up, which keep coming until dawn.
        /// </summary>
        public static bool IsOfMoonNow(Boss boss)
        {
            return boss.Type == NPCID.MourningWood || boss.Type == NPCID.Pumpking
                ? Main.pumpkinMoon
                : Main.snowMoon && (boss.Type == NPCID.Everscream || boss.Type == NPCID.SantaNK1 ||
                                    boss.Type == NPCID.IceQueen);
        }

        /// <summary>
        /// Whether something is a boss or part of one. The pillars are not: with them gone, the Moon Lord would come.
        /// </summary>
        public static bool IsBoss(Npc npc)
        {
            return npc.TreatedAsABossForRainbowBoulders && npc.type != NPCID.LunarTowerSolar &&
                   npc.type != NPCID.LunarTowerVortex && npc.type != NPCID.LunarTowerNebula &&
                   npc.type != NPCID.LunarTowerStardust;
        }

        #endregion

        #region Finding what they need

        private static Point? Find(int reach, Func<Tile, bool> test)
        {
            var middle = Player.Center.ToTileCoordinates();

            for (var x = middle.X - reach; x < middle.X + reach; x++)
            {
                for (var y = middle.Y - reach; y < middle.Y + reach; y++)
                {
                    if (!WorldGen.InWorld(x, y, 1)) continue;

                    var tile = Main.tile[x, y];
                    if (tile != null && tile.active() && test(tile)) return new Point(x, y);
                }
            }

            return null;
        }

        /// <summary>
        /// Whether there is a Lihzahrd Altar near enough for the game to find it. Without one it does nothing at all.
        /// </summary>
        private static bool HasAltar()
        {
            return Find(20, tile => tile.type == TileID.LihzahrdAltar && tile.frameX == 18 && tile.frameY == 0) != null;
        }

        /// <summary>
        /// Finds a Plantera's Bulb near enough to call it, which is less than 50 blocks counting both ways together.
        /// </summary>
        private static Point? FindBulb()
        {
            return Find(22, tile => tile.type == TileID.PlanteraBulb);
        }

        #endregion

        #region Asking a server

        /// <summary>
        /// The server does not check the hour, the place or the item, and never answers.
        /// </summary>
        private static void AskFor(int what)
        {
            NetMessage.SendData(MessageID.SpawnBossUseLicenseStartEvent, -1, -1, null, Me, what);
        }

        /// <summary>
        /// The server has to find one of the player's bobbers. A new projectile is sent at once and messages are read
        /// in order, so it is there when the second one is. Without a fishing rod in hand it is gone again in its next
        /// update.
        /// </summary>
        private static void AskForDuke()
        {
            Projectile.NewProjectile(Player.GetProjectileSource_Misc(0), Player.Center.X + 300 * Player.direction,
                Player.Center.Y, 0f, 0f, ProjectileID.BobberWooden, 0, 0f, Me);

            AskFor(NPCID.DukeFishron);
        }

        /// <summary>
        /// Has the server break a bulb, which is how Plantera is always called. It leaves the block alone if it has
        /// not sent that part of the world to the player yet.
        /// </summary>
        private static void BreakBulb()
        {
            var bulb = FindBulb();

            if (bulb != null)
                NetMessage.SendData(MessageID.TileManipulation, -1, -1, null, ActionTryKillTile, bulb.Value.X, bulb.Value.Y);
        }

        #endregion

        /// <summary>
        /// Draws a boss's head from the map. They are all loaded with the game.
        /// </summary>
        public static void DrawHead(Boss boss, Rectangle area)
        {
            var heads = TextureAssets.NpcHeadBoss;
            if (boss.Head < 0 || boss.Head >= heads.Length || heads[boss.Head] == null) return;

            var texture = heads[boss.Head].Value;
            if (texture == null || texture.Width <= 1) return;

            var size = new Vector2(texture.Width, texture.Height);
            var scale = Math.Min(1f, Math.Min(area.Width / size.X, area.Height / size.Y));

            Main.spriteBatch.Draw(texture, area.Center.ToVector2(), null, Color.White, 0f, size / 2f, scale,
                SpriteEffects.None, 0f);
        }
    }

    /// <summary>
    /// Brings the Empress of Light on a server the way a player does: lets out a Prismatic Lacewing and kills it.
    /// </summary>
    public static class LacewingTrap
    {
        private static int updatesLeft;

        /// <summary>
        /// The server takes this for anything that can be caught, as long as there is room for it. It goes away after
        /// a second outside the Hallow, and cannot be hurt more than 300 pixels from the player.
        /// </summary>
        public static void Start()
        {
            var player = Main.LocalPlayer;

            Npc.ReleaseNPC((int) player.Center.X, (int) player.Center.Y - 48, NPCID.EmpressButterfly, 0, player.whoAmI);
            updatesLeft = 180;
        }

        public static void Stop()
        {
            updatesLeft = 0;
        }

        /// <summary>
        /// Called in every update, to kill it once the server has brought it. The hour is checked again, because she
        /// would come furious by day.
        /// </summary>
        public static void Update()
        {
            if (updatesLeft <= 0) return;

            updatesLeft--;
            if (Main.dayTime) return;

            for (var i = 0; i < Main.maxNPCs; i++)
            {
                var npc = Main.npc[i];
                if (!npc.active || npc.type != NPCID.EmpressButterfly || npc.releaseOwner != Main.myPlayer) continue;

                npc.StrikeNPC(9999, 0f, 1, false, false, Main.myPlayer);
                updatesLeft = 0;
                return;
            }
        }
    }
}
