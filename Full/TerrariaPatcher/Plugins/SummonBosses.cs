using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Microsoft.Xna.Framework;
using PluginLoader;
using Terraria;
using TranscendPlugins.Shared;
using Terraria.GameContent.Events;
using Terraria.ID;
using TranscendPlugins.Shared.Bosses;
using TranscendPlugins.Shared.Places;
using TranscendPlugins.Shared.UI;

namespace TranscendPlugins
{
    [PluginDescription("Summons any boss from the menu. If you are not already where it has to be fought, it first finds a " +
                       "safe and open place there and takes you to it, never inside blocks. It also makes it night for " +
                       "those that need it, and in single player holds back dawn until they are gone. On a server it " +
                       "asks for the boss, and for the night, which changes for everyone.")]
    public class SummonBosses : PluginBase, IPluginPreUpdate, IPluginUpdate, IPluginUpdateTime, IBossList
    {
        /// <summary>
        /// How long to stay at a new place before anything else, in updates, so that the picture is back, the biome is
        /// known, and so is where the player is to a server.
        /// </summary>
        private const int Pause = 60;

        /// <summary>
        /// How long to wait for a server, in updates.
        /// </summary>
        private const int AnswerTime = 300;

        /// <summary>
        /// How long there is to use something again to confirm it, in milliseconds.
        /// </summary>
        private const int TimeToConfirm = 10000;

        /// <summary>
        /// The Underworld is small islands in a sea of lava, and the Wall of Flesh never stops. It is there about 13
        /// seconds after it is summoned, and 8 in Expert mode.
        /// </summary>
        private const string NeedsBridge = "Faça uma ponte longa antes de invocar, porque tem lava por todo lado e a " +
                                           "parede não para. O Construir fácil ajuda.";

        [SettingDescription("Removes every boss, without their items and without counting as beating them.")]
        private readonly HotkeySetting SendAway = new Hotkey();

        private readonly PlaceFinder finder = new PlaceFinder();

        /// <summary>
        /// Only made when the menu asks for them, because plugins are loaded before the game has read its texts.
        /// </summary>
        private IList<BossCard> cards;

        /// <summary>
        /// The boss that was last warned about, and since when.
        /// </summary>
        private readonly Stopwatch sinceWarned = new Stopwatch();
        private Boss warnedAbout;
        private string warnedOf;

        /// <summary>
        /// The bosses that dawn is being held back for.
        /// </summary>
        private readonly List<Boss> nightFor = new List<Boss>();

        /// <summary>
        /// The boss of the last trip in single player, which the player may call in the usual way.
        /// </summary>
        private Boss visited;

        /// <summary>
        /// Whether the steps going on only take the player somewhere.
        /// </summary>
        private bool isVisit;

        /// <summary>
        /// Whether the player was told that the hour would change for everyone on the server, and said yes to it.
        /// </summary>
        private bool mayChangeHour;

        /// <summary>
        /// The world all of this is about. The game makes a new one of these every time one is entered.
        /// </summary>
        private WorldSections world;

        public SummonBosses()
        {
            SendAway.Value.Action = SendThemAway;

            EnabledChanged += () => { if (!Enabled) Reset(); };
        }

        public IList<BossCard> Cards
        {
            get { return cards ?? (cards = BossBook.All.Select(MakeCard).ToList()); }
        }

        public bool IsBusy
        {
            get { return finder.IsBusy; }
        }

        public void Cancel()
        {
            if (!finder.IsBusy) return;

            finder.Stop();
            LacewingTrap.Stop();

            Panel.Tell("Cancelado. O que já foi pedido ao servidor ainda pode acontecer.");
        }

        private BossCard MakeCard(Boss boss)
        {
            return new BossCard
            {
                Id = boss.Id,
                Name = boss.Name,
                About = boss.About,
                Group = boss.Group,
                Picture = area => BossBook.DrawHead(boss, area),
                IsBeaten = () => boss.IsBeaten,
                Go = () =>
                {
                    var refusal = CannotGo(boss);
                    var hour = HourWarning(boss, true);

                    if (refusal != null || !Warn(boss, hour)) Start(Visit(boss), refusal, hour);
                },
                CannotGo = () => CannotGo(boss),
                Summon = () =>
                {
                    var refusal = CannotSummon(boss);

                    if (refusal != null || IsOnlyTrip(boss) || !Warn(boss, Warning(boss)))
                        Start(Call(boss), refusal, HourWarning(boss, false));
                },
                CannotSummon = () => CannotSummon(boss)
            };
        }

