using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using PluginLoader;
using Terraria;
using TranscendPlugins.Shared;
using Terraria.DataStructures;
using Terraria.GameContent.Creative;
using Terraria.GameContent.NetModules;
using Terraria.ID;
using Terraria.Net;
using TranscendPlugins.Shared.UI;

namespace TranscendPlugins
{
#if LIGHT
    [PluginDescription("Stops the Corruption, the Crimson and the Hallow from spreading. On a server, only its host " +
                       "can. None of it is kept in the world, which is back to normal once it is switched off.")]
    public class WorldControl : PluginBase, IDisposable
    {
#else
    [PluginDescription("Stops the clock or changes how fast it runs, stops the Corruption, the Crimson and the Hallow " +
                       "from spreading, makes plants grow faster, plays at another difficulty and gets missing " +
                       "residents to move in within seconds. On a server its host can still stop the infections; the rest " +
                       "belongs to the server. None of it is saved with the world, which is back to normal as soon " +
                       "as it is switched off.")]
    public class WorldControl : PluginBase, IPluginPlayerPreUpdate, IPluginUpdateTime, IPluginUpdate, IDisposable
    {
        private enum Levels
        {
            Journey = 0,
            Classic = 1,
            Expert = 2,
            Master = 3
        }

        [SettingDescription("Whether the clock stands still. Everything else goes on.")]
        private static readonly Setting<bool> StopTime = false;

        [SettingDescription("Whether the days and nights go by at another speed.")]
        private static readonly Setting<bool> ChangeTimeSpeed = false;

        [SettingRange(SlowestTime, FastestTime)]
        [SettingDescription("How many times faster they go by. At half the speed they last twice as long.")]
        private static readonly Setting<float> TimeSpeed = 3f;
#endif

        [SettingDescription("Whether the Corruption, the Crimson and the Hallow stop spreading.")]
        private static readonly Setting<bool> StopInfection = false;

#if !LIGHT
        [SettingDescription("Whether plants, trees and herbs grow faster. The infections do not spread any faster.")]
        private static readonly Setting<bool> FasterGrowth = false;

        [SettingRange(SlowestGrowth, FastestGrowth)]
        [SettingDescription("How many times faster they grow.")]
        private static readonly Setting<int> GrowthSpeed = 5;

        [SettingDescription("Whether the difficulty below is used instead. Enemies that are already around keep their " +
                            "life, how much touching them hurts and the money they drop. Everything else changes at " +
                            "once, such as the items they drop, how much your defense helps and how much money you " +
                            "lose when you die.")]
        private static readonly Setting<bool> ChangeDifficulty = false;

        [SettingDescription("The difficulty used instead of the one of the world.")]
        private static readonly Setting<Levels> Difficulty = Levels.Classic;
#endif

#if !LIGHT
        // Making residents appear is not in the light version, which creates nothing.
        [SettingDescription("Whether residents who are missing arrive within seconds, by day and if there is a house.")]
        private static readonly Setting<bool> FasterResidents = false;
#endif

#if !LIGHT
        /// <summary>
        /// The Journey mode power goes no faster than this.
        /// </summary>
        private const int FastestTime = 24;
        private const float SlowestTime = 0.5f;

        /// <summary>
        /// The game never updates the blocks of the world more than this many times as often, see
        /// <see cref="WorldGen.GetWorldUpdateRate"/>.
        /// </summary>
        private const int FastestGrowth = 24;
        private const int SlowestGrowth = 2;

        /// <summary>
        /// Counted from dusk, as the game does at night.
        /// </summary>
        private const double Midnight = 16200.0;
#endif

        /// <summary>
        /// How often the game works out who can move in, in updates.
        /// </summary>
        private const int TimeBetweenChecks = 7200;
#if !LIGHT

        /// <summary>
        /// Sets the speed the Journey mode power asks for. Null if the game no longer has it, when time can still be
        /// stopped or slowed down.
        /// </summary>
        private static readonly Action<CreativePowers.ModifyTimeRate, int> setTimeRate = FindTimeRate();

#endif

