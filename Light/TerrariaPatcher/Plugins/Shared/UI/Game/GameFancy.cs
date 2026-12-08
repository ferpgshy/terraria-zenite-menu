using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.GameContent.UI.States;
using Terraria.UI;

namespace TranscendPlugins.Shared.UI.Game
{
    /// <summary>
    /// The game's own screens opened over a world (Controles, Conquistas, Bestiário, Emotes) in the colours of the
    /// Zênite's: their blue panels turned into the dark purple ones, gold edges on what is chosen, and the titles
    /// in purple and gold. How they work is the game's; only their colours change, while they are open.
    /// </summary>
    public static class GameFancy
    {
        public static bool Broken;

        private static UIState lastState;

        public static void Update()
        {
            if (Broken) return;

            try
            {
                var look = GameScreensSettings.Look;
                Pictures(look);
                if (!look) return;

                UIState state = null;
                if (Main.gameMenu)
                {
                    if (Main.MenuUI != null) state = Main.MenuUI.CurrentState;
                    if (state != null) MakeRoom(state);
                }
                else
                {
                    if (Main.InGameUI != null) state = Main.InGameUI.CurrentState;
                    var creative = CreativeState();
                    if (creative != null) Recolor(creative, 0);
                }

                if (state == null) return;

                if (!ReferenceEquals(state, lastState))
                {
                    lastState = state;
                    var achievements = state as UIAchievementsMenu;
                    if (achievements != null && !Main.gameMenu) CharacterView.Safe(() => AchievementsView.PrepareInGame(achievements));
                }

                Recolor(state, 0);
            }
            catch
            {
                // Left in the game's colours for the rest of the session.
                Broken = true;
                try { Pictures(false); }
                catch { }
            }
        }

        /// <summary>
        /// The game's blue pictures, panels, tabs, buttons and slots, that take the Zênite's purple.
        /// </summary>
        private static readonly string[] Purpled = BuildPurpled();

        private static readonly HashSet<string> missing = new HashSet<string>();

        private static string[] BuildPurpled()
        {
            var names = new List<string>
            {
                "UI/Achievement_Borders", "UI/Achievement_Borders_MouseHover", "UI/Achievement_Borders_MouseHoverThin",
                "UI/Achievement_InnerPanelBottom", "UI/Achievement_InnerPanelBottom_Large", "UI/Achievement_InnerPanelTop",
                "UI/InnerPanelBackground", "UI/PlayerBackground", "UI/Settings_Panel", "UI/Settings_Panel_2",
                "UI/Settings_Inputs", "UI/Settings_Inputs_2", "UI/Scrollbar2", "UI/Divider", "UI/ButtonBacking",
                "UI/TexturePackButtons", "UI/ButtonPlay", "UI/ButtonDelete", "UI/ButtonRename", "UI/ButtonSeed",
                "UI/ButtonCloudActive", "UI/ButtonCloudInactive", "UI/ButtonFavoriteActive", "UI/ButtonFavoriteInactive",
                "UI/CharCreation/CategoryPanel", "UI/CharCreation/CategoryPanelBorder", "UI/CharCreation/CategoryPanelHighlight",
                "UI/CharCreation/SmallPanel", "UI/CharCreation/SmallPanelBorder", "UI/CharCreation/Separator1",
                "UI/CharCreation/Separator2", "UI/CharCreation/PanelGrayscale", "UI/WorldCreation/PreviewBorder",
                "UI/Workshop/ListBackground", "UI/Workshop/IssueButton", "UI/MultiplayerLobby/HeaderBacking",
                "UI/MultiplayerLobby/Button_DropDown", "UI/MultiplayerLobby/Button_DropUp",
                "UI/Creative/Infinite_Tabs_A", "UI/Creative/Infinite_Tabs_B", "UI/Creative/Infinite_Tabs_B_2",
                "UI/Creative/Research_Slots", "UI/Bestiary/Button_Back", "UI/Bestiary/Button_Forward",
                "UI/Bestiary/Button_Filtering", "UI/Bestiary/Button_Sorting", "UI/Bestiary/Button_Search",
                "UI/Bestiary/Button_Search_2", "UI/Bestiary/Slot_Back", "UI/Bestiary/Slot_Front", "UI/Bestiary/Stat_Panel",
                "UI/Bestiary/Portrait_Front", "UI/UI_BossBar", "ClothesStyleBack", "HairStyleBack", "Chat_Back", "Inventory_Back"
            };
            for (var i = 2; i <= 25; i++) names.Add("Inventory_Back" + i);
            return names.ToArray();
        }

