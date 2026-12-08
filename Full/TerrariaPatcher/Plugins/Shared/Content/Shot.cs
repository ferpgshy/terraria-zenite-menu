using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;

namespace TranscendPlugins.Shared.Content
{
    using NPC = Terraria.NPC;

    /// <summary>
    /// A shot of the Zênite's: of a relic, hitting the game's enemies and the creatures, or of a creature, hitting the
    /// local player. It lives only in the game that made it; what it does to the game's enemies goes to the server.
    /// </summary>
    public sealed class Shot
    {
        public Vector2 Center, Velocity;
        public int Size = 10;
        public int Damage;
        public float Knockback;
        public bool Hostile;
        public int Crit;
        public int Life = 120;
        public int Age;
        public int Pierce = 1;
        public bool TileCollide = true;
        public float Gravity;
        public int Bounces;
        public float Drag = 1f;
        public int Cooldown = 12;

        public string Sprite;
        public float Rotation;
        public float Spin;
        public bool FaceVelocity = true;
        public float Scale = 1f;
        public float Opacity = 1f;
        public bool Glow = true;
        public Color Light = Color.Transparent;
        public Color Trail = Color.Transparent;

        /// <summary>
        /// The relic's item type, which the game names as the source of a hit.
        /// </summary>
        public int ItemType;

        /// <summary>
        /// How a creature's shot says it killed the player, after the name: "foi ...".
        /// </summary>
        public string Death = "foi atingido por uma criatura.";

        public readonly float[] A = new float[4];
        public bool Dead;

        /// <summary>
        /// Knocks what it hits toward the player instead of away, like a lasso.
        /// </summary>
        public bool Pull;

        /// <summary>
        /// Which relic made it, to count how many of its kind are out.
        /// </summary>
        public int Relic;

        /// <summary>
        /// The player whose shot it is.
        /// </summary>
        public int Owner = Main.myPlayer;

        /// <summary>
        /// A copy that only shows another player's shot: it hurts nothing here.
        /// </summary>
        public bool VisualOnly;

        public Action<Shot> Ai;
        public Action<Shot, Vector2> OnHit;
        public Action<Shot> OnDeath;
        public Action<Shot> Paint;
        public Action<Shot, NPC> HitNpc;
        public Action<Shot, Creature> HitCreature;
        public Action<Shot, Player> HitPlayer;

        private readonly Dictionary<object, int> recent = new Dictionary<object, int>();

        public Rectangle Hitbox
        {
            get { return new Rectangle((int) Center.X - Size / 2, (int) Center.Y - Size / 2, Size, Size); }
        }

        public void Kill()
        {
            if (Dead) return;
            Dead = true;
            if (OnDeath != null) OnDeath(this);
        }

        internal void Update()
        {
            Age++;
            if (--Life <= 0)
            {
                Kill();
                return;
            }

            if (Ai != null) Ai(this);
            if (Dead) return;

            Velocity.Y += Gravity;
            Velocity *= Drag;

            if (TileCollide)
            {
                var corner = Center - new Vector2(Size / 2f);
                var moved = Collision.TileCollision(corner, Velocity, Size, Size, true, true, 1, false, false, false);
                if (moved != Velocity)
                {
                    if (Bounces-- > 0)
                    {
                        if (Math.Abs(moved.X - Velocity.X) > 0.01f) Velocity.X = -Velocity.X * 0.85f;
                        if (Math.Abs(moved.Y - Velocity.Y) > 0.01f) Velocity.Y = -Velocity.Y * 0.85f;
                    }
                    else
                    {
                        Center += moved;
                        Kill();
                        return;
                    }
                }
            }

            Center += Velocity;
            Rotation = FaceVelocity && Velocity.LengthSquared() > 0.01f ? (float) Math.Atan2(Velocity.Y, Velocity.X) : Rotation + Spin;

            if (Light.A > 0) Fx.Light(Center, Light, 0.8f);
            if (Trail.A > 0 && Age % 2 == 0) Fx.Spark(Center, -Velocity * 0.1f, Trail, 18, 2f);

            if (VisualOnly) return;

            // Old marks of who was hit fade.
            if (recent.Count > 0)
            {
                var keys = new List<object>(recent.Keys);
                foreach (var key in keys)
                    if (--recent[key] <= 0) recent.Remove(key);
            }

            if (Hostile) HitLocalPlayer();
            else HitEnemies();
        }