        /// <summary>
        /// Raised early in every update, even one that is paused or cut short, and meant for software that is not the
        /// game's own. Found by name because the patcher also makes the field behind it public, and the compiler
        /// cannot tell one from the other.
        /// </summary>
        private static readonly EventInfo tick = typeof(Main).GetEvent("OnTickForThirdPartySoftwareOnly");

        /// <summary>
        /// Raised whether or not the plugin is on, so that what it switched on at a server is switched off again.
        /// </summary>
        private readonly Action askServer;

        /// <summary>
        /// The game lets these cover bare dirt and mud, and thorns grow, even while infections may not spread.
        /// </summary>
        private static readonly int[] infected =
        {
            TileID.CorruptGrass, TileID.CorruptJungleGrass, TileID.CorruptThorns, TileID.CrimsonGrass,
            TileID.CrimsonJungleGrass, TileID.CrimsonThorns, TileID.HallowedGrass, TileID.GolfGrassHallowed
        };
#if !LIGHT

        private readonly Action useDifficulty;

        private CreativePowers.ModifyTimeRate raised;
        private int normalRate, raisedRate;

        private int growth = 1;
        private int infectionTurn;
#endif

#if !LIGHT
        /// <summary>
        /// Where each resident last lived, so that whoever dies can have the same house back.
        /// </summary>
        private readonly Dictionary<int, Point> homes = new Dictionary<int, Point>();

        private int world, residents, updates;
#endif

        public WorldControl() : base(enabledByDefault: false)
        {
            TileEntity._UpdateStart += OnWorldUpdate;

            askServer = AskServer;
            if (tick != null) tick.AddEventHandler(null, askServer);

#if !LIGHT
            useDifficulty = UseDifficulty;
            if (tick != null) tick.AddEventHandler(null, useDifficulty);

#endif
            EnabledChanged += () =>
            {
#if !LIGHT
                PutTimeRateBack();
#endif
                LetInfectedGrassGrow(true);
#if !LIGHT
                homes.Clear();
                residents = -1;
#endif
            };
        }

        public void Dispose()
        {
            TileEntity._UpdateStart -= OnWorldUpdate;
            if (tick != null) tick.RemoveEventHandler(null, askServer);
#if !LIGHT
            if (tick != null) tick.RemoveEventHandler(null, useDifficulty);

            PutTimeRateBack();
#endif
            LetInfectedGrassGrow(true);
        }

#if !LIGHT
        private static Action<CreativePowers.ModifyTimeRate, int> FindTimeRate()
        {
            var property = typeof(CreativePowers.ModifyTimeRate).GetProperty("TargetTimeRate");
            var setter = property == null ? null : property.GetSetMethod(true);
            if (setter == null) return null;

            return Delegate.CreateDelegate(typeof(Action<CreativePowers.ModifyTimeRate, int>), setter, false)
                as Action<CreativePowers.ModifyTimeRate, int>;
        }

        /// <summary>
        /// Nothing holds a value read from Plugins.ini to its range. Anything that is not a number becomes the
        /// minimum.
        /// </summary>
        private static float Limit(float value, float minimum, float maximum)
        {
            return value >= minimum ? Math.Min(value, maximum) : minimum;
        }

        public void OnPlayerPreUpdate(Player player)
        {
            if (!ServerLink.IsTurnOf(player) || Main.netMode == 1) return;

            if (tick == null) UseDifficulty();

            // On a server the clock goes by the Journey mode powers the host asks for, which the players follow too.
            if (Main.netMode == 0) RaiseTimeRate();
        }

        /// <summary>
        /// The game clears this at the start of every update and then sets it in Journey mode only, for the power that
        /// does the same thing. The difficulty saved with the world is another value, which is left alone.
        /// </summary>
        private void UseDifficulty()
        {
            if (Enabled && ChangeDifficulty && Main.netMode != 1 && !Main.gameMenu)
                Main._gameModeDifficultyOverride = Strength(Difficulty);
        }

