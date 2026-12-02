using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using TranscendPlugins.Shared.Building;

namespace TranscendPlugins.Shared.Places
{
    /// <summary>
    /// A biome to look for.
    /// </summary>
    public sealed class Biome
    {
        public static readonly Biome Corruption = new Biome(() => SceneMetrics.CorruptionTileThreshold,
            scene => scene.ZoneCorrupt, false, "Este mundo não tem Corrupção.",
            TileID.CorruptGrass, TileID.CorruptJungleGrass, TileID.CorruptPlants, TileID.Ebonstone,
            TileID.CorruptThorns, TileID.Ebonsand, TileID.CorruptIce, TileID.CorruptSandstone,
            TileID.CorruptHardenedSand);

        public static readonly Biome Crimson = new Biome(() => SceneMetrics.CrimsonTileThreshold,
            scene => scene.ZoneCrimson, false, "Este mundo não tem Carmim.",
            TileID.CrimsonGrass, TileID.CrimsonJungleGrass, TileID.CrimsonPlants, TileID.Crimstone, TileID.FleshIce,
            TileID.CrimsonSandstone, TileID.CrimsonHardenedSand, TileID.Crimsand, TileID.CrimsonThorns);

        public static readonly Biome Hallow = new Biome(() => SceneMetrics.HallowTileThreshold,
            scene => scene.ZoneHallow, false, "Este mundo não tem o Sagrado. Ele surge no modo difícil.",
            TileID.HallowedGrass, TileID.GolfGrassHallowed, TileID.HallowedPlants, TileID.HallowedPlants2,
            TileID.Pearlstone, TileID.Pearlsand, TileID.HallowedIce, TileID.HallowSandstone,
            TileID.HallowHardenedSand);

        public static readonly Biome Snow = new Biome(() => SceneMetrics.SnowTileThreshold,
            scene => scene.ZoneSnow, false, "Este mundo não tem um bioma de neve.",
            TileID.SnowBlock, TileID.SnowBrick, TileID.IceBlock, TileID.BreakableIce, TileID.HallowedIce,
            TileID.CorruptIce, TileID.FleshIce);

        /// <summary>
        /// The game also counts the bricks of the Lihzahrd Temple, which is no place for Plantera or the Queen Bee.
        /// </summary>
        public static readonly Biome UndergroundJungle = new Biome(() => SceneMetrics.JungleTileThreshold,
            scene => scene.ZoneJungle, true, "Não achei um lugar aberto na Selva Subterrânea.",
            TileID.JungleGrass, TileID.JunglePlants, TileID.JungleVines, TileID.JunglePlants2, TileID.Hive);

        public readonly Func<int> Threshold;
        public readonly Func<SceneMetrics, bool> IsIn;
        public readonly bool IsUnderground;
        public readonly string Missing;
        public readonly ushort[] Tiles;

        private Biome(Func<int> threshold, Func<SceneMetrics, bool> isIn, bool isUnderground, string missing,
            params ushort[] tiles)
        {
            Threshold = threshold;
            IsIn = isIn;
            IsUnderground = isUnderground;
            Missing = missing;
            Tiles = tiles;
        }
    }

    /// <summary>
    /// Looks for places to fight in, a few milliseconds in every update. Each search is a method that stops often,
    /// with true when it can go on in the same update and false when it has to wait for the next. It ends with
    /// either <see cref="Place"/> or <see cref="Problem"/> set.
    /// </summary>
    public sealed class PlaceFinder
    {
        /// <summary>
        /// How long to search for in one update, in milliseconds. An update has 16.
        /// </summary>
        private const int Budget = 4;

        /// <summary>
        /// How many blocks there are to a side of the squares biomes are first counted in, and how many squares the
        /// game's own area, of 169 by 124 blocks around the player, reaches to each side of the one in the middle.
        /// </summary>
        private const int Square = 8, Across = 10, Down = 7;

        /// <summary>
        /// How many of the best parts of a biome are looked into.
        /// </summary>
        private const int MostTries = 20;

        /// <summary>
        /// How far from the ends of the world to face the Wall of Flesh, which comes from at least 75 blocks further
        /// out. Being caught by its tongue while it is within 38 blocks of the end kills at once.
        /// </summary>
        private const int WallRoom = 125;

