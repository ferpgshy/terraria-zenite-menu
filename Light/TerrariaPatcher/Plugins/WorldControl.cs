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
    [PluginDescription("Stops the Corruption, the Crimson and the Hallow from spreading, and gets missing residents " +
                       "to move in within seconds. Single player only, because on a server all of this belongs to " +
                       "infections; the rest belongs to the server. None of it is kept in the world, which is back to normal once it is " +
                       "switched off.")]
    public class WorldControl : PluginBase, IPluginUpdate, IDisposable
    {
        [SettingDescription("Whether the Corruption, the Crimson and the Hallow stop spreading.")]
        private static readonly Setting<bool> StopInfection = false;

        [SettingDescription("Whether residents who are missing arrive within seconds, by day and if there is a house.")]
        private static readonly Setting<bool> FasterResidents = false;

        /// <summary>
        /// How often the game works out who can move in, in updates.
        /// </summary>
        private const int TimeBetweenChecks = 7200;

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

        /// <summary>
        /// Where each resident last lived, so that whoever dies can have the same house back.
        /// </summary>
        private readonly Dictionary<int, Point> homes = new Dictionary<int, Point>();

        private int world, residents, updates;

        public WorldControl() : base(enabledByDefault: false)
        {
            TileEntity._UpdateStart += OnWorldUpdate;

            askServer = AskServer;
            if (tick != null) tick.AddEventHandler(null, askServer);

            EnabledChanged += () =>
            {
                LetInfectedGrassGrow(true);
                homes.Clear();
                residents = -1;
            };
        }

        public void Dispose()
        {
            TileEntity._UpdateStart -= OnWorldUpdate;
            if (tick != null) tick.RemoveEventHandler(null, askServer);
            LetInfectedGrassGrow(true);
        }

        /// <summary>
        /// Runs inside <see cref="WorldGen.UpdateWorld"/>, which allows infections to spread again every time just
        /// before this, and only looks at it after. Nothing has to be put back.
        /// </summary>
        private void OnWorldUpdate()
        {
            if (!Enabled || Main.netMode == 1) return;

            if (StopInfection) WorldGen.AllowedToSpreadInfections = false;

            LetInfectedGrassGrow(!StopInfection);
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

            Want<CreativePowers.StopBiomeSpreadPower>("Infeccao", on && StopInfection);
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

        private static void Want<T>(string what, bool wanted) where T : CreativePowers.ASharedTogglePower
        {
            var power = CreativePowerManager.Instance.GetPower<T>();
            if (power == null || power.Enabled == wanted) return;

            // What somebody else switched on stays on.
            if (!wanted && !Mine(what)) return;
            if (!Allowed(power)) return;

            var packet = NetCreativePowersModule.PreparePacket(power.PowerId, 1);
            packet.Writer.Write(wanted);
            NetManager.Instance.SendToServerOrLoopback(packet);

            SetMine(what, wanted);
        }

        private static bool told;

        private static bool Allowed(ICreativePower power)
        {
            if (CreativePowersHelper.IsAvailableForPlayer(power, Main.myPlayer)) return true;

            if (!told) Main.NewText("Só o host do servidor pode mudar o tempo e a infecção.", 230, 190, 110);
            told = true;

            return false;
        }

        #endregion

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
    }
}