        private static float Strength(Levels level)
        {
            switch (level)
            {
                case Levels.Journey:
                    return GameDifficultyLevel.Journey;
                case Levels.Expert:
                    return GameDifficultyLevel.Expert;
                case Levels.Master:
                    return GameDifficultyLevel.Master;
                default:
                    return GameDifficultyLevel.Classic;
            }
        }

        #region Time

        private static float Speed
        {
            get
            {
                if (StopTime) return 0f;

                return ChangeTimeSpeed ? Limit(TimeSpeed, SlowestTime, FastestTime) : 1f;
            }
        }

        /// <summary>
        /// Speeds time up through the Journey mode power, only for as long as the game takes to move the clock. This
        /// way whatever goes by the clock keeps up with it, such as rain and the Travelling Merchant, and nothing is
        /// skipped. The speed itself is not saved, only the slider it normally comes from.
        /// </summary>
        private void RaiseTimeRate()
        {
            PutTimeRateBack();

            var times = (int) Math.Ceiling(Speed);
            if (times <= 1 || setTimeRate == null) return;

            var power = CreativePowerManager.Instance.GetPower<CreativePowers.ModifyTimeRate>();
            if (power == null || power.TargetTimeRate < 1) return;

            normalRate = power.TargetTimeRate;
            raisedRate = Math.Min(normalRate * times, FastestTime);
            if (raisedRate <= normalRate) return;

            setTimeRate(power, raisedRate);
            raised = power;
        }

        /// <returns>How many times faster time has gone by.</returns>
        private float PutTimeRateBack()
        {
            if (raised == null) return 1f;

            setTimeRate(raised, normalRate);
            raised = null;

            return raisedRate / (float) normalRate;
        }

        /// <summary>
        /// Runs right after the clock has moved, and right before the blocks of the world are updated.
        /// </summary>
        public void OnUpdateTime()
        {
            var times = PutTimeRateBack();

            growth = 1;

            // The title screen has a clock of its own, which comes through here too.
            if (Main.gameMenu || Main.netMode == 1) return;

            // A sundial is left to finish, and the clock stops at the hour it was used for.
            if (Main.netMode == 0 && !Main.IsFastForwardingTime())
            {
                // The power also speeds up the blocks of the world, infections included. Plants have their own setting.
                Main.desiredWorldTilesUpdateRate = (int) Math.Round(Main.desiredWorldTilesUpdateRate / times);

                HoldClockBack(1f - Speed / times);
            }

            if (!FasterGrowth) return;

            growth = (int) Limit(GrowthSpeed, SlowestGrowth, FastestGrowth);
            Main.desiredWorldTilesUpdateRate *= growth;
        }

        /// <summary>
        /// Takes back part of the time that has just gone by, or all of it to stop the clock.
        /// </summary>
        private static void HoldClockBack(float part)
        {
            // Dawn and dusk set the clock to zero, which leaves nothing to take back.
            if (part <= 0f || Main.time < Main.dayRate) return;

            // Deerclops comes at the moment the clock reaches midnight. Holding it back there would keep bringing
            // that moment around again.
            if (!Main.dayTime && Main.time >= Midnight && Main.time - Main.dayRate < Midnight) return;

            Main.time -= Main.dayRate * (double) Math.Min(part, 1f);
        }

        #endregion
#endif

        /// <summary>
        /// Runs inside <see cref="WorldGen.UpdateWorld"/>, which allows infections to spread again every time just
        /// before this, and only looks at it after. Nothing has to be put back.
        /// </summary>
        private void OnWorldUpdate()
        {
            if (!Enabled || Main.netMode == 1) return;

#if LIGHT
            if (StopInfection) WorldGen.AllowedToSpreadInfections = false;

            LetInfectedGrassGrow(!StopInfection);
#else
            // Updating blocks more often would spread the infections that much faster as well, so they only get as
            // many turns as they normally would.
            infectionTurn = (infectionTurn + 1) % growth;

            var spreads = !StopInfection && infectionTurn == 0;
            if (!spreads) WorldGen.AllowedToSpreadInfections = false;

            LetInfectedGrassGrow(spreads);
#endif
        }

        private static void LetInfectedGrassGrow(bool grow)
        {
            foreach (var type in infected) TileID.Sets.SpreadOverground[type] = grow;
        }