        private void Reset()
        {
            finder.Stop();
            LacewingTrap.Stop();

            warnedAbout = null;
            visited = null;
            nightFor.Clear();
        }

        #region Hooks

        public void OnPreUpdate()
        {
            if (ReferenceEquals(world, Main.sectionManager)) return;

            world = Main.sectionManager;
            Reset();
        }

        public void OnUpdate()
        {
            LacewingTrap.Update();
            BossBook.TurnArmy();

            if (!finder.IsBusy) return;

            finder.Update();

            if (!finder.IsBusy && finder.Problem != null) Panel.Tell(finder.Problem, true);
        }

        /// <summary>
        /// Comes at the end of every update of the clock. There is nothing to undo once the boss is gone.
        /// </summary>
        public void OnUpdateTime()
        {
            if (Main.dayTime) visited = null;
            else if (visited != null && visited.IsHere) HoldNight(visited);

            nightFor.RemoveAll(boss => !boss.IsHere);

            // A moon event always brings more of its own bosses, and would never end.
            if (nightFor.Any(boss => !BossBook.IsOfMoonNow(boss))) Night.Hold();
        }

        /// <summary>
        /// Holds dawn back until a boss is gone. That starts right away, because the clock moves on before the hook
        /// above comes again.
        /// </summary>
        private void HoldNight(Boss boss)
        {
            if (boss.Hour == BossHour.Any) return;
            if (!nightFor.Contains(boss)) nightFor.Add(boss);

            if (!BossBook.IsOfMoonNow(boss)) Night.Hold();
        }

        #endregion

        #region Starting

        private string CannotGo(Boss boss)
        {
            if (finder.IsBusy) return "Espere terminar a busca de agora.";

            // It would be night for everyone, for a boss that cannot come.
            if (Main.netMode != 0 && boss.Ask == null && boss.Hour != BossHour.Any) return Option.SoloOnly;

            return Travel.WhyNot(Player);
        }

        /// <summary>
        /// What is in the way wherever the player is. The rest depends on whether they have to go anywhere.
        /// </summary>
        private string CannotSummon(Boss boss)
        {
            if (finder.IsBusy) return "Espere terminar a busca de agora.";
            if (Main.netMode != 0 && boss.Ask == null) return Option.SoloOnly;
            if (Player.dead || Player.ghost) return "Espere voltar à vida.";

            if (boss.IsHere) return boss.Name + " já está aqui.";

            // Before the hour is changed, which on a server is for everyone. Plantera's is about the place, and a bulb
            // is looked for first.
            return boss.Refusal == null || IsAboutPlace(boss) ? null : boss.Refusal();
        }

        /// <summary>
        /// Whether summoning a boss now only takes the player there, because they have to get ready for it first.
        /// </summary>
        private static bool IsOnlyTrip(Boss boss)
        {
            return boss.Place == BossPlace.Underworld && BossBook.PlaceRefusal(boss.Place) != null;
        }

        /// <summary>
        /// Starts the steps, unless something is in the way. The warning about the hour, if there was one, was said
        /// yes to.
        /// </summary>
        private void Start(IEnumerable<bool> steps, string refusal, string hourWarning)
        {
            if (refusal != null)
            {
                Panel.Tell(refusal, true);
                return;
            }

            mayChangeHour = !string.IsNullOrEmpty(hourWarning);

            Panel.Dismiss();
            finder.Begin(steps);
        }

        /// <summary>
        /// What summoning a boss now would bring, or nothing.
        /// </summary>
        private static string Warning(Boss boss)
        {
            return (BossBook.WouldDie(boss)
                       ? "A Aura da morte vai matar o chefe na hora. Para lutar, ligue Poupar chefes. " : "") +
                   (boss.Warning == null ? null : boss.Warning()) + " " + HourWarning(boss, false);
        }

        /// <summary>
        /// What changing the hour would bring, or nothing when it would not be changed.
        /// </summary>
        private static string HourWarning(Boss boss, bool visiting)
        {
            if (!NeedsNight(boss, visiting)) return "";
            if (Main.netMode == 0) return Main.eclipse ? "Vai anoitecer, e o eclipse acaba." : "";

            return Main.dayTime
                ? "Vai anoitecer para todos no servidor, e pode vir uma Lua de Sangue ou outro chefe."
                : "A noite vai recomeçar para todos no servidor.";
        }

