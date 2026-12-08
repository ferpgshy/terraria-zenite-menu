using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;

namespace MrBlueSLPlugins
{
    [PluginDescription("Shines a light at your cursor, around yourself, or both, each with its own strength and size.")]
    public class Flashlight : PluginBase, IPluginPlayerUpdate
    {
#if LIGHT
        // In the light version a light is never brighter than a torch on each block, nor much bigger than a few.
        private const int MostStrength = 100;
        private const int MostSize = 4;
#else
        private const int MostStrength = 500;
        private const int MostSize = 40;
        private const int DefaultPlayerSize = 6;
#endif

        [SettingDescription("Whether there is a light at the cursor.")]
        private static readonly Setting<bool> OnCursor = true;

        [SettingRange(10, MostStrength)]
        [SettingDescription("How bright the light at the cursor is, in percent.")]
        private static readonly Setting<int> CursorStrength = 100;

        [SettingRange(1, MostSize)]
        [SettingDescription("How far the light at the cursor reaches, in blocks.")]
        private static readonly Setting<int> CursorSize = 1;

#if !LIGHT
        // The light around the player is not in the light version.
        [SettingDescription("Whether there is a light around you.")]
        private static readonly Setting<bool> OnPlayer = false;

        [SettingRange(10, MostStrength)]
        [SettingDescription("How bright the light around you is, in percent.")]
        private static readonly Setting<int> PlayerStrength = 100;

        [SettingRange(1, MostSize)]
        [SettingDescription("How far the light around you reaches, in blocks.")]
        private static readonly Setting<int> PlayerSize = DefaultPlayerSize;
#endif

        public Flashlight() : base(false, Keys.None)
        { }

        public void OnPlayerUpdate(Player player)
        {
            if (!Enabled || player.whoAmI != Main.myPlayer || Main.dedServ) return;

            if (OnCursor) Shine(Main.MouseWorld, CursorStrength, CursorSize);
#if !LIGHT
            if (OnPlayer && !TranscendPlugins.Shared.Edition.Legit) Shine(player.Center, PlayerStrength, PlayerSize);
#endif
        }

        /// <summary>
        /// Lights a round patch. One light only reaches a few blocks however bright it is, so a larger patch is
        /// lit by several, spaced out so that they still blend into one.
        /// </summary>
        private static void Shine(Vector2 center, int strength, int size)
        {
            // A value saved by the full version is held to this version's limits.
            var bright = Math.Max(10, Math.Min(strength, MostStrength)) / 100f;
            var radius = Math.Max(1, Math.Min(size, MostSize)) - 1;
            var middle = center.ToTileCoordinates();

            if (radius == 0)
            {
                Lighting.AddLight(middle.X, middle.Y, bright, bright, bright);
                return;
            }

            var step = radius < 6 ? 1 : radius < 16 ? 2 : 3;

            for (var x = -radius; x <= radius; x += step)
            {
                for (var y = -radius; y <= radius; y += step)
                {
                    if (x * x + y * y > radius * radius) continue;

                    // A little dimmer towards the edge, so the patch fades out rather than ending in a wall of light.
                    var fade = 1f - 0.5f * (float) Math.Sqrt(x * x + y * y) / radius;
                    var light = bright * fade;

                    Lighting.AddLight(middle.X + x, middle.Y + y, light, light, light);
                }
            }
        }
    }
}