        #region On a server

        /// <summary>
        /// How often what the server has is compared with what is wanted, in updates.
        /// </summary>
        private const int TimeBetweenAsks = 60;

        private int asked;

        /// <summary>
        /// On a server, the clock and the infections belong to it. It takes the Journey mode powers that stop and speed
        /// up the clock and stop the infections from its host in any kind of world, and saves them with the world, so
        /// only what was switched on from here is ever switched off again, here or the next time the world is entered.
        /// </summary>
        private void AskServer()
        {
            if (Main.gameMenu || ++asked % TimeBetweenAsks != 0) return;

            // Alone, the plugin does all of this itself and nothing is saved, so the powers are only ever switched off
            // here, which leaves the world as it was before it was played on a server.
            var on = Enabled && Main.netMode == 1;

            // Outside Journey mode nobody has a way to change these back, so whatever is left in the world (from a
            // server, or from the Journey mode menu while it was unlocked) goes back to normal as long as nothing here
            // asks for it and the Journey mode menu is not open to anyone.
            var journeyMenu = Loader.GetPlugin("JourneyModeUnlocked");
            var force = !Main.IsJourneyMode && (journeyMenu == null || !journeyMenu.Enabled);

            Want<CreativePowers.StopBiomeSpreadPower>("Infeccao", on && StopInfection, force);
#if !LIGHT
            Want<CreativePowers.FreezeTime>("Tempo", on && StopTime, force);
            WantRate(on && ChangeTimeSpeed && !StopTime ? (int) Math.Round(Limit(TimeSpeed, 1, FastestTime)) : 1, force);
#endif
            if (!force) return;

            Want<CreativePowers.FreezeRainPower>("Chuva", false, true);
            Want<CreativePowers.FreezeWindDirectionAndStrength>("Vento", false, true);
        }

        private static string Key(string what)
        {
            return Main.worldID + "." + what;
        }

        private static bool Mine(string what)
        {
            return MenuStore.Read("NoServidor", Key(what), "0") == "1";
        }

        private static void SetMine(string what, bool mine)
        {
            MenuStore.Write("NoServidor", Key(what), mine ? "1" : "0");
        }

        private static void Want<T>(string what, bool wanted, bool force = false) where T : CreativePowers.ASharedTogglePower
        {
            var power = CreativePowerManager.Instance.GetPower<T>();
            if (power == null || power.Enabled == wanted) return;

            // What somebody else switched on stays on, in a Journey world, where it can be switched off again.
            if (!wanted && !Mine(what) && !force) return;

            // Putting things back is only for whoever may, and says nothing to anyone else.
            if (!wanted && !Mine(what) && !CreativePowersHelper.IsAvailableForPlayer(power, Main.myPlayer)) return;
            if (!Allowed(power)) return;

            var packet = NetCreativePowersModule.PreparePacket(power.PowerId, 1);
            packet.Writer.Write(wanted);
            NetManager.Instance.SendToServerOrLoopback(packet);

            SetMine(what, wanted);
        }
#if !LIGHT

        private static void WantRate(int rate, bool force = false)
        {
            var power = CreativePowerManager.Instance.GetPower<CreativePowers.ModifyTimeRate>();
            if (power == null || power.TargetTimeRate == rate) return;
            if (rate == 1 && !Mine("Ritmo") && !force) return;

            // Putting things back is only for whoever may, and says nothing to anyone else.
            if (rate == 1 && force && !Mine("Ritmo") && !CreativePowersHelper.IsAvailableForPlayer(power, Main.myPlayer)) return;
            if (!Allowed(power)) return;

            var packet = NetCreativePowersModule.PreparePacket(power.PowerId, sizeof(float));
            packet.Writer.Write((rate - 1) / (float) (FastestTime - 1));
            NetManager.Instance.SendToServerOrLoopback(packet);

            SetMine("Ritmo", rate != 1);
        }
#endif

        private static bool told;