        private static readonly System.Reflection.FieldInfo creativeState =
            typeof(Terraria.GameContent.Creative.CreativeUI).GetField("_uiState", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        /// <summary>
        /// The Journey powers' window, which the game keeps apart from its other screens.
        /// </summary>
        private static UIElement CreativeState()
        {
            if (creativeState == null || Main.CreativeMenu == null || !Main.CreativeMenu.Enabled) return null;
            return creativeState.GetValue(Main.CreativeMenu) as UIElement;
        }

        /// <summary>
        /// The pictures every panel and scroll bar of the game is cut from, rounded and in the Zênite's colours while
        /// its look is on, and the game's again when it is off.
        /// </summary>
        private static void Pictures(bool on)
        {
            if (Main.Assets == null || Main.showSplash) return;

            Paint.Swap(Main.Assets.Request<Texture2D>("Images/UI/PanelBackground", AssetRequestMode.AsyncLoad), on, Paint.PanelFill);
            Paint.Swap(Main.Assets.Request<Texture2D>("Images/UI/PanelBorder", AssetRequestMode.AsyncLoad), on, Paint.PanelRing);
            Paint.Swap(Main.Assets.Request<Texture2D>("Images/UI/Scrollbar", AssetRequestMode.AsyncLoad), on, Paint.Track);
            Paint.Swap(Main.Assets.Request<Texture2D>("Images/UI/ScrollbarInner", AssetRequestMode.AsyncLoad), on, Paint.Handle);

            foreach (var name in Purpled)
            {
                if (missing.Contains(name)) continue;
                try
                {
                    Paint.Tint(Main.Assets.Request<Texture2D>("Images/" + name, AssetRequestMode.AsyncLoad), on);
                }
                catch
                {
                    // Not in this version of the game, or in a resource pack that changed it: left as it is.
                    missing.Add(name);
                }
            }
        }

        /// <summary>
        /// Whether a colour is one of the game's blues, at any strength.
        /// </summary>
        private static bool Blue(Color color)
        {
            if (color.A == 0) return false;
            var share = Math.Max(color.A / 255f, 0.01f);
            var b = color.B / share;
            var r = color.R / share;
            var g = color.G / share;
            return b > 60 && b > r * 1.35f && b > g * 1.15f;
        }

        private static Color Purple(Color color)
        {
            var share = color.A / 255f;
            var light = (color.R + color.G + color.B) / 3f / Math.Max(share, 0.01f);
            var target = light < 80 ? new Color(28, 20, 52) : light < 105 ? Paint.Back2 : light < 125 ? new Color(46, 34, 84) : Paint.Raised;
            return target * Math.Max(share, 0.88f);
        }

        /// <summary>
        /// The Zênite's logo is taller than the game's: a game screen that starts under where the game's logo ended
        /// would sit over ZÊNITE. It goes down below it, and shorter if the bottom would leave the screen. The
        /// screens the Zênite lays out itself are left alone.
        /// </summary>
        private static void MakeRoom(UIState state)
        {
            if (state is UICharacterSelect || state is UIWorldSelect || state is UICharacterCreation || state is UIWorldCreation ||
                state is UIAchievementsMenu || state is UIVirtualKeyboard) return;

            var title = PluginLoader.Loader.GetPlugin("TitleScreen");
            if (title == null || !title.Enabled) return;

            var device = Main.graphics == null ? null : Main.graphics.GraphicsDevice;
            var screenHeight = device == null ? Main.screenHeight / Main.UIScale : device.PresentationParameters.BackBufferHeight / Main.UIScale;
            var limit = screenHeight >= 880 ? 212f : 176f;

            var top = float.MaxValue;
            var bottom = 0f;
            Measure(state, 0, ref top, ref bottom);
            if (top == float.MaxValue || top >= limit - 1f) return;

            var delta = limit - top;
            foreach (var child in state.Children) child.Top.Pixels += delta;
            state.Recalculate();

            var overflow = bottom + delta - (screenHeight - 8f);
            if (overflow <= 0f) return;

            // The tallest piece gives up what does not fit.
            UIElement tallest = null;
            foreach (var child in state.Children)
                if (tallest == null || child.GetDimensions().Height > tallest.GetDimensions().Height) tallest = child;
            if (tallest != null && tallest.Height.Pixels - overflow > 120f)
            {
                tallest.Height.Pixels -= overflow;
                state.Recalculate();
            }
        }

        private static void Measure(UIElement element, int depth, ref float top, ref float bottom)
        {
            if (depth > 4) return;
            foreach (var child in element.Children)
            {
                var box = child.GetDimensions();
                if (box.Width > 0f && box.Height > 0f && box.X > -1000f)
                {
                    top = Math.Min(top, box.Y);
                    bottom = Math.Max(bottom, box.Y + box.Height);
                }

                // What a list or a clipped box holds can scroll far past its edges; only the box itself counts.
                if (!child.OverflowHidden && !(child is UIList)) Measure(child, depth + 1, ref top, ref bottom);
            }
        }

        private static readonly Dictionary<Type, List<System.Reflection.FieldInfo>> colorFields =
            new Dictionary<Type, List<System.Reflection.FieldInfo>>();

        private static List<System.Reflection.FieldInfo> ColorFields(Type type)
        {
            List<System.Reflection.FieldInfo> fields;
            if (colorFields.TryGetValue(type, out fields)) return fields;

            fields = new List<System.Reflection.FieldInfo>();
            for (var each = type; each != null && each != typeof(UIElement) && each != typeof(UIPanel); each = each.BaseType)
                foreach (var field in each.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public |
                                                     System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly))
                {
                    if (field.FieldType != typeof(Color) || field.IsInitOnly) continue;
                    if (field.Name.IndexOf("text", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                    fields.Add(field);
                }

            colorFields[type] = fields;
            return fields;
        }

        private static void Recolor(UIElement element, int depth)
        {
            if (element == null || depth > 24) return;

            var title = element as UITextPanel<Terraria.Localization.LocalizedText>;
            var panel = element as UIPanel;
            if (panel != null)
            {
                var big = title != null && title.Top.Pixels <= -30f && title.VAlign <= 0.5f;
                if (big)
                {
                    panel.BackgroundColor = new Color(90, 50, 150);
                    panel.BorderColor = Paint.Gold;

                    // A title wider in Portuguese than the box the game made for it: the box grows to fit.
                    var font = title.IsLarge ? Terraria.GameContent.FontAssets.DeathText.Value : Terraria.GameContent.FontAssets.MouseText.Value;
                    var needed = font.MeasureString(title.Text ?? "").X * title.TextScale + title.PaddingLeft + title.PaddingRight + 4f;
                    if (title.GetDimensions().Width + 1f < needed)
                    {
                        title.MinWidth.Set(needed, 0f);
                        title.Width.Set(needed, 0f);
                        title.Recalculate();
                    }
                }
                else
                {
                    if (Blue(panel.BackgroundColor)) panel.BackgroundColor = Purple(panel.BackgroundColor);
                    if (panel.BorderColor == Color.Black || Blue(panel.BorderColor)) panel.BorderColor = Paint.EdgeSoft;
                }
            }

            // The game's own buttons keep their colours in fields of their own: the blue ones turn purple too.
            if (!(element is UIText))
                foreach (var field in ColorFields(element.GetType()))
                {
                    var color = (Color) field.GetValue(element);
                    if (Blue(color)) field.SetValue(element, Purple(color));
                }

            foreach (var child in element.Children) Recolor(child, depth + 1);
        }
    }
}
