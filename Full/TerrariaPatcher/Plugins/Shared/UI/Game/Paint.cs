using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using ReLogic.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI;
using Terraria.GameInput;
using Terraria.UI;

namespace TranscendPlugins.Shared.UI.Game
{
    /// <summary>
    /// The pieces the Zênite's game screens are drawn with: rounded boxes, fades, the game's lettering, item slots.
    /// Everything is drawn in the interface's own space, where the game's mouse already is.
    /// </summary>
    public static class Paint
    {
        public static readonly Color Gold = new Color(255, 206, 72);
        public static readonly Color GoldDark = new Color(214, 140, 30);
        public static readonly Color Back = new Color(22, 16, 42);
        public static readonly Color Back2 = new Color(34, 24, 62);
        public static readonly Color Raised = new Color(52, 38, 92);
        public static readonly Color Edge = new Color(92, 66, 150);
        public static readonly Color EdgeSoft = new Color(66, 50, 110);
        public static readonly Color Line = new Color(60, 44, 104);
        public static readonly Color Ink = Color.White;
        public static readonly Color Soft = new Color(200, 190, 240);
        public static readonly Color Dim = new Color(150, 140, 190);
        public static readonly Color Purple = new Color(120, 84, 200);
        public static readonly Color Field = new Color(14, 10, 28);
        public static readonly Color Good = new Color(170, 255, 170);
        public static readonly Color Bad = new Color(255, 130, 130);

        private static readonly Dictionary<int, Texture2D> fills = new Dictionary<int, Texture2D>();
        private static readonly Dictionary<int, Texture2D> rings = new Dictionary<int, Texture2D>();
        private static Texture2D rampX, rampY, glow, dot;

        private static SpriteBatch Batch { get { return Main.spriteBatch; } }

        private static Texture2D Pixel { get { return TextureAssets.MagicPixel.Value; } }

        #region Textures

        private static Texture2D Make(int width, int height, Func<int, int, float> alpha)
        {
            var texture = new Texture2D(Main.instance.GraphicsDevice, width, height);
            var data = new Color[width * height];
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    var a = MathHelper.Clamp(alpha(x, y), 0f, 1f);
                    data[y * width + x] = Color.White * a;
                }

            texture.SetData(data);
            return texture;
        }

        /// <summary>
        /// Whether a pixel of a corner square of the given radius is inside the rounding, pixel by pixel as the
        /// prototypes were drawn.
        /// </summary>
        private static bool Inside(int x, int y, int size, float radius)
        {
            var cx = x < radius ? radius - 0.5f : x >= size - radius ? size - radius - 0.5f : x;
            var cy = y < radius ? radius - 0.5f : y >= size - radius ? size - radius - 0.5f : y;
            var dx = x - cx;
            var dy = y - cy;
            return dx * dx + dy * dy <= radius * radius;
        }

        private static Texture2D Fill(int radius)
        {
            Texture2D texture;
            if (fills.TryGetValue(radius, out texture)) return texture;

            var size = radius * 2 + 2;
            texture = Make(size, size, (x, y) => Inside(x, y, size, radius) ? 1f : 0f);
            fills[radius] = texture;
            return texture;
        }

        private static Texture2D Ring(int key)
        {
            Texture2D texture;
            if (rings.TryGetValue(key, out texture)) return texture;

            var radius = key / 10;
            var width = key % 10;
            var size = radius * 2 + 2;
            texture = Make(size, size, (x, y) =>
            {
                if (!Inside(x, y, size, radius)) return 0f;
                var inner = Math.Max(0, radius - width);
                if (x < width || y < width || x >= size - width || y >= size - width) return 1f;
                return Inside(x - width, y - width, size - width * 2, inner) ? 0f : 1f;
            });
            rings[key] = texture;
            return texture;
        }

        private static Texture2D RampX
        {
            get { return rampX ?? (rampX = Make(256, 1, (x, y) => x / 255f)); }
        }

        private static Texture2D RampY
        {
            get { return rampY ?? (rampY = Make(1, 256, (x, y) => y / 255f)); }
        }

        /// <summary>
        /// A soft glow, strongest in the middle, for a slot or a card that is chosen.
        /// </summary>
        private static Texture2D Glow
        {
            get
            {
                return glow ?? (glow = Make(48, 48, (x, y) =>
                {
                    var dx = Math.Max(0, Math.Max(16 - x, x - 31));
                    var dy = Math.Max(0, Math.Max(16 - y, y - 31));
                    var d = (float) Math.Sqrt(dx * dx + dy * dy) / 16f;
                    return (1f - d) * (1f - d);
                }));
            }
        }

