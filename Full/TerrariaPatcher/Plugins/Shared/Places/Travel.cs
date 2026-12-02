using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.Events;
using Terraria.ID;

namespace TranscendPlugins.Shared.Places
{
    /// <summary>
    /// Takes the player to a place found by <see cref="Footing"/>.
    /// </summary>
    public static class Travel
    {
        /// <summary>
        /// How long nothing hurts the player for after arriving, in updates.
        /// </summary>
        private const int SafeTime = 120;

        /// <summary>
        /// How near somebody else's fight has to be, in pixels, for going away to matter to it.
        /// </summary>
        private const float FightReach = 4000f;

        /// <summary>
        /// The first row in which the Wall of Flesh can catch someone.
        /// </summary>
        private static int WallDepth
        {
            get { return Main.maxTilesY - 250; }
        }

        /// <summary>
        /// Why going anywhere now would kill the player, or null when it would not.
        /// </summary>
        public static string Danger(Player player)
        {
            if (player.dead || player.ghost) return "Espere voltar à vida.";

            // It kills whoever it has caught and gets away from it. On a server somebody else can be facing it, and it
            // only reaches whoever is in the Underworld.
            return WallOfFlesh.HasSeen(player) ||
                   Main.wofNPCIndex >= 0 && (Main.netMode == 0 || player.position.Y > WallDepth * 16)
                ? "Você não pode se afastar da Parede de Carne."
                : null;
        }

        /// <summary>
        /// Why nobody should go to somewhere in this row now, or null when they can.
        /// </summary>
        public static string DangerAt(int row)
        {
            return Main.wofNPCIndex >= 0 && row > WallDepth ? "A Parede de Carne está no Submundo." : null;
        }

        /// <summary>
        /// Whether the tongue of the Wall of Flesh would catch the player at a place, given as their top left corner.
        /// The rule is kept where the light version, which has none of this folder, can use it too.
        /// </summary>
        public static bool IsCaughtAt(Player player, Vector2 position)
        {
            return WallOfFlesh.IsCaughtAt(player, position);
        }

        /// <summary>
        /// Why this is no time to go and find a boss, or null when it is. Many bosses leave for good when the player
        /// goes away. Invasions and the like go on by themselves.
        /// </summary>
        public static string WhyNot(Player player)
        {
            var danger = Danger(player);

            if (danger != null) return danger;
            if (player.hostile) return "Desligue o PvP primeiro.";
            if (player.CCed) return "Espere o efeito que está prendendo você acabar.";
            if (DD2Event.Ongoing) return "Termine o Exército do Ancião primeiro.";
            if (Terraria.NPC.MoonLordCountdown > 0) return "O Senhor da Lua já está vindo.";

            for (var i = 0; i < Main.maxNPCs; i++)
            {
                var npc = Main.npc[i];
                if (!npc.active || !npc.boss && npc.type != NPCID.EaterofWorldsHead) continue;

                // A server sends bosses to everyone, however far they are. Somebody else's fight on the other side of
                // the world goes on without the player.
                if (Main.netMode == 0 || npc.target == player.whoAmI || npc.Distance(player.Center) < FightReach)
                    return "Termine a luta atual primeiro.";
            }

            return null;
        }

        /// <summary>
        /// Goes to a place, after checking it once more, since the world or the size of the player may have changed
        /// since it was found. Does nothing, and returns false, if the player would not fit there.
        /// </summary>
        public static bool Go(Player player, Point place, bool inTemple)
        {
            // Minecarts are no use off their tracks, and a mount may be too big.
            if (player.mount.Active && (player.mount.Cart ||
                !Footing.CanStand(place.X, place.Y, player.width, player.height, inTemple)))
                player.mount.Dismount(player);

            if (!Footing.CanStand(place.X, place.Y, player.width, player.height, inTemple)) return false;

            return Arrive(player, new Vector2(place.X * 16 + 8 - player.width / 2, place.Y * 16 - player.height));
        }

        /// <summary>
        /// Puts the player's top left corner somewhere safe, with nothing left over from where they were. Returns false
        /// if the game did not move them, or if the Wall of Flesh would pull them back.
        /// </summary>
        public static bool Arrive(Player player, Vector2 position)
        {
            if (IsCaughtAt(player, position)) return false;

            // What Player.Teleport leaves as it was. Reversed gravity would have the player fall up. Conversations and
            // chests are closed by the game itself, which has more to clear than who the player is talking to.
            player.gravDir = 1f;
            player.pulley = false;
            player.jump = 0;

            player.Teleport(position, TeleportationStyleID.RodOfDiscord, 0);
            if (player.position != position) return false; // It hides its own errors.

            player.velocity = Vector2.Zero;
            player.ResetFallDamage();
            player.TouchedTiles.Clear(); // Otherwise spikes touched at the old place hurt once more.

            // Teleport only does this when the new place is far enough to be off screen.
            Main.UpdateSceneMetrics();
            player.UpdateBiomes();

            if (player.immuneTime < SafeTime) player.SetImmuneTimeForAllTypes(SafeTime);
            player.immuneNoBlink = true;

            Main.mapFullscreen = false;

            // The server moves its copy of the player, tells everyone else and sends what it has not sent of the
            // world around the new place in its next update.
            if (Main.netMode == 1)
            {
                NetMessage.SendData(MessageID.TeleportEntity, -1, -1, null, 0, player.whoAmI, position.X, position.Y,
                    TeleportationStyleID.RodOfDiscord);
            }

            return true;
        }
    }
}
