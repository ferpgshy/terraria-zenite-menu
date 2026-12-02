using System.Collections.Generic;
using PluginLoader;
using Terraria;
using Terraria.ID;

namespace TranscendPlugins
{
    [PluginDescription("Your bombs, dynamite, rockets, grenades and mines no longer break blocks or walls. They hurt " +
                       "enemies as much as before. Bombs and hand grenades can still break the cracked bricks of the " +
                       "Dungeon. While you have PvP on, Scarab Bombs and the Snowman Cannon's Mini Nuke II still " +
                       "break blocks, since what they are swapped for has a bigger blast. Other players' explosives " +
                       "are not changed. Works on a server, since the game of whoever made an explosion is the one " +
                       "that breaks the blocks.")]
    public class SafeExplosions : PluginBase, IPluginProjectileSetDefaults, IPluginPlayerPreUpdate, IPluginPlayerUpdate
    {
        /// <summary>
        /// Every rocket, grenade, mine and fragment that breaks blocks, with the one that is the same in everything
        /// else.
        /// </summary>
        private static readonly Dictionary<int, int> Twins = new Dictionary<int, int>
        {
            { ProjectileID.GrenadeII, ProjectileID.GrenadeI },
            { ProjectileID.RocketII, ProjectileID.RocketI },
            { ProjectileID.ProximityMineII, ProjectileID.ProximityMineI },
            { ProjectileID.GrenadeIV, ProjectileID.GrenadeIII },
            { ProjectileID.RocketIV, ProjectileID.RocketIII },
            { ProjectileID.ProximityMineIV, ProjectileID.ProximityMineIII },
            { ProjectileID.RocketSnowmanII, ProjectileID.RocketSnowmanI },
            { ProjectileID.RocketSnowmanIV, ProjectileID.RocketSnowmanIII },
            { ProjectileID.ClusterRocketII, ProjectileID.ClusterRocketI },
            { ProjectileID.ClusterGrenadeII, ProjectileID.ClusterGrenadeI },
            { ProjectileID.ClusterMineII, ProjectileID.ClusterMineI },
            { ProjectileID.ClusterFragmentsII, ProjectileID.ClusterFragmentsI },
            { ProjectileID.ClusterSnowmanRocketII, ProjectileID.ClusterSnowmanRocketI },
            { ProjectileID.ClusterSnowmanFragmentsII, ProjectileID.ClusterSnowmanFragmentsI },
            { ProjectileID.MiniNukeRocketII, ProjectileID.MiniNukeRocketI },
            { ProjectileID.MiniNukeGrenadeII, ProjectileID.MiniNukeGrenadeI },
            { ProjectileID.MiniNukeMineII, ProjectileID.MiniNukeMineI },
            { ProjectileID.MiniNukeSnowmanRocketII, ProjectileID.MiniNukeSnowmanRocketI },
            { ProjectileID.Celeb2RocketExplosive, ProjectileID.Celeb2Rocket },
            { ProjectileID.Celeb2RocketExplosiveLarge, ProjectileID.Celeb2RocketLarge }
        };

        /// <summary>
        /// What a bomb explodes as, since bombs have no twin.
        /// </summary>
        private struct Blast
        {
            public readonly int Type;
            public readonly int Damage;

            public Blast(int type, int damage)
            {
                Type = type;
                Damage = damage;
            }
        }

        private static readonly Blast Small = new Blast(ProjectileID.Grenade, 100);
        private static readonly Blast Large = new Blast(ProjectileID.MiniNukeRocketI, 250);
        private static readonly Blast Super = new Blast(ProjectileID.MiniNukeRocketI, 200);

        private static readonly Dictionary<int, Blast> Bombs = new Dictionary<int, Blast>
        {
            { ProjectileID.Bomb, Small },
            { ProjectileID.StickyBomb, Small },
            { ProjectileID.BouncyBomb, Small },
            { ProjectileID.BombFish, Small },
            { ProjectileID.ScarabBomb, Small },
            { ProjectileID.Dynamite, Large },
            { ProjectileID.StickyDynamite, Large },
            { ProjectileID.BouncyDynamite, Large },
            { ProjectileID.SuperBomb, Super },
            { ProjectileID.SuperStickyBomb, Super }
        };

        /// <summary>
        /// What these are swapped for has a bigger blast than they do, so they are left alone while PvP is on.
        /// </summary>
        private static readonly HashSet<int> Weaker = new HashSet<int>
        {
            ProjectileID.ScarabBomb, ProjectileID.MiniNukeSnowmanRocketII
        };

