using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace TranscendPlugins.Shared.Building
{
    /// <summary>
    /// Takes out what was built, with the items coming back. It leaves what has changed since then alone.
    /// </summary>
    public sealed class UndoJob : AreaJob
    {
        private const int MostTaken = 32;

        // What message 17 does.
        private const int ActionKillWall = 2;
        private const int ActionKillTileWithoutItem = 4;
        private const int ActionKillActuator = 9;

        // How long a part of the world that a server sends again gets to arrive, in updates.
        private const int SectionTime = 60;

        /// <summary>
        /// The same list as the job's own, so that what is left can still be taken out later.
        /// </summary>
        private readonly List<BuildJob.Placed> left;
        private readonly Room room = new Room();
        private readonly uint startAt = Main.GameUpdateCount;
        private readonly Piece piece;
        private readonly Stopwatch watch = new Stopwatch();

        public UndoJob(BuildJob built, AreaKit kit) : base(built.Area, kit, built.Built.Count)
        {
            piece = built.Piece;

            left = built.Built;

            if (Main.netMode != 1) return;

            // When Hardmode starts, a server forgets which parts of the world it has sent, and would only hit the
            // blocks there. Asking for a part makes it send it again if it has forgotten.
            startAt += SectionTime;
            var sections = new HashSet<Point>();

            foreach (var placed in left)
            {
                var section = new Point(Netplay.GetSectionX(placed.X), Netplay.GetSectionY(placed.Y));
                if (sections.Add(section))
                    NetMessage.SendData(MessageID.RequestSection, -1, -1, null, section.X, section.Y);
            }
        }

        public override string Doing
        {
            get { return "Desfazendo:"; }
        }

        public override bool RemovesBlocks
        {
            get { return !piece.IsWall; }
        }

        protected override void Work(Player player)
        {
            if (Placing.IsBusy(player) || Main.GameUpdateCount < startAt) return;

            if (player.preventAllItemPickups)
            {
                End("Parei: a Pedra Sobrecarregada não deixa você pegar itens.", true);
                return;
            }

            if (Kit.Drops.LeftBehind)
            {
                End(NoRoom, true);
                return;
            }

            if (!DropCollector.CanCollect(player) || !DropCollector.HasPlaces) return;

            var count = MostTaken;
            var back = 0;

            watch.Restart();

            while (left.Count > 0 && count > 0 && watch.Elapsed.TotalMilliseconds < MostMilliseconds)
            {
                // From the last to the first, so that nothing is left to fall.
                var placed = left[left.Count - 1];

                // Only what is known can be taken out. A server only hits what it has not sent, and hitting grass
                // turns it into dirt.
                if (!AreaBlocks.IsKnown(placed.X, placed.Y) || !piece.Matches(Main.tile[placed.X, placed.Y]))
                {
                    left.RemoveAt(left.Count - 1);
                    continue;
                }

                if (!Kit.Limit.Allows(0, 1)) break;

                // A block is given back without dropping, so only a wall needs room on the way.
                if (piece.IsWall && (placed.Paid || Main.netMode == 1))
                {
                    var waiting = room.IsWaiting;

                    if (!room.Fits(player, piece.Material))
                    {
                        if (!waiting) End(NoRoom, true);
                        break;
                    }
                }

                left.RemoveAt(left.Count - 1);
                count--;

                // Something on top of it can come down too.
                Kit.Drops.Begin();
                var taken = piece.IsWall ? TakeWall(placed, ref back) : TakeBlock(placed, ref back);
                Kit.Drops.End(player);

                if (!taken) continue;
                if (piece.IsWall) room.ExpectForAWhile(piece.Material);

                CountOne();
                Kit.Limit.Sent(0, 1);
                Kit.Drops.Expect(Bounds);
            }

            // Every time, so that nothing is lost if this is stopped.
            Materials.GiveBack(player, piece.Material, back);

            if (IsOver || left.Count > 0) return;

            End(Done == Total ? "Pronto! Tirados: " + Done + "."
                : "Tirados: " + Done + " de " + Total + ". O resto mudou ou não dá para tirar.", false);
        }

        /// <summary>
        /// Takes out a block without dropping anything, since what was used up for it is given back instead.
        /// </summary>
        private bool TakeBlock(BuildJob.Placed placed, ref int back)
        {
            var tile = Main.tile[placed.X, placed.Y];

            switch (tile.type)
            {
                // Breaking the first two can leave lava behind, and the last one can break the ones around it, which
                // are lost.
                case TileID.Hellstone:
                case TileID.CrispyHoneyBlock:
                case TileID.DesertFossil:
                    return false;

                // In For the Worthy worlds the ash around it can fall.
                case TileID.Ash:
                    if (Main.getGoodWorld) return false;
                    break;
            }

            // A boulder, a TNT barrel or a plate can be on it by now, or on something that is.
            if (Support.HoldsWhatMustStay(placed.X, placed.Y)) return false;

            // There can be a chest, a tree or an altar on it by now.
            if (!WorldGen.CanKillTile(placed.X, placed.Y) ||
                WorldGen.CheckTileBreakability(placed.X, placed.Y) != 0) return false;

            WorldGen.KillTile(placed.X, placed.Y, false, false, true);
            if (tile.active()) return false;

            if (Main.netMode == 1)
                NetMessage.SendData(MessageID.TileManipulation, -1, -1, null, ActionKillTileWithoutItem, placed.X, placed.Y);

            // What it drops is picked up like anything else.
            if (placed.Actuated && WorldGen.KillActuator(placed.X, placed.Y) && Main.netMode == 1)
                NetMessage.SendData(MessageID.TileManipulation, -1, -1, null, ActionKillActuator, placed.X, placed.Y);

            if (placed.Paid) back++;
            return true;
        }

        /// <summary>
        /// A wall always drops something when it is taken out, which is collected like any other drop. The ones that
        /// creatures can appear in front of drop something else or nothing, so those are left alone.
        /// </summary>
        private bool TakeWall(BuildJob.Placed placed, ref int back)
        {
            var tile = Main.tile[placed.X, placed.Y];
            if (!Main.wallHouse[tile.wall]) return false;

            // Paintings and the like would fall with it.
            if (tile.active() && TileID.Sets.FramesOnKillWall[tile.type]) return false;

            if (placed.Paid || Main.netMode == 1)
            {
                WorldGen.KillWall(placed.X, placed.Y);
            }
            else
            {
                // Nothing was used up for it, so nothing may come out of it either.
                var type = piece.Material;
                if (Item.cachedItemSpawnsByType[type] != -1) return false;

                Item.StartCachingType(type);

                try
                {
                    WorldGen.KillWall(placed.X, placed.Y);
                }
                finally
                {
                    Item.cachedItemSpawnsByType[type] = -1;
                }
            }

            if (tile.wall != WallID.None) return false;

            if (Main.netMode == 1)
                NetMessage.SendData(MessageID.TileManipulation, -1, -1, null, ActionKillWall, placed.X, placed.Y);

            return true;
        }
    }
}