        public static Texture2D Dot
        {
            get
            {
                return dot ?? (dot = Make(16, 16, (x, y) =>
                {
                    var dx = x - 7.5f;
                    var dy = y - 7.5f;
                    return dx * dx + dy * dy <= 7.5f * 7.5f ? 1f : 0f;
                }));
            }
        }

        #endregion

        #region Shapes

        /// <summary>
        /// Cuts a square picture into nine and stretches the middle, keeping the corners as they are.
        /// </summary>
        private static void Nine(Texture2D texture, Rectangle area, int corner, Color color)
        {
            if (area.Width <= 0 || area.Height <= 0) return;

            corner = Math.Min(corner, Math.Min(area.Width / 2, area.Height / 2));
            var size = texture.Width;
            var c = Math.Min(corner, size / 2);
            var mid = size - c * 2;
            var w = area.Width - corner * 2;
            var h = area.Height - corner * 2;
            var x1 = area.X + corner;
            var x2 = area.Right - corner;
            var y1 = area.Y + corner;
            var y2 = area.Bottom - corner;

            Batch.Draw(texture, new Rectangle(area.X, area.Y, corner, corner), new Rectangle(0, 0, c, c), color);
            Batch.Draw(texture, new Rectangle(x2, area.Y, corner, corner), new Rectangle(size - c, 0, c, c), color);
            Batch.Draw(texture, new Rectangle(area.X, y2, corner, corner), new Rectangle(0, size - c, c, c), color);
            Batch.Draw(texture, new Rectangle(x2, y2, corner, corner), new Rectangle(size - c, size - c, c, c), color);
            if (w > 0)
            {
                Batch.Draw(texture, new Rectangle(x1, area.Y, w, corner), new Rectangle(c, 0, mid, c), color);
                Batch.Draw(texture, new Rectangle(x1, y2, w, corner), new Rectangle(c, size - c, mid, c), color);
            }

            if (h > 0)
            {
                Batch.Draw(texture, new Rectangle(area.X, y1, corner, h), new Rectangle(0, c, c, mid), color);
                Batch.Draw(texture, new Rectangle(x2, y1, corner, h), new Rectangle(size - c, c, c, mid), color);
            }

            if (w > 0 && h > 0) Batch.Draw(texture, new Rectangle(x1, y1, w, h), new Rectangle(c, c, mid, mid), color);
        }

        /// <summary>
        /// A rounded box with an edge, the shape every panel, slot and button of the screens is made of.
        /// </summary>
        public static void Box(Rectangle area, Color fill, Color edge, int radius = 10, int border = 2)
        {
            radius = Math.Max(1, Math.Min(radius, Math.Min(area.Width, area.Height) / 2));
            if (fill.A > 0) Nine(Fill(radius), area, radius, fill);
            if (edge.A > 0 && border > 0) Nine(Ring(radius * 10 + Math.Min(9, border)), area, radius, edge);
        }

        public static void Rect(Rectangle area, Color color)
        {
            Batch.Draw(Pixel, area, color);
        }

        /// <summary>
        /// A fade from one colour to another, across or down. The two ends of a rounded box keep its colour.
        /// </summary>
        public static void Fade(Rectangle area, Color from, Color to, bool across)
        {
            if (area.Width <= 0 || area.Height <= 0) return;
            Batch.Draw(Pixel, area, from);
            Batch.Draw(across ? RampX : RampY, area, to);
        }

        /// <summary>
        /// A rounded box that fades from one colour to another, like the gold buttons and the bars.
        /// </summary>
        public static void FadeBox(Rectangle area, Color from, Color to, bool across, int radius)
        {
            radius = Math.Max(1, Math.Min(radius, Math.Min(area.Width, area.Height) / 2));
            if (across)
            {
                Box(new Rectangle(area.X, area.Y, radius * 2, area.Height), from, Color.Transparent, radius, 0);
                Box(new Rectangle(area.Right - radius * 2, area.Y, radius * 2, area.Height), to, Color.Transparent, radius, 0);
                Fade(new Rectangle(area.X + radius, area.Y, area.Width - radius * 2, area.Height), from, to, true);
            }
            else
            {
                Box(new Rectangle(area.X, area.Y, area.Width, radius * 2), from, Color.Transparent, radius, 0);
                Box(new Rectangle(area.X, area.Bottom - radius * 2, area.Width, radius * 2), to, Color.Transparent, radius, 0);
                Fade(new Rectangle(area.X, area.Y + radius, area.Width, area.Height - radius * 2), from, to, false);
            }
        }

