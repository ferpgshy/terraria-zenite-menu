using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.Graphics.Effects;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// The title screen's sky: from the deep night at the zenith down to a golden dusk, with stars, drawn by the
    /// game behind its hills and trees as any of its skies, and the hills tinted to match.
    /// </summary>
    public sealed class TitleSky : CustomSky
    {
        public const string Name = "ZeniteTitle";

        private static readonly Color[] Stops =
        {
            new Color(8, 6, 26), new Color(22, 12, 52), new Color(40, 20, 84), new Color(78, 34, 118), new Color(150, 64, 128),
            new Color(214, 112, 112), new Color(255, 172, 96)
        };

        private static readonly Color Dusk = new Color(128, 92, 186);

        private bool active, leaving;
        private float opacity;
        private readonly Vector2[] stars = new Vector2[220];
        private readonly float[] twinkle = new float[220];

        public TitleSky()
        {
            var random = new Random(7);
            for (var i = 0; i < stars.Length; i++)
            {
                stars[i] = new Vector2((float) random.NextDouble(), (float) Math.Pow(random.NextDouble(), 1.4) * 0.6f);
                twinkle[i] = (float) random.NextDouble() * 6.28f;
            }
        }

        /// <summary>
        /// Puts the sky in the game's list, once.
        /// </summary>
        public static void Register()
        {
            if (SkyManager.Instance == null || SkyManager.Instance[Name] != null) return;
            SkyManager.Instance[Name] = new TitleSky();
        }

        public override void OnLoad()
        {
        }

        public override void Update(GameTime gameTime)
        {
            var step = (float) gameTime.ElapsedGameTime.TotalSeconds;
            if (leaving)
            {
                opacity -= step * 1.5f;
                if (opacity > 0f) return;

                opacity = 0f;
                active = false;
                return;
            }

            opacity = Math.Min(1f, opacity + step * 1.2f);
        }

        public override void Draw(SpriteBatch spriteBatch, float minDepth, float maxDepth)
        {
            if (opacity <= 0f) return;

            // Last, over the nearest hills and trees: the dusk coming down, so the title reads well over them, and the
            // panel behind the game's own words.
            if (minDepth == float.MinValue)
            {
                Veil(spriteBatch);
                if (Backdrop.Width > 0) GameLook.Panel(OnScreen(spriteBatch, Backdrop), new Color(33, 43, 79) * 0.88f, new Color(20, 20, 40));
            }

            // First, as far back as there is: the sky.
            if (maxDepth != float.MaxValue) return;

            var pixel = TextureAssets.MagicPixel.Value;
            var width = Main.screenWidth + 200;
            var height = Main.screenHeight + 200;
            const int bands = 90;
            var band = height / (float) bands;

            for (var i = 0; i < bands; i++)
            {
                var place = i / (float) (bands - 1) * (Stops.Length - 1);
                var from = (int) Math.Floor(place);
                var to = Math.Min(Stops.Length - 1, from + 1);
                var color = Color.Lerp(Stops[from], Stops[to], place - from);
                var y0 = (int) Math.Round(-100 + i * band);
                var y1 = (int) Math.Round(-100 + (i + 1) * band);
                spriteBatch.Draw(pixel, new Rectangle(-100, y0, width, y1 - y0), color * opacity);
            }

            var time = (float) Main.GlobalTimeWrappedHourly;
            for (var i = 0; i < stars.Length; i++)
            {
                var light = 0.55f + 0.45f * (float) Math.Sin(time * 1.7f + twinkle[i]);
                var size = i % 9 == 0 ? 4 : 2;
                var at = new Vector2(stars[i].X * Main.screenWidth, stars[i].Y * Main.screenHeight);
                var fade = 1f - stars[i].Y / 0.62f;
                spriteBatch.Draw(pixel, new Rectangle((int) at.X, (int) at.Y, size, size), new Color(235, 232, 255) * (light * fade * opacity));
            }
        }

        private static readonly Color VeilColor = new Color(34, 14, 60);

        /// <summary>
        /// A panel drawn behind what the game draws as words, such as its settings, in the screen's pixels; empty for
        /// none. Set on every update.
        /// </summary>
        public static Rectangle Backdrop;

        private static readonly System.Reflection.FieldInfo Transform =
            typeof(SpriteBatch).GetField("transformMatrix", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        /// <summary>
        /// The background is drawn through the camera's own scaling; a place on the screen is turned into the place
        /// to draw at, so the panel lands where the game's words are.
        /// </summary>
        private static Rectangle OnScreen(SpriteBatch spriteBatch, Rectangle area)
        {
            if (Transform == null) return area;

            var matrix = (Matrix) Transform.GetValue(spriteBatch);
            var inverse = Matrix.Invert(matrix);
            var from = Vector2.Transform(new Vector2(area.X, area.Y), inverse);
            var to = Vector2.Transform(new Vector2(area.Right, area.Bottom), inverse);
            return new Rectangle((int) from.X, (int) from.Y, (int) (to.X - from.X), (int) (to.Y - from.Y));
        }

        private void Veil(SpriteBatch spriteBatch)
        {
            // One row of pixels at a time, each drawn once, so no two overlap into a darker line.
            var pixel = TextureAssets.MagicPixel.Value;
            var fadeIn = (int) (Main.screenHeight * 0.06f);
            var top = (int) (Main.screenHeight * 0.22f);
            var bottom = Main.screenHeight + 100;
            for (var y = top - fadeIn; y < bottom; y += 2)
            {
                var alpha = y < top ? 0.28f * (y - (top - fadeIn)) / fadeIn : 0.28f + 0.42f * (y - top) / (float) (bottom - top);
                spriteBatch.Draw(pixel, new Rectangle(-100, y, Main.screenWidth + 200, 2), VeilColor * (alpha * opacity));
            }
        }

        /// <summary>
        /// The hills and trees in the colours of the dusk.
        /// </summary>
        public override Color OnTileColor(Color inColor)
        {
            return Color.Lerp(inColor, Dusk, 0.6f * opacity);
        }

        public override float GetCloudAlpha()
        {
            return 1f - 0.6f * opacity;
        }

        public override void Activate(Vector2 position, params object[] args)
        {
            active = true;
            leaving = false;
        }

        public override void Deactivate(params object[] args)
        {
            leaving = true;
        }

        public override void Reset()
        {
            active = false;
            leaving = false;
            opacity = 0f;
        }

        public override bool IsActive()
        {
            return active;
        }
    }
}
