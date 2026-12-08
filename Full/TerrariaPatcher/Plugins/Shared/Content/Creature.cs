using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;

namespace TranscendPlugins.Shared.Content
{
    using NPC = Terraria.NPC;

    /// <summary>
    /// Where a kind of creature is born.
    /// </summary>
    public enum Habitat
    {
        Ground,
        Air,
        Water,
        Lava,
        Ceiling,
        Inside
    }

    /// <summary>
    /// A kind of the Zênite's creatures: its name, where it lives, what it drops, and how one is made.
    /// </summary>
    public sealed class Kind
    {
        public string Id;
        public string Name;
        public string Where;
        public string About;
        public string Icon;
        public Habitat Habitat;
        public float Weight = 1f;
        public Func<Player, bool> Lives;
        public Func<Creature> Make;

        /// <summary>
        /// The relic it may drop, and one chance in how many.
        /// </summary>
        public int Relic;
        public int RelicChance = 10;

        /// <summary>
        /// The game's own items it may drop: type, least, most, one chance in how many.
        /// </summary>
        public int[][] Loot = new int[0][];

        /// <summary>
        /// Its worth in copper coins, before the world's progress.
        /// </summary>
        public int Coins = 100;
    }

    /// <summary>
    /// One of the Zênite's creatures. Each game has its own, born around its own player: the game's server would not
    /// take new kinds of enemy from a player, so they are made here, and what they do to the player and what they drop
    /// goes through the game's own ways.
    /// </summary>
    public abstract class Creature
    {
        public Kind Kind;
        public Vector2 Position, Velocity;
        public int Width = 24, Height = 24;
        public int Life, LifeMax = 50, Damage = 15, Defense;
        public float KnockbackTaken = 1f;
        public int Direction = 1;
        public bool Dead;
        public int Age, Timer, State;
        public readonly float[] A = new float[6];
        public bool OnGround, HitWall, Wet, InLava;
        public bool NoGravity;
        public bool TileCollide = true;
        public bool FallThrough;
        public float Gravity = 0.3f, MaxFall = 10f;
        public bool Contact = true;
        public bool CanBeHit = true;
        public float Opacity = 1f;
        public bool Glow;
        public float Rotation;
        public float DrawScale = 1f;
        public int HurtFlash;
        public int Far;

        /// <summary>
        /// Updates left without thinking, from a relic's flash or bubble.
        /// </summary>
        public int Stunned;

        /// <summary>
        /// Updates left without thinking, moving or touching: only shown.
        /// </summary>
        public int Frozen;

        /// <summary>
        /// Only an image: one hit and it is gone, with nothing left behind.
        /// </summary>
        public bool Decoy;
        public string Death = "foi derrotado por uma criatura.";

        /// <summary>
        /// Waits after a hit by each melee swing and each shot of the player.
        /// </summary>
        private int meleeWait;
        private readonly Dictionary<int, int> shotWait = new Dictionary<int, int>();

        public Vector2 Center
        {
            get { return Position + new Vector2(Width / 2f, Height / 2f); }
            set { Position = value - new Vector2(Width / 2f, Height / 2f); }
        }

        public Rectangle Hitbox
        {
            get { return new Rectangle((int) Position.X, (int) Position.Y, Width, Height); }
        }

        public Player Target
        {
            get { return Main.LocalPlayer; }
        }

        public float Distance
        {
            get { return Vector2.Distance(Center, Target.Center); }
        }

        public bool SeesTarget
        {
            get
            {
                var player = Target;
                return !player.dead && Collision.CanHitLine(Position, Width, Height, player.position, player.width, player.height);
            }
        }

        /// <summary>
        /// Sets life, damage and defence, made stronger by how far the world has gone.
        /// </summary>
        protected void Stats(int life, int damage, int defense, float knockback = 1f)
        {
            LifeMax = Math.Max(1, (int) (life * Creatures.LifePower));
            Life = LifeMax;
            Damage = (int) (damage * Creatures.DamagePower);
            Defense = defense + Creatures.DefensePower;
            KnockbackTaken = knockback;
        }

        /// <summary>
        /// What it does each update, before it moves.
        /// </summary>
        protected abstract void Think();

        /// <summary>
        /// The picture for the moment, facing right.
        /// </summary>
        protected abstract string Frame();

        /// <summary>
        /// Called when hurt, after the life is lost; and its hit can be changed before that.
        /// </summary>
        protected virtual void OnHurt(int damage, int direction)
        {
        }

        protected virtual int Shield(int damage, int direction)
        {
            return damage;
        }

        protected virtual void OnDeath()
        {
        }

        /// <summary>
        /// Draws more over or under the picture; the picture itself unless this returns false.
        /// </summary>
        protected virtual bool PaintBefore()
        {
            return true;
        }

        protected virtual void PaintAfter()
        {
        }

        protected virtual Color DeathColor
        {
            get { return new Color(200, 180, 255); }
        }

