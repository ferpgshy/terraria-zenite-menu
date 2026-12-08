using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;

namespace TranscendPlugins.Shared.Content
{
    /// <summary>
    /// The Zênite's own sparks: little squares of colour that fly, fall and fade, drawn by the creatures' layer. Only
    /// for the eye, so each game keeps its own.
    /// </summary>
    public static class Fx
    {
        private struct Mote
        {
            public Vector2 Position, Velocity;
            public Color Color;
            public int Life, Max;
            public float Size, Gravity, Drag;
            public bool Glow;
        }

        private const int Most = 1500;
        private static readonly List<Mote> sparks = new List<Mote>();
        private static readonly Random random = new Random();
        private static Texture2D dot;

        public static float Next(float min, float max)
        {
            return min + (float) random.NextDouble() * (max - min);
        }

        public static void Spark(Vector2 position, Vector2 velocity, Color color, int life = 30, float size = 2f,
            float gravity = 0f, bool glow = true, float drag = 0.96f)
        {
            if (Main.dedServ || sparks.Count >= Most) return;
            sparks.Add(new Mote
            {
                Position = position, Velocity = velocity, Color = color, Life = life, Max = life, Size = size,
                Gravity = gravity, Glow = glow, Drag = drag
            });
        }

        /// <summary>
        /// A ring of sparks thrown out from a point.
        /// </summary>
        public static void Burst(Vector2 center, Color color, int count, float speed, int life = 28, float size = 2f,
            float gravity = 0f)
        {
            for (var i = 0; i < count; i++)
            {
                var angle = Next(0f, MathHelper.TwoPi);
                var v = new Vector2((float) Math.Cos(angle), (float) Math.Sin(angle)) * Next(speed * 0.35f, speed);
                Spark(center, v, color, (int) Next(life * 0.6f, life), size, gravity);
            }
        }

        /// <summary>
        /// Sparks scattered over an area, drifting.
        /// </summary>
        public static void Cloud(Rectangle area, Color color, int count, float drift = 0.6f, int life = 36, float size = 2f)
        {
            for (var i = 0; i < count; i++)
                Spark(new Vector2(Next(area.Left, area.Right), Next(area.Top, area.Bottom)),
                    new Vector2(Next(-drift, drift), Next(-drift, drift)), color, (int) Next(life * 0.5f, life), size);
        }

        public static void Update()
        {
            for (var i = sparks.Count - 1; i >= 0; i--)
            {
                var s = sparks[i];
                s.Life--;
                if (s.Life <= 0)
                {
                    sparks.RemoveAt(i);
                    continue;
                }

                s.Velocity.Y += s.Gravity;
                s.Velocity *= s.Drag;
                s.Position += s.Velocity;
                sparks[i] = s;
            }
        }

        public static void Clear()
        {
            sparks.Clear();
        }

        public static Texture2D Dot
        {
            get
            {
                if (dot == null || dot.IsDisposed)
                {
                    dot = new Texture2D(Main.instance.GraphicsDevice, 1, 1);
                    dot.SetData(new[] { Color.White });
                }

                return dot;
            }
        }

        public static void Draw()
        {
            var screen = new Rectangle((int) Main.screenPosition.X - 50, (int) Main.screenPosition.Y - 50, Main.screenWidth + 100,
                Main.screenHeight + 100);
            foreach (var s in sparks)
            {
                if (!screen.Contains((int) s.Position.X, (int) s.Position.Y)) continue;

                var fade = Math.Min(1f, s.Life / (float) s.Max * 1.5f);
                var color = s.Glow ? s.Color : Lit(s.Color, s.Position);
                var size = Math.Max(1f, (float) Math.Round(s.Size));
                Main.spriteBatch.Draw(Dot, new Vector2((int) (s.Position.X - Main.screenPosition.X), (int) (s.Position.Y - Main.screenPosition.Y)),
                    null, color * fade, 0f, new Vector2(0.5f, 0.5f), size, SpriteEffects.None, 0f);
            }
        }

        public static Color Lit(Color color, Vector2 world)
        {
            var light = Lighting.GetColor((int) (world.X / 16f), (int) (world.Y / 16f));
            return new Color(color.R * light.R / 255, color.G * light.G / 255, color.B * light.B / 255, color.A);
        }

        /// <summary>
        /// A straight line of the world, from one point to another, for threads, beams and rays.
        /// </summary>
        public static void Line(Vector2 from, Vector2 to, Color color, float width = 2f)
        {
            var delta = to - from;
            var length = delta.Length();
            if (length < 0.5f) return;

            Main.spriteBatch.Draw(Dot, from - Main.screenPosition, null, color, (float) Math.Atan2(delta.Y, delta.X),
                new Vector2(0f, 0.5f), new Vector2(length, width), SpriteEffects.None, 0f);
        }

        /// <summary>
        /// A soft round glow, drawn as rings of squares so it keeps the pixel look.
        /// </summary>
        public static void Glow(Vector2 center, float radius, Color color)
        {
            for (var r = radius; r > 1f; r -= 4f)
            {
                var size = (int) (r * 2);
                Main.spriteBatch.Draw(Dot, new Rectangle((int) (center.X - Main.screenPosition.X - r), (int) (center.Y - Main.screenPosition.Y - r),
                    size, size), color * (0.10f * (1f - r / radius) + 0.02f));
            }
        }

        public static void Light(Vector2 world, Color color, float strength = 1f)
        {
            Lighting.AddLight(world, color.R / 255f * strength, color.G / 255f * strength, color.B / 255f * strength);
        }

        /// <summary>
        /// One of the game's older sounds, kept by number, as a style.
        /// </summary>
        public static Terraria.Audio.LegacySoundStyle Style(int type)
        {
            return new Terraria.Audio.LegacySoundStyle(type, 0);
        }

        public static void Sound(Terraria.Audio.LegacySoundStyle style, Vector2 at, float pitch = 0f)
        {
            if (Main.dedServ || style == null) return;
            try
            {
                SoundEngine.PlaySound(style, at, pitch, 1f);
            }
            catch
            {
                // A sound never stops the game.
            }
        }

        private static readonly HashSet<string> told = new HashSet<string>();

        /// <summary>
        /// Writes an error to the menu's log once per place, since a hook that throws switches its plugin off.
        /// </summary>
        public static void Report(string where, Exception ex)
        {
            if (!told.Add(where)) return;
            try
            {
                File.AppendAllText("ZeniteMenu.log", DateTime.Now.ToString("s") + " [" + where + "] " + ex + Environment.NewLine);
            }
            catch
            {
                // Nothing else to do.
            }
        }
    }
}
