using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// The list of what is on, shown over the game.
    /// </summary>
    public static class Hud
    {
        private const int Margin = 16;

        /// <summary>
        /// Room left at the bottom of the screen, where the game shows how far along an invasion is.
        /// </summary>
        private const int BottomMargin = 170;

        private const int MostRows = 12;

        private static bool? visible;
        private static bool? onLeft;

        public static bool Visible
        {
            get { return Read(ref visible, "Lista", true); }
            set { Write(ref visible, "Lista", value); }
        }

        public static bool OnLeft
        {
            get { return Read(ref onLeft, "ListaNaEsquerda", false); }
            set { Write(ref onLeft, "ListaNaEsquerda", value); }
        }

        private static bool Read(ref bool? value, string key, bool fallback)
        {
            if (!value.HasValue) value = MenuStore.Read("Menu", key, fallback ? "1" : "0") == "1";

            return value.Value;
        }

        private static void Write(ref bool? value, string key, bool now)
        {
            value = now;
            MenuStore.Write("Menu", key, now ? "1" : "0");
        }

        /// <summary>
        /// Draws the list, unless the game is using that part of the screen.
        /// </summary>
        /// <param name="window">Where the menu is, or an empty rectangle while it is closed.</param>
        public static void Draw(Rectangle window)
        {
            if (!Visible || Main.gameMenu || Main.hideUI || Main.mapFullscreen || Main.playerInventory) return;

            // There is only room for some, so the ones that can cause trouble go first.
            var active = FeatureList.Active()
                .OrderByDescending(feature => feature.Urgent || feature.Note == Note.Careful).ToList();

            if (active.Count == 0) return;

            var rows = new List<string>();
            foreach (var feature in active.Take(MostRows)) rows.Add(feature.Name);

            if (active.Count > MostRows) rows.Add("e mais " + (active.Count - MostRows));

            // The Zênite's HUD folds the list into one card under the minimap.
            if (Game.GameHud.On)
            {
                if (!window.Contains(Main.mouseX, Main.mouseY)) Game.GameHud.FeaturesCard(rows, active.Count);
                return;
            }

            var title = active.Count == 1 ? "1 ligado" : active.Count + " ligados";
            var rowHeight = Lettering.Small.Height + 3;
            var titleHeight = Lettering.Name.Height + 4;

            var widest = rows.Max(row => Lettering.Small.Measure(row));
            var width = (int) Math.Ceiling(Math.Max(widest, Lettering.Name.Measure(title))) + 16;
            var height = titleHeight + rows.Count * rowHeight;

            var left = OnLeft;
            var y = Math.Max(0, Main.screenHeight - BottomMargin - height);
            var whole = new Rectangle(left ? Margin : Main.screenWidth - Margin - width, y, width, height);

            // The lines the game writes under the map, for the information accessories, are on the right too. The
            // list goes under them, or to the left when there is no room there.
            var info = InfoLines();

            if (!left && whole.Intersects(info))
            {
                if (info.Bottom + 6 + height <= Main.screenHeight - 8) y = info.Bottom + 6;
                else left = true;

                whole = new Rectangle(left ? Margin : Main.screenWidth - Margin - width, y, width, height);
            }

            if (whole.Intersects(window)) return;

            DrawRow(title, y, titleHeight, Lettering.Name, Theme.Now.Accent, Theme.Now.OnAccent, left);

            for (var i = 0; i < rows.Count; i++)
                DrawRow(rows[i], y + titleHeight + i * rowHeight, rowHeight, Lettering.Small, new Color(0, 0, 0, 160),
                    Theme.Now.Soft, left);
        }

        /// <summary>
        /// Where the game wrote the lines of the information accessories this frame, worked out the way it places
        /// them with the inventory closed. Empty when there are none.
        /// </summary>
        private static Rectangle InfoLines()
        {
            var count = Terraria.UI.Gamepad.UILinkPointNavigator.Shortcuts.INFOACCCOUNT;
            if (count <= 0) return Rectangle.Empty;

            var x = Main.screenWidth - 280;
            var top = -32 + (Main.mapStyle == 1 && Main.mapEnabled ? 261 : 0) + 74 + 48;
            var line = Main.screenHeight < 650 ? 20 : 22;

            return new Rectangle(x - 10, top, Main.screenWidth - x + 10, count * line + 30);
        }

        private static void DrawRow(string text, int y, int height, Lettering font, Color back, Color color, bool left)
        {
            var width = (int) Math.Ceiling(font.Measure(text)) + 16;
            var row = new Rectangle(left ? Margin : Main.screenWidth - Margin - width, y, width, height);

            Gui.Fill(row, back);
            Gui.TextCentered(text, row, color, font);
        }
    }

    /// <summary>
    /// The features the player has starred.
    /// </summary>
    public static class Favorites
    {
#if LIGHT
        private const string Suggested = "veio,alcance,construirfacil";
#else
        private const string Suggested = "god,voo,minerar,luz";
#endif

        private static List<string> ids;

        private static List<string> Ids
        {
            get
            {
                return ids ?? (ids = MenuStore.Read("Menu", "Favoritos", Suggested)
                    .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).ToList());
            }
        }

        public static List<Feature> All
        {
            get { return Ids.Select(FeatureList.Find).Where(feature => feature != null).ToList(); }
        }

        public static bool Contains(Feature feature)
        {
            return Ids.Contains(feature.Id);
        }

        public static void Toggle(Feature feature)
        {
            if (!Ids.Remove(feature.Id)) Ids.Add(feature.Id);

            MenuStore.Write("Menu", "Favoritos", string.Join(",", Ids.ToArray()));
        }
    }

    /// <summary>
    /// Whole sets of switches and adjustments, saved to go back to later.
    /// </summary>
    public static class Profiles
    {
#if LIGHT
        public static readonly string[] Names = { "Padrão", "Construção", "Exploração" };
#else
        public static readonly string[] Names = { "Padrão", "Construção", "Chefes" };
#endif

        /// <summary>
        /// A value no setting has, to tell one that was never saved from one saved as empty.
        /// </summary>
        private const string Missing = "\u0001";

        private static int current = -1;

        public static int Current
        {
            get
            {
                if (current < 0)
                {
                    int saved;
                    int.TryParse(MenuStore.Read("Menu", "Perfil", "0"), out saved);
                    current = saved >= 0 && saved < Names.Length ? saved : 0;
                }

                return current;
            }
        }

        private static string Section(int index)
        {
            return "Perfil" + (index + 1);
        }

        /// <summary>
        /// What a profile keeps. Keys stay the same whichever profile is in use, and the menu itself is not part of
        /// one.
        /// </summary>
        private static IEnumerable<Setting> Settings()
        {
            return Loader.GetSettings().Where(setting =>
                setting.ValueType != typeof(Hotkey) && setting.ValueType != typeof(Keys) &&
                setting.Section != "SettingsMenu");
        }

        public static void Save()
        {
            foreach (var setting in Settings())
                MenuStore.Write(Section(Current), setting.FullName, setting.Serialize());

            MenuStore.Write(Section(Current), "Salvo", "1");
        }

        /// <summary>
        /// Changes profile. One that was never saved leaves everything as it is, ready to be adjusted and saved.
        /// </summary>
        public static void Switch(int index)
        {
            current = index;
            MenuStore.Write("Menu", "Perfil", index.ToString());

            if (MenuStore.Read(Section(index), "Salvo", "0") != "1")
            {
                Panel.Say(Names[index] + " está vazio. Ajuste tudo e salve.");
                return;
            }

            foreach (var setting in Settings().ToList())
            {
                var value = MenuStore.Read(Section(index), setting.FullName, Missing);
                if (value != Missing) setting.SetFrom(value);

                // Whatever is newer than the profile cannot have been on when it was saved.
                else if (setting.ValueType == typeof(bool)) setting.Reset();
            }

            Panel.Say("Perfil " + Names[index] + " ativado");
        }
    }
}
