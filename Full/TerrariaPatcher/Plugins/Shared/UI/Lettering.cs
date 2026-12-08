using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// Text in one of Windows' own fonts. The characters are drawn once by Windows into a texture, at the exact
    /// size they take up on screen, so that they stay sharp whatever the player's interface scale is.
    /// </summary>
    /// <remarks>
    /// Windows is asked directly rather than through System.Drawing. The plugins are compiled against whatever the
    /// game happens to have loaded, so leaning on a library that was not there would stop every one of them from
    /// compiling. Anything that cannot be drawn this way is drawn in the game's own font instead.
    /// </remarks>
    public sealed class Lettering
    {
        private const string Regular = "Bahnschrift";
        private const string Bold = "Bahnschrift SemiBold";

        public static readonly Lettering Small = new Lettering(Regular, "Segoe UI", 14);
        public static readonly Lettering Body = new Lettering(Regular, "Segoe UI", 16);
        public static readonly Lettering Name = new Lettering(Bold, "Segoe UI Semibold", 17);
        public static readonly Lettering Title = new Lettering(Bold, "Segoe UI Semibold", 29);
        public static readonly Lettering Brand = new Lettering(Bold, "Segoe UI Semibold", 38);

        /// <summary>
        /// How tall the game's own font is, for matching its size to the one it stands in for.
        /// </summary>
        private const float GameFontSize = 21f;

        private const int AtlasWidth = 1024;
        private const int MaxAtlasHeight = 2048;
        private const int Spacing = 2;

        private struct Glyph
        {
            public Rectangle Source;
            public int X;
            public int Y;
            public int Advance;
        }

        private readonly string family;
        private readonly string fallback;
        private readonly int size;

        private readonly Dictionary<char, Glyph> glyphs = new Dictionary<char, Glyph>();
        private readonly Dictionary<string, float> widths = new Dictionary<string, float>();

        private Texture2D atlas;
        private float zoom;
        private int ascent;
        private int lineHeight;

        /// <summary>
        /// Set when Windows could not provide the font, so that it is not asked again on every frame.
        /// </summary>
        private bool failed;

        private Lettering(string family, string fallback, int size)
        {
            this.family = family;
            this.fallback = fallback;
            this.size = size;
        }

        #region Using it

        /// <summary>
        /// Inside a world with the Zênite's game screens on, every text is in the game's own lettering, as those
        /// screens are.
        /// </summary>
        public static bool GameFont
        {
            get { return !Main.gameMenu && Game.GameHud.On; }
        }

        private bool lastGameFont;

        private float GameScale
        {
            get { return size / GameFontSize; }
        }

        /// <summary>
        /// How tall a line is, from the top of its accents to the bottom of its tails.
        /// </summary>
        public int Height
        {
            get
            {
                Prepare();
                if (GameFont) return (int) Math.Ceiling(FontAssets.MouseText.Value.MeasureString("Ag").Y * GameScale * 0.86f);
                return atlas == null ? size + 4 : (int) Math.Ceiling(lineHeight / zoom);
            }
        }

        public float Measure(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0f;

            Prepare();

            float width;
            if (widths.TryGetValue(text, out width)) return width;

            if (Covers(text))
            {
                var total = 0;
                foreach (var character in text) total += glyphs[character].Advance;

                width = total / zoom;
            }
            else width = FontAssets.MouseText.Value.MeasureString(text).X * size / GameFontSize;

            // Numbers being dragged and text being typed would otherwise pile up for as long as the game is open.
            if (widths.Count > 4000) widths.Clear();

            widths[text] = width;
            return width;
        }

        /// <summary>
        /// Draws text with a dark edge all round, the way the game draws its own words.
        /// </summary>
        public void DrawOutlined(string text, float x, float y, Color color)
        {
            if (string.IsNullOrEmpty(text)) return;

            Prepare();

            // The game's font already has its own edge.
            if (!Covers(text))
            {
                Draw(text, x, y, color);
                return;
            }

            var edge = (size >= 24 ? 2f : 1f) / Math.Max(zoom, 0.01f);
            var dark = new Color(0, 0, 0, color.A);

            for (var dx = -1; dx <= 1; dx++)
                for (var dy = -1; dy <= 1; dy++)
                    if (dx != 0 || dy != 0)
                        Draw(text, x + dx * edge, y + dy * edge, dark);

            Draw(text, x, y, color);
        }

        /// <summary>
        /// Draws a line of text with its top left corner at a position.
        /// </summary>
        public void Draw(string text, float x, float y, Color color)

        {

            if (string.IsNullOrEmpty(text)) return;

            Prepare();

            if (!Covers(text))
            {
                Utils.DrawBorderString(Main.spriteBatch, text, new Vector2(x, y), color, size / GameFontSize);
                return;
            }

            // Worked out in the screen's own pixels and only then scaled back, so that every character lands on
            // whole pixels.
            var pen = (float) Math.Round(x * zoom);
            var baseline = (float) Math.Round(y * zoom) + ascent;

            foreach (var character in text)
            {
                var glyph = glyphs[character];

                if (glyph.Source.Width > 0)
                    Main.spriteBatch.Draw(atlas, new Vector2(pen + glyph.X, baseline - glyph.Y) / zoom, glyph.Source,
                        color, 0f, Vector2.Zero, 1f / zoom, SpriteEffects.None, 0f);

                pen += glyph.Advance;
            }
        }

        private bool Covers(string text)
        {
            if (atlas == null || GameFont) return false;

            foreach (var character in text)
                if (!glyphs.ContainsKey(character)) return false;

            return true;
        }

        #endregion

        #region Making it

        /// <summary>
        /// Makes the texture the first time, and again when the interface scale changes or the graphics device is
        /// replaced, which takes every texture with it.
        /// </summary>
        private void Prepare()
        {
            var wanted = Main.UIScale;

            // The widths kept are for one lettering or the other.
            if (lastGameFont != GameFont)
            {
                lastGameFont = GameFont;
                widths.Clear();
            }

            if (atlas != null && !atlas.IsDisposed && zoom == wanted) return;
            if (failed && zoom == wanted) return;

            // The old texture is left for the garbage collector: it may still be waiting to be drawn this frame.
            atlas = null;
            zoom = wanted;
            failed = false;

            glyphs.Clear();
            widths.Clear();

            try
            {
                Build();
            }
            catch (Exception)
            {
                atlas = null;
            }

            failed = atlas == null;
        }

        private void Build()
        {
            var context = CreateCompatibleDC(IntPtr.Zero);
            if (context == IntPtr.Zero) return;

            var before = IntPtr.Zero;
            var font = IntPtr.Zero;

            try
            {
                font = Load(context, family, out before);

                // Windows quietly hands over some other font when it does not have the one it was asked for.
                if (!IsLoaded(context, family))
                {
                    SelectObject(context, before);
                    DeleteObject(font);

                    font = Load(context, fallback, out before);
                }

                Render(context);
            }
            finally
            {
                if (before != IntPtr.Zero) SelectObject(context, before);
                if (font != IntPtr.Zero) DeleteObject(font);

                DeleteDC(context);
            }
        }

        private IntPtr Load(IntPtr context, string name, out IntPtr before)
        {
            var font = CreateFont(-(int) Math.Round(size * zoom), 0, 0, 0, 0, 0, 0, 0, DefaultCharSet, 0, 0,
                AntialiasedQuality, 0, name);

            before = SelectObject(context, font);
            return font;
        }

        private static bool IsLoaded(IntPtr context, string name)
        {
            var actual = new StringBuilder(64);
            GetTextFace(context, actual.Capacity, actual);

            return string.Equals(actual.ToString(), name, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Every character Portuguese and the other western languages use, with the few marks the menu adds.
        /// </summary>
        private static IEnumerable<char> Characters()
        {
            for (var character = ' '; character <= '~'; character++) yield return character;
            for (var character = ' '; character <= 'ÿ'; character++) yield return character;

            foreach (var character in "‹›…–—•‘’“”") yield return character;
        }

        private void Render(IntPtr context)
        {
            TextMetrics metrics;
            if (!GetTextMetrics(context, out metrics)) return;

            ascent = metrics.Ascent;
            lineHeight = metrics.Height;

            var pixels = new List<KeyValuePair<Rectangle, byte[]>>();
            var identity = new Matrix2 { M11 = new Fixed { Value = 1 }, M22 = new Fixed { Value = 1 } };

            var x = 0;
            var y = 0;
            var rowHeight = 0;

            foreach (var character in Characters())
            {
                GlyphMetrics shape;
                var length = GetGlyphOutline(context, character, Gray8Bitmap, out shape, 0, null, ref identity);

                if (length == GdiError) continue;

                var glyph = new Glyph { X = shape.OriginX, Y = shape.OriginY, Advance = shape.CellIncX };

                if (length > 0)
                {
                    var bitmap = new byte[length];
                    if (GetGlyphOutline(context, character, Gray8Bitmap, out shape, length, bitmap, ref identity) == GdiError)
                        continue;

                    var width = (int) shape.BlackBoxX;
                    var height = (int) shape.BlackBoxY;

                    if (x + width > AtlasWidth)
                    {
                        x = 0;
                        y += rowHeight + Spacing;
                        rowHeight = 0;
                    }

                    glyph.Source = new Rectangle(x, y, width, height);
                    pixels.Add(new KeyValuePair<Rectangle, byte[]>(glyph.Source, bitmap));

                    x += width + Spacing;
                    rowHeight = Math.Max(rowHeight, height);
                }

                glyphs[character] = glyph;
            }

            var atlasHeight = y + rowHeight;
            if (pixels.Count == 0 || atlasHeight > MaxAtlasHeight) return;

            var colors = new Color[AtlasWidth * atlasHeight];

            foreach (var entry in pixels)
                Copy(entry.Value, entry.Key, colors);

            var texture = new Texture2D(Main.spriteBatch.GraphicsDevice, AtlasWidth, atlasHeight);
            texture.SetData(colors);

            atlas = texture;
        }

        /// <summary>
        /// Copies a character into the texture, as white that is as solid as the pixel is covered.
        /// </summary>
        private static void Copy(byte[] bitmap, Rectangle area, Color[] colors)
        {
            // Windows pads every row to a multiple of four bytes.
            var stride = (area.Width + 3) & ~3;

            for (var row = 0; row < area.Height; row++)
            {
                for (var column = 0; column < area.Width; column++)
                {
                    var coverage = bitmap[row * stride + column] / 64.0;
                    if (coverage <= 0) continue;

                    // Light text on a dark background looks thinner than it is, so the edges are brought up a bit.
                    var level = (int) Math.Round(Math.Pow(Math.Min(1.0, coverage), 0.8) * 255);

                    colors[(area.Y + row) * AtlasWidth + area.X + column] = new Color(level, level, level, level);
                }
            }
        }

        #endregion

        #region Windows

        private const uint DefaultCharSet = 1;
        private const uint AntialiasedQuality = 4;
        private const uint Gray8Bitmap = 6;
        private const uint GdiError = 0xFFFFFFFF;

        [StructLayout(LayoutKind.Sequential)]
        private struct Fixed
        {
            public ushort Fraction;
            public short Value;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct Matrix2
        {
            public Fixed M11;
            public Fixed M12;
            public Fixed M21;
            public Fixed M22;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct GlyphMetrics
        {
            public uint BlackBoxX;
            public uint BlackBoxY;
            public int OriginX;
            public int OriginY;
            public short CellIncX;
            public short CellIncY;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct TextMetrics
        {
            public int Height;
            public int Ascent;
            public int Descent;
            public int InternalLeading;
            public int ExternalLeading;
            public int AverageWidth;
            public int MaximumWidth;
            public int Weight;
            public int Overhang;
            public int AspectX;
            public int AspectY;
            public char First;
            public char Last;
            public char Default;
            public char Break;
            public byte Italic;
            public byte Underlined;
            public byte StruckOut;
            public byte PitchAndFamily;
            public byte CharacterSet;
        }

        [DllImport("gdi32.dll")]
        private static extern IntPtr CreateCompatibleDC(IntPtr context);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteDC(IntPtr context);

        [DllImport("gdi32.dll")]
        private static extern IntPtr SelectObject(IntPtr context, IntPtr item);

        [DllImport("gdi32.dll")]
        private static extern bool DeleteObject(IntPtr item);

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr CreateFont(int height, int width, int escapement, int orientation, int weight,
            uint italic, uint underline, uint strikeOut, uint charSet, uint outputPrecision, uint clipPrecision,
            uint quality, uint pitchAndFamily, string face);

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetTextFace(IntPtr context, int length, StringBuilder name);

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
        private static extern bool GetTextMetrics(IntPtr context, out TextMetrics metrics);

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
        private static extern uint GetGlyphOutline(IntPtr context, uint character, uint format,
            out GlyphMetrics metrics, uint length, byte[] buffer, ref Matrix2 matrix);

        #endregion
    }
}
