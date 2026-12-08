using System;
using System.Globalization;
using Terraria;
using TranscendPlugins.Shared.UI;

namespace TranscendPlugins.Shared.World
{
    /// <summary>
    /// The Zênite's own difficulties. The game saves only its four modes in a world, and has a strength for each
    /// (Journey 0.5, Classic 1, Expert 2, Master 3) that sets enemy life, damage, knockback, money and more, with
    /// a fifth, Legendary, at 4. A Zênite world is saved in one of the four, and its strength is kept here, by the
    /// world's id, and used while it is played alone or hosted with the plugins.
    /// </summary>
    public static class WorldModes
    {
        public sealed class Mode
        {
            public string Name;

            /// <summary>
            /// The game's mode the world is saved in: 0 Classic, 1 Expert, 2 Master, 3 Journey.
            /// </summary>
            public int Base;

            /// <summary>
            /// The strength used instead, or null for the game's own.
            /// </summary>
            public float? Strength;

            public string About;
        }

        public const int Journey = 0, Calm = 1, Classic = 2, Expert = 3, Master = 4, Legendary = 5;

        public static readonly Mode[] All =
        {
            new Mode { Name = "Jornada", Base = 3, About = null },
            new Mode
            {
                Name = "Tranquilo", Base = 0, Strength = 0.75f,
                About = "Tranquilo (Zênite): o Clássico mais leve, com inimigos com 75% da vida e do dano. A força vale no solo; " +
                        "online, quem decide é o servidor."
            },
            new Mode { Name = "Clássico", Base = 0, About = null },
            new Mode { Name = "Perito", Base = 1, About = null },
            new Mode { Name = "Mestre", Base = 2, About = null },
            new Mode
            {
                Name = "Lendário", Base = 2, Strength = 4f,
                About = "Lendário (Zênite): o Mestre com a força Lendária escondida do jogo, inimigos com 4× a vida e mais dano. " +
                        "A força vale no solo; online, quem decide é o servidor."
            }
        };

        private const string Section = "ModoMundo";

        private static Guid lastWorld;
        private static float? lastStrength;
        private static uint readAt;

        public static void Remember(Guid world, int mode)
        {
            var strength = All[mode].Strength;
            MenuStore.Write(Section, world.ToString("N"),
                strength.HasValue ? strength.Value.ToString(CultureInfo.InvariantCulture) + "|" + mode : null);
            lastWorld = Guid.Empty;
        }

        /// <summary>
        /// The strength of the world being played, if it is a Zênite one.
        /// </summary>
        public static float? Strength()
        {
            var data = Main.ActiveWorldFileData;
            if (Main.gameMenu || data == null || data.UniqueId == Guid.Empty) return null;

            if (data.UniqueId == lastWorld && Main.GameUpdateCount - readAt < 600) return lastStrength;

            lastWorld = data.UniqueId;
            readAt = Main.GameUpdateCount;
            lastStrength = null;

            var saved = MenuStore.Read(Section, data.UniqueId.ToString("N"), "");
            float strength;
            var bar = saved.IndexOf('|');
            if (bar > 0 && float.TryParse(saved.Substring(0, bar), NumberStyles.Float, CultureInfo.InvariantCulture, out strength))
                lastStrength = Math.Max(0.5f, Math.Min(strength, 4f));

            return lastStrength;
        }

        /// <summary>
        /// The name of the Zênite mode of the world being played, if any.
        /// </summary>
        public static string NameOfThisWorld()
        {
            var data = Main.ActiveWorldFileData;
            if (data == null) return null;

            var mode = ModeOf(data.UniqueId);
            return mode < 0 ? null : All[mode].Name;
        }

        /// <summary>
        /// The Zênite mode a world was made in, or -1 for the game's own.
        /// </summary>
        public static int ModeOf(Guid world)
        {
            var saved = MenuStore.Read(Section, world.ToString("N"), "");
            int mode;
            var bar = saved.IndexOf('|');
            return bar > 0 && int.TryParse(saved.Substring(bar + 1), out mode) && mode >= 0 && mode < All.Length ? mode : -1;
        }

        private const string EvilSection = "MalMundo";

        /// <summary>
        /// The evil chosen for a world made on the Zênite's screen, by name, kept for its card in the world list.
        /// </summary>
        public static void RememberEvil(Guid world, string name)
        {
            MenuStore.Write(EvilSection, world.ToString("N"), name);
        }

        public static string EvilOf(Guid world)
        {
            var name = MenuStore.Read(EvilSection, world.ToString("N"), "");
            return name.Length == 0 ? null : name;
        }
    }
}
