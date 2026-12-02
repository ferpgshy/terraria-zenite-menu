using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using PluginLoader;
using Terraria;
using Terraria.ID;

namespace TranscendPlugins
{
    [PluginDescription("Changes what your weapons shoot: more of it at once, faster, through enemies or through " +
                       "blocks. It works for every weapon whose shots just fly away. Whatever is held, swung, tied " +
                       "to you, guided, summoned, placed or comes back to your hand is left alone, and nothing is " +
                       "changed while you have PvP on. Works on a server, but one started with secure=1 boots a " +
                       "client that keeps making more than 24 projectiles a second, which ExtraShots can do.")]
    public class Shots : PluginBase, IPluginPlayerPreUpdate, IPluginPlayerUpdateArmorSets, IPluginPlayerUpdate,
                         IPluginProjectileSetDefaults, IPluginProjectileAI
    {
        [SettingDescription("Whether every shot becomes several, side by side.")]
        private static readonly Setting<bool> ExtraShots = false;

        [SettingRange(FewestShots, MostShots)]
        [SettingDescription("How many each shot becomes.")]
        private static readonly Setting<int> ShotCount = 3;

        [SettingDescription("Whether shots fly faster. They still follow the same path.")]
        private static readonly Setting<bool> FasterShots = false;

        [SettingRange(LowestSpeed, HighestSpeed)]
        [SettingDescription("How many times faster they fly.")]
        private static readonly Setting<int> ShotSpeed = 2;

        [SettingDescription("Whether shots go on through the enemies they hit.")]
        private static readonly Setting<bool> ThroughEnemies = false;

        [SettingDescription("Whether shots go through blocks.")]
        private static readonly Setting<bool> ThroughBlocks = false;

        private const int FewestShots = 2;
        private const int MostShots = 10;
        private const int LowestSpeed = 2;
        private const int HighestSpeed = 5;

        /// <summary>
        /// The angle between one copy and the next, in radians.
        /// </summary>
        private const float Spread = 0.05f;

        /// <summary>
        /// How many of the game's thousand projectiles can be in use before copies stop being made. With no place
        /// left, the game takes away another one to make room, which could be anybody's.
        /// </summary>
        private const int Crowded = 800;

        /// <summary>
        /// How many times all of them together can be moved in a frame before copies stop being made, so that a lot
        /// of fast shots cannot slow the game down.
        /// </summary>
        private const int Busy = 3000;

        /// <summary>
        /// How many moves each move of the dusty shots counts as.
        /// </summary>
        private const int DustyMove = 5;

        /// <summary>
        /// Shots that make ten dusts every time they move, which takes the game much longer than the move itself.
        /// </summary>
        private static readonly HashSet<int> DustyShots = new HashSet<int>
        {
            ProjectileID.ChlorophyteBullet, ProjectileID.PulseBolt
        };

        /// <summary>
        /// What stays around for longer than this, in frames, is not copied, since it would only pile up.
        /// </summary>
        private const int LongLife = 3600;

        /// <summary>
        /// How many copies can be made on a server each frame on average, and how many can be saved up for later.
        /// Every one of them is announced to everybody.
        /// </summary>
        private const int CopiesPerFrame = 4;
        private const int SavedCopies = 60;

        /// <summary>
        /// The most times a shot made faster is moved in a frame. The game checks for hits after every one.
        /// </summary>
        private const int MostUpdates = 16;

        /// <summary>
        /// More hits than a shot can ever make. It is not -1, which is what the game uses for no limit, because some
        /// shots also lose one when they bounce and are only gone when there is none left.
        /// </summary>
        private const int NoLimit = 999;

        /// <summary>
        /// How long a shot goes on after the hit that would have been its last, in moves. One that follows enemies
        /// would otherwise circle the same one until its time ran out.
        /// </summary>
        private const int TimeAfterLastHit = 60;

        /// <summary>
        /// How far from the player a shot that goes through blocks can get, in pixels. That is well off the screen,
        /// and nothing else would stop it. On a server it would also freeze, and keep its place, in a part of the
        /// world that has not been sent yet.
        /// </summary>
        private const float Farthest = 2000;

        private const int BombStyle = 16;

        /// <summary>
        /// How the shots that just fly away move, by aiStyle: arrows, bullets and most others, thrown weapons, falling
        /// stars, bouncing balls, streams, boulders, rockets and grenades, scythes, notes, crystals, sword beams, ice
        /// bolts, gem bolts, ornaments, fireworks, bees, leaves, rays, fire bolts, souls, flasks, typhoons, bubbles,
        /// nails, javelins, petals, flames and so on. A style that is not here is never touched.
        /// </summary>
        private static readonly HashSet<int> ShotStyles = new HashSet<int>
        {
            1, 2, 5, 8, 12, 14, BombStyle, 18, 21, 24, 27, 28, 29, 30, 34, 36, 40, 48, 50, 51, 68, 71, 72, 78, 81, 91,
            93, 95, 113, 118, 147, 151, 157, 167, 171, 181, 182, 191, 193, 196
        };

        /// <summary>
        /// Never touched: what changes the land or plants trees, what hurts town residents, what is made already stuck
        /// to an enemy, and what Stardust Cells shoot when the player hits something.
        /// </summary>
        private static readonly HashSet<int> LeftAlone = new HashSet<int>
        {
            ProjectileID.HolyWater, ProjectileID.UnholyWater, ProjectileID.BloodWater,
            ProjectileID.AcornSlingshotAcorn, ProjectileID.RottenEgg,
            ProjectileID.TentacleSpike, ProjectileID.BloodButcherer, ProjectileID.StardustCellMinionShot
        };

        /// <summary>
        /// The only rockets and grenades that are copied. The rest break blocks, change liquids or are mines.
        /// </summary>
        private static readonly HashSet<int> CopiedBombs = new HashSet<int>
        {
            ProjectileID.Grenade, ProjectileID.StickyGrenade, ProjectileID.BouncyGrenade, ProjectileID.PartyGirlGrenade,
            ProjectileID.GrenadeI, ProjectileID.GrenadeIII, ProjectileID.ClusterGrenadeI,
            ProjectileID.MiniNukeGrenadeI, ProjectileID.RocketI, ProjectileID.RocketIII, ProjectileID.ClusterRocketI,
            ProjectileID.MiniNukeRocketI, ProjectileID.RocketSnowmanI, ProjectileID.RocketSnowmanIII,
            ProjectileID.ClusterSnowmanRocketI, ProjectileID.MiniNukeSnowmanRocketI
        };

        /// <summary>
        /// The other rockets that break blocks, which move in a way of their own.
        /// </summary>
        private static readonly HashSet<int> NeverCopied = new HashSet<int>
        {
            ProjectileID.Celeb2RocketExplosive, ProjectileID.Celeb2RocketExplosiveLarge
        };

        /// <summary>
        /// Styles and shots that a higher speed would hurt, since they slow down and stay in place, do something
        /// every so often, set their own speed, or pass on the time they had left.
        /// </summary>
        private static readonly HashSet<int> SteadyStyles = new HashSet<int>
        {
            24, 30, 36, 48, 72, 78, 95, 118, 157, 171, 182, 191, 196
        };

        private static readonly HashSet<int> SteadyShots = new HashSet<int>
        {
            ProjectileID.PurpleLaser, ProjectileID.UnholyTridentFriendly, ProjectileID.BoneJavelin,
            ProjectileID.MoonlordArrow
        };

        /// <summary>
        /// Styles and shots that have to stop at enemies, since they explode, split, stick or bounce there, use the
        /// number of enemies left for something else, or follow an enemy for as long as they last.
        /// </summary>
        private static readonly HashSet<int> StoppingStyles = new HashSet<int>
        {
            34, 36, 50, 51, 68, 78, 118, 147, 157, 167, 171, 196
        };

        private static readonly HashSet<int> StoppingShots = new HashSet<int>
        {
            ProjectileID.MeteorShot, ProjectileID.CrystalBullet, ProjectileID.HolyArrow, ProjectileID.BoneArrow,
            ProjectileID.AmethystBolt, ProjectileID.TopazBolt, ProjectileID.SapphireBolt, ProjectileID.EmeraldBolt,
            ProjectileID.RubyBolt, ProjectileID.DiamondBolt, ProjectileID.AmberBolt, ProjectileID.CannonballFriendly,
            ProjectileID.Beenade, ProjectileID.Stynger, ProjectileID.VenomBullet, ProjectileID.ExplosiveBullet,
            ProjectileID.EatersBite, ProjectileID.JackOLantern, ProjectileID.PulseBolt, ProjectileID.Meteor1,
            ProjectileID.Meteor2, ProjectileID.Meteor3, ProjectileID.ElectrosphereMissile, ProjectileID.InfluxWaver,
            ProjectileID.ChargedBlasterOrb, ProjectileID.BeeArrow, ProjectileID.CrystalDart, ProjectileID.CursedDart,
            ProjectileID.IchorDart, ProjectileID.SeedlerNut, ProjectileID.ShadowFlameKnife, ProjectileID.ToxicFlask,
            ProjectileID.NailFriendly, ProjectileID.CrystalPulse, ProjectileID.VortexBeaterRocket,
            ProjectileID.NebulaBlaze1, ProjectileID.NebulaBlaze2, ProjectileID.MoonlordArrow, ProjectileID.BlackBolt,
            ProjectileID.DD2BetsyArrow, ProjectileID.ApprenticeStaffT3Shot, ProjectileID.ZapinatorLaser,
            ProjectileID.DeadCellsBarrel, ProjectileID.ChlorophyteBullet, ProjectileID.BoneGloveProj
        };

        /// <summary>
        /// Styles and shots that would fall through the ground they are meant to roll on or break against.
        /// </summary>
        private static readonly HashSet<int> GroundStyles = new HashSet<int> { 14, 68 };

        private static readonly HashSet<int> GroundShots = new HashSet<int>
        {
            ProjectileID.JackOLantern, ProjectileID.ToxicFlask, ProjectileID.DeadCellsBarrel
        };

        /// <summary>
        /// Guns that are projectiles themselves, and so make their shots when projectiles are updated.
        /// </summary>
        private static readonly HashSet<int> HeldGuns = new HashSet<int>
        {
            ProjectileID.LaserMachinegun, ProjectileID.ChargedBlasterCannon, ProjectileID.VortexBeater,
            ProjectileID.Phantasm, ProjectileID.DD2PhoenixBow, ProjectileID.Celeb2Weapon
        };

        /// <summary>
        /// A projectile of the player's. The game uses the same objects again and again, but every new projectile
        /// gets a key that the last one in its place did not have.
        /// </summary>
        private sealed class Shot
        {
            public readonly Projectile Projectile;

            /// <summary>
            /// Whether ExtraShots applies to it.
            /// </summary>
            public readonly bool MakesCopies;

            /// <summary>
            /// What the shot had before it was made faster.
            /// </summary>
            public readonly int ExtraUpdates;

            /// <summary>
            /// How many hits it could make before it was made to go through enemies. Zero if that has not changed.
            /// </summary>
            public int Hits;

            public bool PassesBlocks;

            private readonly uint key;

            public Shot(Projectile projectile, bool makesCopies)
            {
                Projectile = projectile;
                MakesCopies = makesCopies;
                ExtraUpdates = projectile.extraUpdates;
                key = (uint) projectile.key;
            }

            /// <summary>
            /// Whether this is still the same shot and still in the world. Leaving a world replaces every object, so
            /// the key alone would not do.
            /// </summary>
            public bool Exists
            {
                get
                {
                    return Projectile.active && (uint) Projectile.key == key &&
                           ReferenceEquals(Main.projectile[Projectile.whoAmI], Projectile);
                }
            }
        }

        /// <summary>
        /// Shots that have just been made. Their speed and damage are only filled in after the game says so.
        /// </summary>
        private readonly List<Shot> fresh = new List<Shot>();

        /// <summary>
        /// Copies, and whatever else has been changed.
        /// </summary>
        private readonly List<Shot> flying = new List<Shot>();

        private bool usingItem;
        private bool copying;
        private int copiesAllowed;

        public Shots() : base(enabledByDefault: false)
        {
            EnabledChanged += OnEnabledChanged;
        }

        private void OnEnabledChanged()
        {
            usingItem = false;
            fresh.Clear();

            foreach (var shot in flying)
                if (shot.PassesBlocks && shot.Exists) shot.Projectile.tileCollide = true;

            flying.Clear();
        }

        public void OnPlayerPreUpdate(Player player)
        {
            if (player.whoAmI != Main.myPlayer) return;

            usingItem = false;
            copiesAllowed = Math.Min(copiesAllowed + CopiesPerFrame, SavedCopies);

            // What a held gun made last frame and OnProjectileAI001 has not been given.
            if (!player.hostile) LaunchFresh();

            fresh.Clear();
            flying.RemoveAll(shot => !KeepWatching(shot, player));
        }

        /// <summary>
        /// The last hook before the player uses what they are holding.
        /// </summary>
        public void OnPlayerUpdateArmorSets(Player player)
        {
            if (player.whoAmI == Main.myPlayer) usingItem = !player.hostile;
        }

        public void OnPlayerUpdate(Player player)
        {
            if (player.whoAmI != Main.myPlayer) return;

            usingItem = false;

            // Only on the frame an item is used is all of the wait still ahead. Anything made on another one comes
            // from a hit or an accessory.
            if (player.itemTimeMax > 0 && player.itemTime == player.itemTimeMax) LaunchFresh();

            fresh.Clear();
        }

        public void OnProjectileSetDefaults(Projectile projectile)
        {
            if (copying || Main.gameMenu) return;

            bool makesCopies;
            if (!IsFromWeapon(out makesCopies) || !IsMine(projectile)) return;

            fresh.Add(new Shot(projectile, makesCopies));
        }

        /// <summary>
        /// Most of what a held gun shoots gets here before it has moved. Waiting for the player's next update would be
        /// too late for a shot that hits something right away.
        /// </summary>
        public void OnProjectileAI001(Projectile projectile)
        {
            for (var i = 0; i < fresh.Count; i++)
            {
                var shot = fresh[i];
                if (!ReferenceEquals(shot.Projectile, projectile)) continue;

                fresh.RemoveAt(i);
                Launch(shot);
                return;
            }
        }

        /// <summary>
        /// Whether whatever is being made right now comes from the player's weapon.
        /// </summary>
        private bool IsFromWeapon(out bool makesCopies)
        {
            makesCopies = usingItem;
            if (usingItem) return true;

            var index = Main.ProjectileUpdateLoopIndex;
            if (index < 0 || index >= Main.maxProjectiles || Main.LocalPlayer.hostile) return false;

            var source = Main.projectile[index];
            if (source.owner != Main.myPlayer) return false;

            makesCopies = HeldGuns.Contains(source.type);

            // The Xenopopper shoots bubbles, and they shoot the bullets. Copying the bubbles is enough.
            return makesCopies || source.type == ProjectileID.Xenopopper;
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

        private static bool IsShot(Projectile projectile)
        {
            return projectile.friendly && !projectile.hostile && projectile.damage > 0 && !projectile.npcProj &&
                   !projectile.trap && !projectile.netImportant && ShotStyles.Contains(projectile.aiStyle) &&
                   !LeftAlone.Contains(projectile.type);
        }

        private void LaunchFresh()
        {
            for (var i = 0; i < fresh.Count; i++) Launch(fresh[i]);

            fresh.Clear();
        }

        private void Launch(Shot shot)
        {
            if (!shot.Exists || !IsShot(shot.Projectile)) return;

            if (ExtraShots && shot.MakesCopies) MakeCopies(shot.Projectile);
            Change(shot, false);
        }

        #region Extra shots

        private void MakeCopies(Projectile original)
        {
            if (!CanBeCopied(original)) return;

            var count = Math.Min(Clamp(ShotCount, FewestShots, MostShots) - 1, CountRoom());

            if (Main.netMode != 0)
            {
                count = Math.Min(count, copiesAllowed);
                copiesAllowed -= Math.Max(count, 0);
            }

            // Swapped every frame, so that an odd one out is not always on the same side.
            var side = Main.GameUpdateCount % 2 == 0 ? Spread : -Spread;

            for (var i = 0; i < count; i++)
            {
                var copy = MakeCopy(original, original.velocity.RotatedBy((i / 2 + 1) * (i % 2 == 0 ? side : -side)));
                if (copy == null) return;

                Change(new Shot(copy, false), true);
            }
        }

        private static bool CanBeCopied(Projectile original)
        {
            if (original.timeLeft > LongLife || NeverCopied.Contains(original.type)) return false;
            if (original.aiStyle == BombStyle && !CopiedBombs.Contains(original.type)) return false;

            // Without a direction to spread out from, the copies would all be in the same place.
            return original.velocity.LengthSquared() >= 1;
        }

        private Projectile MakeCopy(Projectile original, Vector2 velocity)
        {
            int index;

            copying = true;

            try
            {
                index = Projectile.NewProjectile(original.GetProjectileSource_FromThis(), original.Center, velocity,
                    original.type, original.damage, original.knockBack, original.owner, original.ai[0], original.ai[1],
                    original.ai[2]);
            }
            finally
            {
                copying = false;
            }

            if (index < 0 || index >= Main.maxProjectiles) return null;

            var copy = Main.projectile[index];

            // What a weapon gives its shots after making them.
            copy.melee = original.melee;
            copy.ranged = original.ranged;
            copy.magic = original.magic;
            copy.originalDamage = original.originalDamage;
            copy.tagEffectType = original.tagEffectType;
            copy.bonusTagDamage = original.bonusTagDamage;
            copy.bonusCritChance = original.bonusCritChance;
            copy.armorPenetration = original.armorPenetration;
            Array.Copy(original.localAI, copy.localAI, Math.Min(original.localAI.Length, copy.localAI.Length));

            // Nothing was spent to make it, so there is nothing to pick up again.
            copy.noDropItem = true;

            return copy;
        }

        /// <summary>
        /// How many more copies there can be right now.
        /// </summary>
        private static int CountRoom()
        {
            var room = Crowded;
            var updates = 0;

            for (var i = 0; i < Main.maxProjectiles; i++)
            {
                var projectile = Main.projectile[i];
                if (!projectile.active) continue;

                room--;
                updates += (projectile.extraUpdates + 1) * (DustyShots.Contains(projectile.type) ? DustyMove : 1);
            }

            return updates < Busy ? room : 0;
        }

        #endregion

        #region Changes

        /// <summary>
        /// Gives a shot whatever is switched on. None of it is sent to a server, where everybody else sees the shot
        /// as it would have been, but only its owner's game decides what it hits.
        /// </summary>
        private void Change(Shot shot, bool isCopy)
        {
            var isChanged = isCopy;

            if (FasterShots && SpeedUp(shot.Projectile)) isChanged = true;
            if (ThroughEnemies && PassEnemies(shot)) isChanged = true;
            if (ThroughBlocks && PassBlocks(shot)) isChanged = true;

            if (isChanged) flying.Add(shot);
        }

        /// <summary>
        /// Moves a shot more times a frame instead of further each time, which would change its path, let it jump over
        /// enemies, and be undone by the top speed most shots have.
        /// </summary>
        private static bool SpeedUp(Projectile projectile)
        {
            // The game makes room for a new mine by setting off the one with the least time left, which would be the
            // new one itself if the others had been given more.
            if (SteadyStyles.Contains(projectile.aiStyle) || SteadyShots.Contains(projectile.type) ||
                ProjectileID.Sets.IsAMineThatDealsTripleDamageWhenStationary[projectile.type]) return false;

            var updates = projectile.extraUpdates + 1;

            // The Magic Quiver only does this to arrows that have no extra updates yet, so it has to come first.
            if (projectile.arrow && Main.LocalPlayer.magicQuiver) updates = Math.Max(updates, 2);

            var faster = Math.Min(updates * Clamp(ShotSpeed, LowestSpeed, HighestSpeed), MostUpdates);
            if (faster <= updates) return false;

            // Time runs out with every update, and some shots compare the two.
            projectile.timeLeft = projectile.timeLeft * faster / updates;
            projectile.extraUpdates = faster - 1;

            return true;
        }

        private static bool PassEnemies(Shot shot)
        {
            var projectile = shot.Projectile;

            if (projectile.penetrate <= 0 || StoppingStyles.Contains(projectile.aiStyle) ||
                StoppingShots.Contains(projectile.type)) return false;

            // Nothing keeps a shot that is gone after one hit from hitting the same enemy again on its next update,
            // because it was never meant to have one. This way it hits each enemy once.
            if (projectile.penetrate == 1 && !projectile.usesLocalNPCImmunity)
            {
                projectile.usesLocalNPCImmunity = true;
                projectile.usesIDStaticNPCImmunity = false;
                projectile.localNPCHitCooldown = -1;
            }

            shot.Hits = projectile.penetrate;
            projectile.penetrate = NoLimit;
            projectile.maxPenetrate = NoLimit;

            return true;
        }

        private static bool PassBlocks(Shot shot)
        {
            var projectile = shot.Projectile;

            if (!projectile.tileCollide || GroundStyles.Contains(projectile.aiStyle) ||
                GroundShots.Contains(projectile.type)) return false;

            // Grenades and mines fall, so only rockets can.
            if (projectile.aiStyle == BombStyle &&
                !ProjectileID.Sets.IsARocketThatDealsDoubleDamageToPrimaryEnemy[projectile.type] &&
                !ProjectileID.Sets.RocketsSkipDamageForPlayers[projectile.type]) return false;

            projectile.tileCollide = false;
            shot.PassesBlocks = true;

            return true;
        }

        /// <summary>
        /// Looks after a shot that has been launched, until there is nothing left to do for it.
        /// </summary>
        private static bool KeepWatching(Shot shot, Player player)
        {
            if (!shot.Exists) return false;

            var projectile = shot.Projectile;

            // Nothing launched before PvP was switched on can be left to hit another player.
            if (player.hostile)
            {
                projectile.Despawn();
                return false;
            }

            // Some enemies send shots back. From the next frame on, those are as fast as usual and stop at blocks.
            if (projectile.hostile)
            {
                projectile.extraUpdates = Math.Min(projectile.extraUpdates, shot.ExtraUpdates);
                if (shot.PassesBlocks) projectile.tileCollide = true;
                return false;
            }

            if (shot.PassesBlocks && Vector2.DistanceSquared(projectile.Center, player.Center) > Farthest * Farthest)
            {
                projectile.Despawn();
                return false;
            }

            if (shot.Hits > 0 && projectile.numHits >= shot.Hits)
            {
                shot.Hits = 0;
                projectile.timeLeft = Math.Min(projectile.timeLeft, TimeAfterLastHit);
            }

            return true;
        }

        #endregion

        private static int Clamp(int value, int minimum, int maximum)
        {
            return Math.Max(minimum, Math.Min(value, maximum));
        }
    }
}
