using System;
using Microsoft.Xna.Framework;
using PluginLoader;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// What the menu remembers that is not a plugin's setting: its colour, favourites, own keys and profiles. Kept
    /// in a file of its own, so that Plugins.ini only ever holds what the plugins put there.
    /// </summary>
    public static class MenuStore
    {
        /// <summary>
        /// Big enough for the longest list a plugin saves.
        /// </summary>
        private const int MaxLength = 8192;

        private static readonly string path = Environment.CurrentDirectory + "\\ZeniteMenu.ini";

        public static string Read(string section, string key, string fallback)
        {
            return IniAPI.ReadIni(section, key, fallback, MaxLength, path);
        }

        public static void Write(string section, string key, string value)
        {
            IniAPI.WriteIni(section, key, value, path);
        }
    }

    /// <summary>
    /// The colours of the menu. Each edition has a look of its own, drawn from the game: the Full is the celestial
    /// one, gold over the night sky, with the colours of the four pillars; the Light is the builder's, the blue of the
    /// game's own panels in a wooden frame, with the colours of the surface biomes.
    /// </summary>
    public sealed class Theme
    {
        public readonly string Id;
        public readonly string Name;

        public readonly Color Accent;

        /// <summary>
        /// A lighter accent, for text on the dark backgrounds.
        /// </summary>
        public readonly Color Soft;

        /// <summary>
        /// Text drawn on top of the accent.
        /// </summary>
        public readonly Color OnAccent;

        public readonly Color Back;
        public readonly Color Card;
        public readonly Color Control;
        public readonly Color Raised;
        public readonly Color Line;
        public readonly Color Text;
        public readonly Color Dim;

        /// <summary>
        /// The frame around the menu: gold in the Full, wood in the Light.
        /// </summary>
        public readonly Color Frame;

        /// <summary>
        /// The thin dark edge around the frame.
        /// </summary>
        public readonly Color FrameEdge;

        /// <summary>
        /// A tab that is not chosen, and the box a key is shown in.
        /// </summary>
        public readonly Color Tab;

        public readonly Color Button;
        public readonly Color ButtonRim;

        /// <summary>
        /// One colour of a look, with only the accent changed.
        /// </summary>
        private Theme(string id, string name, int accent, int soft, int onAccent, Theme look)
        {
            Id = id;
            Name = name;
            Accent = Rgb(accent);
            Soft = Rgb(soft);
            OnAccent = Rgb(onAccent);
            Back = look.Back;
            Card = look.Card;
            Control = look.Control;
            Raised = look.Raised;
            Line = look.Line;
            Text = look.Text;
            Dim = look.Dim;
            Frame = look.Frame;
            FrameEdge = look.FrameEdge;
            Tab = look.Tab;
            Button = look.Button;
            ButtonRim = look.ButtonRim;
        }

        private Theme(string id, string name, int accent, int soft, int onAccent, int[] look)
        {
            Id = id;
            Name = name;
            Accent = Rgb(accent);
            Soft = Rgb(soft);
            OnAccent = Rgb(onAccent);
            Back = Rgb(look[0]);
            Card = Rgb(look[1]);
            Control = Rgb(look[2]);
            Raised = Rgb(look[3]);
            Line = Rgb(look[4]);
            Text = Rgb(look[5]);
            Dim = Rgb(look[6]);
            Frame = Rgb(look[7]);
            FrameEdge = Rgb(look[8]);
            Tab = Rgb(look[9]);
            Button = Rgb(look[10]);
            ButtonRim = Rgb(look[11]);
        }

        private static Color Rgb(int value)
        {
            return new Color((value >> 16) & 255, (value >> 8) & 255, value & 255);
        }

        // Each look, in order: back, card, control, raised, line, text, dim, frame, frame edge, tab, button, button rim.

#if LIGHT
        /// <summary>
        /// The game's blue panels in a wooden frame. Only the accent changes from one colour to the next.
        /// </summary>
        private static readonly Theme Builder = new Theme("floresta", "Floresta", 0x5fae3a, 0x9be05a, 0x0f2a05,
            new[]
            {
                0x3f5297, 0x2f3f7a, 0x3a4c8e, 0x4b62b0, 0x25336a, 0xffffff, 0xb8c4ee, 0x7a4f24, 0x3d2710, 0x5a3d1e,
                0x9a6a35, 0xf0c060
            });

        public static readonly Theme[] All =
        {
            Builder,
            new Theme("neve", "Neve", 0x4fb8e8, 0xaee6ff, 0x002033, Builder),
            new Theme("deserto", "Deserto", 0xe0a82e, 0xffd77a, 0x2e1c00, Builder),
            new Theme("sakura", "Sakura", 0xe86b9c, 0xffc2da, 0x3a0b1c, Builder)
        };
#else
        /// <summary>
        /// The night sky in a gold frame. Only the accent changes: gold, or one of the four celestial pillars.
        /// </summary>
        private static readonly Theme Divine = new Theme("divino", "Divino", 0xc9a227, 0xffe76a, 0x2a1c00,
            new[]
            {
                0x120f2b, 0x1a1640, 0x241d55, 0x2f2470, 0x4a3f8f, 0xf4f0ff, 0xa99fe0, 0xd4a92a, 0x5c4610, 0x1c1840,
                0x2f2470, 0xd4a92a
            });

        public static readonly Theme[] All =
        {
            Divine,
            new Theme("solar", "Solar", 0xff7a1a, 0xffc08a, 0x2c1100, Divine),
            new Theme("vortice", "Vórtice", 0x2fd6c3, 0xa3f0e4, 0x00261f, Divine),
            new Theme("nebulosa", "Nebulosa", 0xff5ad1, 0xffc4f1, 0x2c0025, Divine),
            new Theme("estelar", "Estelar", 0x6fb6ff, 0xc4e2ff, 0x001d33, Divine)
        };

#endif

        /// <summary>
        /// The four celestial pillars: Solar, Vortex, Nebula and Stardust.
        /// </summary>
        public static readonly Color[] Pillars =
        {
            new Color(255, 122, 26), new Color(47, 214, 195), new Color(255, 90, 209), new Color(111, 182, 255)
        };

        /// <summary>
        /// The look of the Zênite's game screens: dark purple, gold and purple. Used in a world while they are on,
        /// in both editions.
        /// </summary>
        private static readonly Theme Zenite = new Theme("zenite", "Zênite", 0x7854c8, 0xffce48, 0xffffff,
            new[]
            {
                0x16102a, 0x120c22, 0x1c1434, 0x34265c, 0x3c2c68, 0xffffff, 0x968cbe, 0xffce48, 0x5c4296, 0x0e0a1c,
                0x22183e, 0x503e88
            });

        private static Theme now;

        public static Theme Now
        {
            get
            {
                if (Lettering.GameFont) return Zenite;
                if (now != null) return now;

                var saved = MenuStore.Read("Menu", "Cor", All[0].Id);
                now = Array.Find(All, theme => theme.Id == saved) ?? All[0];

                return now;
            }
        }

        public static void Use(Theme theme)
        {
            now = theme;
            MenuStore.Write("Menu", "Cor", theme.Id);
        }
    }
}