        /// <summary>
        /// Warns the first time something is asked for. Says whether it has to be asked for again.
        /// </summary>
        private bool Warn(Boss boss, string warning)
        {
            if (string.IsNullOrWhiteSpace(warning)) return false;

            if (warnedAbout == boss && warnedOf == warning && sinceWarned.ElapsedMilliseconds < TimeToConfirm)
            {
                // The second half of a double click is no answer.
                if (sinceWarned.ElapsedMilliseconds < 700) return true;

                warnedAbout = null;
                return false;
            }

            warnedAbout = boss;
            warnedOf = warning;
            sinceWarned.Restart();

            Panel.Tell(warning.Trim() + " Clique de novo para confirmar.", true);
            return true;
        }

        #endregion

        #region Steps

        // Each of these stops often, with true when it can go on in the same update and false when it has to wait for
        // the next. They are run by the finder, and one that could not be finished leaves a problem there.

        /// <summary>
        /// Goes where a boss is fought, at the right hour.
        /// </summary>
        private IEnumerable<bool> Visit(Boss boss)
        {
            isVisit = true;

            foreach (var more in GetReady(boss, false)) yield return more;
            if (finder.Problem != null) yield break;

            if (Main.netMode == 0 && boss.Hour != BossHour.Any) visited = boss;

            Panel.Tell(boss.Id == "esqueletron" && Terraria.NPC.AnyNPCs(NPCID.OldMan)
                ? "Fale com o Velho e escolha Amaldiçoar."
                : boss.Place == BossPlace.Underworld ? NeedsBridge : "Tudo pronto para " + boss.Name + ".");
        }

        /// <summary>
        /// Summons a boss, after doing all of that if it has to be done.
        /// </summary>
        private IEnumerable<bool> Call(Boss boss)
        {
            isVisit = false;

            // The Underworld is small islands in a sea of lava, and the Wall never stops. There has to be time to
            // make a bridge before it comes.
            var isOnlyTrip = IsOnlyTrip(boss);

            foreach (var more in GetReady(boss, true)) yield return more;
            if (finder.Problem != null) yield break;

            if (isOnlyTrip)
            {
                Panel.Tell(NeedsBridge, true);
                yield break;
            }

            var refusal = BossBook.Refusal(boss);

            if (refusal != null)
            {
                finder.Fail(refusal);
                yield break;
            }

            if (Main.netMode != 0)
            {
                foreach (var more in AskServer(boss)) yield return more;
                yield break;
            }

            if (!boss.Summon())
            {
                // There may be no ground or no room here, and it can be fought anywhere else too.
                if (BossBook.PlaceRefusal(boss.Place) == null && CanMove(boss.Place))
                {
                    foreach (var more in GoTo(boss, finder.FindOpenGround())) yield return more;
                    if (finder.Problem != null) yield break;
                }

                refusal = BossBook.Refusal(boss);
                if (refusal == null && !boss.Summon()) refusal = "Não tem espaço para invocar aqui. Vá para um lugar aberto.";

                if (refusal != null)
                {
                    finder.Fail(refusal);
                    yield break;
                }
            }

            if (boss.Cry != null) boss.Cry();
            HoldNight(boss);
        }

        private static bool CanMove(BossPlace place)
        {
            return place == BossPlace.Anywhere || place == BossPlace.Hallow || place == BossPlace.Sky;
        }

        /// <summary>
        /// Asks a server for a boss. It never says no, so this looks for the boss for a while.
        /// </summary>
        private IEnumerable<bool> AskServer(Boss boss)
        {
            if (boss.Cry != null) boss.Cry();

            for (var attempt = 0; attempt < boss.Tries; attempt++)
            {
                // Some of what the server does not check can have changed since the last time.
                if (attempt > 0 && BossBook.Refusal(boss) != null) yield break;

                boss.Ask();

                for (var i = 0; i < AnswerTime / boss.Tries; i++)
                {
                    if (BossBook.HasCome(boss)) yield break;

                    yield return false;
                }
            }

            finder.Fail("O servidor não invocou: " + boss.Name + ".");
        }

        /// <summary>
        /// Takes the player where a boss is fought, unless they can stay where they are, and makes it the right hour.
        /// </summary>
        private IEnumerable<bool> GetReady(Boss boss, bool canStay)
        {
            if (boss.Place == BossPlace.Cursed)
            {
                foreach (var more in MeetOldMan(boss, canStay)) yield return more;
                yield break;
            }

            if (canStay && BossBook.PlaceRefusal(boss.Place) == null && HasWhatItNeeds(boss))
            {
                foreach (var more in SetHour(boss)) yield return more;
                yield break;
            }

            foreach (var more in GoTo(boss, FindPlace(boss))) yield return more;
        }

