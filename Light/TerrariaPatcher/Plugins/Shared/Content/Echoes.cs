using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace TranscendPlugins.Shared.Content
{
    /// <summary>
    /// Online, what a player's relics do is shown to the others who have the mod. The game's server carries no new
    /// messages, so each use rides on one of the game's own harmless projectiles (the confetti gun's, which lives two
    /// updates and draws nothing at first): its spot is where the use starts, its speed points at where it aims, and its
    /// first number says which relic or effect it was. Each game that sees one draws the same, only as pictures; any
    /// damage is done by the game of the player who used it, through the game's own messages.
    /// </summary>
    public static class Echoes
    {
        private const int Carrier = ProjectileID.ConfettiGun;
        private const float Mark = 7100f;

        // Effects of worn relics, after the relics' own numbers.
        public const int Flash = 102, Dodge = 105, Thunder = 109, Spores = 114, Cocoon = 119, Heartbeat = 120, Embers = 126;

        /// <summary>
        /// True while another player's use is being drawn: every shot made then is only a picture.
        /// </summary>
        public static bool Replaying;
        public static int ReplayOwner;
        public static float ReplayVariant;

        /// <summary>
        /// A number a relic's use picked (the grimoire's rune), sent along so the others draw the same.
        /// </summary>
        public static float LastVariant;

        private static readonly Dictionary<int, int> cocoons = new Dictionary<int, int>();

        /// <summary>
        /// Tells the others, online only, what the local player just did.
        /// </summary>
        public static void Send(int code, Vector2 from, Vector2 aim, float variant = 0f)
        {
            if (Main.netMode != 1 || Replaying) return;

            var player = Main.LocalPlayer;
            var index = Projectile.NewProjectile(player.GetProjectileSource_Misc(0), from, aim - from, Carrier, 0, 0f, Main.myPlayer,
                Mark + code, variant, 0f, null);

            // The game has already sent it; here it is not needed.
            if (index >= 0 && index < Main.maxProjectiles) Main.projectile[index].active = false;
        }

        /// <summary>
        /// Looks for the others' messages, as soon as they arrive and before the game moves them.
        /// </summary>
        public static void Receive()
        {
            if (Main.netMode != 1) return;

            for (var i = 0; i < Main.maxProjectiles; i++)
            {
                var p = Main.projectile[i];
                if (!p.active || p.type != Carrier || p.ai[0] < Mark || p.ai[0] > Mark + 500f) continue;

                p.active = false;
                if (p.owner == Main.myPlayer || p.owner < 0 || p.owner >= Main.maxPlayers) continue;

                var who = Main.player[p.owner];
                if (who == null || !who.active) continue;

                Relics.Replay(who, (int) (p.ai[0] - Mark + 0.5f), p.Center, p.Center + p.velocity, p.ai[1]);
            }
        }

        public static void StartCocoon(int player)
        {
            cocoons[player] = (int) Main.GameUpdateCount + 180;
        }

        public static bool InCocoon(int player)
        {
            int until;
            return cocoons.TryGetValue(player, out until) && Main.GameUpdateCount < until;
        }
    }
}
