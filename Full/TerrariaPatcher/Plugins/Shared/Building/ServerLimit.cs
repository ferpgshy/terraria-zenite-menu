using System;
using Terraria;
using Terraria.ID;
using Terraria.Net;

namespace TranscendPlugins.Shared.Building
{
    /// <summary>
    /// Keeps from being taken for spam by a server.
    /// </summary>
    /// <remarks>
    /// A server started with secure=1 counts what a client places and removes, and kicks it out past a limit. A
    /// client cannot tell whether its server does that, unless it started the server itself. This keeps a copy of
    /// both counts that is always at least as high as the server's own, with what the player does by hand included.
    /// </remarks>
    public sealed class ServerLimit
    {
        // The server adds one for each block, wall or piece of furniture, takes 0.3 off in every update, and kicks
        // out past 100. Taking only half of that off leaves room for a server that runs at half speed.
        private const float PlacedPerUpdate = 0.15f;
        private const float MostPlaced = 40f;
        private const float ServerPlaced = 100f;

        // It adds one for each thing removed, takes 5 off in every update, and kicks out past 500. Some of that is
        // left for Vein Miner, which can remove 4 in every update.
        private const float RemovedPerUpdate = 2f;
        private const float MostRemoved = 100f;
        private const float ServerRemoved = 500f;

        /// <summary>
        /// How many updates without a word from the server mean that it is stuck. Whatever is sent meanwhile would be
        /// counted all at once, so nothing more is sent. It answers every ping, so asking often is enough to know.
        /// </summary>
        private const int MostQuiet = 30;

        private const int PingEvery = 15;

        /// <summary>
        /// Only some servers count anything, but all of them have to tell everyone else.
        /// </summary>
        private const int MostInAnUpdate = 20;

        /// <summary>
        /// Starts full, since there is no telling what the player placed by hand before this was there to see it. It
        /// takes less than seven seconds to go down enough.
        /// </summary>
        private float placed = ServerPlaced;

        private float removed;
        private int left;
        private uint pinged;

        /// <summary>
        /// Whether to go as fast as if the server counted nothing, because the player knows that it does not.
        /// </summary>
        public bool Unlimited;

        /// <summary>
        /// Whether the server is the one this game started for "Criar e Jogar", which never counts anything. The
        /// game's own flag is not enough: it stays on when a friend's game is joined through Steam later.
        /// </summary>
        public static bool IsOwnServer
        {
            get
            {
                if (!Netplay.IsHostAndPlay || Netplay.Connection.Socket == null) return false;

                var address = Netplay.Connection.Socket.GetRemoteAddress() as TcpAddress;
                return address != null && address.IsLocalHost();
            }
        }

        /// <summary>
        /// Takes some off the counts and adds what the player has just placed by hand. Called at the end of every one
        /// of the player's updates on a server, whether or not anything is being built.
        /// </summary>
        public void Update(Player player)
        {
            placed = Math.Max(placed - PlacedPerUpdate, 0f);
            removed = Math.Max(removed - RemovedPerUpdate, 0f);
            left = MostInAnUpdate;

            // Something has just been placed by hand if its use time has only just started. A wall can also fill up
            // to four gaps beside it. The player would no longer be here if this had ever gone past the limit.
            if (player.itemTimeMax == 0 || player.itemTime != player.itemTimeMax) return;

            var held = player.HeldItem;
            placed = Math.Min(placed + (held.createWall > 0 ? 5 : held.createTile >= 0 ? 1 : 0), ServerPlaced);
        }

        /// <summary>
        /// Keeps the server talking, so that it can be told when it is stuck. Called in every update in which there
        /// is something to send.
        /// </summary>
        public void Ping()
        {
            if (Main.netMode != 1 || Main.GameUpdateCount - pinged < PingEvery) return;

            pinged = Main.GameUpdateCount;
            NetMessage.SendData(MessageID.Ping);
        }

        /// <summary>
        /// Whether something more can be sent in this update. Swapping, sloping and painting are not counted, and
        /// neither is asking for a block to be broken. There is nothing to send in single player.
        /// </summary>
        public bool Allows(int places, int removes)
        {
            if (Main.netMode != 1) return true;
            if (left <= 0 || Netplay.Connection.TimeOutTimer > MostQuiet) return false;
            if (Unlimited || IsOwnServer) return true;

            return (places == 0 || placed + places <= MostPlaced) && (removes == 0 || removed + removes <= MostRemoved);
        }

        public void Sent(int places, int removes)
        {
            // Alone, nothing is sent, and nothing would ever take this off again.
            if (Main.netMode != 1) return;

            // The player would no longer be here if either had ever gone past the server's limit.
            left--;
            placed = Math.Min(placed + places, ServerPlaced);
            removed = Math.Min(removed + removes, ServerRemoved);
        }
    }
}