        public static void Shine(Rectangle area, Color color, int size = 12)
        {
            Nine(Glow, new Rectangle(area.X - size, area.Y - size, area.Width + size * 2, area.Height + size * 2), 16, color);
        }

        /// <summary>
        /// A panel of the screens: dark, rounded, with a gold line along its top.
        /// </summary>
        public static void Panel(Rectangle area, float opacity = 0.93f)
        {
            Box(area, Back * opacity, Edge, 14);
            Fade(new Rectangle(area.X + 16, area.Y + 1, area.Width - 32, 2), Gold, Purple, true);
        }

        /// <summary>
        /// A panel with its title in gold and a line under it. Returns where its inside starts.
        /// </summary>
        public static int TitledPanel(Rectangle area, string title, string right = null)
        {
            Panel(area);
            Title(title, area.X + 20, area.Y + 30);
            if (right != null) TextRight(right, area.Right - 20, area.Y + 30, Dim, 0.78f);
            Rect(new Rectangle(area.X + 16, area.Y + 56, area.Width - 32, 2), Line);
            return area.Y + 66;
        }

        public static void Line_(int x, int y, int width, Color color)
        {
            Rect(new Rectangle(x, y, width, 1), color);
        }

        #endregion

        #region Lettering

        public static Vector2 Measure(string text, float scale)
        {
            return FontAssets.MouseText.Value.MeasureString(text ?? "") * scale;
        }

        public static Vector2 MeasureTitle(string text, float scale)
        {
            return FontAssets.DeathText.Value.MeasureString(text ?? "") * scale;
        }

        /// <summary>
        /// Text in the game's lettering with its dark outline, its middle on the given height.
        /// </summary>
        public static void Text(string text, float x, float middle, Color color, float scale = 0.85f)
        {
            var size = Measure(text, scale);
            Utils.DrawBorderString(Batch, text ?? "", new Vector2((int) x, (int) (middle - size.Y / 2f + 3f * scale)), color, scale);
        }

        /// <summary>
        /// Dark text without the outline, centred, for the gold buttons, where an outline would smudge it.
        /// </summary>
        public static void Plain(string text, float center, float middle, Color color, float scale)
        {
            var size = Measure(text, scale);
            DynamicSpriteFontExtensionMethods.DrawString(Batch, FontAssets.MouseText.Value, text,
                new Vector2((int) (center - size.X / 2f), (int) (middle - size.Y / 2f + 3f * scale)), color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        }

        public static void TextRight(string text, float right, float middle, Color color, float scale = 0.85f)
        {
            Text(text, right - Measure(text, scale).X, middle, color, scale);
        }

        public static void TextCentered(string text, float center, float middle, Color color, float scale = 0.85f)
        {
            Text(text, center - Measure(text, scale).X / 2f, middle, color, scale);
        }

        /// <summary>
        /// The game's big lettering, for titles: gold by default.
        /// </summary>
        public static void Title(string text, float x, float middle, float scale = 0.5f, Color? color = null)
        {
            var size = MeasureTitle(text, scale);
            Utils.DrawBorderStringBig(Batch, text ?? "", new Vector2((int) x, (int) (middle - size.Y / 2f + 4f * scale)), color ?? Gold, scale);
        }

        public static void Small(string text, float x, float y, Color color, float scale = 0.8f)
        {
            Utils.DrawBorderStringFourWay(Batch, FontAssets.ItemStack.Value, text ?? "", (int) x, (int) y, color, Color.Black, Vector2.Zero, scale);
        }

        public static Vector2 MeasureSmall(string text, float scale)
        {
            return FontAssets.ItemStack.Value.MeasureString(text ?? "") * scale;
        }

        public static string Fit(string text, float width, float scale)
        {
            if (Measure(text, scale).X <= width) return text;
            while (text.Length > 1 && Measure(text + "…", scale).X > width) text = text.Substring(0, text.Length - 1);
            return text + "…";
        }

        #endregion

        #region Input

        /// <summary>
        /// The part of the screen being drawn to while a list scrolls; the rest of it can not be clicked.
        /// </summary>
        public static Rectangle? Clip;

        private static Rectangle scissorBefore;

        private static readonly RasterizerState Clipped = new RasterizerState { CullMode = CullMode.None, ScissorTestEnable = true };

        public static void Begin(RasterizerState rasterizer = null)
        {
            Batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None,
                rasterizer ?? RasterizerState.CullCounterClockwise, null, Main.UIScaleMatrix);
        }

