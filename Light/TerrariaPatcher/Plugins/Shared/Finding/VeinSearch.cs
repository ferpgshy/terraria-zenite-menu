using System;
using System.Collections.Generic;
using System.Diagnostics;
using Terraria;

namespace TranscendPlugins.Shared.Finding
{
    /// <summary>
    /// How to tell a target by its tile, and by its frame when one tile has several things.
    /// </summary>
    public sealed class TileRule
    {
        public int Target;
        public int Tile;

        /// <summary>
        /// Whether the frame (frameX, frameY) is the right one, or null when any will do.
        /// </summary>
        public Func<int, int, bool> Frame;

        /// <summary>
        /// The size in tiles of something that is one object, which is counted by its top left corner. Zero for
        /// tiles that join into veins.
        /// </summary>
        public int Wide, High;

        /// <summary>
        /// The item for a kind of it, from the frame, or null when it is always the target's own.
        /// </summary>
        public Func<int, int, int> ItemOf;

        public bool IsObject
        {
            get { return Wide > 0; }
        }
    }

    /// <summary>
    /// Something that was found: neighbouring tiles of one kind, or a single object.
    /// </summary>
    public struct Vein
    {
        /// <summary>
        /// A tile that really belongs to it, the nearest to its middle. The top left one for an object.
        /// </summary>
        public int X, Y;

        /// <summary>
        /// How many tiles it has, or 1 for an object.
        /// </summary>
        public int Size;

        /// <summary>
        /// The item for its kind, or 0 for the target's own.
        /// </summary>
        public int Item;

        public int Target;

        /// <summary>
        /// The size of an object in tiles, and 1 by 1 for a vein.
        /// </summary>
        public byte Wide, High;

        public bool IsObject;
    }

    /// <summary>
    /// Goes through the whole world over and over, a little on each update, and keeps what it finds by section.
    /// </summary>
    /// <remarks>
    /// A vein is followed wherever it goes as soon as one of its tiles is reached, and every tile followed is marked
    /// until the next time round. So where one step ends and the next begins makes no difference. Everything here runs
    /// on the game's own thread and only reads the world.
    /// </remarks>
    public sealed class VeinSearch
    {
        public const int SectionWide = 200, SectionHigh = 150;

        /// <summary>
        /// The game keeps players this far from the edges, and the map is black there.
        /// </summary>
        private const int Edge = 40;

        /// <summary>
        /// A deposit larger than this becomes several, which keeps every step short and spreads the icons over it.
        /// </summary>
        private const int LargestVein = 600;

        /// <summary>
        /// How many updates to rest between one time round and the next, and the least of them when the server has
        /// sent something new.
        /// </summary>
        private const int Rest = 180, ShortRest = 45;

        private TileRule[][] rules;
        private bool[] wanted;

        /// <summary>
        /// The game makes a new section manager for every world (WorldGen.clearWorld), so it tells worlds apart.
        /// </summary>
        private object world;

        private int width, height;

        private uint[] seen;
        private readonly int[] queue = new int[LargestVein];

        /// <summary>
        /// The sections that can be read. The others only have stray tiles, and even null, on a client.
        /// </summary>
        private bool[] known;

        private List<Vein>[] shown, building;

        private bool sweeping;
        private int rested, start, step, x, y;

        public int Columns { get; private set; }
        public int Rows { get; private set; }

        /// <summary>
        /// Goes up every time what there is to show may have changed.
        /// </summary>
        public int Version { get; private set; }

        /// <summary>
        /// Whether the world has been gone through at least once.
        /// </summary>
        public bool Complete
        {
            get { return shown != null; }
        }

        /// <summary>
        /// What was found, by section (row * Columns + column), where a section without anything may be null. Before
        /// the first time round ends this is what there is so far. Null when it is not from the world being played.
        /// </summary>
        public List<Vein>[] Found
        {
            get { return world != null && ReferenceEquals(world, Main.sectionManager) ? shown ?? building : null; }
        }

        /// <summary>
        /// Starts again, looking for something else. Null rules stop the search and let go of its memory.
        /// </summary>
        public void Choose(TileRule[][] newRules, bool[] newWanted)
        {
            Clear();

            rules = newRules;
            wanted = newWanted;
        }

        /// <summary>
        /// Forgets the world. It is prepared again on the next step.
        /// </summary>
        public void Clear()
        {
            world = null;
            seen = null;
            known = null;
            shown = null;
            building = null;
            sweeping = false;
            Version++;
        }

