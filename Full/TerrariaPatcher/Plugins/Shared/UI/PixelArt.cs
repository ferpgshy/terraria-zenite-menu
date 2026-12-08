using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// Turns the pixel art in <see cref="ZeniteArt"/> into textures, made once and kept. Always at a whole size, so a
    /// picture is never stretched or squashed, and with the game's colours: premultiplied, as it draws them.
    /// </summary>
    public static class PixelArt
    {
        private static readonly Dictionary<string, Texture2D> made = new Dictionary<string, Texture2D>();

        /// <summary>
        /// The game's shadow under its world creation icons: black at a fifth, one pixel of the art down and right.
        /// </summary>
        private static readonly Color Shadow = new Color(0, 0, 0, 51);

        /// <summary>
        /// The picture with each of its pixels <paramref name="size"/> wide, or null if there is no such picture or no
        /// graphics yet. Must be called from the game's own thread.
        /// </summary>
        public static Texture2D Get(string name, int size, bool shadow)
        {
            var key = name + "|" + size + "|" + shadow;
            Texture2D texture;
            if (made.TryGetValue(key, out texture) && texture != null && !texture.IsDisposed) return texture;

            ZeniteArt.Picture picture;
            if (!ZeniteArt.All.TryGetValue(name, out picture) || Main.instance == null || Main.instance.GraphicsDevice == null)
                return null;

            var rows = picture.Rows;
            var height = rows.Length;
            var width = 0;
            foreach (var row in rows) width = System.Math.Max(width, row.Length);

            var grid = new Color[width, height];
            for (var y = 0; y < height; y++)
                for (var x = 0; x < rows[y].Length; x++)
                {
                    Color color;
                    if (rows[y][x] != '.' && picture.Palette.TryGetValue(rows[y][x], out color)) grid[x, y] = color;
                }

            if (shadow)
                for (var y = height - 1; y > 0; y--)
                    for (var x = width - 1; x > 0; x--)
                        if (grid[x, y].A == 0 && grid[x - 1, y - 1].A > 0 && grid[x - 1, y - 1] != Shadow) grid[x, y] = Shadow;

            var pixels = new Color[width * size * height * size];
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    var c = grid[x, y];
                    var premultiplied = new Color(c.R * c.A / 255, c.G * c.A / 255, c.B * c.A / 255, c.A);
                    for (var dy = 0; dy < size; dy++)
                        for (var dx = 0; dx < size; dx++)
                            pixels[(y * size + dy) * width * size + x * size + dx] = premultiplied;
                }

            texture = new Texture2D(Main.instance.GraphicsDevice, width * size, height * size);
            texture.SetData(pixels);
            made[key] = texture;
            return texture;
        }
    }
}