        public static void BeginClip(Rectangle area)
        {
            var device = Batch.GraphicsDevice;
            var zoom = Main.UIScale;
            Batch.End();
            scissorBefore = device.ScissorRectangle;
            var left = (int) Math.Floor(area.X * zoom);
            var top = (int) Math.Floor(area.Y * zoom);
            device.ScissorRectangle = Rectangle.Intersect(device.Viewport.Bounds, new Rectangle(left, top,
                (int) Math.Ceiling(area.Right * zoom) - left, (int) Math.Ceiling(area.Bottom * zoom) - top));
            Begin(Clipped);
            Clip = area;
        }

        public static void EndClip()
        {
            Batch.End();
            Batch.GraphicsDevice.ScissorRectangle = scissorBefore;
            Begin();
            Clip = null;
        }

        private static bool menuWasDown = true;

        /// <summary>
        /// At the title, drawn after the game: the mouse in the menu's units and a press told from the mouse itself,
        /// since the game's menu has used and cleared its click by then.
        /// </summary>
        public static void MenuMouse(Action draw)
        {
            var oldX = Main.mouseX;
            var oldY = Main.mouseY;
            var oldRelease = Main.mouseLeftRelease;
            var oldLeft = Main.mouseLeft;
            var down = Main.instance.IsActive && Microsoft.Xna.Framework.Input.Mouse.GetState().LeftButton ==
                       Microsoft.Xna.Framework.Input.ButtonState.Pressed;
            Main.mouseX = (int) (PlayerInput.MouseX / Main.UIScale);
            Main.mouseY = (int) (PlayerInput.MouseY / Main.UIScale);
            Main.mouseLeft = down;
            Main.mouseLeftRelease = !menuWasDown;
            try
            {
                draw();
            }
            finally
            {
                menuWasDown = down;
                Main.mouseX = oldX;
                Main.mouseY = oldY;
                Main.mouseLeftRelease = oldRelease;
                Main.mouseLeft = oldLeft;
            }
        }

        public static bool Over(Rectangle area)
        {
            if (Clip.HasValue && !Clip.Value.Contains(Main.mouseX, Main.mouseY)) return false;
            return !PlayerInput.IgnoreMouseInterface && area.Contains(Main.mouseX, Main.mouseY);
        }

        /// <summary>
        /// Keeps the click from reaching the world under a panel.
        /// </summary>
        public static void Take(Rectangle area)
        {
            if (Over(area)) Main.LocalPlayer.mouseInterface = true;
        }

        public static bool Clicked(Rectangle area)
        {
            if (!Over(area) || !Main.mouseLeft || !Main.mouseLeftRelease) return false;
            Main.mouseLeftRelease = false;
            Terraria.Audio.SoundEngine.PlaySound(12, -1, -1, 1, 1f, 0f);
            return true;
        }

        #endregion

        #region Controls

        /// <summary>
        /// A round-ended label that can be chosen.
        /// </summary>
        public static int ChipWidth(string text, float scale = 0.75f, int pad = 14)
        {
            return (int) Measure(text, scale).X + pad * 2;
        }

        public static bool Chip(Rectangle area, string text, bool on, float scale = 0.75f)
        {
            var hot = Over(area);
            Box(area, on ? new Color(70, 46, 120) : hot ? Raised : Back2, on ? Gold : hot ? Edge : EdgeSoft, area.Height / 2);
            TextCentered(text, area.Center.X, area.Center.Y, on || hot ? Ink : Soft, scale);
            return Clicked(area);
        }

