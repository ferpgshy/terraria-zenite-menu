using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.Graphics.Effects;
using Terraria.IO;
using Terraria.Localization;
using TranscendPlugins.Shared.World;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// The Terraria Zênite title screen. The game keeps drawing its own (the living background, its links and its
    /// version) and keeps doing what its buttons do; only its logo and its button texts are hidden while the title is
    /// shown, and this draws over it: the logo with ZÊNITE under it, the buttons in the game's panels, going back to
    /// where one stopped, and the edition with what is new. A button clicked here is handed to the game as if its own
    /// had been, so it opens the same screens in the same way.
    /// </summary>
    public static class TitleView
    {
        private const BindingFlags Inside = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        /// <summary>
        /// The game's title buttons, in its order (the number it acts on), with an item for each.
        /// </summary>
        private static readonly int[] Icons = { ItemIds.CopperShortsword, ItemIds.WormholePotion, ItemIds.Trophy, ItemIds.Tinkerer, ItemIds.Wrench, ItemIds.Book, ItemIds.Door };

        private static class ItemIds
        {
            public const int CopperShortsword = 3507, WormholePotion = 2997, Trophy = 1360, Tinkerer = 398, Wrench = 509, Book = 149,
                Door = 25, Zenith = 4956;
        }

        /// <summary>
        /// What is new in this version, said on the title. Changed with each release.
        /// </summary>
        private static readonly string[] News =
        {
            "Nova tela inicial Zênite",
            "Criar mundo do seu jeito",
            "Mundos Miúdo, Imenso e Mega",
            "Tranquilo, Lendário e infecções novas"
        };

        private static bool textsHidden, logoShown, skyShown;
        private static int hovered = -1;
        private static bool wasDown;
        private static Layout layout;

        #region Updating

        /// <summary>
        /// Called on every update, in the menu or not: hides and brings back the game's own pieces, and acts on clicks.
        /// </summary>
        public static void Update(bool enabled)
        {
            var menu = enabled && Main.gameMenu && !Main.showSplash && !Main.dedServ;
            var state = menu && Main.MenuUI != null ? Main.MenuUI.CurrentState : null;

            // The title's button texts stay hidden all through the menu, so going back to the title never shows the
            // game's own for a moment; only the two screens that also show them get them back.
            var theirs = state is Terraria.GameContent.UI.States.UIMultiplayerLobby ||
                         state is Terraria.GameContent.UI.States.UIResourcePackSelectionMenu;
            var hideTexts = menu && !theirs;
            var logo = menu;
            var sky = menu && Main.menuMode != 3000;

            if (hideTexts != textsHidden)
            {
                textsHidden = hideTexts;
                Texts(hideTexts);
            }

            if (logo != logoShown)
            {
                logoShown = logo;
                Logos(logo);
            }

            if (sky != skyShown)
            {
                skyShown = sky;
                Sky(sky);
            }

            // The game's character and world screens made ready before they are first shown, not after.
            if (menu)
            {
                CharacterView.Preload();
                WorldView.Preload();
            }

            CharacterView.Update(enabled);
            WorldView.Update(enabled);

            Settings.Update(menu);

            var title = menu && Main.menuMode == 0;
            if (!title)
            {
                hovered = -1;
                wasDown = Main.mouseLeft;
                return;
            }

            // The game may have been told a new language.
            if (textsHidden) Texts(true);
            Continue.Refresh();

            layout = Layout.Now();
            var mouse = new Vector2(PlayerInput.MouseX, PlayerInput.MouseY) / Main.UIScale;

            var over = -1;
            for (var i = 0; i < layout.Buttons.Length; i++)
                if (layout.Buttons[i].Contains((int) mouse.X, (int) mouse.Y)) over = i;
            if (Continue.Ready && layout.Play.Contains((int) mouse.X, (int) mouse.Y)) over = 100;

            if (over != hovered && over >= 0) SoundEngine.PlaySound(12, -1, -1, 1, 1f, 0f);
            hovered = over;

            var down = Main.mouseLeft;
            var clicked = down && !wasDown;
            wasDown = down;
            if (!clicked || hovered < 0) return;

            // Achievements and the workshop are opened here, so they are in the Zênite's look from their first frame.
            if (hovered == 100) Continue.Play();
            else if (hovered == 2) AchievementsView.Open();
            else if (hovered == 3) WorkshopView.Open();
            else Main.instance.selectedMenu = hovered;
        }

        #endregion

        #region Hiding the game's own

        private static readonly string[] LogoNames = { "Logo", "Logo2", "Logo3", "Logo4", "Logo5", "Logo6" };
        private static readonly Dictionary<string, Texture2D> realLogos = new Dictionary<string, Texture2D>();
        private static Texture2D nothing;

        /// <summary>
        /// The game's logo hidden while the title is shown, as this draws it, and its own back otherwise.
        /// </summary>
        private static void Logos(bool hide)
        {
            foreach (var name in LogoNames)
            {
                var field = typeof(TextureAssets).GetField(name, BindingFlags.Static | BindingFlags.Public);
                var asset = field == null ? null : field.GetValue(null) as Asset<Texture2D>;
                if (asset == null) continue;

                if (hide)
                {
                    if (!realLogos.ContainsKey(name) || !ReferenceEquals(asset.Value, Nothing())) realLogos[name] = asset.Value;
                    AssetValue.Set(asset, Nothing());
                }
                else
                {
                    Texture2D real;
                    if (realLogos.TryGetValue(name, out real) && real != null) AssetValue.Set(asset, real);
                }
            }
        }

        public static Texture2D RealLogo(string name)
        {
            Texture2D real;
            if (realLogos.TryGetValue(name, out real) && real != null) return real;

            var field = typeof(TextureAssets).GetField(name, BindingFlags.Static | BindingFlags.Public);
            var asset = field == null ? null : field.GetValue(null) as Asset<Texture2D>;
            return asset == null ? null : asset.Value;
        }

        private static Texture2D Nothing()
        {
            if (nothing == null || nothing.IsDisposed)
            {
                nothing = new Texture2D(Main.instance.GraphicsDevice, 1, 1);
                nothing.SetData(new[] { Color.Transparent });
            }

            return nothing;
        }

        /// <summary>
        /// The game's texts of its title buttons, in its order. Read before they are hidden, so they are in the
        /// player's language.
        /// </summary>
        private static readonly string[] labels = new string[7];

        private static IEnumerable<LocalizedText> ButtonTexts()
        {
            yield return Lang.menu[12];
            yield return Lang.menu[13];
            yield return Lang.menu[131];
            yield return Language.GetText(Terraria.Social.SocialAPI.Workshop != null ? "UI.Workshop" : "UI.ResourcePacks");
            yield return Lang.menu[14];
            yield return Language.GetText("UI.Credits");
            yield return Lang.menu[15];
        }

        private static readonly MethodInfo SetValue = typeof(LocalizedText).GetMethod("SetValue", Inside);

        /// <summary>
        /// The game's button texts emptied while the title is shown: it then draws nothing, and nothing of it can be
        /// clicked, while it still does what the buttons here hand it. Put back otherwise.
        /// </summary>
        private static void Texts(bool hide)
        {
            if (SetValue == null) return;

            var i = 0;
            foreach (var text in ButtonTexts())
            {
                if (hide)
                {
                    if (text.Value.Length > 0) labels[i] = text.Value;
                    if (text.Value.Length > 0) SetValue.Invoke(text, new object[] { "" });
                }
                else if (labels[i] != null && text.Value.Length == 0)
                {
                    SetValue.Invoke(text, new object[] { labels[i] });
                }

                i++;
            }
        }

        public static string Label(int index)
        {
            return labels[index] ?? "";
        }

        private static void Sky(bool show)
        {
            TitleSky.Register();
            if (SkyManager.Instance == null || SkyManager.Instance[TitleSky.Name] == null) return;

            if (show) SkyManager.Instance.Activate(TitleSky.Name, default(Vector2));
            else if (SkyManager.Instance[TitleSky.Name].IsActive()) SkyManager.Instance.Deactivate(TitleSky.Name);
        }

        #endregion

        #region Drawing

        /// <summary>
        /// Draws the title over the game's menu, and the mouse again over it. Called after the game has drawn.
        /// </summary>
        public static void Draw()
        {
            if (!logoShown || !Main.gameMenu) return;

            // Decided now, as drawn: a click may have changed the screen since the last update.
            var title = Main.menuMode == 0;
            layout = title ? Layout.Now() : Layout.Small();
            var batch = Main.spriteBatch;
            var fade = Main.fadeCounter > 0 ? 1f - Main.fadeCounter / 120f : 1f;

            batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None,
                RasterizerState.CullCounterClockwise, null, Main.UIScaleMatrix);
            try
            {
                DrawLogo(batch, fade);
                if (Game.GameLoading.Showing)
                {
                    var screen = Layout.Small();
                    try
                    {
                        Game.GameLoading.Draw((int) screen.Width, (int) screen.Height);
                    }
                    catch (Exception)
                    {
                        Game.GameLoading.Broken = true;
                    }
                }

                if (HeroForge.Active)
                {
                    try
                    {
                        HeroForge.Draw();
                    }
                    catch (Exception ex)
                    {
                        HeroForge.Restore();
                        try { System.IO.File.AppendAllText("ZeniteMenu.log", DateTime.Now.ToString("s") + " Ateliê: " + ex + Environment.NewLine); }
                        catch { }
                    }
                }

                if (World.WorldForge.Active)
                {
                    try
                    {
                        World.WorldForge.Draw();
                    }
                    catch (Exception)
                    {
                        // The game's own screen comes back the next time it opens.
                        World.WorldForge.Broken = true;
                        throw;
                    }
                }

                if (Game.GameOptions.TitleOpen)
                {
                    var screen = Layout.Small();
                    Paint_TitleOptions((int) screen.Width, (int) screen.Height);
                }
                else Settings.Draw(batch);
                if (Main.menuMode == 3000) DrawCredits(batch);
                if (title)
                {
                    DrawButtons(batch, fade);
                    if (layout.Cards)
                    {
                        DrawContinue(batch, fade);
                        DrawEdition(batch, fade);
                    }

                    DrawFooter(batch, fade);
                }
            }
            finally
            {
                batch.End();
            }

            // The game drew its mouse before this; it goes on top again.
            batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.SamplerStateForCursor, DepthStencilState.None,
                RasterizerState.CullCounterClockwise, null, Main.UIScaleMatrix);
            try
            {
                Main.DrawCursor(Main.DrawThickCursor(false), false);
            }
            finally
            {
                batch.End();
            }
        }

        private static void Paint_TitleOptions(int width, int height)
        {
            Game.Paint.MenuMouse(() => Game.GameOptions.DrawAtTitle(width, height));
        }

        private static void DrawLogo(SpriteBatch batch, float fade)
        {
            var k = layout.Size;
            var center = layout.LogoCenter;
            var rotation = Main.instance.logoRotation;
            var breathe = 1f + (Main.instance.logoScale - 1f) * 0.12f;
            var scale = k * breathe;

            // A golden light behind it.
            var sun = TextureAssets.Sun.Value;
            batch.Draw(sun, center + new Vector2(0, 20 * k), null, new Color(255, 190, 90) * (0.22f * fade), 0f,
                new Vector2(sun.Width, sun.Height) / 2f, new Vector2(9f, 4.2f) * k, SpriteEffects.None, 0f);

            var day = RealLogo("Logo");
            var night = RealLogo("Logo2");
            if (day == null) return;

            var origin = new Vector2(day.Width, day.Height) / 2f;
            var dayLight = Main.LogoA / 255f;
            var nightLight = Main.LogoB / 255f;
            if (dayLight + nightLight < 0.01f) dayLight = 1f;

            // The Zenith behind ZÊNITE, and ZÊNITE under the logo, turning and breathing with it.
            Main.instance.LoadItem(ItemIds.Zenith);
            var sword = TextureAssets.Item[ItemIds.Zenith].Value;
            var lettering = PixelArt.Get("Zenite", 2, false);
            if (lettering != null)
            {
                var letteringAt = new Vector2(-lettering.Width / 2f + 30f, day.Height / 2f - 22f);
                var swordAt = letteringAt + new Vector2(-sword.Width + 20f, -12f);
                batch.Draw(sword, center, null, Color.White * fade, rotation, -swordAt, scale, SpriteEffects.None, 0f);
                batch.Draw(day, center, null, Color.White * (dayLight * fade), rotation, origin, scale, SpriteEffects.None, 0f);
                if (night != null)
                    batch.Draw(night, center, null, Color.White * (nightLight * fade), rotation, origin, scale, SpriteEffects.None, 0f);
                batch.Draw(lettering, center, null, Color.White * fade, rotation, -letteringAt, scale, SpriteEffects.None, 0f);
            }
            else
            {
                batch.Draw(day, center, null, Color.White * fade, rotation, origin, scale, SpriteEffects.None, 0f);
            }

            if (layout.Buttons.Length > 0)
                Utils.DrawBorderString(batch, "Terraria do seu jeito", new Vector2(center.X, layout.TagY), new Color(236, 222, 255) * fade, 1f,
                    0.5f, 0f);
        }

        private static readonly Color Back = new Color(63, 82, 151);
        private static readonly Color BackHot = new Color(96, 120, 210);
        private static readonly Color Edge = new Color(20, 20, 40);
        private static readonly Color Gold = new Color(255, 210, 90);

        private static void DrawButtons(SpriteBatch batch, float fade)
        {
            for (var i = 0; i < layout.Buttons.Length; i++)
            {
                var area = layout.Buttons[i];
                var hot = hovered == i;
                GameLook.Panel(area, (hot ? BackHot : Back) * ((hot ? 0.95f : 0.85f) * fade), (hot ? Gold : Edge) * fade);

                Main.instance.LoadItem(Icons[i]);
                var icon = TextureAssets.Item[Icons[i]].Value;
                var frame = IconFrame(Icons[i], icon);
                var box = new Rectangle(area.X + 12, area.Y, 48, area.Height);
                batch.Draw(icon, new Vector2(box.X + (box.Width - frame.Width) / 2, box.Y + (box.Height - frame.Height) / 2), frame,
                    Color.White * fade);

                var label = Label(i);
                Utils.DrawBorderStringBig(batch, label, new Vector2(area.Center.X + 14, area.Center.Y + 4 * layout.Size),
                    (hot ? new Color(255, 226, 120) : Color.White) * fade, layout.LabelScale, 0.5f, 0.5f);
            }
        }

        /// <summary>
        /// The first picture of an item that has several stacked, as the game draws it.
        /// </summary>
        private static Rectangle IconFrame(int item, Texture2D texture)
        {
            var frames = Main.itemAnimations[item];
            return frames != null ? frames.GetFrame(texture) : texture.Frame();
        }

        private static void Card(Rectangle area, float fade)
        {
            GameLook.Panel(area, new Color(40, 30, 90) * (0.9f * fade), Edge * fade);
        }

        /// <summary>
        /// Before anything was played with the Zênite, what is worth knowing, where Continuar will be.
        /// </summary>
        private static readonly string[] Tips =
        {
            "Insert abre o menu do mod no jogo",
            "Criar mundo: tamanhos e modos novos",
            "Modo Zênite: base junto com o time",
            "Continuar aparece depois do 1º jogo"
        };

        private static void DrawWelcome(SpriteBatch batch, float fade)
        {
            var area = layout.Left;
            area.Height = 100 + Tips.Length * 26 + 12;
            Card(area, fade);
            Utils.DrawBorderStringBig(batch, "Bem-vindo", new Vector2(area.X + 20, area.Y + 12), Gold * fade, 0.6f);
            Utils.DrawBorderString(batch, "ao Terraria Zênite", new Vector2(area.X + 20, area.Y + 54), new Color(200, 210, 255) * fade, 0.9f);

            var pixel = TextureAssets.MagicPixel.Value;
            batch.Draw(pixel, new Rectangle(area.X + 20, area.Y + 86, area.Width - 40, 2), new Color(120, 100, 190) * fade);
            for (var i = 0; i < Tips.Length; i++)
            {
                var y = area.Y + 100 + i * 26;
                batch.Draw(pixel, new Rectangle(area.X + 22, y + 9, 6, 6), Gold * fade);
                Utils.DrawBorderString(batch, Tips[i], new Vector2(area.X + 36, y), new Color(215, 220, 255) * fade, 0.82f);
            }
        }

        private static void DrawContinue(SpriteBatch batch, float fade)
        {
            if (!Continue.Ready)
            {
                DrawWelcome(batch, fade);
                return;
            }

            var area = layout.Left;
            Card(area, fade);
            Utils.DrawBorderStringBig(batch, "Continuar", new Vector2(area.X + 20, area.Y + 12), Gold * fade, 0.6f);

            var head = new Rectangle(area.X + 20, area.Y + 56, 84, 84);
            GameLook.Panel(head, new Color(90, 110, 190) * fade, Edge * fade);
            try
            {
                Main.PlayerRenderer.DrawPlayerHead(Main.Camera, Continue.Player.Player, new Vector2(head.Center.X, head.Center.Y), fade, 2f,
                    Color.Black);
            }
            catch
            {
                // A head that cannot be drawn leaves the box empty.
            }

            var x = head.Right + 14;
            Utils.DrawBorderString(batch, Continue.Player.Name, new Vector2(x, area.Y + 60), Color.White * fade, 1.05f);
            Utils.DrawBorderString(batch, "em " + Continue.World.Name, new Vector2(x, area.Y + 88), new Color(200, 210, 255) * fade, 0.9f);
            Utils.DrawBorderString(batch, Continue.Details, new Vector2(x, area.Y + 112), new Color(255, 190, 120) * fade, 0.82f);

            var hot = hovered == 100;
            GameLook.Panel(layout.Play, (hot ? new Color(80, 200, 110) : new Color(60, 170, 90)) * fade, (hot ? Gold : (Game.GameScreensSettings.Look ? new Color(255, 206, 72) : new Color(170, 255, 180))) * fade);
            Utils.DrawBorderStringBig(batch, "Jogar", new Vector2(layout.Play.Center.X, layout.Play.Center.Y + 4), Color.White * fade, 0.6f, 0.5f,
                0.5f);
        }

        private static void DrawEdition(SpriteBatch batch, float fade)
        {
            var area = layout.Right;
            Card(area, fade);

#if LIGHT
            var edition = "Zênite Light";
#else
            var edition = FullLock.IsLocked ? "Zênite Full (bloqueado)" : "Zênite Full";
#endif
            Utils.DrawBorderStringBig(batch, edition, new Vector2(area.X + 20, area.Y + 12), Gold * fade, 0.6f);

            Main.instance.LoadItem(ItemIds.Zenith);
            var sword = TextureAssets.Item[ItemIds.Zenith].Value;
            batch.Draw(sword, new Vector2(area.Right - sword.Width - 16, area.Y + 8), Color.White * fade);

            var outdated = ModUpdate.IsOutdated;
            var version = "Versão " + ModUpdate.Version + (outdated ? "   ·   saiu a " + ModUpdate.Newest : "   ·   em dia");
            Utils.DrawBorderString(batch, version, new Vector2(area.X + 20, area.Y + 54),
                (outdated ? new Color(255, 170, 90) : new Color(150, 255, 170)) * fade, 0.9f);

            var pixel = TextureAssets.MagicPixel.Value;
            batch.Draw(pixel, new Rectangle(area.X + 20, area.Y + 86, area.Width - 40, 2), new Color(120, 100, 190) * fade);
            Utils.DrawBorderString(batch, "Novidades", new Vector2(area.X + 20, area.Y + 96), Color.White * fade, 0.95f);

            for (var i = 0; i < News.Length; i++)
            {
                var y = area.Y + 128 + i * 26;
                batch.Draw(pixel, new Rectangle(area.X + 22, y + 9, 6, 6), Gold * fade);
                Utils.DrawBorderString(batch, News[i], new Vector2(area.X + 36, y), new Color(215, 220, 255) * fade, 0.82f);
            }

            var bottom = area.Y + 128 + News.Length * 26 + 6;
            batch.Draw(pixel, new Rectangle(area.X + 20, bottom, area.Width - 40, 2), new Color(120, 100, 190) * fade);
#if LIGHT
            const string thanks = "Quer mais? Conheça o Full no menu";
#else
            const string thanks = "Valeu por apoiar o Zênite!";
#endif
            Utils.DrawBorderString(batch, thanks, new Vector2(area.X + 20, bottom + 10), new Color(255, 226, 120) * fade, 0.82f);
        }

        /// <summary>
        /// Over the game's credits, who made the Zênite.
        /// </summary>
        private static void DrawCredits(SpriteBatch batch)
        {
            // Under the Back button, clear of the game's scenes.
            var w = layout.Width;
            var area = new Rectangle((int) (w / 2f - 300), (int) (layout.Height - 190), 600, 124);
            GameLook.Panel(area, new Color(40, 30, 90) * 0.92f, Gold);
            Utils.DrawBorderStringBig(batch, "Terraria Zênite", new Vector2(area.Center.X, area.Y + 12), Gold, 0.6f, 0.5f);
            Utils.DrawBorderString(batch, "Feito por ferpgshy", new Vector2(area.Center.X, area.Y + 56), Color.White, 1f, 0.5f);
            Utils.DrawBorderString(batch, "Ideias, testes e muita paciência: os amigos do time", new Vector2(area.Center.X, area.Y + 86),
                new Color(200, 210, 255), 0.85f, 0.5f);
        }

        #region Settings

        /// <summary>
        /// The game's settings screens keep their own options, drawn by it as words; here they get a panel behind
        /// them and, beside them, the seven kinds of settings as buttons, the one open lit, to go between them.
        /// </summary>
        private static class Settings
        {
            /// <summary>
            /// The screen each kind opens, in the game's order, and what it is called and shown with.
            /// </summary>
            private static readonly int[] Screens = { 112, 1112, 1111, 26, 1125, 1127, 1213 };
            private static readonly int[] Texts = { 114, 210, 63, 65, 218, 219, 103 };
            private static readonly int[] Items = { 1, 3611, 1071, 4048, 0, 3229, 149 };

            private static Rectangle[] buttons = new Rectangle[0];
            private static Rectangle side;
            private static int over = -1;
            private static bool down;
            private static int lastMode;

            /// <summary>
            /// How tall the panel behind each kind's options is; the rest reach down the screen.
            /// </summary>
            private static readonly Dictionary<int, int> Heights = new Dictionary<int, int>
            {
                { 112, 470 }, { 26, 470 }, { 1125, 600 }, { 1111, 410 }, { 1213, 378 }
            };

            /// <summary>
            /// Where the panel starts, for the kinds whose options the game begins higher.
            /// </summary>
            private static readonly Dictionary<int, int> Tops = new Dictionary<int, int> { { 1111, 184 }, { 1213, 224 } };

            public static int Open()
            {
                for (var i = 0; i < Screens.Length; i++)
                    if (Main.menuMode == Screens[i]) return i;
                return -1;
            }

            public static bool Shown { get { return Main.gameMenu && (Main.menuMode == 11 || Open() >= 0); } }

            public static void Update(bool menu)
            {
                TitleSky.Backdrop = Rectangle.Empty;
                buttons = new Rectangle[0];

                // The Zênite's own settings window, when its look is on.
                if (menu && Main.menuMode == 11 && Game.GameOptions.TitleWanted)
                {
                    Game.GameOptions.OpenAtTitle();
                    lastMode = 0;
                    return;
                }

                // The game's settings start on a list of the same kinds the side shows: it opens on the first kind
                // instead, and Back from a kind goes back to the title.
                if (menu && Main.menuMode == 11)
                    Main.menuMode = Array.IndexOf(Screens, lastMode) >= 0 ? 0 : Screens[0];
                lastMode = menu ? Main.menuMode : 0;
                if (!menu || !Shown)
                {
                    over = -1;
                    down = Main.mouseLeft;
                    return;
                }

                var screen = Layout.Small();
                var w = screen.Width;
                var h = screen.Height;
                int tall, top;
                if (!Tops.TryGetValue(Main.menuMode, out top)) top = 206;
                var content = new Rectangle((int) (w / 2f - 330), top, 660,
                    (int) Math.Min(h - top - 50, Heights.TryGetValue(Main.menuMode, out tall) ? tall : h));
                TitleSky.Backdrop = new Rectangle((int) (content.X * Main.UIScale), (int) (content.Y * Main.UIScale),
                    (int) (content.Width * Main.UIScale), (int) (content.Height * Main.UIScale));

                // The side stays put whichever kind is open.
                side = new Rectangle(content.X - 20 - 300, 206, 300, 70 + Screens.Length * 66);
                if (side.X < 10)
                {
                    over = -1;
                    return;
                }

                buttons = new Rectangle[Screens.Length];
                for (var i = 0; i < Screens.Length; i++) buttons[i] = new Rectangle(side.X + 14, side.Y + 60 + i * 66, side.Width - 28, 58);

                var mouse = new Vector2(PlayerInput.MouseX, PlayerInput.MouseY) / Main.UIScale;
                var now = -1;
                for (var i = 0; i < buttons.Length; i++)
                    if (buttons[i].Contains((int) mouse.X, (int) mouse.Y)) now = i;
                if (now != over && now >= 0) SoundEngine.PlaySound(12, -1, -1, 1, 1f, 0f);
                over = now;

                var pressed = Main.mouseLeft && !down;
                down = Main.mouseLeft;
                if (!pressed || over < 0 || Open() == over) return;

                SoundEngine.PlaySound(10, -1, -1, 1, 1f, 0f);
                Main.menuMode = Screens[over];
            }

            public static void Draw(SpriteBatch batch)
            {
                if (!Shown || buttons.Length == 0) return;

                GameLook.Panel(side, new Color(40, 30, 90) * 0.92f, Edge);
                Utils.DrawBorderStringBig(batch, Lang.menu[14].Value.Length > 0 ? Lang.menu[14].Value : Label(4), new Vector2(side.Center.X, side.Y + 12),
                    Gold, 0.6f, 0.5f);

                var open = Open();
                for (var i = 0; i < buttons.Length; i++)
                {
                    var area = buttons[i];
                    var lit = i == open;
                    var hot = i == over;
                    GameLook.Panel(area, lit ? BackHot : hot ? new Color(76, 98, 178) : Back, lit || hot ? Gold : Edge);

                    Texture2D icon;
                    Rectangle frame;
                    if (Items[i] == 0)
                    {
                        icon = TextureAssets.Cursors[0].Value;
                        frame = icon.Frame();
                    }
                    else
                    {
                        Main.instance.LoadItem(Items[i]);
                        icon = TextureAssets.Item[Items[i]].Value;
                        frame = IconFrame(Items[i], icon);
                    }

                    batch.Draw(icon, new Vector2(area.X + 14 + (40 - frame.Width) / 2, area.Y + (area.Height - frame.Height) / 2), frame, Color.White);
                    Utils.DrawBorderStringBig(batch, Lang.menu[Texts[i]].Value, new Vector2(area.X + 66, area.Center.Y + 3),
                        lit ? new Color(255, 226, 120) : Color.White, 0.55f, 0f, 0.5f);
                }
            }
        }

        #endregion

        private static void DrawFooter(SpriteBatch batch, float fade)
        {
#if LIGHT
            const string edition = "Light";
#else
            const string edition = "Full";
#endif
            var text = "Zênite " + ModUpdate.Version + " " + edition;
            // Beside the game's own version, which it writes at the bottom left, above its links.
            var game = FontAssets.MouseText.Value.MeasureString(Main.versionNumber);
            var x = 10 + game.X + 18;
            Utils.DrawBorderString(batch, "·   " + text, new Vector2(x, layout.Height - game.Y - 2 - 32), new Color(220, 205, 255) * fade, 1f);
        }

        #endregion

        #region Layout

        private sealed class Layout
        {
            public float Width, Height;
            public int Size;
            public Vector2 LogoCenter;
            public float TagY;
            public float LabelScale;
            public Rectangle[] Buttons;
            public bool Cards;
            public Rectangle Left, Right, Play;

            /// <summary>
            /// Only the logo, at its own size, over the other screens.
            /// </summary>
            /// <summary>
            /// The screen in the menu's own units, the same when updating and drawing.
            /// </summary>
            private static Vector2 Screen()
            {
                var device = Main.graphics == null ? null : Main.graphics.GraphicsDevice;
                var size = device == null ? new Vector2(Main.screenWidth, Main.screenHeight)
                    : new Vector2(device.PresentationParameters.BackBufferWidth, device.PresentationParameters.BackBufferHeight);
                return size / Main.UIScale;
            }

            public static Layout Small()
            {
                var screen = Screen();
                var w = screen.X;
                var h = screen.Y;
                return new Layout
                {
                    // The language screen writes its title high, where ZÊNITE would be: there the logo goes up a little.
                    Width = w, Height = h, Size = 1, LogoCenter = new Vector2(w / 2f, 8f + 71f - (Main.menuMode == 1213 || Main.menuMode == 1111 ? 22f : 0f)),
                    Buttons = new Rectangle[0],
                    LabelScale = 0.6f
                };
            }

            public static Layout Now()
            {
                var screen = Screen();
                var w = screen.X;
                var h = screen.Y;
                var k = w >= 1400 && h >= 880 ? 2 : 1;
                var l = new Layout { Width = w, Height = h, Size = k };

                const float top = 18f;
                l.LogoCenter = new Vector2(w / 2f, top + 71 * k);
                var letteringBottom = top + 142 * k - 22 * k + 74 * k;
                l.TagY = letteringBottom + 8;

                var buttonWidth = k == 2 ? 460 : 380;
                var buttonHeight = k == 2 ? 56 : 46;
                const int gap = 8;
                var first = (int) (l.TagY + 36);
                var room = h - 60 - first;
                if (room < 7 * (buttonHeight + gap)) buttonHeight = Math.Max(34, (int) room / 7 - gap);
                l.LabelScale = buttonHeight >= 56 ? 0.78f : buttonHeight >= 44 ? 0.64f : 0.5f;

                l.Buttons = new Rectangle[7];
                for (var i = 0; i < 7; i++)
                    l.Buttons[i] = new Rectangle((int) (w / 2f - buttonWidth / 2f), first + i * (buttonHeight + gap), buttonWidth, buttonHeight);

                var side = (int) Math.Min(420, (w - buttonWidth) / 2f - 70);
                l.Cards = side >= 330;
                l.Left = new Rectangle((int) Math.Max(30, w / 2f - buttonWidth / 2f - 40 - side), first, side, 236);
                l.Right = new Rectangle((int) (w / 2f + buttonWidth / 2f + 40), first, side, 128 + News.Length * 26 + 48);
                l.Play = new Rectangle(l.Left.X + 20, l.Left.Y + 166, l.Left.Width - 40, 50);
                return l;
            }
        }

        #endregion

        #region Going back to where one stopped

        /// <summary>
        /// The character and world last played alone, kept in ZeniteMenu.ini, and going straight into them.
        /// </summary>
        public static class Continue
        {
            private const string Section = "Continuar";

            public static PlayerFileData Player;
            public static WorldFileData World;
            public static string Details;
            public static bool Ready;

            private static string lastPlayer, lastWorld;
            private static bool looked;
            private static uint lookedAt;

            /// <summary>
            /// Writes down the character and world being played, alone. Called in every update of a world.
            /// </summary>
            public static void Remember()
            {
                if (Main.netMode != 0 || Main.ActivePlayerFileData == null || Main.ActiveWorldFileData == null) return;

                var player = Main.ActivePlayerFileData.Path;
                var world = Main.ActiveWorldFileData.Path;
                if (string.IsNullOrEmpty(player) || string.IsNullOrEmpty(world) || player == lastPlayer && world == lastWorld) return;

                lastPlayer = player;
                lastWorld = world;
                MenuStore.Write(Section, "Personagem", player);
                MenuStore.Write(Section, "Mundo", world);
                looked = false;

                // Each character's last world, for its card.
                var data = Main.ActiveWorldFileData;
                var size = BigWorlds.All[BigWorlds.IndexOf(Main.maxTilesX, Main.maxTilesY)].Name;
                var zenite = WorldModes.ModeOf(data.UniqueId);
                var mode = zenite >= 0 ? WorldModes.All[zenite].Name
                    : data.GameMode == 3 ? "Jornada" : data.GameMode == 2 ? "Mestre" : data.GameMode == 1 ? "Perito" : "Clássico";
                MenuStore.Write("UltimoMundo", System.IO.Path.GetFileName(player), (data.Name ?? "").Replace("|", " ") + "|" + size + "  ·  " + mode);
            }

            public static string LastPlayerPath()
            {
                return MenuStore.Read(Section, "Personagem", "");
            }

            public static string LastWorldPath()
            {
                return MenuStore.Read(Section, "Mundo", "");
            }

            /// <summary>
            /// Finds them in the game's lists, now and then while the title is shown.
            /// </summary>
            public static void Refresh()
            {
                if (looked && Main.GameUpdateCount - lookedAt < 600) return;

                looked = true;
                lookedAt = Main.GameUpdateCount;
                Ready = false;

                var player = MenuStore.Read(Section, "Personagem", "");
                var world = MenuStore.Read(Section, "Mundo", "");
                if (player.Length == 0 || world.Length == 0) return;

                try
                {
                    Content.Relics.Prepare(Content.Relics.On);
                    if (Main.PlayerList == null || Main.PlayerList.Count == 0) Main.LoadPlayers();
                    if (Main.WorldList == null || Main.WorldList.Count == 0) Main.LoadWorlds();
                }
                catch
                {
                    return;
                }

                Player = Main.PlayerList.FirstOrDefault(each => each != null && string.Equals(each.Path, player, StringComparison.OrdinalIgnoreCase));
                World = Main.WorldList.FirstOrDefault(each => each != null && string.Equals(each.Path, world, StringComparison.OrdinalIgnoreCase));
                if (Player == null || World == null || Player.Player == null || !World.IsValid) return;

                var size = BigWorlds.All[BigWorlds.IndexOf(World.WorldSizeX, World.WorldSizeY)].Name;
                var zenite = WorldModes.ModeOf(World.UniqueId);
                var mode = zenite >= 0 ? WorldModes.All[zenite].Name
                    : World.GameMode == 3 ? "Jornada" : World.GameMode == 2 ? "Mestre" : World.GameMode == 1 ? "Perito" : "Clássico";
                var time = Player.GetPlayTime();
                Details = size + "  ·  " + mode + "  ·  " + string.Format("{0:00}:{1:00}:{2:00}", (int) time.TotalHours, time.Minutes, time.Seconds);
                Ready = true;
            }

            /// <summary>
            /// Into the world with the character, as the game's own Play buttons do.
            /// </summary>
            public static void Play()
            {
                if (!Ready) return;

                var journeyPlayer = Player.Player.difficulty == 3;
                var journeyWorld = World.GameMode == 3;
                if (Player.Player.loadStatus != 0 || journeyPlayer != journeyWorld)
                {
                    Main.instance.selectedMenu = 0;
                    return;
                }

                if (BigWorlds.IsBeyondGame(World.WorldSizeX, World.WorldSizeY))
                {
                    try
                    {
                        BigWorlds.Ensure(World.WorldSizeX, World.WorldSizeY);
                    }
                    catch (OutOfMemoryException)
                    {
                        Main.instance.selectedMenu = 0;
                        return;
                    }
                }

                Main.ClearPendingPlayerSelectCallbacks();
                Main.menuMultiplayer = false;
                Main.myPlayer = 0;
                Main.ServerSideCharacter = false;
                Player.SetAsActive();
                World.SetAsActive();
                SoundEngine.PlaySound(10, -1, -1, 1, 1f, 0f);
                Main.clrInput();
                Main.menuMode = 10;
                WorldGen.playWorld();
                looked = false;
            }
        }

        #endregion
    }

    /// <summary>
    /// Changes what one of the game's pictures shows, for all that draw it.
    /// </summary>
    public static class AssetValue
    {
        private static readonly Dictionary<Type, FieldInfo> fields = new Dictionary<Type, FieldInfo>();

        public static void Set(Asset<Texture2D> asset, Texture2D value)
        {
            FieldInfo field;
            var type = asset.GetType();
            if (!fields.TryGetValue(type, out field))
            {
                for (var each = type; each != null && field == null; each = each.BaseType)
                    field = each.GetField("<Value>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
                fields[type] = field;
            }

            if (field != null) field.SetValue(asset, value);
        }
    }
}