        /// <summary>
        /// How many updates to wait for between requests to somebody else's server, and for any server to answer them.
        /// The player's own server is asked for one part in every update, since a large world has hundreds.
        /// </summary>
        private const int RequestDelay = 4, AnswerTime = 300;

        /// <summary>
        /// How many parts of the world to ask somebody else's server for. Each of them is work for it, and there can
        /// be hundreds.
        /// </summary>
        private const int MostRequests = 24;

        private readonly Stopwatch clock = new Stopwatch();

        private SceneMetrics scene;
        private IEnumerator<bool> search;
        private int world;

        private Point? best;
        private float bestWorth;

        /// <summary>
        /// Whether only the parts of the world that a server had already sent could be looked at.
        /// </summary>
        private bool isPartial;

        public Point? Place { get; private set; }

        /// <summary>
        /// What to tell the player if there is no place.
        /// </summary>
        public string Problem { get; private set; }

        public bool IsBusy
        {
            get { return search != null; }
        }

        public void Begin(IEnumerable<bool> steps)
        {
            Place = null;
            Problem = null;
            isPartial = false;
            world = Main.worldID;
            search = steps.GetEnumerator();
        }

        public void Stop()
        {
            search = null;
        }

        /// <summary>
        /// Goes on with the search. To be called in every update, such as from IPluginUpdate.
        /// </summary>
        public void Update()
        {
            if (search == null) return;

            if (Main.gameMenu || Main.worldID != world)
            {
                Stop();
                return;
            }

            clock.Restart();

            try
            {
                do
                {
                    if (search.MoveNext()) continue;

                    Stop();
                    return;
                } while (search.Current && clock.ElapsedMilliseconds < Budget);
            }
            catch (Exception)
            {
                // The loader would turn the plugin off until the game is closed.
                Stop();
                Fail("Algo deu errado na busca.");
            }
        }

        /// <summary>
        /// Ends the search that asks for this with something to tell the player.
        /// </summary>
        public void Fail(string problem)
        {
            Place = null;
            Problem = problem;
        }

        /// <summary>
        /// Forgets how a search ended, to go on with another.
        /// </summary>
        public void Forget()
        {
            Place = null;
            Problem = null;
        }

        /// <summary>
        /// Ends a search that found nothing. That does not mean much when there were parts it could not look at.
        /// </summary>
        private void FailToFind(string problem)
        {
            Fail(isPartial ? "Não achei na parte do mundo que o servidor já enviou." : problem);
        }

        #region Around a place

        /// <summary>
        /// Finds the best place to stand near another, from the nearest columns to the furthest, and stops when not
        /// even the most open place could be better than the best one so far. Openness is how much more that matters
        /// than being near, from 0 to 1.
        /// </summary>
        private IEnumerable<bool> LookAround(Point target, int reachAcross, int reachDown, float openness,
            Func<int, int, bool> suits, bool inTemple = false)
        {
            var width = Main.LocalPlayer.width;
            var height = Main.LocalPlayer.height;
            var furthest = (float) Math.Sqrt(reachAcross * reachAcross + reachDown * reachDown);

            best = null;
            bestWorth = float.MinValue;

            for (var i = 0; i <= reachAcross * 2; i++)
            {
                // 0, 1, -1, 2, -2 and so on.
                var across = (i + 1) / 2 * (i % 2 == 0 ? -1 : 1);

                if (openness - (1 - openness) * Math.Abs(across) / furthest <= bestWorth) break;

                for (var down = -reachDown; down <= reachDown; down++)
                {
                    var x = target.X + across;
                    var floor = target.Y + down;

                    if (!Footing.CanStand(x, floor, width, height, inTemple) || suits != null && !suits(x, floor))
                        continue;

                    var distance = (float) Math.Sqrt(across * across + down * down) / furthest;
                    var worth = openness * Footing.Openness(x, floor) - (1 - openness) * distance;
                    if (Footing.IsNearLava(x, floor)) worth -= 0.25f;

                    if (worth <= bestWorth) continue;

                    worth -= (1 - Footing.Safety(x, floor)) * 0.5f;
                    if (worth <= bestWorth) continue;

                    best = new Point(x, floor);
                    bestWorth = worth;
                }

                yield return true;
            }
        }