        public static bool Button(Rectangle area, string text, bool main = false, float scale = 0.85f, bool enabled = true)
        {
            var hot = enabled && Over(area);
            var radius = area.Height < 40 ? area.Height / 2 : 12;
            if (main && enabled)
            {
                FadeBox(area, hot ? new Color(255, 228, 130) : new Color(255, 214, 96), GoldDark, false, radius);
                Box(area, Color.Transparent, new Color(120, 70, 10), radius);
                Plain(text, area.Center.X, area.Center.Y, new Color(50, 26, 0), scale);
            }
            else
            {
                Box(area, hot ? Raised : Back2, hot ? Gold : new Color(80, 62, 136), Math.Min(10, radius));
                TextCentered(text, area.Center.X, area.Center.Y, enabled ? Ink : Dim, scale);
            }

            return enabled && Clicked(area);
        }

        public static bool Toggle(Rectangle area, bool on)
        {
            var hot = Over(area);
            Box(area, on ? Purple : new Color(40, 30, 66), on || hot ? Gold : new Color(80, 64, 130), area.Height / 2);
            var knob = area.Height - 8;
            var x = on ? area.Right - 4 - knob : area.X + 4;
            Batch.Draw(Dot, new Rectangle(x, area.Y + 4, knob, knob), on ? new Color(255, 240, 200) : new Color(150, 140, 190));
            return Clicked(area);
        }

        /// <summary>
        /// A field to type a search in. Typing goes through the game's own text input.
        /// </summary>
        public static void SearchBox(Rectangle area, string text, string hint, bool focused)
        {
            Box(area, Field, focused ? Gold : new Color(80, 62, 136), area.Height / 2);
            var cx = area.X + 20;
            var cy = area.Center.Y - 2;
            DrawLoupe(cx, cy, focused ? Gold : new Color(170, 160, 220));
            // While typing, a blinking bar shows where the letters go, even before the first one.
            var caret = focused && Main.GlobalTimeWrappedHourly % 1f < 0.5f ? "|" : "";
            if (string.IsNullOrEmpty(text))
            {
                if (focused) Text(caret, area.X + 38, area.Center.Y, Gold, 0.78f);
                else Text(Fit(hint, area.Width - 50, 0.78f), area.X + 38, area.Center.Y, new Color(130, 120, 175), 0.78f);
            }
            else Text(Fit(text, area.Width - 56, 0.78f) + caret, area.X + 38, area.Center.Y, Ink, 0.78f);
        }

        private static void DrawLoupe(int cx, int cy, Color color)
        {
            Box(new Rectangle(cx - 7, cy - 7, 13, 13), Color.Transparent, color, 6, 2);
            for (var i = 0; i < 5; i++) Rect(new Rectangle(cx + 4 + i, cy + 4 + i, 3, 3), color);
        }

        public static void Bar(Rectangle area, float share, Color from, Color to)
        {
            Box(area, new Color(16, 10, 30) * 0.92f, new Color(10, 6, 20), area.Height / 2);
            share = MathHelper.Clamp(share, 0f, 1f);
            var inner = new Rectangle(area.X + 2, area.Y + 2, area.Width - 4, area.Height - 4);
            var width = Math.Max(inner.Height, (int) (inner.Width * share));
            if (share <= 0f) return;
            FadeBox(new Rectangle(inner.X, inner.Y, width, inner.Height), from, to, true, inner.Height / 2);
            Box(new Rectangle(inner.X + 3, inner.Y + 1, Math.Max(4, width - 6), Math.Max(2, inner.Height / 3)), Color.White * 0.22f,
                Color.Transparent, 2, 0);
        }

        #endregion

        #region Items

        public static Color Rarity(Item item)
        {
            if (item == null || item.IsAir) return EdgeSoft;
            if (item.expert || item.rare == -12) return new Color(Main.DiscoR, Main.DiscoG, Main.DiscoB);
            if (item.rare == -13) return new Color(255, (int) (Main.masterColor * 200f), 0);
            return ItemRarity.GetColor(item.rare);
        }

