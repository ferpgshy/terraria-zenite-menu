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
    /// The colours of the menu.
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

        private Theme(string id, string name, int accent, int soft, int onAccent, int back, int card, int control,
            int raised, int line, int text, int dim)
        {
            Id = id;
            Name = name;
            Accent = Rgb(accent);
            Soft = Rgb(soft);
            OnAccent = Rgb(onAccent);
            Back = Rgb(back);
            Card = Rgb(card);
            Control = Rgb(control);
            Raised = Rgb(raised);
            Line = Rgb(line);
            Text = Rgb(text);
            Dim = Rgb(dim);
        }

        private static Color Rgb(int value)
        {
            return new Color((value >> 16) & 255, (value >> 8) & 255, value & 255);
        }

        public static readonly Theme[] All =
        {
            new Theme("carmesim", "Carmesim", 0xf4566a, 0xffb3bd, 0x2b0007, 0x190f13, 0x23161b, 0x301e25, 0x432a33,
                0x573742, 0xf8ebee, 0xc29fa8),
            new Theme("solar", "Solar", 0xff9838, 0xffd08a, 0x2c1500, 0x18120d, 0x231a13, 0x31251a, 0x443425,
                0x594532, 0xf9efe4, 0xc3ab93),
            new Theme("vortice", "Vórtice", 0x2fd3a8, 0xa3f0da, 0x00261c, 0x0c1716, 0x122220, 0x1a302d, 0x25433e,
                0x335852, 0xe6f5f1, 0x93b8b0),
            new Theme("nebulosa", "Nebulosa", 0xee6fd6, 0xffc4f1, 0x2c0025, 0x160f1c, 0x201628, 0x2d2037, 0x402d4e,
                0x543c66, 0xf6ecfa, 0xb9a2c6),
            new Theme("estelar", "Estelar", 0x4db5ff, 0xb0deff, 0x001d33, 0x0c131f, 0x121c2c, 0x1b293e, 0x273a56,
                0x364e70, 0xe9f2fc, 0x97adc9)
        };

        private static Theme now;

        public static Theme Now
        {
            get
            {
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