        /// <summary>
        /// Searches for about this long, starting each time round from a column, which should be the player's.
        /// </summary>
        public void Step(double milliseconds, int nearColumn)
        {
            if (rules == null || Main.sectionManager == null) return;

            var limit = Stopwatch.GetTimestamp() + (long) (milliseconds * Stopwatch.Frequency / 1000.0);

            // Getting the memory ready takes long enough to be all this update does.
            if (!ReferenceEquals(world, Main.sectionManager) || width != Main.maxTilesX || height != Main.maxTilesY)
            {
                Prepare();
                return;
            }

            if (!sweeping)
            {
                rested++;
                if (Complete && rested < Rest && (rested < ShortRest || rested % ShortRest != 0 || !ServerSentMore())) return;

                Begin(nearColumn);
            }

            do
            {
                if (ReadSome(limit)) continue;

                End();
                return;
            } while (Stopwatch.GetTimestamp() < limit);
        }

        #region Going through the world

        private void Prepare()
        {
            Clear();

            world = Main.sectionManager;
            width = Main.maxTilesX;
            height = Main.maxTilesY;

            Columns = (width + SectionWide - 1) / SectionWide;
            Rows = (height + SectionHigh - 1) / SectionHigh;

            seen = new uint[(width * height + 31) / 32];
            known = new bool[Columns * Rows];
            building = new List<Vein>[Columns * Rows];
        }

        private static bool IsKnown(int column, int row)
        {
            return Main.netMode != 1 || Main.sectionManager.SectionLoaded(column, row);
        }

        private bool ServerSentMore()
        {
            if (Main.netMode != 1) return false;

            for (var i = 0; i < known.Length; i++)
                if (!known[i] && IsKnown(i % Columns, i / Columns)) return true;

            return false;
        }

        private void Begin(int nearColumn)
        {
            Array.Clear(seen, 0, seen.Length);

            for (var i = 0; i < known.Length; i++)
            {
                known[i] = IsKnown(i % Columns, i / Columns);
                if (building[i] != null) building[i].Clear();
            }

            start = Math.Max(Edge, Math.Min(width - Edge - 1, nearColumn));
            step = 0;
            x = start;
            y = Edge;
            sweeping = true;
        }

        private void End()
        {
            var old = shown;

            shown = building;
            building = old ?? new List<Vein>[shown.Length];

            sweeping = false;
            rested = 0;
            Version++;
        }

