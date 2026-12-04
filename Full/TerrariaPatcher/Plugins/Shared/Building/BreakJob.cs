using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace TranscendPlugins.Shared.Building
{
    /// <summary>
    /// Breaks what is in an area and gives everything that drops to the player. Nothing is broken without somewhere
    /// to put what comes out of it.
    /// </summary>
    /// <remarks>
    /// It goes from the top down, so that little is left to fall. Walls come after all the blocks, when nothing in
    /// front of them can still be holding something up.
    /// </remarks>
    public sealed class BreakJob : AreaJob
    {
        private struct Cell
        {
            public int X;
            public int Y;
            public bool IsWall;
        }

        /// <summary>
        /// Something a server was asked to break.
        /// </summary>
        private struct Request
        {
            public Cell Cell;
            public ushort Type;
            public int Item;
            public uint Time;
        }

        private const int MostBroken = 24;

        /// <summary>
        /// Falling sand is made of projectiles, and there can only be 1000. One more takes the place of another, which
        /// is lost.
        /// </summary>
        private const int MostProjectiles = 400;

        /// <summary>
        /// How projectiles that turn back into blocks move. The game has no names for these.
        /// </summary>
        private const int FallingBlock = 10;

        /// <summary>
        /// How many times the area is gone through at most, since sand from above can land in it every time.
        /// </summary>
        private const int MostPasses = 500;

        private const int MostAskedFor = 4;
        private const int MostWaitedFor = 60;

        // How long a server gets to answer, and how long what a wall drops is still expected, in updates. Nothing
        // says when a server is done with a wall.
        private const int RequestTime = 300;
        private const int WallTime = 120;

        /// <summary>
        /// How long a part of the world that a server sends again gets to arrive, in updates.
        /// </summary>
        private const int SectionTime = 60;

        /// <summary>
        /// How long to wait for whatever keeps drops from being picked up, in updates, before giving up.
        /// </summary>
        private const int LongestWait = 600;

        // What message 17 does. With the first, the server breaks the block and tells everyone, this player as well,
        // whether it is gone. The game breaks mannequins like that, and it is not counted as spam.
        private const int ActionTryKillTile = 20;
        private const int ActionKillWall = 2;

        /// <summary>
        /// Keeps a desert fossil from taking the ones around it along without their items. The game sets it itself
        /// while that is going on.
        /// </summary>
        private static readonly FieldInfo fossilBreak = typeof(WorldGen).GetField("fossilBreak",
            BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);

        private readonly BreakChoice choice;
        private readonly List<Point> places = new List<Point>();
        private readonly Queue<Cell> queue = new Queue<Cell>();
        private readonly List<Request> requests = new List<Request>();

        /// <summary>
        /// Blocks that did not break, such as the ones Man Eaters hold on to, so that they are only tried once.
        /// </summary>
        private readonly HashSet<int> refused = new HashSet<int>();

        /// <summary>
        /// Hellstone that already held back lava or Shimmer when this began. The lava that the rest of the vein
        /// leaves as it breaks does not count.
        /// </summary>
        private readonly HashSet<int> dams = new HashSet<int>();

        private readonly Room room = new Room();
        private readonly Stopwatch watch = new Stopwatch();
        private readonly uint startAt = Main.GameUpdateCount;

        private int passes;
        private int brokenInPass;
        private int waited;
        private int fallingFor;

        public BreakJob(Area area, AreaKit kit, int total, BreakChoice choice) : base(area, kit, total)
        {
            this.choice = choice;

            foreach (var place in area.All())
                if (AreaBlocks.IsKnown(place.X, place.Y)) places.Add(place);

            if (!choice.Special)
            {
                foreach (var place in places)
                {
                    var tile = Main.tile[place.X, place.Y];

                    if (tile.active() && tile.type == TileID.Hellstone && Support.HoldsLiquid(place.X, place.Y))
                        dams.Add(Key(new Cell { X = place.X, Y = place.Y }));
                }
            }

            if (Main.netMode != 1) return;

            startAt += SectionTime;
            AskForSections();
        }

        public override string Doing
        {
            get { return "Quebrando:"; }
        }

        public override bool RemovesBlocks
        {
            get { return choice.Blocks; }
        }

        protected override void End(string ending, bool hadTrouble)
        {
            base.End(ending, hadTrouble);

            queue.Clear();
            requests.Clear();
        }

        protected override void Work(Player player)
        {
            if (Kit.Drops.LeftBehind)
            {
                End(NoRoom, true);
                return;
            }

            if (player.preventAllItemPickups)
            {
                End("Parei: a Pedra Sobrecarregada não deixa você pegar itens.", true);
                return;
            }

            CheckRequests();

            if (Main.GameUpdateCount < startAt)
            {
                Waiting = "o servidor mandar essa parte do mundo";
                return;
            }

            Waiting = Placing.BusyWith(player);
            if (Waiting != null) return;

            if (queue.Count == 0 && !FillQueue())
            {
                if (!IsOver) Waiting = requests.Count > 0 ? "o servidor responder" : "o que está caindo chegar ao chão";
                return;
            }

            if (!DropCollector.HasPlaces || !DropCollector.CanCollect(player) || CountProjectiles() > MostProjectiles)
            {
                Waiting = !DropCollector.HasPlaces ? "sobrar lugar para itens no chão (tem itens demais caídos)"
                    : CountProjectiles() > MostProjectiles ? "sumirem projéteis (tem projéteis demais no mundo)"
                    : "você poder pegar itens";

                if (++waited >= LongestWait)
                    End("Parei: tem itens demais no chão ou areia demais caindo.", true);

                return;
            }

            waited = 0;
            watch.Restart();

            if (Main.netMode == 1) AskServer(player);
            else BreakHere(player);
        }

        /// <summary>
        /// Goes through the area again once everything has come down, until there is nothing left to break.
        /// </summary>
        private bool FillQueue()
        {
            if (requests.Count > 0) return false;

            // What is still coming down lands before the next pass. Somebody else can keep something in the air for
            // as long as they like, and before the first pass nothing of this job can be falling.
            if (passes > 0 && IsAnythingFalling() && ++fallingFor < LongestWait) return false;

            fallingFor = 0;

            // Sand that could not land as a block is an item by now.
            Kit.Drops.Sweep(Main.LocalPlayer, Bounds);

            if (passes > 1 && brokenInPass == 0)
            {
                End(Done == 0 ? "Não tinha nada para quebrar." : "Pronto! Quebrados: " + Done + ".", false);
                return false;
            }

            if (passes >= MostPasses)
            {
                End("Quebrados: " + Done + ". Ainda cai areia na área, então clique de novo para continuar.", true);
                return false;
            }

            passes++;
            brokenInPass = 0;

            if (choice.Blocks)
            {
                // Sand turns into an item over what is not solid, such as a torch, so then that goes first.
                var sandFalls = HoldsSand();

                if (sandFalls)
                {
                    foreach (var place in places)
                        if (!AreaBlocks.IsFull(place.X, place.Y)) queue.Enqueue(new Cell { X = place.X, Y = place.Y });
                }

                foreach (var place in places)
                {
                    if (!sandFalls || AreaBlocks.IsFull(place.X, place.Y))
                        queue.Enqueue(new Cell { X = place.X, Y = place.Y });
                }
            }

            if (choice.Walls && (passes > 1 || !choice.Blocks))
                foreach (var place in places) queue.Enqueue(new Cell { X = place.X, Y = place.Y, IsWall = true });

            return true;
        }

        /// <summary>
        /// Whether sand or the like is on something in the area, and comes down once that is broken.
        /// </summary>
        private bool HoldsSand()
        {
            foreach (var place in places)
                if (AreaBlocks.IsFalling(place.X, place.Y - 1)) return true;

            return false;
        }

        /// <summary>
        /// Whether something is still coming down that can land in the area.
        /// </summary>
        private bool IsAnythingFalling()
        {
            for (var i = 0; i < Main.maxProjectiles; i++)
            {
                var projectile = Main.projectile[i];
                if (!projectile.active || projectile.aiStyle != FallingBlock) continue;

                var place = projectile.Center / 16f;
                if (place.X > Bounds.Left - 2 && place.X < Bounds.Right + 2 && place.Y < Bounds.Bottom) return true;
            }

            return false;
        }

        private static int CountProjectiles()
        {
            var count = 0;

            for (var i = 0; i < Main.maxProjectiles; i++)
                if (Main.projectile[i].active) count++;

            return count;
        }

        private bool CanBreak(Cell cell)
        {
            return cell.IsWall
                ? BreakRules.CanBreakWall(cell.X, cell.Y, choice)
                : !refused.Contains(Key(cell)) && !dams.Contains(Key(cell)) &&
                  BreakRules.CanBreakBlock(cell.X, cell.Y, choice, true);
        }

        private static int Key(Cell cell)
        {
            return cell.Y * Main.maxTilesX + cell.X;
        }

        private int DropOf(Cell cell)
        {
            return cell.IsWall ? room.DropOfWall(cell.X, cell.Y) : room.DropOfBlock(cell.X, cell.Y);
        }

        /// <summary>
        /// A whole column of sand comes down at once, so the projectiles are counted again after each one.
        /// </summary>
        private static bool MakesSandFall(Cell cell)
        {
            return !cell.IsWall && AreaBlocks.IsFalling(cell.X, cell.Y - 1);
        }

        private void Broke()
        {
            brokenInPass++;
            CountOne();
        }

        #region Single player

        private void BreakHere(Player player)
        {
            var count = 0;

            while (queue.Count > 0 && count < MostBroken && watch.Elapsed.TotalMilliseconds < MostMilliseconds)
            {
                var cell = queue.Peek();

                if (!CanBreak(cell))
                {
                    queue.Dequeue();
                    continue;
                }

                if (Kit.Drops.Keep && !room.Fits(player, DropOf(cell)))
                {
                    End(NoRoom, true);
                    return;
                }

                queue.Dequeue();
                count++;

                var falls = MakesSandFall(cell);
                Break(player, cell);

                if (falls || Kit.Drops.LeftBehind) return;
            }
        }

        private void Break(Player player, Cell cell)
        {
            var tile = Main.tile[cell.X, cell.Y];
            var type = tile.type;

            Kit.Drops.Begin();

            if (fossilBreak != null) fossilBreak.SetValue(null, true);

            try
            {
                if (cell.IsWall) WorldGen.KillWall(cell.X, cell.Y);
                else WorldGen.KillTile(cell.X, cell.Y);
            }
            finally
            {
                if (fossilBreak != null) fossilBreak.SetValue(null, false);
            }

            Kit.Drops.End(player);

            if (cell.IsWall ? tile.wall == WallID.None : !tile.active() || tile.type != type) Broke();
            else if (!cell.IsWall) refused.Add(Key(cell));
        }

        #endregion

        #region Multiplayer

        /// <summary>
        /// When Hardmode starts, a server forgets which parts of the world it has sent, and nothing tells this
        /// client. It would then only hit the blocks there. Asking for a part makes it send it again if it has
        /// forgotten, and does nothing if it has not.
        /// </summary>
        private void AskForSections()
        {
            var sections = new HashSet<Point>();

            foreach (var place in places)
                sections.Add(new Point(Netplay.GetSectionX(place.X), Netplay.GetSectionY(place.Y)));

            foreach (var section in sections)
                NetMessage.SendData(MessageID.RequestSection, -1, -1, null, section.X, section.Y);
        }

        private void AskServer(Player player)
        {
            var waiting = CountBlockRequests();
            var count = 0;

            while (queue.Count > 0 && count < MostAskedFor && waiting < MostWaitedFor &&
                   watch.Elapsed.TotalMilliseconds < MostMilliseconds)
            {
                var cell = queue.Peek();

                // Walls wait until the server is done with the blocks in front of them.
                if (cell.IsWall && waiting > 0) return;

                if (!CanBreak(cell))
                {
                    queue.Dequeue();
                    continue;
                }

                // A column of sand waits until the one before has come down.
                var falls = MakesSandFall(cell);
                if (falls && waiting > 0) return;

                var item = DropOf(cell);

                if (Kit.Drops.Keep && !room.Fits(player, item))
                {
                    // What is on its way may still take up less than was set aside for it.
                    if (requests.Count == 0) End(NoRoom, true);
                    return;
                }

                if (!Kit.Limit.Allows(0, cell.IsWall ? 1 : 0)) return;

                queue.Dequeue();
                Ask(cell, item);

                count++;
                if (!cell.IsWall) waiting++;
                if (falls) return;
            }
        }

        private void Ask(Cell cell, int item)
        {
            var tile = Main.tile[cell.X, cell.Y];

            if (!cell.IsWall)
            {
                NetMessage.SendData(MessageID.TileManipulation, -1, -1, null, ActionTryKillTile, cell.X, cell.Y);
            }
            else
            {
                // The server does not tell whoever broke a wall that it is gone. The item this makes here goes to a
                // place that is never used, so the only real one is the server's.
                WorldGen.KillWall(cell.X, cell.Y);
                if (tile.wall != WallID.None) return;

                NetMessage.SendData(MessageID.TileManipulation, -1, -1, null, ActionKillWall, cell.X, cell.Y);
                Broke();
            }

            Kit.Limit.Sent(0, cell.IsWall ? 1 : 0);
            Kit.Drops.Expect(Bounds);

            room.Expect(item);
            requests.Add(new Request { Cell = cell, Type = tile.type, Item = item, Time = Main.GameUpdateCount });
        }

        private int CountBlockRequests()
        {
            var count = 0;

            foreach (var request in requests)
                if (!request.Cell.IsWall) count++;

            return count;
        }

        /// <summary>
        /// The server sends what dropped before it says that the block is gone, and both are read before the player
        /// is updated, so by the time the block is gone here its drops have been picked up.
        /// </summary>
        private void CheckRequests()
        {
            for (var i = requests.Count - 1; i >= 0; i--)
            {
                var request = requests[i];
                var age = Main.GameUpdateCount - request.Time;
                var tile = Main.tile[request.Cell.X, request.Cell.Y];

                var gone = tile == null || !tile.active() || tile.type != request.Type;

                if (request.Cell.IsWall ? age <= WallTime : !gone && age <= RequestTime) continue;

                if (!request.Cell.IsWall)
                {
                    if (gone) Broke();
                    else refused.Add(Key(request.Cell));
                }

                room.Arrived(request.Item);
                requests.RemoveAt(i);
            }
        }

        #endregion
    }
}
