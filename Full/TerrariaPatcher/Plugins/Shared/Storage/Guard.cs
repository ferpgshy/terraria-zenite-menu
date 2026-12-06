using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Xna.Framework;
using Terraria;
using TranscendPlugins.Shared.UI;

namespace TranscendPlugins.Shared.Storage
{
    /// <summary>
    /// The protected parts of the world being played: nothing in them breaks, block or wall, until building mode is
    /// on. Kept as rectangles of blocks, one line per world in the menu's settings file, so a whole base is a few
    /// rectangles and a single block is one of one by one. A block placed later inside a rectangle is protected too.
    /// </summary>
    public static class Guard
    {
        private const string Section = "Protecao";
        private const int ReadEvery = 60;

        /// <summary>
        /// The largest side of one rectangle, so that it fits in two letters when shared.
        /// </summary>
        public const int MostSide = 1295;

        private static readonly List<Rectangle> areas = new List<Rectangle>();
        private static string world;
        private static string readText;
        private static uint readAt;

        /// <summary>
        /// Whether protection is set aside for building. Off whenever a world is entered.
        /// </summary>
        public static bool BuildMode { get; set; }

        /// <summary>
        /// Goes up whenever the areas change.
        /// </summary>
        public static int Version { get; private set; }

        private static string WorldKey()
        {
            var text = new StringBuilder();
            foreach (var letter in Main.worldName ?? "")
                if (char.IsLetterOrDigit(letter)) text.Append(letter);

            return text + "_" + Main.worldID;
        }

        private static void Fresh()
        {
            if (Main.gameMenu)
            {
                if (world != null)
                {
                    world = null;
                    areas.Clear();
                    BuildMode = false;
                    Version++;
                }

                return;
            }

            var key = WorldKey();
            if (key == world && Main.GameUpdateCount - readAt < ReadEvery) return;

            readAt = Main.GameUpdateCount;
            var text = MenuStore.Read(Section, key, "");
            if (key == world && text == readText) return;

            if (key != world) BuildMode = false;

            world = key;
            readText = text;
            areas.Clear();

            foreach (var part in text.Split(';'))
            {
                var bits = part.Split(',');
                int x, y, width, height;
                if (bits.Length != 4 || !int.TryParse(bits[0], out x) || !int.TryParse(bits[1], out y) ||
                    !int.TryParse(bits[2], out width) || !int.TryParse(bits[3], out height) || width < 1 || height < 1)
                    continue;

                areas.Add(new Rectangle(x, y, width, height));
            }

            Version++;
        }

        private static void Save()
        {
            var text = new StringBuilder();
            foreach (var area in areas)
            {
                if (text.Length > 0) text.Append(';');
                text.Append(area.X).Append(',').Append(area.Y).Append(',').Append(area.Width).Append(',').Append(area.Height);
            }

            readText = text.ToString();
            readAt = Main.GameUpdateCount;
            MenuStore.Write(Section, world, readText);
            Version++;
        }

        #region Reading

        public static List<Rectangle> Areas
        {
            get
            {
                Fresh();
                return new List<Rectangle>(areas);
            }
        }

        public static int Count
        {
            get
            {
                Fresh();
                return areas.Count;
            }
        }

        /// <summary>
        /// Whether a block, and the wall behind it, is protected right now: inside an area, with building mode off.
        /// </summary>
        public static bool Stops(int x, int y)
        {
            return !BuildMode && IsInside(x, y);
        }

        public static bool IsInside(int x, int y)
        {
            Fresh();

            foreach (var area in areas)
                if (x >= area.X && x < area.Right && y >= area.Y && y < area.Bottom) return true;

            return false;
        }

        #endregion

        #region Changing

        public static void Add(Rectangle area)
        {
            Fresh();
            if (world == null) return;

            foreach (var piece in Split(area)) areas.Add(piece);
            Save();
        }

        /// <summary>
        /// Takes a rectangle out of every area it touches, leaving the rest of each as smaller rectangles.
        /// </summary>
        public static void Remove(Rectangle cut)
        {
            Fresh();
            if (world == null) return;

            var kept = new List<Rectangle>();
            foreach (var area in areas)
            {
                if (!area.Intersects(cut))
                {
                    kept.Add(area);
                    continue;
                }

                var top = cut.Y - area.Y;
                var bottom = area.Bottom - cut.Bottom;
                var middleTop = Math.Max(area.Y, cut.Y);
                var middleBottom = Math.Min(area.Bottom, cut.Bottom);

                if (top > 0) kept.Add(new Rectangle(area.X, area.Y, area.Width, top));
                if (bottom > 0) kept.Add(new Rectangle(area.X, cut.Bottom, area.Width, bottom));
                if (cut.X > area.X) kept.Add(new Rectangle(area.X, middleTop, cut.X - area.X, middleBottom - middleTop));
                if (cut.Right < area.Right)
                    kept.Add(new Rectangle(cut.Right, middleTop, area.Right - cut.Right, middleBottom - middleTop));
            }

            areas.Clear();
            areas.AddRange(kept);
            Save();
        }

        public static void Clear()
        {
            Fresh();
            if (world == null) return;

            areas.Clear();
            Save();
        }

        /// <summary>
        /// Takes areas another player shared: in place of these, or as well as them.
        /// </summary>
        public static void Take(List<Rectangle> shared, bool keepMine)
        {
            Fresh();
            if (world == null) return;

            if (!keepMine) areas.Clear();
            areas.AddRange(shared);
            Save();
        }

        /// <summary>
        /// Cuts a rectangle too large to share into ones that are not.
        /// </summary>
        private static IEnumerable<Rectangle> Split(Rectangle area)
        {
            for (var y = area.Y; y < area.Bottom; y += MostSide)
                for (var x = area.X; x < area.Right; x += MostSide)
                    yield return new Rectangle(x, y, Math.Min(MostSide, area.Right - x), Math.Min(MostSide, area.Bottom - y));
        }

        #endregion
    }
}