        private void HitLocalPlayer()
        {
            var player = Main.LocalPlayer;
            if (player == null || player.dead || !player.active || !Hitbox.Intersects(player.Hitbox)) return;
            if (recent.ContainsKey(player)) return;

            if (Combat.HurtPlayer(player, Damage, Velocity.X >= 0 ? 1 : -1, Death))
            {
                recent[player] = Cooldown;
                if (HitPlayer != null) HitPlayer(this, player);
                if (OnHit != null) OnHit(this, player.Center);
                if (Pierce > 0 && --Pierce == 0) Kill();
            }
        }

        private void HitEnemies()
        {
            var box = Hitbox;
            var player = Main.LocalPlayer;

            for (var i = 0; i < Main.maxNPCs && !Dead; i++)
            {
                var npc = Main.npc[i];
                if (!Combat.CanHit(npc) || recent.ContainsKey(npc) || !box.Intersects(npc.Hitbox)) continue;

                var crit = Main.rand.Next(100) < Crit;
                var direction = Pull ? (npc.Center.X < player.Center.X ? 1 : -1) : Velocity.X == 0 ? (npc.Center.X > player.Center.X ? 1 : -1) : Math.Sign(Velocity.X);
                Combat.HitNpc(npc, Damage, Knockback, direction, crit, ItemType);
                recent[npc] = Cooldown;
                if (HitNpc != null) HitNpc(this, npc);
                if (OnHit != null) OnHit(this, npc.Center);
                if (Pierce > 0 && --Pierce == 0) Kill();
            }

            foreach (var creature in Creatures.All)
            {
                if (Dead) break;
                if (creature.Dead || !creature.CanBeHit || recent.ContainsKey(creature) || !box.Intersects(creature.Hitbox)) continue;

                var crit = Main.rand.Next(100) < Crit;
                var direction = Pull ? (creature.Center.X < player.Center.X ? 1 : -1) : Velocity.X == 0 ? (creature.Center.X > player.Center.X ? 1 : -1) : Math.Sign(Velocity.X);
                creature.TakeHit(Damage, Knockback, direction, crit);
                recent[creature] = Cooldown;
                if (HitCreature != null) HitCreature(this, creature);
                if (OnHit != null) OnHit(this, creature.Center);
                if (Pierce > 0 && --Pierce == 0) Kill();
            }
        }

        internal void Draw()
        {
            if (Paint != null)
            {
                Paint(this);
                return;
            }

            if (Sprite != null) Sprites.World(Sprite, Center, Rotation, false, Opacity, Glow, Scale);
        }
    }

    /// <summary>
    /// Every shot alive in this game.
    /// </summary>
    public static class Shots
    {
        private const int Most = 300;
        public static readonly List<Shot> All = new List<Shot>();

        public static Shot Add(Shot shot)
        {
            if (Echoes.Replaying)
            {
                shot.VisualOnly = true;
                shot.Owner = Echoes.ReplayOwner;
            }

            if (All.Count >= Most) All.RemoveAt(0);
            All.Add(shot);
            return shot;
        }

        public static void Update()
        {
            for (var i = 0; i < All.Count; i++)
            {
                var shot = All[i];
                if (!shot.Dead)
                {
                    try
                    {
                        shot.Update();
                    }
                    catch (Exception ex)
                    {
                        Fx.Report("tiro", ex);
                        shot.Dead = true;
                    }
                }
            }

            All.RemoveAll(shot => shot.Dead);
        }

        public static void Draw()
        {
            var screen = new Rectangle((int) Main.screenPosition.X - 200, (int) Main.screenPosition.Y - 200, Main.screenWidth + 400,
                Main.screenHeight + 400);
            foreach (var shot in All)
                if (!shot.Dead && screen.Contains((int) shot.Center.X, (int) shot.Center.Y)) shot.Draw();
        }

        public static void Clear()
        {
            All.Clear();
        }
    }
}