        internal void Update()
        {
            Age++;
            if (meleeWait > 0) meleeWait--;
            if (HurtFlash > 0) HurtFlash--;
            if (shotWait.Count > 0)
            {
                var keys = new List<int>(shotWait.Keys);
                foreach (var key in keys)
                    if (--shotWait[key] <= 0) shotWait.Remove(key);
            }

            // Held still on show, for the full version's showcase.
            if (Frozen > 0)
            {
                Frozen--;
                return;
            }

            if (Stunned > 0)
            {
                Stunned--;
                Velocity *= 0.9f;
                if (Age % 6 == 0) Fx.Spark(Center + new Vector2(Rand(-8f, 8f), -Height / 2f), new Vector2(0f, -0.6f), new Color(255, 240, 160), 20);
            }
            else Think();

            if (Dead) return;
            Move();
            if (Contact) Touch();
        }

        /// <summary>
        /// Moves with the game's own collision with blocks.
        /// </summary>
        protected virtual void Move()
        {
            if (!NoGravity)
            {
                Velocity.Y += Gravity;
                if (Velocity.Y > MaxFall) Velocity.Y = MaxFall;
            }

            if (TileCollide)
            {
                var before = Velocity;
                Velocity = Collision.TileCollision(Position, Velocity, Width, Height, FallThrough, FallThrough, 1, false, false, false);
                OnGround = before.Y > 0f && Math.Abs(Velocity.Y - before.Y) > 0.001f;
                HitWall = Math.Abs(Velocity.X - before.X) > 0.001f;
            }
            else
            {
                OnGround = false;
                HitWall = false;
            }

            Position += Velocity;
            Wet = Collision.WetCollision(Position, Width, Height);
            InLava = Wet && Collision.LavaCollision(Position, Width, Height);

            // Never out of the world.
            Position.X = MathHelper.Clamp(Position.X, 160f, Main.maxTilesX * 16f - 160f - Width);
            Position.Y = MathHelper.Clamp(Position.Y, 160f, Main.maxTilesY * 16f - 160f - Height);
        }

        private void Touch()
        {
            var player = Target;
            if (player.dead || !player.active || Damage <= 0 || Opacity < 0.3f) return;
            if (!Hitbox.Intersects(player.Hitbox)) return;

            if (Combat.HurtPlayer(player, Damage, player.Center.X < Center.X ? -1 : 1, Death)) OnTouch(player);
        }

        protected virtual void OnTouch(Player player)
        {
        }

        /// <summary>
        /// Takes the player's swing, if it reaches, and the player's shots and servants.
        /// </summary>
        internal void CheckPlayerHits()
        {
            if (!CanBeHit || Dead) return;

            var player = Target;
            var box = Hitbox;

            if (meleeWait <= 0 && player.itemAnimation > 0 && !player.dead)
            {
                var item = player.HeldItem;
                if (item != null && !item.IsAir && item.damage > 0 && !item.noMelee && item.useStyle != 0)
                {
                    bool skip;
                    Rectangle sword;
                    player.ItemCheck_GetMeleeHitbox(item, Item.GetDrawHitbox(item.type, player), out skip, out sword);
                    if (!skip && sword.Intersects(box))
                    {
                        var damage = player.GetWeaponDamage(item);
                        var knockback = player.GetWeaponKnockback(item, item.knockBack);
                        TakeHit(damage, knockback, player.direction, Combat.RollCrit(player, item));
                        meleeWait = Math.Max(8, player.itemAnimation + 1);
                        Relics.OnMeleeHit(player, item, Center);
                    }
                }
            }

            for (var i = 0; i < Main.maxProjectiles; i++)
            {
                var shot = Main.projectile[i];
                if (!shot.active || shot.owner != Main.myPlayer || !shot.friendly || shot.hostile || shot.damage <= 0 || shot.npcProj) continue;
                if (shotWait.ContainsKey(i) || !shot.Colliding(shot.Hitbox, box)) continue;

                var direction = shot.velocity.X == 0f ? (Center.X > player.Center.X ? 1 : -1) : Math.Sign(shot.velocity.X);
                TakeHit(shot.damage, shot.knockBack, direction, Main.rand.Next(100) < 4 + shot.bonusCritChance);
                shotWait[i] = shot.usesLocalNPCImmunity && shot.localNPCHitCooldown > 0 ? shot.localNPCHitCooldown :
                    shot.usesIDStaticNPCImmunity && shot.idStaticNPCHitCooldown > 0 ? shot.idStaticNPCHitCooldown : 10;

                if (shot.penetrate > 0 && --shot.penetrate == 0) shot.Kill();
                if (Dead) return;
            }
        }