        /// <summary>
        /// Finds a place near another, at least as many columns to its sides as the gap, and never where the Dungeon
        /// Guardian can come, or ends with a problem.
        /// </summary>
        public IEnumerable<bool> FindNear(Point target, int reachAcross, int reachDown, float openness, string problem,
            int gap = 0)
        {
            foreach (var more in Load(target.X - 100, target.Y - 75, target.X + 100, target.Y + 75)) yield return more;
            foreach (var more in LookAround(target, reachAcross, reachDown, openness,
                         (x, floor) => Math.Abs(x - target.X) >= gap))
                yield return more;

            if (best.HasValue && !IsGuardianNear(Measure(best.Value))) Place = best;
            else FailToFind(problem);
        }

        /// <summary>
        /// What the game would take a player standing somewhere to be in. This is how its pylons check where they
        /// are, and it changes nothing. The game's own list of rules is long, and not the same in every world.
        /// </summary>
        private SceneMetrics Measure(Point place)
        {
            if (scene == null) scene = new SceneMetrics();

            var settings = new SceneMetricsScanSettings();
            settings.BiomeScanCenterPositionInWorld =
                new Vector2(place.X * 16 + 8, place.Y * 16 - Main.LocalPlayer.height / 2f);

            scene.Scan(settings);
            return scene;
        }

        #endregion

        #region The server's world

        /// <summary>
        /// Asks the server for whatever it has not sent yet of an area, a part of 200 by 150 blocks at a time, and
        /// waits for it. The game asks for parts it needs in the same way, however far they are. Anything that does
        /// not come is left out of the search, and so is everything that would be too much to ask of somebody else's
        /// server. Does nothing in single player.
        /// </summary>
        private IEnumerable<bool> Load(int left, int top, int right, int bottom)
        {
            if (Main.netMode != 1 || Main.sectionManager == null) yield break;

            var missing = new List<Point>();

            for (var x = Math.Max(left, 0) / 200; x <= Math.Min(right, Main.maxTilesX - 1) / 200; x++)
            {
                for (var y = Math.Max(top, 0) / 150; y <= Math.Min(bottom, Main.maxTilesY - 1) / 150; y++)
                {
                    if (!Main.sectionManager.SectionLoaded(x, y)) missing.Add(new Point(x, y));
                }
            }

            if (missing.Count > MostRequests && !ServerLimit.IsOwnServer)
            {
                isPartial = true;
                yield break;
            }

            var delay = ServerLimit.IsOwnServer ? 1 : RequestDelay;

            foreach (var section in missing)
            {
                NetMessage.SendData(MessageID.RequestSection, -1, -1, null, section.X, section.Y);

                for (var i = 0; i < delay; i++) yield return false;
            }

            for (var i = 0; i < AnswerTime; i++)
            {
                if (missing.All(section => Main.sectionManager.SectionLoaded(section.X, section.Y))) yield break;

                yield return false;
            }
        }

        #endregion

        #region Biomes

        /// <summary>
        /// Finds an open place in the middle of a biome. Those that are also on the surface are only looked for
        /// underground if there is nothing up there.
        /// </summary>
        public IEnumerable<bool> FindBiome(Biome biome)
        {
            if (biome.IsUnderground)
            {
                // Plantera gets angry above the surface and in the Underworld, and the Queen Bee above the surface.
                foreach (var more in FindBiome(biome, (int) Main.worldSurface + 60, Main.UnderworldLayer - 80))
                    yield return more;
            }
            else
            {
                foreach (var more in FindBiome(biome, SkyLine, (int) Main.worldSurface)) yield return more;

                if (!Place.HasValue)
                {
                    foreach (var more in FindBiome(biome, (int) Main.worldSurface + 1, Main.UnderworldLayer))
                        yield return more;
                }
            }

            if (!Place.HasValue) FailToFind(biome.Missing);
        }

        /// <summary>
        /// The row the game takes the sky to end at.
        /// </summary>
        private static int SkyLine
        {
            get { return (int) (Main.worldSurface * 0.35); }
        }

