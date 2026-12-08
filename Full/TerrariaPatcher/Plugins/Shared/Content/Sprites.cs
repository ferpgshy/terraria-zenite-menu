using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace TranscendPlugins.Shared.Content
{
    /// <summary>
    /// The pixel art of the Zênite's creatures and relics, kept as text: each letter of a row is a pixel of the
    /// palette written beside it, a dot an empty one. Every picture is drawn twice as big as it is written, like the
    /// game's own art, and always at a whole size, so it is never stretched.
    /// </summary>
    public static partial class Sprites
    {
        private sealed class Picture
        {
            public string[] Rows;
            public Dictionary<char, Color> Palette;
            public int Width;
        }

        /// <summary>
        /// The size each written pixel is drawn at, the game's own.
        /// </summary>
        public const int Scale = 2;

        private static readonly Dictionary<string, Picture> pictures = new Dictionary<string, Picture>();
        private static readonly Dictionary<string, Texture2D> made = new Dictionary<string, Texture2D>();
        private static bool loaded;

        /// <summary>
        /// Adds a picture. The palette is a list of "letter hex" pairs, as in "a 2b1d0f b 4a8c2acc", with an optional
        /// alpha at the end of the hex.
        /// </summary>
        private static void Add(string name, string palette, params string[] rows)
        {
            var colors = new Dictionary<char, Color>();
            var parts = palette.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (var i = 0; i + 1 < parts.Length; i += 2)
            {
                var hex = parts[i + 1];
                var r = int.Parse(hex.Substring(0, 2), NumberStyles.HexNumber);
                var g = int.Parse(hex.Substring(2, 2), NumberStyles.HexNumber);
                var b = int.Parse(hex.Substring(4, 2), NumberStyles.HexNumber);
                var a = hex.Length >= 8 ? int.Parse(hex.Substring(6, 2), NumberStyles.HexNumber) : 255;
                colors[parts[i][0]] = new Color(r, g, b, a);
            }

            var width = 0;
            foreach (var row in rows) width = Math.Max(width, row.Length);
            pictures[name] = new Picture { Rows = rows, Palette = colors, Width = width };
        }

        private static void Load()
        {
            if (loaded) return;
            loaded = true;
            Creatures();
            Relics();
            Shots();
        }

        public static bool Has(string name)
        {
            Load();
            return name != null && pictures.ContainsKey(name);
        }

        /// <summary>
        /// The picture's size on screen, in pixels.
        /// </summary>
        public static Point Size(string name)
        {
            Load();
            Picture picture;
            if (name == null || !pictures.TryGetValue(name, out picture)) return new Point(16, 16);
            return new Point(picture.Width * Scale, picture.Rows.Length * Scale);
        }

        /// <summary>
        /// The picture as a texture already at its drawing size, or null before there are graphics. Made once.
        /// </summary>
        public static Texture2D Get(string name)
        {
            Load();
            if (name == null) return null;

            Texture2D texture;
            if (made.TryGetValue(name, out texture) && texture != null && !texture.IsDisposed) return texture;

            Picture picture;
            if (!pictures.TryGetValue(name, out picture) || Main.instance == null || Main.instance.GraphicsDevice == null) return null;

            var height = picture.Rows.Length;
            var width = picture.Width;
            var pixels = new Color[width * Scale * height * Scale];
            for (var y = 0; y < height; y++)
            {
                var row = picture.Rows[y];
                for (var x = 0; x < row.Length; x++)
                {
                    Color c;
                    if (row[x] == '.' || !picture.Palette.TryGetValue(row[x], out c)) continue;

                    // The game draws premultiplied colours.
                    var color = new Color(c.R * c.A / 255, c.G * c.A / 255, c.B * c.A / 255, c.A);
                    for (var dy = 0; dy < Scale; dy++)
                        for (var dx = 0; dx < Scale; dx++)
                            pixels[(y * Scale + dy) * width * Scale + x * Scale + dx] = color;
                }
            }

            texture = new Texture2D(Main.instance.GraphicsDevice, width * Scale, height * Scale);
            texture.SetData(pixels);
            made[name] = texture;
            return texture;
        }

        /// <summary>
        /// Draws a picture centred on a point of the world, lit by the light there unless <paramref name="glow"/>.
        /// </summary>
        public static void World(string name, Vector2 center, float rotation = 0f, bool flip = false, float opacity = 1f,
            bool glow = false, float scale = 1f, Color? tint = null)
        {
            var texture = Get(name);
            if (texture == null) return;

            var light = glow ? Color.White : Lighting.GetColor((int) (center.X / 16f), (int) (center.Y / 16f));
            var color = tint.HasValue ? Multiply(tint.Value, light) : light;
            Main.spriteBatch.Draw(texture, center - Main.screenPosition, null, color * opacity, rotation,
                new Vector2(texture.Width / 2f, texture.Height / 2f), scale, flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
        }

        private static Color Multiply(Color a, Color b)
        {
            return new Color(a.R * b.R / 255, a.G * b.G / 255, a.B * b.B / 255, a.A);
        }

        /// <summary>
        /// Draws a picture on the screen, centred and no bigger than <paramref name="limit"/>, the way the game fits
        /// its own items in a slot: never bigger than drawn, only smaller.
        /// </summary>
        public static void Icon(string name, Vector2 center, float limit, Color color, float grow = 1f)
        {
            var texture = Get(name);
            if (texture == null) return;

            var biggest = Math.Max(texture.Width, texture.Height) * grow;
            var scale = grow * Math.Min(1f, limit / biggest);
            Main.spriteBatch.Draw(texture, center, null, color, 0f, new Vector2(texture.Width / 2f, texture.Height / 2f), scale,
                SpriteEffects.None, 0f);
        }
    }
}