        /// <summary>
        /// Takes a hit: half of the defence comes off, as with the game's enemies.
        /// </summary>
        public void TakeHit(int damage, float knockback, int direction, bool crit)
        {
            if (Dead || !CanBeHit) return;

            if (Decoy)
            {
                Fx.Burst(Center, DeathColor, 16, 3f, 24);
                Fx.Sound(SoundID.Item10, Center, 0.3f);
                Vanish();
                return;
            }

            damage = Shield(damage, direction);
            if (damage <= 0)
            {
                Fx.Sound(SoundID.NPCHit4, Center, 0.4f);
                CombatText.NewText(Hitbox, new Color(180, 180, 200), "bloqueado", false, true);
                return;
            }

            var dealt = Math.Max(1, damage - Defense / 2);
            if (crit) dealt *= 2;
            Life -= dealt;
            HurtFlash = 8;
            CombatText.NewText(Hitbox, crit ? CombatText.DamagedHostileCrit : CombatText.DamagedHostile, dealt, crit, false);
            Velocity.X += direction * knockback * KnockbackTaken * 0.8f;
            if (!NoGravity && OnGround) Velocity.Y -= knockback * KnockbackTaken * 0.35f;
            Fx.Burst(Center, DeathColor, 5, 2.5f, 18);
            Fx.Sound(HitSound, Center);

            if (Life <= 0)
            {
                Life = 0;
                Die();
                return;
            }

            OnHurt(dealt, direction);
        }

        protected virtual Terraria.Audio.LegacySoundStyle HitSound
        {
            get { return SoundID.NPCHit1; }
        }

        protected virtual Terraria.Audio.LegacySoundStyle DeathSound
        {
            get { return SoundID.NPCDeath1; }
        }

        private void Die()
        {
            Dead = true;
            Fx.Burst(Center, DeathColor, 26, 4.5f, 34, 2f, 0.06f);
            Fx.Sound(DeathSound, Center);
            OnDeath();
            Creatures.Killed(this);
        }

        /// <summary>
        /// Takes it away with no loot.
        /// </summary>
        public void Vanish()
        {
            Dead = true;
        }

        internal void Paint()
        {
            if (!PaintBefore()) return;

            var frame = Frame();
            if (frame != null)
            {
                var flash = HurtFlash > 0 ? new Color(255, 140, 140) : Color.White;
                Sprites.World(frame, Center, Rotation, Direction < 0, Opacity, Glow, DrawScale, flash);
            }

            PaintAfter();
        }

        internal void PaintBar()
        {
            if (Life >= LifeMax || Opacity < 0.3f) return;

            var width = Math.Max(24, Math.Min(56, Width + 8));
            var x = (int) (Center.X - Main.screenPosition.X - width / 2f);
            var y = (int) (Position.Y + Height + 8 - Main.screenPosition.Y);
            var share = Life / (float) LifeMax;
            Main.spriteBatch.Draw(Fx.Dot, new Rectangle(x - 1, y - 1, width + 2, 6), new Color(20, 12, 36) * 0.9f);
            Main.spriteBatch.Draw(Fx.Dot, new Rectangle(x, y, (int) (width * share), 4),
                Color.Lerp(new Color(255, 90, 110), new Color(255, 206, 72), share));
        }

        // ---------------------------------------------------------------- Helpers for the kinds

        public void Heal(int amount)
        {
            if (Dead || amount <= 0 || Life >= LifeMax) return;
            amount = Math.Min(amount, LifeMax - Life);
            Life += amount;
            CombatText.NewText(Hitbox, CombatText.HealLife, amount, false, false);
        }

        protected void Face(Vector2 point)
        {
            Direction = point.X < Center.X ? -1 : 1;
        }

        protected void FaceTarget()
        {
            Face(Target.Center);
        }

        /// <summary>
        /// Walks toward a speed, and hops over a wall in the way.
        /// </summary>
        protected void Walk(float speed, float accel = 0.12f, float hop = 6f)
        {
            if (Velocity.X < speed) Velocity.X = Math.Min(speed, Velocity.X + accel);
            else if (Velocity.X > speed) Velocity.X = Math.Max(speed, Velocity.X - accel);
            if (HitWall && OnGround) Velocity.Y = -hop;
        }

        /// <summary>
        /// Flies toward a point with some weight.
        /// </summary>
        protected void FlyTo(Vector2 point, float speed, float inertia = 20f)
        {
            var wanted = Combat.Toward(Center, point, speed);
            Velocity = (Velocity * (inertia - 1f) + wanted) / inertia;
        }

        protected Shot Fire(Vector2 velocity, int damage, string sprite, Color light, int life = 150, int size = 10)
        {
            var shot = new Shot
            {
                Center = Center, Velocity = velocity, Damage = damage, Hostile = true, Sprite = sprite, Light = light, Life = life,
                Size = size, Death = Death
            };
            return Shots.Add(shot);
        }

        protected bool Chance(int oneIn)
        {
            return Main.rand.Next(Math.Max(1, oneIn)) == 0;
        }

        protected static float Rand(float min, float max)
        {
            return Fx.Next(min, max);
        }

        protected int Cycle(int frames, int speed)
        {
            return Age / Math.Max(1, speed) % frames;
        }

        protected bool TileSolid(int x, int y)
        {
            return WorldGen.InWorld(x, y, 2) && Main.tile[x, y] != null && WorldGen.SolidTile(x, y);
        }
    }
}