        /// <summary>
        /// Whether what a boss needs besides the hour and the place also depends on where the player is, so that a trip
        /// takes care of it. On a server Plantera only comes from a real bulb, and in remix worlds the Empress is
        /// furious near the surface.
        /// </summary>
        private static bool IsAboutPlace(Boss boss)
        {
            return boss.Type == NPCID.Plantera || boss.Type == NPCID.HallowBoss;
        }

        private static bool HasWhatItNeeds(Boss boss)
        {
            // She is furious whenever she is above the surface herself, and she flies well above the player.
            if (boss.Type == NPCID.QueenBee) return Player.position.Y > Main.worldSurface * 16.0 + 480.0;

            return !IsAboutPlace(boss) || boss.Refusal() == null;
        }

        /// <summary>
        /// Goes to the place that a search finds, with the hour changed only once there is one.
        /// </summary>
        private IEnumerable<bool> GoTo(Boss boss, IEnumerable<bool> search)
        {
            var problem = Travel.WhyNot(Player);

            if (problem != null)
            {
                finder.Fail(problem);
                yield break;
            }

            Panel.Tell("Procurando o melhor lugar para " + boss.Name + "...");

            foreach (var more in search) yield return more;
            if (!finder.Place.HasValue) yield break;

            var place = finder.Place.Value;

            foreach (var more in SetHour(boss)) yield return more;
            if (finder.Problem != null) yield break;

            // Searching and waiting take time, in which anything may have happened.
            problem = Travel.WhyNot(Player) ?? Travel.DangerAt(place.Y);

            if (problem != null) finder.Fail(problem);
            else if (!Travel.Go(Player, place, boss.Place == BossPlace.Temple)) finder.Fail("O lugar mudou. Tente de novo.");
            if (finder.Problem != null) yield break;

            for (var i = 0; i < Pause; i++) yield return false;
        }

        /// <summary>
        /// Whether there has to be a new night for a boss. In single player dawn is held back from the moment it is
        /// summoned here. Otherwise there have to be three minutes left, or six for those that kill in one hit by day.
        /// </summary>
        private static bool NeedsNight(Boss boss, bool visiting)
        {
            var least = Main.netMode == 0 && !visiting ? 0.0 : boss.KillsByDay ? 21600.0 : 10800.0;

            return boss.Hour != BossHour.Any && Night.IsNeeded(boss.Hour == BossHour.RealNight, least);
        }

        private IEnumerable<bool> SetHour(Boss boss)
        {
            if (!NeedsNight(boss, isVisit)) yield break;

            if (Main.netMode == 0)
            {
                Night.Start();
                yield break;
            }

            // It changes for everyone, so only once the player has said yes to that. The night can have run short
            // since the click, while the place was being looked for.
            if (!mayChangeHour)
            {
                finder.Fail((Main.dayTime ? boss.Name + " só vem à noite." : "Falta pouco para amanhecer.") +
                            " Clique de novo para mudar a hora para todos no servidor.");
                yield break;
            }

            if (!Night.AskServer())
            {
                finder.Fail("O servidor não deixa mudar a hora, e " + (Main.dayTime
                    ? boss.Name + " só vem à noite." : "falta pouco para amanhecer."));
                yield break;
            }

            for (var i = 0; i < AnswerTime && NeedsNight(boss, isVisit); i++) yield return false;

            if (NeedsNight(boss, isVisit)) finder.Fail("O servidor não mudou a hora.");
        }