        private static bool Allowed(ICreativePower power)
        {
            if (CreativePowersHelper.IsAvailableForPlayer(power, Main.myPlayer)) return true;

            if (!told) Main.NewText("Só o host do servidor pode mudar o tempo e a infecção.", 230, 190, 110);
            told = true;

            return false;
        }

        #endregion

#if !LIGHT
        #region Residents

        public void OnUpdate()
        {

            // The game only lets people move in under these conditions too.
            if (!FasterResidents || Main.netMode == 1 || Main.gameMenu || !Main.dayTime || Main.eclipse ||
                Main.invasionType > 0)
                return;

            if (updates++ % 30 == 0)
            {
                CheckResidents();
                ChooseResident();
            }

            if (WorldGen.prioritizedTownNPCType == 0) return;

            Point home;
            if (updates % 30 == 1 && homes.TryGetValue(WorldGen.prioritizedTownNPCType, out home))
                TryHouse(home.X, home.Y - 2);
            else
                LookForHouse();
        }

        /// <summary>
        /// Has the game work out who can move in when someone has come or gone, or when it has been a while, since
        /// it would only do it every two minutes. It goes through every house, so it is not done all the time.
        /// </summary>
        private void CheckResidents()
        {
            if (world != Main.worldID)
            {
                world = Main.worldID;
                homes.Clear();
                residents = -1;
            }

            var count = 0;

            foreach (var npc in Main.npc)
            {
                if (npc == null || !npc.active || !npc.townNPC || npc.type == NPCID.OldMan) continue;

                count++;

                // Someone the player has moved out is not to be put back.
                if (npc.homeless) homes.Remove(npc.type);
                else homes[npc.type] = new Point(npc.homeTileX, npc.homeTileY);
            }

            if (count == residents && updates % 1800 != 1) return;

            residents = count;
            Main.checkForSpawns = TimeBetweenChecks;
        }

        /// <summary>
        /// Gives everyone who can come a turn. The game sticks to one at a time, who may not have a suitable house,
        /// as the Truffle often does not. Whoever lives in the world without a house is left to go first.
        /// </summary>
        private static void ChooseResident()
        {
            var current = WorldGen.prioritizedTownNPCType;
            if (current != 0 && Terraria.NPC.AnyNPCs(current)) return;

            var types = Main.townNPCCanSpawn.Length;
            var next = 0;

            // Pets can share a house. While it is their turn, the game also sends anyone else who was given a room to
            // houses that are taken, so they wait for them. The game checks by itself where the Truffle can live.
            var petsWait = Enumerable.Range(0, types).Any(t => !NPCID.Sets.IsTownPet[t] && t != NPCID.Truffle &&
                Main.townNPCCanSpawn[t] && WorldGen.TownManager.HasRoomQuick(t) && !Terraria.NPC.AnyNPCs(t));

            for (var i = 1; i <= types && next == 0; i++)
            {
                var type = (Math.Max(current, 0) + i) % types;
                if (petsWait && NPCID.Sets.IsTownPet[type]) continue;
                if (Main.townNPCCanSpawn[type] && !Terraria.NPC.AnyNPCs(type)) next = type;
            }

            WorldGen.prioritizedTownNPCType = next;
        }

        /// <summary>
        /// Looks around the player or around one of the houses in use, where most empty ones are.
        /// </summary>
        private void LookForHouse()
        {
            var center = homes.Count > 0 && Main.rand.Next(2) == 0
                ? homes.Values.ElementAt(Main.rand.Next(homes.Count))
                : ServerLink.Someone().Center.ToTileCoordinates();

            for (var i = 0; i < 30; i++)
            {
                if (TryHouse(center.X + Main.rand.Next(-60, 61), center.Y + Main.rand.Next(-40, 41))) return;
            }
        }

        /// <summary>
        /// Lets the game check a house and fill it, as it does with a few blocks of the world at random.
        /// </summary>
        private static bool TryHouse(int x, int y)
        {
            if (!WorldGen.InWorld(x, y, 10)) return false;

            var tile = Main.tile[x, y];
            if (tile == null || !Main.wallHouse[tile.wall]) return false;

            WorldGen.SpawnTownNPC(x, y);
            return true;
        }

        #endregion
#endif
    }
}