        /// <summary>
        /// Counts the biome's blocks in squares all over the world, looks into the parts with the most of them, and
        /// asks the game about the best place in each.
        /// </summary>
        private IEnumerable<bool> FindBiome(Biome biome, int top, int bottom)
        {
            var onSurface = bottom <= Main.worldSurface;

            // The game counts 62 rows to each side of the player.
            var first = Math.Max(top - 62, 0) / Square;
            var rows = Math.Min(bottom + 62, Main.maxTilesY - Square) / Square - first + 1;
            var columns = Main.maxTilesX / Square;
            if (rows <= 0) yield break;

            // The jungle is always on the other side of the world from the Dungeon, so a server does not have to
            // send all of it.
            var left = 0;
            var right = Main.maxTilesX - 1;

            if (biome.IsUnderground)
            {
                left = Main.dungeonX > Main.maxTilesX / 2 ? Main.maxTilesX / 10 : Main.maxTilesX * 6 / 10;
                right = left + Main.maxTilesX * 3 / 10;
            }

            foreach (var more in Load(left, first * Square, right, (first + rows) * Square)) yield return more;

            var counts = new bool[TileID.Count];
            foreach (var type in biome.Tiles) counts[type] = true;

            // How many there are above and to the left of each corner, so that only four corners have to be read to
            // know how many there are in any area.
            var sums = new int[columns + 1, rows + 1];

            for (var i = 0; i < columns; i++)
            {
                var sum = 0;

                for (var j = 0; j < rows; j++)
                {
                    sum += CountSquare(i * Square, (first + j) * Square, counts);
                    sums[i + 1, j + 1] = sums[i, j + 1] + sum;
                }

                yield return true;
            }

            var parts = new List<KeyValuePair<float, Point>>();
            var threshold = (float) Math.Max(biome.Threshold(), 1);

            for (var i = 0; i < columns; i += 3)
            {
                var x = i * Square + Square / 2;

                for (var j = 0; j < rows; j += 2)
                {
                    var y = (first + j) * Square + Square / 2;

                    if (onSurface)
                    {
                        // Only the ground counts up here.
                        y = FindGround(x, top, bottom);
                        if (y < 0) break;

                        j = y / Square - first;
                    }

                    var here = CountArea(sums, i, j) / threshold;

                    if (here >= 1 && y >= top && y <= bottom)
                    {
                        // Players move around in a fight, and some bosses leave or get angry outside their biome, so
                        // its edges are only for when there is nothing else.
                        var around = Math.Min(CountArea(sums, i - 6, j), CountArea(sums, i + 6, j)) / threshold;

                        parts.Add(new KeyValuePair<float, Point>(Math.Min(here, 3) + Math.Min(around, 3) -
                                                                 (around < 1 ? 20 : 0), new Point(x, y)));
                    }

                    if (onSurface) break;
                }

                yield return true;
            }

            parts.Sort((a, b) => b.Key.CompareTo(a.Key));

            var tried = new List<Point>();
            var most = float.MinValue;

            foreach (var part in parts)
            {
                var middle = part.Value;

                if (tried.Count >= MostTries) break;
                if (tried.Any(other => Math.Abs(other.X - middle.X) < 60 && Math.Abs(other.Y - middle.Y) < 45)) continue;

                tried.Add(middle);

                foreach (var more in LookAround(middle, 40, 30, 0.8f, (x, floor) => floor - 2 >= top &&
                                                                                    floor - 2 <= bottom))
                    yield return more;

                var worth = bestWorth + part.Key * 0.05f;
                if (!best.HasValue || worth <= most) continue;

                var measured = Measure(best.Value);
                if (!biome.IsIn(measured) || IsGuardianNear(measured)) continue;

                Place = best;
                most = worth;
            }
        }

        private static bool IsGuardianNear(SceneMetrics scene)
        {
            return scene.ZoneDungeon && !Terraria.NPC.downedBoss3;
        }

        /// <summary>
        /// Only reads one block in four, which is enough to know where to look.
        /// </summary>
        private static int CountSquare(int left, int top, bool[] counts)
        {
            var count = 0;

            for (var x = left; x < left + Square; x += 2)
            {
                for (var y = top; y < top + Square; y += 2)
                {
                    var tile = Main.tile[x, y];
                    if (tile != null && tile.active() && counts[tile.type]) count += 4;
                }
            }

            return count;
        }

        /// <summary>
        /// About how many blocks the game would count for someone in the middle of a square.
        /// </summary>
        private static int CountArea(int[,] sums, int column, int row)
        {
            var left = Within(column - Across, sums.GetLength(0));
            var right = Within(column + Across + 1, sums.GetLength(0));
            var top = Within(row - Down, sums.GetLength(1));
            var bottom = Within(row + Down + 1, sums.GetLength(1));

            return sums[right, bottom] - sums[left, bottom] - sums[right, top] + sums[left, top];
        }