        /// <summary>
        /// Takes the player to whoever turns into Skeletron. The hour comes first here, because that is when the Old
        /// Man goes home.
        /// </summary>
        private IEnumerable<bool> MeetOldMan(Boss boss, bool canStay)
        {
            if (!Terraria.NPC.downedBoss3 && BossBook.FindCursed() < 0) BossBook.BringOldMan();

            if (BossBook.CursedPlace() == null)
            {
                finder.Fail(Main.netMode == 0 || Main.dungeonX < 0
                    ? "Este mundo não tem Calabouço."
                    : "Não tem Velho nem Alfaiate no mundo. O Velho volta de dia, até o Esqueletron ser derrotado.");
                yield break;
            }

            // Nothing is changed for a trip that could not be made.
            var isThere = canStay && BossBook.PlaceRefusal(BossPlace.Cursed) == null;
            var problem = isThere ? null : Travel.WhyNot(Player);

            if (problem != null)
            {
                finder.Fail(problem);
                yield break;
            }

            foreach (var more in SetHour(boss)) yield return more;
            if (finder.Problem != null) yield break;

            // He gets there at once when nobody is around to see it.
            for (var i = 0; i < Pause; i++) yield return false;

            if (canStay && BossBook.PlaceRefusal(BossPlace.Cursed) == null) yield break;

            var index = BossBook.FindCursed();

            if (index < 0)
            {
                foreach (var more in GoTo(boss, finder.FindDungeon())) yield return more;
            }
            else if (!canStay)
            {
                // Close enough to talk to.
                foreach (var more in GoTo(boss, finder.FindResident(Main.npc[index]))) yield return more;
            }
            else
            {
                var npc = Main.npc[index];
                var feet = new Point((int) npc.Center.X >> 4, (int) (npc.position.Y + npc.height + 4) >> 4);

                foreach (var more in GoTo(boss, finder.FindNear(feet, 60, 40, 0.6f,
                             "Não achei um lugar seguro perto de " + npc.GivenOrTypeName + ".", 8))) yield return more;
            }
        }

        /// <summary>
        /// Looks for the best place to fight a boss in.
        /// </summary>
        private IEnumerable<bool> FindPlace(Boss boss)
        {
            var isOnRight = Player.Center.X > Main.maxTilesX * 8;

            switch (boss.Place)
            {
                case BossPlace.Evil:
                    return Either(finder.FindBiome(WorldGen.crimson ? Biome.Crimson : Biome.Corruption),
                        finder.FindBiome(WorldGen.crimson ? Biome.Corruption : Biome.Crimson));

                case BossPlace.Crimson:
                    return finder.FindBiome(Biome.Crimson);

                case BossPlace.Jungle:
                    if (boss.Type == NPCID.Plantera && Main.netMode != 0) return finder.FindPlanteraBulb();

                    // There is hardly any room beside a bulb, so that is only for calling her in the usual way.
                    return boss.Type == NPCID.Plantera && isVisit
                        ? Either(finder.FindPlanteraBulb(), finder.FindBiome(Biome.UndergroundJungle))
                        : finder.FindBiome(Biome.UndergroundJungle);

                case BossPlace.Temple:
                    return finder.FindAltar();

                case BossPlace.Ocean:
                    return Either(finder.FindOcean(isOnRight), finder.FindOcean(!isOnRight));

                case BossPlace.Snow:
                    return finder.FindBiome(Biome.Snow);

                case BossPlace.Hallow:
                    return boss.Type == NPCID.HallowBoss && Main.remixWorld
                        ? finder.FindDeepGround()
                        : Either(finder.FindBiome(Biome.Hallow), finder.FindOpenGround());

                case BossPlace.Underworld:
                    return Either(finder.FindUnderworld(isOnRight), finder.FindUnderworld(!isOnRight));

                case BossPlace.Dungeon:
                    return Either(finder.FindDungeon(), finder.FindOpenGround());

                default:
                    return finder.FindOpenGround();
            }
        }

        /// <summary>
        /// Goes on to a second search if the first one finds nothing.
        /// </summary>
        private IEnumerable<bool> Either(IEnumerable<bool> first, IEnumerable<bool> second)
        {
            foreach (var more in first) yield return more;
            if (finder.Place.HasValue) yield break;

            finder.Forget();

            foreach (var more in second) yield return more;
        }

        #endregion

        private static void SendThemAway()
        {
            if (ServerLink.Forward("SummonBosses", "SendAway")) return;

            if (Main.netMode == 1)
            {
                Panel.Tell(Option.SoloOnly, true);
                return;
            }

            var any = false;

            foreach (var npc in Main.npc)
            {
                // Probes only come from the Destroyer, and would stay.
                if (npc == null || !npc.active || !BossBook.IsBoss(npc) && npc.type != NPCID.Probe) continue;

                // The last wave of the Old One's Army only ends with Betsy, and she only comes once.
                if (npc.type == NPCID.DD2Betsy && DD2Event.Ongoing) continue;

                // Taken away rather than killed, which would count as beating them.
                npc.life = 0;
                npc.active = false;
                if (Main.netMode == 2) NetMessage.SendData(23, -1, -1, null, npc.whoAmI);
                any = true;
            }

            if (any) Panel.Tell("Os chefes foram embora, sem soltar nada.");
            else Panel.Tell("Não tem nenhum chefe no mundo.", true);
        }
    }
}