        /// <summary>
        /// A slot of the screens: its back, the item at the game's own size, and how many. The edge has the item's
        /// rarity colour, gold when chosen.
        /// </summary>
        public static void Slot(Rectangle area, Item item, bool chosen = false, int number = -1, bool faded = false, bool showRarity = true)
        {
            var hot = Over(area);
            if (chosen) Shine(area, Gold * 0.45f, 10);
            var rare = item != null && !item.IsAir && item.rare > 0 && showRarity;
            Box(area, (chosen ? Raised : hot ? new Color(44, 32, 80) : new Color(30, 22, 56)) * (faded ? 0.7f : 0.93f), Color.Transparent, 8, 0);

            if (chosen) Box(area, Color.Transparent, Gold, 8, 3);
            else if (rare)
            {
                var color = Rarity(item);
                Box(area, Color.Transparent, color * 0.55f, 8, 2);
                Rect(new Rectangle(area.X + 8, area.Bottom - 4, area.Width - 16, 2), color);
            }
            else Box(area, Color.Transparent, hot ? Edge : new Color(70, 54, 118), 8, 2);

            if (item != null && !item.IsAir)
            {
                if (item.favorited) Box(new Rectangle(area.X + 3, area.Y + 3, area.Width - 6, area.Height - 6), Color.Transparent, Gold * 0.6f, 6, 1);
                var limit = area.Width - 18f;
                TranscendPlugins.Shared.Content.Relics.DrawIcon(item, 0, Batch, area.Center.ToVector2(), 1f, limit, Color.White, faded ? 0.5f : 1f);
                if (item.stack > 1)
                {
                    var stack = item.stack.ToString();
                    var size = MeasureSmall(stack, 0.8f);
                    Small(stack, area.Right - 5 - size.X, area.Bottom - 4 - size.Y * 0.8f, Color.White, 0.8f);
                }
            }

            if (number >= 0) Small(number.ToString(), area.X + 6, area.Y + 3, chosen ? Gold : new Color(230, 225, 255), 0.75f);
        }

        #endregion

        #region Pictures

        private static readonly Dictionary<Asset<Texture2D>, Texture2D> swapped = new Dictionary<Asset<Texture2D>, Texture2D>();

        /// <summary>
        /// Puts a picture of the Zênite's in place of one of the game's while <paramref name="on"/>, the same size, and
        /// gives the game's back after.
        /// </summary>
        public static void Swap(Asset<Texture2D> asset, bool on, Func<int, int, Texture2D> make)
        {
            if (asset == null || !asset.IsLoaded) return;

            Texture2D original;
            var done = swapped.TryGetValue(asset, out original);
            if (on && !done)
            {
                original = asset.Value;
                swapped[asset] = original;
                AssetValue.Set(asset, make(original.Width, original.Height));
            }
            else if (!on && done)
            {
                AssetValue.Set(asset, original);
                swapped.Remove(asset);
            }
        }

        /// <summary>
        /// One of the game's pictures with its blues turned into the Zênite's purples while <paramref name="on"/>; its
        /// shape and every other colour stay as they are.
        /// </summary>
        public static void Tint(Asset<Texture2D> asset, bool on)
        {
            Swap(asset, on, (width, height) => Purpled(asset.Value));
        }

        private static Texture2D Purpled(Texture2D original)
        {
            var data = new Color[original.Width * original.Height];
            original.GetData(data);
            for (var i = 0; i < data.Length; i++)
            {
                var c = data[i];
                if (c.A == 0) continue;

                float r = c.R / 255f, g = c.G / 255f, b = c.B / 255f;
                var max = Math.Max(r, Math.Max(g, b));
                var min = Math.Min(r, Math.Min(g, b));
                var delta = max - min;
                if (max <= 0f || delta / max < 0.12f || max != b) continue;

                var hue = 60f * ((r - g) / delta) + 240f;
                if (hue < 185f || hue > 255f) continue;

                // Blue to purple, a little apart where the game's blues were apart.
                hue = 262f + (hue - 222f) * 0.3f;
                var saturation = delta / max;
                data[i] = FromHsv(hue, Math.Min(1f, saturation * 1.05f), max, c.A);
            }

            var texture = new Texture2D(Main.instance.GraphicsDevice, original.Width, original.Height);
            texture.SetData(data);
            return texture;
        }

        private static Color FromHsv(float hue, float saturation, float value, byte alpha)
        {
            var h = (hue % 360f) / 60f;
            var i = (int) Math.Floor(h);
            var f = h - i;
            var p = value * (1f - saturation);
            var q = value * (1f - saturation * f);
            var t = value * (1f - saturation * (1f - f));
            float r, g, b;
            switch (i)
            {
                case 0: r = value; g = t; b = p; break;
                case 1: r = q; g = value; b = p; break;
                case 2: r = p; g = value; b = t; break;
                case 3: r = p; g = q; b = value; break;
                case 4: r = t; g = p; b = value; break;
                default: r = value; g = p; b = q; break;
            }

            return new Color((int) (r * 255), (int) (g * 255), (int) (b * 255), alpha);
        }

