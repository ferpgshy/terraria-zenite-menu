using System;
using System.Diagnostics;

namespace TranscendPlugins.Shared.Building
{
    /// <summary>
    /// Keeps what would happen to each block of an area. Some of the checks are slow and an area can be very large, so
    /// only some of them are made in each update, over and over, which also notices what changes in the world.
    /// </summary>
    public sealed class AreaPreview
    {
        /// <summary>
        /// How many blocks are gone through before looking at the clock.
        /// </summary>
        private const int Step = 16;

        public readonly Area Area;

        private readonly byte[] outlooks;
        private readonly int[] counts = new int[4];
        private readonly Stopwatch watch = new Stopwatch();

        private int next;

        public AreaPreview(Area area)
        {
            Area = area;
            outlooks = new byte[area.Width * area.Height];
        }

        /// <summary>
        /// Starts from what was already known about the blocks that are in both areas, so that nothing flickers while
        /// an area is being dragged.
        /// </summary>
        public AreaPreview(Area area, AreaPreview old) : this(area)
        {
            if (old == null) return;

            foreach (var block in area.All()) Set(IndexOf(block.X, block.Y), old.Look(block.X, block.Y));
        }

        public int Changes
        {
            get { return counts[(int) Outlook.Changes]; }
        }

        public int Kept
        {
            get { return counts[(int) Outlook.Kept]; }
        }

        /// <summary>
        /// Whether every block has been looked at.
        /// </summary>
        public bool IsComplete
        {
            get { return Changes + Kept + counts[(int) Outlook.Nothing] >= Area.Count; }
        }

        public Outlook Look(int x, int y)
        {
            return Area.IsInBox(x, y) ? (Outlook) outlooks[IndexOf(x, y)] : Outlook.Unknown;
        }

        /// <summary>
        /// Goes on looking for some milliseconds, or until it has been through the whole area once.
        /// </summary>
        public void Update(Func<int, int, Outlook> look, double milliseconds)
        {
            watch.Restart();

            for (var seen = 0; seen < outlooks.Length; seen++)
            {
                if (seen % Step == 0 && watch.Elapsed.TotalMilliseconds >= milliseconds) return;

                var x = Area.Left + next % Area.Width;
                var y = Area.Top + next / Area.Width;

                if (Area.Contains(x, y)) Set(next, look(x, y));

                next = (next + 1) % outlooks.Length;
            }
        }

        private int IndexOf(int x, int y)
        {
            return (y - Area.Top) * Area.Width + x - Area.Left;
        }

        private void Set(int index, Outlook outlook)
        {
            counts[outlooks[index]]--;
            outlooks[index] = (byte) outlook;
            counts[(int) outlook]++;
        }
    }
}