        private static int Within(int index, int length)
        {
            return Math.Max(0, Math.Min(index, length - 1));
        }

        /// <summary>
        /// The first block from the sky down, or -1.
        /// </summary>
        private static int FindGround(int x, int top, int bottom)
        {
            for (var y = top; y <= bottom; y++)
            {
                if (Footing.IsKnown(x, y) && Footing.IsBlock(Main.tile[x, y])) return y;
            }

            return -1;
        }

        /// <summary>
        /// The top of the land or the sea, or -1. Nothing with open air under it counts, such as a floating island or
        /// the top of a large tree, unless there is nothing else.
        /// </summary>
        private static int FindSurface(int x, int top, int bottom)
        {
            const int openAir = 30;

            var first = -1;
            var surface = -1;
            var air = 0;

            for (var y = top; y <= bottom; y++)
            {
                if (!Footing.IsKnown(x, y)) continue;

                var tile = Main.tile[x, y];

                if (tile.liquid > 0 || Footing.IsBlock(tile))
                {
                    if (first < 0) first = y;
                    if (surface < 0) surface = y;

                    air = 0;
                }
                else if (tile.wall > 0) air = 0;
                else if (++air == openAir) surface = -1;
            }

            return surface >= 0 ? surface : first;
        }

        /// <summary>
        /// Whether there is any liquid over the ground. What grows there may leave a block without any.
        /// </summary>
        private static bool IsUnderWater(int x, int ground)
        {
            for (var y = ground - 1; y >= ground - 5; y--)
            {
                if (Footing.IsKnown(x, y) && Main.tile[x, y].liquid > 0) return true;
            }

            return false;
        }

        #endregion

        #region Other places

        /// <summary>
        /// Finds a place by the sea, where Duke Fishron does not get angry: within 400 blocks of the edge, between
        /// the sky and the underground. The game takes someone to be at the ocean within 380.
        /// </summary>
        public IEnumerable<bool> FindOcean(bool right)
        {
            var top = SkyLine;
            var bottom = (int) Main.worldSurface;
            var width = WorldGen.beachDistance;

            foreach (var more in Load(right ? Main.maxTilesX - width : 0, top, right ? Main.maxTilesX : width, bottom))
                yield return more;

            // Goes in from the edge, over the water, until the ground comes out of it and stays out.
            var shore = -1;
            var wet = false;
            var dry = 0;

            for (var i = Footing.Edge; i < width - 10 && shore < 0; i++)
            {
                var x = right ? Main.maxTilesX - 1 - i : i;
                var ground = FindGround(x, top, bottom + 100);

                if (ground < 0) continue;

                var isWater = IsUnderWater(x, ground);
                wet |= isWater;
                dry = isWater ? 0 : dry + 1;

                if (wet && dry == 4) shore = x;
            }

            if (shore >= 0)
            {
                foreach (var more in LookAround(new Point(shore, FindGround(shore, top, bottom + 100)), 60, 90, 0.5f,
                             (x, floor) => WorldGen.oceanDepths(x, floor - 2) && floor - 2 < Main.worldSurface &&
                                           floor > 60))
                    yield return more;
            }

            if (shore >= 0 && best.HasValue) Place = best;
            else FailToFind("Não achei uma praia segura.");
        }

        /// <summary>
        /// Whether a column is too near one of the ends of the world to face the Wall of Flesh in.
        /// </summary>
        public static bool IsNearEnd(float x)
        {
            return x < WallRoom || x > Main.maxTilesX - WallRoom;
        }

        /// <summary>
        /// Finds a place in the Underworld with most of the world ahead to run along.
        /// </summary>
        public IEnumerable<bool> FindUnderworld(bool right)
        {
            const int reach = 20;

            var top = Main.UnderworldLayer + 15;
            var bottom = Main.maxTilesY - 60;
            var most = float.MinValue;

            // It comes from the nearer end, so the middle is left out. A server is only asked for part of it.
            var last = Main.netMode == 0 ? Main.maxTilesX / 2 - 100 : 1000;

            for (var i = WallRoom + reach + 2; i < last && most < 0.6f; i += reach * 2)
            {
                var x = right ? Main.maxTilesX - 1 - i : i;

                foreach (var more in Load(x - 90, top, x + 90, bottom)) yield return more;

                foreach (var more in LookAround(new Point(x, (top + bottom) / 2), reach, (bottom - top) / 2, 0.85f,
                             (column, floor) => !IsNearEnd(column)))
                    yield return more;

                if (!best.HasValue) continue;

                var worth = bestWorth - LavaAhead(best.Value, right ? -1 : 1);
                if (worth <= most) continue;

                Place = best;
                most = worth;
            }

            if (!Place.HasValue) FailToFind("Não achei um lugar seguro no Submundo.");
        }