        /// <summary>
        /// Goes on to the next column, out from the first one to both sides in turn.
        /// </summary>
        private bool NextColumn()
        {
            while (++step <= width * 2)
            {
                var away = (step + 1) / 2;
                x = (step & 1) == 1 ? start + away : start - away;

                if (x < Edge || x >= width - Edge) continue;

                y = Edge;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Reads one column as far as the next section, or until a vein takes it past the limit. Returns false at
        /// the end of the world.
        /// </summary>
        private bool ReadSome(long limit)
        {
            if (y >= height - Edge && !NextColumn()) return false;

            var row = y / SectionHigh;
            var end = Math.Min(height - Edge, (row + 1) * SectionHigh);

            if (!known[row * Columns + x / SectionWide])
            {
                y = end;
                return true;
            }

            var tiles = Main.tile;
            var byTile = rules;

            while (y < end)
            {
                var tile = tiles[x, y++];
                if (tile == null) continue;

                int type = tile.type;
                if (type >= byTile.Length || byTile[type] == null || !tile.active()) continue;

                var rule = Match(tile);
                if (rule == null) continue;

                if (rule.IsObject)
                {
                    if (tile.frameX % (18 * rule.Wide) == 0 && tile.frameY % (18 * rule.High) == 0)
                        Keep(x, y - 1, 1, rule, tile);
                }
                else if (!IsSeen(x, y - 1))
                {
                    Follow(x, y - 1, rule);
                    if (Stopwatch.GetTimestamp() >= limit) return true;
                }
            }

            return true;
        }

        private TileRule Match(Tile tile)
        {
            var options = rules[tile.type];
            if (options == null) return null;

            foreach (var rule in options)
            {
                if (rule.Frame != null && !rule.Frame(tile.frameX, tile.frameY)) continue;

                return wanted[rule.Target] ? rule : null;
            }

            return null;
        }

        private bool IsSeen(int tileX, int tileY)
        {
            var index = tileY * width + tileX;
            return (seen[index >> 5] & (1u << (index & 31))) != 0;
        }

        /// <summary>
        /// Joins a tile with every neighbour of the same kind, and theirs, corners included.
        /// </summary>
        private void Follow(int firstX, int firstY, TileRule rule)
        {
            var count = 0;
            long sumX = 0, sumY = 0;

            Mark(firstX, firstY, ref count);

            for (var at = 0; at < count; at++)
            {
                var atX = queue[at] % width;
                var atY = queue[at] / width;

                sumX += atX;
                sumY += atY;

                for (var nextX = atX - 1; nextX <= atX + 1; nextX++)
                {
                    for (var nextY = atY - 1; nextY <= atY + 1; nextY++)
                    {
                        // When it is full the rest is left unmarked, and becomes another vein.
                        if (count == queue.Length) break;

                        if (nextX < Edge || nextX >= width - Edge || nextY < Edge || nextY >= height - Edge) continue;
                        if (IsSeen(nextX, nextY)) continue;
                        if (!known[nextY / SectionHigh * Columns + nextX / SectionWide]) continue;

                        if (IsPartOf(nextX, nextY, rule.Target)) Mark(nextX, nextY, ref count);
                    }
                }
            }

            var middleX = (int) (sumX / count);
            var middleY = (int) (sumY / count);
            var best = 0;
            var nearest = long.MaxValue;

            for (var i = 0; i < count; i++)
            {
                long awayX = queue[i] % width - middleX;
                long awayY = queue[i] / width - middleY;
                var away = awayX * awayX + awayY * awayY;

                if (away >= nearest) continue;

                nearest = away;
                best = queue[i];
            }

            Keep(best % width, best / width, count, rule, Main.tile[best % width, best / width]);
        }

        private void Mark(int tileX, int tileY, ref int count)
        {
            var index = tileY * width + tileX;

            seen[index >> 5] |= 1u << (index & 31);
            queue[count++] = index;
        }

        private bool IsPartOf(int tileX, int tileY, int target)
        {
            var tile = Main.tile[tileX, tileY];
            if (tile == null || !tile.active() || tile.type >= rules.Length) return false;

            var rule = Match(tile);
            return rule != null && rule.Target == target && !rule.IsObject;
        }

        private void Keep(int tileX, int tileY, int size, TileRule rule, Tile tile)
        {
            var section = tileY / SectionHigh * Columns + tileX / SectionWide;
            var veins = building[section];

            if (veins == null) building[section] = veins = new List<Vein>();

            veins.Add(new Vein
            {
                X = tileX, Y = tileY, Size = size, Target = rule.Target, IsObject = rule.IsObject,
                Wide = (byte) (rule.IsObject ? rule.Wide : 1), High = (byte) (rule.IsObject ? rule.High : 1),
                Item = rule.ItemOf == null ? 0 : rule.ItemOf(tile.frameX, tile.frameY)
            });

            if (shown == null) Version++;
        }

        #endregion

        #region Keeping it true

        /// <summary>
        /// Looks again at what is near a place, which is where things are mined, so that they go right away instead
        /// of on the next time round. One that lost the tile it was marked by is marked by another close to it.
        /// </summary>
        public void CheckAround(int tileX, int tileY, int distance)
        {
            var lists = Found;
            if (lists == null) return;

            var left = Math.Max(0, (tileX - distance) / SectionWide);
            var right = Math.Min(Columns - 1, (tileX + distance) / SectionWide);
            var top = Math.Max(0, (tileY - distance) / SectionHigh);
            var bottom = Math.Min(Rows - 1, (tileY + distance) / SectionHigh);

            for (var row = top; row <= bottom; row++)
            {
                for (var column = left; column <= right; column++)
                {
                    var veins = lists[row * Columns + column];
                    if (veins == null) continue;

                    for (var i = veins.Count - 1; i >= 0; i--)
                    {
                        var vein = veins[i];
                        if (Math.Abs(vein.X - tileX) > distance || Math.Abs(vein.Y - tileY) > distance) continue;
                        if (IsStill(vein.X, vein.Y, vein)) continue;

                        if (!vein.IsObject && FindClose(ref vein)) veins[i] = vein;
                        else
                        {
                            // The last one takes its place. It has been looked at already.
                            veins[i] = veins[veins.Count - 1];
                            veins.RemoveAt(veins.Count - 1);
                        }

                        Version++;
                    }
                }
            }
        }

        private bool IsStill(int tileX, int tileY, Vein vein)
        {
            var tile = Main.tile[tileX, tileY];
            if (tile == null || !tile.active() || tile.type >= rules.Length) return false;

            var rule = Match(tile);
            return rule != null && rule.Target == vein.Target && rule.IsObject == vein.IsObject;
        }

        private bool FindClose(ref Vein vein)
        {
            for (var away = 1; away <= 6; away++)
            {
                for (var tileX = vein.X - away; tileX <= vein.X + away; tileX++)
                {
                    for (var tileY = vein.Y - away; tileY <= vein.Y + away; tileY++)
                    {
                        if (Math.Max(Math.Abs(tileX - vein.X), Math.Abs(tileY - vein.Y)) != away) continue;
                        if (tileX < Edge || tileX >= width - Edge || tileY < Edge || tileY >= height - Edge) continue;
                        if (!IsStill(tileX, tileY, vein)) continue;

                        vein.X = tileX;
                        vein.Y = tileY;
                        vein.Size = Math.Max(1, vein.Size - 1);
                        return true;
                    }
                }
            }

            return false;
        }

        #endregion
    }
}
