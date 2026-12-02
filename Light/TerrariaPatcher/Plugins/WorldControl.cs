using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using PluginLoader;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.Creative;
using Terraria.ID;

namespace TranscendPlugins
{
    [PluginDescription("Stops the Corruption, the Crimson and the Hallow from spreading, and gets missing residents " +
                       "to move in within seconds. Single player only, because on a server all of this belongs to " +
                       "the server. None of it is saved with the world, which is back to normal as soon as it is " +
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
            LetInfectedGrassGrow(true);
        }

        /// <summary>
        /// Runs inside <see cref="WorldGen.UpdateWorld"/>, which allows infections to spread again every time just
        /// before this, and only looks at it after. Nothing has to be put back.
        /// </summary>
        private void OnWorldUpdate()
        {
            if (!Enabled || Main.netMode != 0) return;

            if (StopInfection) WorldGen.AllowedToSpreadInfections = false;

            LetInfectedGrassGrow(!StopInfection);
        }

        private static void LetInfectedGrassGrow(bool grow)
        {
            foreach (var type in infected) TileID.Sets.SpreadOverground[type] = grow;
        }

        #region Residents

        public void OnUpdate()
        {
            // The game only lets people move in under these conditions too.
            if (!FasterResidents || Main.netMode != 0 || Main.gameMenu || !Main.dayTime || Main.eclipse ||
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
                : Player.Center.ToTileCoordinates();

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
