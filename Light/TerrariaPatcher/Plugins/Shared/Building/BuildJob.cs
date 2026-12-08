using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;

namespace TranscendPlugins.Shared.Building
{
    /// <summary>
    /// What is cut once everything is in place.
    /// </summary>
    public enum CornerCut
    {
        None,

        /// <summary>
        /// Every platform becomes a step of stairs that go up to one side.
        /// </summary>
        StepsToRight,
        StepsToLeft,

        /// <summary>
        /// The blocks at the edge of a slanted or round shape lose the corner that sticks out.
        /// </summary>
        Edges
    }

    /// <summary>
    /// Builds an area with one kind of block, platform or wall.
    /// </summary>
    public sealed class BuildJob : AreaJob
    {
        /// <summary>
        /// Something that was placed where there was nothing. What was swapped is not kept, because swapping it back
        /// would take an item that the player may not have any more.
        /// </summary>
        public struct Placed
        {
            public int X;
            public int Y;

            /// <summary>
            /// Whether an item was used up for it.
            /// </summary>
            public bool Paid;

            /// <summary>
            /// Whether the Presserator used up an actuator on it.
            /// </summary>
            public bool Actuated;
        }

        private const int MostPlaced = 32;

        /// <summary>
        /// A server drops something for every swap and only has room for 400 things on the ground, so what it drops
        /// has to have time to be picked up.
        /// </summary>
        private const int MostSwappedOnline = 4;

        /// <summary>
        /// How many updates can go by with nothing done because of creatures or of a place that has not arrived.
        /// </summary>
        private const int LongestWait = 600;

        private readonly Queue<Point> places = new Queue<Point>();
        private readonly Queue<KeyValuePair<Point, int>> cuts = new Queue<KeyValuePair<Point, int>>();

        private readonly HashSet<Point> asked = new HashSet<Point>();
        private readonly HashSet<Point> absent = new HashSet<Point>();
        private readonly Room room = new Room();
        private readonly Stopwatch watch = new Stopwatch();

        private readonly bool swap;
        private readonly CornerCut corners;

        private bool isCutting;
        private int waited;
        private int swapped;
        private int cut;
        private int missing;

        /// <summary>
        /// What has been placed so far, in order.
        /// </summary>
        public readonly List<Placed> Built = new List<Placed>();

        public Piece Piece { get; private set; }

        /// <summary>
        /// Whether this swaps the protected base's blocks, as asked, and so goes past the protection.
        /// </summary>
        private readonly bool baseSwap;

        public BuildJob(Area area, AreaKit kit, int total, Piece piece, bool swap, CornerCut corners, bool baseSwap = false)
            : base(area, kit, total)
        {
            Piece = piece;
            this.baseSwap = baseSwap;

            this.swap = swap;
            this.corners = corners;

            // From the bottom up, so that sand always has something under it.
            foreach (var place in area.All(true)) places.Enqueue(place);
        }

        public override string Doing
        {
            get { return isCutting ? "Acertando os cantos:" : "Construindo:"; }
        }

        protected override void Work(Player player)
        {
            Waiting = Placing.BusyWith(player);
            if (Waiting != null) return;

            if (swap && !isCutting && player.preventAllItemPickups)
            {
                End("Parei: a Pedra Sobrecarregada não deixa você pegar itens.", true);
                return;
            }

            Placing.GuardFree = baseSwap;
            try
            {
                if (!isCutting) Place(player);
                else Cut();
            }
            finally
            {
                Placing.GuardFree = false;
            }
        }

        private void Place(Player player)
        {
            var free = Materials.AreFree;

            // What has to wait goes to the end, and is only looked at again in the next update.
            var look = places.Count;
            var swaps = Main.netMode == 0 ? MostPlaced : MostSwappedOnline;
            var count = MostPlaced;
            var limited = false;
            var sounded = false;

            watch.Restart();

            while (look-- > 0 && count > 0 && watch.Elapsed.TotalMilliseconds < MostMilliseconds)
            {
                var place = places.Peek();
                var known = AreaBlocks.IsKnown(place.X, place.Y);
                var swapping = swap && known && !Placing.CanPlace(player, Piece, place.X, place.Y);

                // A server does not count swaps. It counts everything else, and what is removed to make room for it.
                limited = swapping && swaps <= 0 || !Kit.Limit.Allows(swapping ? 0 : 1, swapping ? 0 : 1);
                if (limited) break;

                var outcome = swapping ? Swap(player, place, free) : PlaceOne(player, place, free);

                if (outcome == Outcome.NoRoom)
                {
                    End(NoRoom, true);
                    return;
                }

                if (outcome == Outcome.OutOfItems)
                {
                    StartCutting();
                    return;
                }

                places.Dequeue();

                if (outcome == Outcome.Later)
                {
                    if (!known) Ask(place);

                    places.Enqueue(place);
                    continue;
                }

                if (outcome != Outcome.Done) continue;

                count--;
                waited = 0;
                CountOne();
                if (swapping) swaps--;

                if (!sounded) SoundEngine.PlaySound(SoundID.Dig, place.X * 16, place.Y * 16);
                sounded = true;
            }

            if (limited) Waiting = "o servidor aceitar mais blocos";
            else if (waited > 30) Waiting = "um lugar livre, sem criaturas, areia caindo ou mundo por chegar";

            if (Kit.Drops.LeftBehind) End(NoRoom, true);
            else if (places.Count == 0) StartCutting();
            else if (!limited && ++waited >= LongestWait) StartCutting();
        }

