using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace TranscendPlugins.Shared.Building
{
    /// <summary>
    /// Gives the player what comes out of the blocks they change, just as picking it up does, wherever they are.
    /// </summary>
    public sealed class DropCollector
    {
        /// <summary>
        /// How many of the places for items on the ground have to be free. A pile of coins or a tree can take up
        /// dozens of them for a moment, and the oldest item is lost when there are none left.
        /// </summary>
        private const int FreePlaces = 100;

        /// <summary>
        /// Whatever a server makes while it does what this player asked for is set aside for them for 100 updates.
        /// Anything else is for 15 at most, so what has more than that left came from their own actions.
        /// </summary>
        private const int UsualReservation = 15;

        /// <summary>
        /// How long drops are looked for after the last time something was asked of a server, in updates.
        /// </summary>
        private const int LookTime = 300;

        private readonly WorldItem[] before = new WorldItem[Main.maxItems];

        /// <summary>
        /// The world to look in. The game makes a new one of these every time a world is entered, and no plugin is
        /// called in between, so this is the only way to know that it is another world.
        /// </summary>
        private WorldSections world;

        private Rectangle reach;
        private uint lookUntil;

        /// <summary>
        /// Whether something had to stay on the ground since this was last cleared.
        /// </summary>
        public bool LeftBehind;

        /// <summary>
        /// Whether what comes out goes into the inventory. When not, it is taken off the ground and thrown away, as
        /// picking it up would take it, with nothing kept.
        /// </summary>
        public bool Keep = true;

        private void Take(Player player, WorldItem drop)
        {
            if (Keep)
            {
                player.PickupItem(drop);
                return;
            }

            // The same as the game does for hearts and stars, which are taken without going anywhere.
            drop.TurnToAir();
            drop.SyncItem();
        }

        /// <summary>
        /// Whether what drops now can be picked up. The game also waits while the player uses up what is in their
        /// hand, because the next item would end up in the same place and be used instead. While a server puts
        /// things away in chests, whatever joins a stack it is looking at is lost when it sends that stack back.
        /// </summary>
        public static bool CanCollect(Player player)
        {
            return !player.preventAllItemPickups && !player.HasLockedInventory() &&
                   (player.HeldItem.type != ItemID.None || player.itemAnimation <= 0);
        }

        /// <summary>
        /// Whether there are enough free places for things to drop without any being lost.
        /// </summary>
        public static bool HasPlaces
        {
            get
            {
                var free = 0;

                for (var i = 0; i < Main.maxItems; i++)
                    if (!Main.item[i].active) free++;

                return free >= FreePlaces;
            }
        }

        #region Single player

        /// <summary>
        /// Notes what is on the ground, to tell it from what drops until <see cref="End"/>.
        /// </summary>
        public void Begin()
        {
            if (Main.netMode == 0) Array.Copy(Main.item, before, before.Length);
        }

        /// <summary>
        /// Picks up everything that has dropped since <see cref="Begin"/>. A new item is always a new object in its
        /// place, and nothing is added to one that was already there until later, when items are updated.
        /// </summary>
        public void End(Player player)
        {
            if (Main.netMode != 0) return;

            for (var i = 0; i < before.Length; i++)
            {
                var drop = Main.item[i];
                if (ReferenceEquals(drop, before[i]) || !drop.active) continue;

                Take(player, drop);
                if (drop.active) LeftBehind = true;
            }
        }

        /// <summary>
        /// Picks up what is on the ground in an area, such as sand that fell on something it cannot land on. It only
        /// becomes an item then, so it cannot be told from what was already there. Alone, it is all the player's.
        /// </summary>
        public void Sweep(Player player, Rectangle blocks)
        {
            if (Main.netMode != 0 || !CanCollect(player)) return;

            var place = new Rectangle(blocks.X * 16, blocks.Y * 16, blocks.Width * 16, blocks.Height * 16);

            for (var i = 0; i < Main.maxItems; i++)
            {
                var drop = Main.item[i];

                if (drop.active && drop.grabDelayTime <= 0 && drop.shimmerTime == 0 &&
                    place.Contains((int) drop.Center.X, (int) drop.Center.Y) && (!Keep || player.ItemSpace(drop).CanTakeItem))
                    Take(player, drop);
            }
        }

        #endregion

        #region Multiplayer

        /// <summary>
        /// Looks for what a server drops in an area for a while. A tree drops its wood all the way up.
        /// </summary>
        public void Expect(Rectangle blocks)
        {
            if (Main.netMode != 1) return;

            var place = new Rectangle((blocks.X - 20) * 16, (blocks.Y - 60) * 16, (blocks.Width + 40) * 16,
                (blocks.Height + 80) * 16);

            var stillLooking = ReferenceEquals(world, Main.sectionManager) && Main.GameUpdateCount <= lookUntil;

            reach = stillLooking ? Rectangle.Union(reach, place) : place;
            world = Main.sectionManager;
            lookUntil = Main.GameUpdateCount + LookTime;
        }

        /// <summary>
        /// Picks up what the server has dropped for this player. Called at the end of the player's update: after the
        /// messages from the server have been read and before items are updated, which is when they join others,
        /// burn in lava and stop being set aside. The server only checks who an item is set aside for, not how far
        /// away it is.
        /// </summary>
        public void Collect(Player player)
        {
            if (Main.netMode != 1 || Main.GameUpdateCount > lookUntil) return;
            if (!ReferenceEquals(world, Main.sectionManager) || !CanCollect(player)) return;

            for (var i = 0; i < Main.maxItems; i++)
            {
                var drop = Main.item[i];
                if (!IsMine(drop)) continue;

                if (!Keep || player.ItemSpace(drop).CanTakeItem) Take(player, drop);
                if (drop.active) LeftBehind = true;
            }
        }

        private bool IsMine(WorldItem drop)
        {
            return drop.active && drop.playerIndexTheItemIsReservedFor == Main.myPlayer &&
                   drop.timeToKeepReservation > UsualReservation && drop.shimmerTime == 0 &&
                   reach.Contains((int) drop.Center.X, (int) drop.Center.Y);
        }

        #endregion
    }
}