        /// <summary>
        /// How much of the way ahead has nothing but lava to fall into, from 0 to 1. Platforms count as ground.
        /// </summary>
        private static float LavaAhead(Point place, int direction)
        {
            const int length = 150;
            var count = 0;

            for (var i = 1; i <= length; i++)
            {
                var x = place.X + i * direction;

                for (var y = place.Y - 4; Footing.IsKnown(x, y); y++)
                {
                    var tile = Main.tile[x, y];
                    if (tile.nactive() && Main.tileSolid[tile.type]) break;
                    if (tile.liquid == 0 || !tile.lava()) continue;

                    count++;
                    break;
                }
            }

            return count / (float) length;
        }

        /// <summary>
        /// Finds an open place by the entrance of the Dungeon.
        /// </summary>
        public IEnumerable<bool> FindDungeon()
        {
            if (!WorldGen.InWorld(Main.dungeonX, Main.dungeonY, Footing.Edge))
            {
                Fail("Este mundo não tem Calabouço.");
                yield break;
            }

            foreach (var more in FindNear(new Point(Main.dungeonX, Main.dungeonY), 60, 40, 0.6f,
                         "Não achei um lugar seguro perto da entrada do Calabouço.", 8))
                yield return more;
        }

        /// <summary>
        /// Finds somewhere to stand right by a resident, close enough to talk to if there is room. Where residents are
        /// is known to every player on a server.
        /// </summary>
        public IEnumerable<bool> FindResident(Terraria.NPC resident)
        {
            var feet = new Point((int) resident.Center.X >> 4, (int) (resident.position.Y + resident.height + 4) >> 4);
            var problem = "Não achei um lugar seguro perto de " + resident.GivenOrTypeName + ".";

            // Not right on top of them if there is room, because that is where Skeletron appears.
            foreach (var gap in new[] { 4, 0 })
            {
                foreach (var more in FindNear(feet, 5, 3, 0.1f, problem, gap)) yield return more;
                if (Place.HasValue) yield break;

                Problem = null;
            }

            foreach (var more in FindNear(feet, 60, 40, 0.4f, problem)) yield return more;
        }

        /// <summary>
        /// Finds the best place to stand near one of the nearest blocks of a kind, under the surface and above the
        /// Underworld, as many columns to its sides as the first of the gaps there is a place for. Reads one block in
        /// four, so each side of what is looked for must be at least two blocks long.
        /// </summary>
        private IEnumerable<bool> FindObject(ushort type, int[] gaps, int reachAcross, int reachDown, float openness,
            Func<int, int, bool> suits, bool inTemple, string problem)
        {
            var top = (int) Main.worldSurface;
            var bottom = Main.UnderworldLayer;

            var left = Main.dungeonX > Main.maxTilesX / 2 ? Main.maxTilesX / 10 : Main.maxTilesX * 6 / 10;
            foreach (var more in Load(left, top, left + Main.maxTilesX * 3 / 10, bottom)) yield return more;

            var found = new List<Point>();

            for (var x = Footing.Edge; x < Main.maxTilesX - Footing.Edge; x += 2)
            {
                for (var y = top; y < bottom; y += 2)
                {
                    var tile = Main.tile[x, y];
                    if (tile == null || tile.type != type || !tile.active()) continue;

                    if (!found.Any(other => Math.Abs(other.X - x) < 4 && Math.Abs(other.Y - y) < 4))
                        found.Add(new Point(x, y));
                }

                yield return true;
            }

            var from = Main.LocalPlayer.Center.ToTileCoordinates();

            foreach (var gap in gaps)
            {
                var most = float.MinValue;

                foreach (var place in found.OrderBy(p => Math.Abs(p.X - from.X) + Math.Abs(p.Y - from.Y))
                             .Take(MostTries))
                {
                    foreach (var more in LookAround(place, reachAcross, reachDown, openness, (x, floor) =>
                                 Math.Abs(x - place.X) >= gap && (suits == null || suits(x, floor)), inTemple))
                        yield return more;

                    if (!best.HasValue || bestWorth <= most) continue;

                    Place = best;
                    most = bestWorth;
                }

                if (Place.HasValue) yield break;
            }

            FailToFind(problem);
        }