        private Outcome PlaceOne(Player player, Point place, bool free)
        {
            bool cleared, actuated;

            // What is broken to make room can drop something.
            Kit.Drops.Begin();
            var outcome = Placing.Place(player, Piece, place.X, place.Y, free, out cleared, out actuated);
            Kit.Drops.End(player);

            if (outcome == Outcome.Done)
                Built.Add(new Placed { X = place.X, Y = place.Y, Paid = !free, Actuated = actuated });

            if (outcome == Outcome.Done || cleared)
            {
                Kit.Limit.Sent(outcome == Outcome.Done ? 1 : 0, cleared ? 1 : 0);
                if (cleared) Kit.Drops.Expect(Bounds);
            }

            return outcome;
        }

        private Outcome Swap(Player player, Point place, bool free)
        {
            if (!DropCollector.CanCollect(player) || !DropCollector.HasPlaces) return Outcome.Later;
            if (!Placing.CanSwap(player, Piece, place.X, place.Y)) return Outcome.Skipped;

            var drop = Piece.IsWall ? room.DropOfWall(place.X, place.Y) : room.DropOfBlock(place.X, place.Y);

            // What is on its way may still take up less than was set aside for it.
            var waiting = room.IsWaiting;
            if (Kit.Drops.Keep && !room.Fits(player, drop)) return waiting ? Outcome.Later : Outcome.NoRoom;

            Kit.Drops.Begin();
            var outcome = Placing.Swap(player, Piece, place.X, place.Y, free);
            Kit.Drops.End(player);

            if (outcome != Outcome.Done) return outcome;

            swapped++;
            Kit.Limit.Sent(0, 0);
            Kit.Drops.Expect(Bounds);
            room.ExpectForAWhile(drop);

            return outcome;
        }

        /// <summary>
        /// Asks the server for the part of the world around a place, as the game does for ropes that go down too far.
        /// It only answers the first time, so asking once is enough.
        /// </summary>
        private void Ask(Point place)
        {
            if (Main.netMode != 1) return;

            for (var x = place.X - 3; x <= place.X + 3; x += 6)
            {
                for (var y = place.Y - 3; y <= place.Y + 3; y += 6)
                {
                    var section = new Point(Netplay.GetSectionX(x), Netplay.GetSectionY(y));

                    if (!Main.sectionManager.SectionLoaded(section.X, section.Y) && asked.Add(section))
                        NetMessage.SendData(MessageID.RequestSection, -1, -1, null, section.X, section.Y);
                }
            }
        }

        #region Corners

        /// <summary>
        /// Works out every cut before making any, because a block that has been cut no longer looks whole to the ones
        /// beside it.
        /// </summary>
        private void StartCutting()
        {
            isCutting = true;

            // A place that has not arrived yet is still missing.
            foreach (var place in places)
            {
                var look = Placing.Look(Main.LocalPlayer, Piece, place.X, place.Y, swap);
                if (look == Outlook.Changes || look == Outlook.Unknown) absent.Add(place);
            }

            missing = absent.Count;
            places.Clear();

            if (corners == CornerCut.None || Piece.IsWall || !Main.tileSolid[Piece.Tile]) return;

            foreach (var place in Area.All())
            {
                if (!AreaBlocks.IsKnown(place.X, place.Y) || !Piece.Matches(Main.tile[place.X, place.Y])) continue;

                var corner = CornerOf(place.X, place.Y);
                if (corner != Placing.Whole) cuts.Enqueue(new KeyValuePair<Point, int>(place, corner));
            }
        }

        /// <summary>
        /// What could still be placed counts as being there, so that only the corners of the whole shape are cut.
        /// </summary>
        private bool IsFull(int x, int y)
        {
            return AreaBlocks.IsFull(x, y) || absent.Contains(new Point(x, y));
        }

        private int CornerOf(int x, int y)
        {
            if (Piece.IsPlatform)
            {
                return corners == CornerCut.StepsToRight ? Placing.CutTopLeft
                    : corners == CornerCut.StepsToLeft ? Placing.CutTopRight
                    : Placing.Whole;
            }

            if (corners != CornerCut.Edges) return Placing.Whole;

            var above = IsFull(x, y - 1);
            var below = IsFull(x, y + 1);
            var left = IsFull(x - 1, y);
            var right = IsFull(x + 1, y);

            // Only the corner between two open sides sticks out, and the other two sides have to hold the block.
            if (above == below || left == right) return Placing.Whole;

            return above
                ? left ? Placing.CutBottomRight : Placing.CutBottomLeft
                : left ? Placing.CutTopRight : Placing.CutTopLeft;
        }

        private void Cut()
        {
            var count = MostPlaced;

            while (cuts.Count > 0 && count-- > 0)
            {
                // A server does not count these.
                if (!Kit.Limit.Allows(0, 0)) return;

                var next = cuts.Dequeue();
                if (!Placing.Cut(next.Key.X, next.Key.Y, next.Value)) continue;

                cut++;
                Kit.Limit.Sent(0, 0);
            }

            if (cuts.Count == 0) Finish();
        }

        #endregion

        private void Finish()
        {
            if (missing > 0 && Materials.Find(Main.LocalPlayer, Piece.Material) == null)
            {
                End("Acabou: " + Lang.GetItemNameValue(Piece.Material) + ". Faltou colocar " + missing + ".", true);
            }
            else if (missing > 0)
            {
                End("Faltou colocar " + missing + ". Pode ter alguém no caminho ou nada embaixo.", true);
            }
            else if (Built.Count + swapped == 0)
            {
                End(cut > 0 ? "Pronto! Cantos acertados: " + cut + "." : "Não tinha nada para colocar.", false);
            }
            else
            {
                End("Pronto! Colocados: " + Built.Count + (swapped > 0 ? ". Trocados: " + swapped : "") + ".", false);
            }
        }
    }
}
