using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace TranscendPlugins.Shared.Content
{
    using NPC = Terraria.NPC;

    /// <summary>
    /// Small drawings and shot makers shared by the creatures and the relics.
    /// </summary>
    public static class Kit
    {
        /// <summary>
        /// A square core of pixels with a soft glow around it.
        /// </summary>
        public static Action<Shot> Orb(Color core, Color glow, int size = 6, float radius = 14f)
        {
            return shot =>
            {
                Fx.Glow(shot.Center, radius * shot.Scale, glow * shot.Opacity);
                var s = Math.Max(2, (int) (size * shot.Scale));
                Main.spriteBatch.Draw(Fx.Dot, new Rectangle((int) (shot.Center.X - Main.screenPosition.X) - s / 2,
                    (int) (shot.Center.Y - Main.screenPosition.Y) - s / 2, s, s), core * shot.Opacity);
            };
        }

        /// <summary>
        /// A ring that grows, for waves of sound, pulses and shocks.
        /// </summary>
        public static Action<Shot> Ring(Color color)
        {
            return shot =>
            {
                var radius = shot.Size / 2f;
                var steps = Math.Max(12, (int) (radius / 3f));
                var fade = Math.Min(1f, shot.Life / 12f) * shot.Opacity;
                for (var i = 0; i < steps; i++)
                {
                    var angle = MathHelper.TwoPi * i / steps;
                    var at = shot.Center + new Vector2((float) Math.Cos(angle), (float) Math.Sin(angle)) * radius;
                    Main.spriteBatch.Draw(Fx.Dot, new Rectangle((int) (at.X - Main.screenPosition.X) - 2, (int) (at.Y - Main.screenPosition.Y) - 2, 4, 4),
                        color * fade);
                }
            };
        }

        /// <summary>
        /// A ring shot that grows from a point to a size, hitting what it passes over once.
        /// </summary>
        public static Shot Wave(Vector2 center, int damage, bool hostile, int from, int to, int life, Color color, string death)
        {
            var shot = new Shot
            {
                Center = center, Velocity = Vector2.Zero, Damage = damage, Hostile = hostile, Size = from, Life = life, Pierce = -1,
                TileCollide = false, FaceVelocity = false, Cooldown = life + 1, Death = death, Paint = Ring(color)
            };
            shot.Ai = s =>
            {
                s.Size = (int) MathHelper.Lerp(from, to, 1f - s.Life / (float) life);
                if (s.Age % 3 == 0) Fx.Light(s.Center, color, 0.5f);
            };
            return Shots.Add(shot);
        }

        /// <summary>
        /// A shot that turns a little toward the nearest target of its side each update.
        /// </summary>
        public static void Homing(Shot shot, float share, float range)
        {
            if (shot.Hostile)
            {
                var player = Main.LocalPlayer;
                if (!player.dead && Vector2.Distance(player.Center, shot.Center) < range)
                    shot.Velocity = Combat.Steer(shot.Velocity, shot.Center, player.Center, share);
                return;
            }

            var target = Combat.NearestTarget(shot.Center, range, true);
            if (target.HasValue) shot.Velocity = Combat.Steer(shot.Velocity, shot.Center, target.Value, share);
        }

        /// <summary>
        /// Gives a buff to an enemy of the game (online the server is told) or stuns a creature.
        /// </summary>
        public static void Debuff(NPC npc, int buff, int time)
        {
            if (npc != null && npc.active && buff > 0 && npc.type < Terraria.ID.NPCID.Count && !npc.buffImmune[buff]) npc.AddBuff(buff, time, false);
        }

        public static void Line(Vector2 from, Vector2 to, Color color, float width)
        {
            Fx.Line(from, to, color, width);
        }

        /// <summary>
        /// Whether a line of the world passes through a box, for threads and beams.
        /// </summary>
        public static bool Crosses(Vector2 a, Vector2 b, Rectangle box)
        {
            float point = 0f;
            return Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(), a, b, 6f, ref point);
        }

        public static Vector2 Polar(float angle, float length)
        {
            return new Vector2((float) Math.Cos(angle), (float) Math.Sin(angle)) * length;
        }

        public static float Angle(Vector2 v)
        {
            return (float) Math.Atan2(v.Y, v.X);
        }

        public static void Sprite(string name, Vector2 center, float rotation, float opacity = 1f, bool glow = true, float scale = 1f)
        {
            Sprites.World(name, center, rotation, false, opacity, glow, scale);
        }

        public static Texture2D Dot
        {
            get { return Fx.Dot; }
        }
    }
}
