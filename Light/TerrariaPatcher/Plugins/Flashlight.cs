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
        [SettingDescription("Whether there is a light at the cursor.")]
        private static readonly Setting<bool> OnCursor = true;

        [SettingRange(10, 500)]
        [SettingDescription("How bright the light at the cursor is, in percent.")]
        private static readonly Setting<int> CursorStrength = 100;

        [SettingRange(1, 40)]
        [SettingDescription("How far the light at the cursor reaches, in blocks.")]
        private static readonly Setting<int> CursorSize = 1;

        [SettingDescription("Whether there is a light around you.")]
        private static readonly Setting<bool> OnPlayer = false;

        [SettingRange(10, 500)]
        [SettingDescription("How bright the light around you is, in percent.")]
        private static readonly Setting<int> PlayerStrength = 100;

        [SettingRange(1, 40)]
        [SettingDescription("How far the light around you reaches, in blocks.")]
        private static readonly Setting<int> PlayerSize = 6;

        public Flashlight() : base(false, Keys.None)
        { }

        public void OnPlayerUpdate(Player player)
        {
            if (!Enabled || player.whoAmI != Main.myPlayer || Main.dedServ) return;

            if (OnCursor) Shine(Main.MouseWorld, CursorStrength, CursorSize);
            if (OnPlayer) Shine(player.Center, PlayerStrength, PlayerSize);
        }

        /// <summary>
        /// Lights a round patch. One light only reaches a few blocks however bright it is, so a larger patch is
        /// lit by several, spaced out so that they still blend into one.
        /// </summary>
        private static void Shine(Vector2 center, int strength, int size)
        {
            var bright = Math.Max(10, Math.Min(strength, 500)) / 100f;
            var radius = Math.Max(1, Math.Min(size, 40)) - 1;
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