        /// <summary>
        /// A rounded shape the size of a picture, in white to be tinted, filled or as a ring <paramref name="ring"/>
        /// pixels thick, with soft edges.
        /// </summary>
        public static Texture2D Rounded(int width, int height, int radius, int ring, Color inside, Color edge)
        {
            var texture = new Texture2D(Main.instance.GraphicsDevice, width, height);
            var data = new Color[width * height];
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    var px = x + 0.5f;
                    var py = y + 0.5f;
                    var cx = Math.Max(radius, Math.Min(width - radius, px));
                    var cy = Math.Max(radius, Math.Min(height - radius, py));
                    var d = (float) Math.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
                    var outer = MathHelper.Clamp(radius - d + 0.5f, 0f, 1f);
                    if (outer <= 0f) continue;

                    // How far in from the edge, the straight sides included.
                    var depth = Math.Min(Math.Min(px, width - px), Math.Min(py, height - py));
                    if (d > 0f) depth = Math.Min(depth, radius - d);
                    var onEdge = ring > 0 ? MathHelper.Clamp(ring - depth + 0.5f, 0f, 1f) : 0f;
                    var color = Color.Lerp(inside, edge, onEdge);
                    data[y * width + x] = color * outer;
                }

            texture.SetData(data);
            return texture;
        }

        public static Texture2D PanelFill(int width, int height)
        {
            return Rounded(28, 28, 10, 0, Color.White, Color.White);
        }

        public static Texture2D PanelRing(int width, int height)
        {
            return Rounded(28, 28, 10, 2, Color.Transparent, Color.White);
        }

        public static Texture2D Track(int width, int height)
        {
            return Rounded(width, height, Math.Min(width / 2, 6), 2, new Color(22, 16, 42), new Color(80, 62, 136));
        }

        public static Texture2D Handle(int width, int height)
        {
            return Rounded(width, height, Math.Min(width / 2, 6), 2, new Color(140, 100, 230), Gold);
        }

        /// <summary>
        /// A rounded bar in the screens' colours, bright enough for the game's own dimming tint to leave it purple.
        /// </summary>
        public static Texture2D Bar(int width, int height)
        {
            var texture = new Texture2D(Main.instance.GraphicsDevice, width, height);
            var data = new Color[width * height];
            var radius = Math.Min(10, height / 2);
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    var cx = x < radius ? radius - 0.5f : x >= width - radius ? width - radius - 0.5f : x;
                    var cy = y < radius ? radius - 0.5f : y >= height - radius ? height - radius - 0.5f : y;
                    var d = Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    if (d > radius) continue;
                    var edge = d > radius - 2 || x < 2 || y < 2 || x >= width - 2 || y >= height - 2;
                    data[y * width + x] = edge ? new Color(255, 206, 72) : new Color(90, 62, 160);
                }

            texture.SetData(data);
            return texture;
        }

        private static readonly Dictionary<string, Asset<Texture2D>> pictures = new Dictionary<string, Asset<Texture2D>>();

        public static Texture2D Picture(string path)
        {
            Asset<Texture2D> asset;
            if (!pictures.TryGetValue(path, out asset))
            {
                asset = Main.Assets.Request<Texture2D>(path, AssetRequestMode.ImmediateLoad);
                pictures[path] = asset;
            }

            return asset.Value;
        }

        /// <summary>
        /// One of the Bestiary's little pictures of biomes, times and events.
        /// </summary>
        public static void Tag(int column, int row, Vector2 center, float scale = 1f)
        {
            var sheet = Picture("Images/UI/Bestiary/Icon_Tags_Shadow");
            Batch.Draw(sheet, center, new Rectangle(column * 30, row * 30, 30, 30), Color.White, 0f, new Vector2(15f, 15f), scale, SpriteEffects.None, 0f);
        }

        public static void Draw(Texture2D texture, Vector2 center, Rectangle? frame = null, float scale = 1f, Color? color = null)
        {
            var source = frame ?? texture.Bounds;
            Batch.Draw(texture, center, source, color ?? Color.White, 0f, new Vector2(source.Width / 2f, source.Height / 2f), scale, SpriteEffects.None, 0f);
        }

        #endregion
    }
}
