using System.Collections.Generic;
using System.Text;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using TranscendPlugins.Shared.UI;

namespace TranscendPlugins.Shared.Storage
{
    /// <summary>
    /// Which chest is kept for which kind of item, in the world being played. A chest is known by the block of its
    /// top left corner. Kept in the menu's settings file, one line per world, so the world file itself is never
    /// touched, and read again now and then, as the menu and the plugin can be two copies of this code.
    /// </summary>
    public static class ChestLinks
    {
        private const string Section = "PilhaRapida";
        private const int ReadEvery = 60;

        private static readonly Dictionary<Point, int> links = new Dictionary<Point, int>();
        private static string world;
        private static string readText;
        private static uint readAt;

        /// <summary>
        /// Goes up whenever the links change.
        /// </summary>
        public static int Version { get; private set; }

        private static string WorldKey()
        {
            var text = new StringBuilder();
            foreach (var letter in Main.worldName ?? "")
                if (char.IsLetterOrDigit(letter)) text.Append(letter);

            return text + "_" + Main.worldID;
        }

        /// <summary>
        /// Reads the links again when the world changed or a while has passed.
        /// </summary>
        private static void Fresh()
        {
            if (Main.gameMenu)
            {
                if (world != null)
                {
                    world = null;
                    links.Clear();
                    Version++;
                }

                return;
            }

            var key = WorldKey();
            if (key == world && Main.GameUpdateCount - readAt < ReadEvery) return;

            readAt = Main.GameUpdateCount;
            var text = MenuStore.Read(Section, key, "");
            if (key == world && text == readText) return;

            world = key;
            readText = text;
            links.Clear();

            foreach (var part in text.Split(';'))
            {
                var bits = part.Split(',');
                int x, y, kind;
                if (bits.Length != 3 || !int.TryParse(bits[0], out x) || !int.TryParse(bits[1], out y) ||
                    !int.TryParse(bits[2], out kind) || StorageCategories.Get(kind) == null) continue;

                links[new Point(x, y)] = kind;
            }

            Version++;
        }

        private static void Save()
        {
            var text = new StringBuilder();
            foreach (var pair in links)
            {
                if (text.Length > 0) text.Append(';');
                text.Append(pair.Key.X).Append(',').Append(pair.Key.Y).Append(',').Append(pair.Value);
            }

            readText = text.ToString();
            readAt = Main.GameUpdateCount;
            MenuStore.Write(Section, world, readText);
            Version++;
        }

        #region Reading

        public static int KindOf(Point chest)
        {
            Fresh();

            int kind;
            return links.TryGetValue(chest, out kind) ? kind : StorageCategories.None;
        }

        /// <summary>
        /// The chests kept for a kind, in the order they were added: top to bottom, then left to right, so the same
        /// chest fills first every time.
        /// </summary>
        public static List<Point> ChestsFor(int kind)
        {
            Fresh();

            var list = new List<Point>();
            foreach (var pair in links)
                if (pair.Value == kind) list.Add(pair.Key);

            list.Sort((left, right) => left.Y != right.Y ? left.Y.CompareTo(right.Y) : left.X.CompareTo(right.X));
            return list;
        }

        public static int Count(int kind)
        {
            Fresh();

            var count = 0;
            foreach (var pair in links)
                if (pair.Value == kind) count++;

            return count;
        }

        public static List<KeyValuePair<Point, int>> All()
        {
            Fresh();
            return new List<KeyValuePair<Point, int>>(links);
        }

        #endregion

        #region Changing

        /// <summary>
        /// Keeps exactly these chests for a kind: the ones left out stop being kept for it, and the ones that were
        /// kept for another kind change to this one.
        /// </summary>
        public static void SetChests(int kind, IEnumerable<Point> chests)
        {
            Fresh();
            if (world == null) return;

            var remove = new List<Point>();
            foreach (var pair in links)
                if (pair.Value == kind) remove.Add(pair.Key);

            foreach (var chest in remove) links.Remove(chest);
            foreach (var chest in chests) links[chest] = kind;

            Save();
        }

        /// <summary>
        /// Takes a whole setup in place of the one there was, in this world: what another player shared.
        /// </summary>
        public static void ReplaceAll(IEnumerable<KeyValuePair<Point, int>> chosen)
        {
            Fresh();
            if (world == null) return;

            links.Clear();
            foreach (var pair in chosen)
                if (StorageCategories.Get(pair.Value) != null) links[pair.Key] = pair.Value;

            Save();
        }

        public static void Remove(Point chest)

        {
            Fresh();
            if (world == null || !links.Remove(chest)) return;

            Save();
        }

        public static void Clear(int kind)
        {
            SetChests(kind, new Point[0]);
        }

        #endregion

        #region Chests in the world

        /// <summary>
        /// The top left block of the chest or dresser covering a block, or null for none. The block must be there
        /// to tell, which online means the part of the world around it has been sent.
        /// </summary>
        public static Point? ChestAt(int x, int y)
        {
            if (!WorldGen.InWorld(x, y, 2) || !IsLoaded(x, y)) return null;

            var tile = Main.tile[x, y];
            if (!tile.active()) return null;

            int width;
            if (TileID.Sets.BasicChest[tile.type]) width = 2;
            else if (TileID.Sets.BasicDresser[tile.type]) width = 3;
            else return null;

            var left = x - tile.frameX % (width * 18) / 18;
            var top = y - tile.frameY % 36 / 18;
            return new Point(left, top);
        }

        public static bool IsLoaded(int x, int y)
        {
            return Main.netMode != 1 || Main.sectionManager == null || Main.sectionManager.TileLoaded(x, y);
        }

        /// <summary>
        /// Drops the chests that are not there any more, where the world around them can be seen. Called now and
        /// then.
        /// </summary>
        public static void Prune()
        {
            Fresh();
            if (world == null || links.Count == 0) return;

            var gone = new List<Point>();
            foreach (var pair in links)
            {
                var chest = pair.Key;
                if (!IsLoaded(chest.X, chest.Y)) continue;

                var found = ChestAt(chest.X, chest.Y);
                if (!found.HasValue || found.Value != chest) gone.Add(chest);
            }

            if (gone.Count == 0) return;

            foreach (var chest in gone) links.Remove(chest);
            Save();
        }

        #endregion
    }
}