        private const int BombStyle = 16;

        /// <summary>
        /// How little time a bomb has left when the game sets it off.
        /// </summary>
        private const int TimeToExplode = 3;

        /// <summary>
        /// The most time a bomb can have left for bouncing on Shimmer to set it off. The bounce takes 60 away, and the
        /// update it happens in takes one more, or two in some special worlds.
        /// </summary>
        private const int TimeToBounce = 62;

        /// <summary>
        /// What the game adds to a bomb's falling speed in an update, before it looks for Shimmer.
        /// </summary>
        private const float Gravity = 0.2f;

        public SafeExplosions() : base(enabledByDefault: false)
        { }

        /// <summary>
        /// Done before the game does anything else with the projectile, so that a rocket that hits something right
        /// away is changed too, and everybody is told of the twin.
        /// </summary>
        public void OnProjectileSetDefaults(Projectile projectile)
        {
            int twin;
            if (Main.gameMenu || !Twins.TryGetValue(projectile.type, out twin)) return;

            if (IsMine(projectile) && CanSwap(projectile)) projectile.type = twin;
        }

        /// <summary>
        /// Swaps the bombs that are about to explode. This hook comes before projectiles are updated, and even while
        /// the player is dead.
        /// </summary>
        public void OnPlayerPreUpdate(Player player)
        {
            SwapBombs(player);
        }

        /// <summary>
        /// For a bomb thrown from under Shimmer, which would be gone before the next <see cref="OnPlayerPreUpdate"/>.
        /// </summary>
        public void OnPlayerUpdate(Player player)
        {
            SwapBombs(player);
        }

        private static void SwapBombs(Player player)
        {
            if (player.whoAmI != Main.myPlayer) return;

            for (var i = 0; i < Main.maxProjectiles; i++)
            {
                var projectile = Main.projectile[i];
                if (!projectile.active || !IsMyBomb(projectile)) continue;

                Blast blast;
                if (!Bombs.TryGetValue(projectile.type, out blast) || !CanSwap(projectile)) continue;
                if (projectile.timeLeft > TimeToExplode && !WillShimmerSetOff(projectile)) continue;

                // A bomb only gets its damage when it explodes, and what it explodes as would leave it with none.
                projectile.type = blast.Type;
                projectile.damage = blast.Damage;
                if (projectile.timeLeft > TimeToExplode) projectile.timeLeft = TimeToExplode;
            }
        }

        /// <summary>
        /// Whether a bomb is about to be set off by Shimmer, which takes a second off the time of one that falls on it
        /// and destroys one that is under it. Both come after the game has looked at how much time it has left.
        /// </summary>
        private static bool WillShimmerSetOff(Projectile projectile)
        {
            if (!Collision.WetCollision(projectile.position, projectile.width, projectile.height) ||
                !Collision.shimmer && !projectile.shimmerWet) return false;

            if (projectile.timeLeft <= TimeToBounce && projectile.velocity.Y > -Gravity) return true;

            var x = (int) (projectile.Center.X / 16);
            var y = (int) (projectile.position.Y / 16);

            return HasShimmer(x, y, 255) && HasShimmer(x, y - 1, 1);
        }

        private static bool HasShimmer(int x, int y, int amount)
        {
            if (!WorldGen.InWorld(x, y)) return false;

            var tile = Main.tile[x, y];
            return tile != null && tile.liquid >= amount && tile.shimmer();
        }

        private static bool CanSwap(Projectile projectile)
        {
            return !Main.LocalPlayer.hostile || !Weaker.Contains(projectile.type);
        }

        private static bool IsMyBomb(Projectile projectile)
        {
            return projectile.aiStyle == BombStyle && projectile.owner == Main.myPlayer && projectile.friendly &&
                   !projectile.hostile && !projectile.npcProj && !projectile.trap;
        }

        /// <summary>
        /// Whether a projectile is in the world, rather than only there to be drawn, and was made by this game rather
        /// than sent by somebody else's.
        /// </summary>
        private static bool IsMine(Projectile projectile)
        {
            var index = projectile.whoAmI;

            return index >= 0 && index < Main.maxProjectiles && ReferenceEquals(Main.projectile[index], projectile) &&
                   projectile.key.Spawner == Main.myPlayer;
        }
    }
}