        /// <summary>
        /// Breaking it calls Plantera, if someone is within 50 blocks.
        /// </summary>
        public IEnumerable<bool> FindPlanteraBulb()
        {
            return FindObject(TileID.PlanteraBulb, new[] { 0 }, 12, 10, 0.4f, null, false,
                "Não achei nenhum Bulbo da Plantera.");
        }

        /// <summary>
        /// The game only calls Golem for someone less than 20 blocks away from the altar, across and down. He comes
        /// down right on it and reaches 5 blocks to each side, so the nearest places are only for when there is
        /// nothing else.
        /// </summary>
        public IEnumerable<bool> FindAltar()
        {
            return FindObject(TileID.LihzahrdAltar, new[] { 11, 8, 6, 0 }, 17, 12, 0.6f,
                (x, floor) => Main.tile[x, floor - 2].wall == WallID.LihzahrdBrickUnsafe, true,
                "Não achei o Altar Lagharto.");
        }

        /// <summary>
        /// Finds an open place near the player but far under the surface, for the Empress of Light in remix worlds.
        /// </summary>
        public IEnumerable<bool> FindDeepGround()
        {
            const int reach = 200;

            var player = Main.LocalPlayer.Center.ToTileCoordinates();
            var top = (int) Main.worldSurface + 70;
            var middle = new Point(player.X, Math.Max(player.Y, top + 60));

            foreach (var more in Load(middle.X - reach, middle.Y - 60, middle.X + reach, middle.Y + 60))
                yield return more;

            foreach (var more in LookAround(middle, reach, 60, 0.8f, (x, floor) => floor >= top)) yield return more;

            if (best.HasValue && !IsGuardianNear(Measure(best.Value))) Place = best;
            else FailToFind("Não achei um lugar aberto longe da superfície.");
        }

        /// <summary>
        /// Finds an open place on the surface near the player, away from the homes of residents if there is one.
        /// </summary>
        public IEnumerable<bool> FindOpenGround()
        {
            const int reach = 200;

            var player = Main.LocalPlayer.Center.ToTileCoordinates();
            var x = Math.Max(Footing.Edge, Math.Min(player.X, Main.maxTilesX - Footing.Edge - 1));
            var bottom = (int) Main.worldSurface;

            foreach (var more in Load(x - reach, SkyLine, x + reach, bottom)) yield return more;

            // A floating island, the top of a large tree or something built in the sky may be right above, and at sea
            // the water is the surface. The middle one of the surfaces of all the columns around is the ground itself.
            var grounds = new List<int>();

            for (var column = x - reach; column <= x + reach; column++)
            {
                var row = FindSurface(column, SkyLine, bottom);
                if (row >= 0) grounds.Add(row);

                if (column % 50 == 0) yield return true;
            }

            grounds.Sort();

            var ground = grounds.Count == 0 ? -1 : grounds[grounds.Count / 2];

            if (ground >= 0)
            {
                var homes = Main.npc.Where(npc => npc != null && npc.active && npc.townNPC && !npc.homeless)
                    .Select(npc => npc.homeTileX).ToArray();

                foreach (var more in LookAround(new Point(x, ground), reach, 60, 0.7f, (column, floor) =>
                             floor - 2 <= bottom && floor > ground - 40 &&
                             homes.All(home => Math.Abs(home - column) > 70)))
                    yield return more;

                if (!best.HasValue)
                {
                    foreach (var more in LookAround(new Point(x, ground), reach, 60, 0.7f,
                                 (column, floor) => floor - 2 <= bottom && floor > ground - 40))
                        yield return more;
                }

                Place = best;
            }

            if (!Place.HasValue)
            {
                foreach (var more in FindNear(player, 60, 45, 0.7f, "Não achei um lugar aberto por perto."))
                    yield return more;
            }
        }

        #endregion
    }
}
