using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.UI.BigProgressBar;
using Terraria.GameInput;
using Terraria.Localization;
using Terraria.UI;

namespace TranscendPlugins.Shared.UI.Game
{
    /// <summary>
    /// The game's settings in the Zênite's look: categories on the left with a search over all of them, and each
    /// option as a row with what it does and its switch, slider or choice. Every row changes the same value the
    /// game's own menu does, and the game saves them as it closes. "Menu clássico" brings the game's own back until
    /// the window closes, for what is not here.
    /// </summary>
    public static class GameOptions
    {
        public static bool Broken;

        /// <summary>
        /// The game's own window for the rest of this opening.
        /// </summary>
        private static bool classic;

        private static int category;
        private static float scroll;
        private static string dragging;
        private static readonly TextBox search = new TextBox();

        private enum Kind
        {
            Slider,
            Switch,
            Choice,
            Pair,
            Colors,
        }

        private sealed class Row
        {
            public string Section;
            public string Name;
            public string About;
            public Kind Kind;
            public Func<float> Get;
            public Action<float> Set;
            public Action Released;
            public Func<string> Value;
            public Func<bool> On;
            public Action Flip;
            public Action Next;
            public string[] Pair;
            public Func<int> Chosen;
            public Color[] Colors;
            public Func<Color> Current;
            public Action<Color> Pick;
            public Func<bool> Shown;
        }

        private sealed class Category
        {
            public string Name;
            public int Icon;
            public bool Cursor;
            public Row[] Rows;
            public Action Open;
            public bool TitleOnly;
        }

        private static Category[] categories;

        public static bool Wanted()
        {
            return Main.ingameOptionsWindow && !classic;
        }

        /// <summary>
        /// Set when Controles or Conquistas is opened from here: leaving it comes back to the settings, where the
        /// game's own would drop the player in the inventory.
        /// </summary>
        private static bool comeBack;

        public static void Update()
        {
            if (comeBack && !Main.inFancyUI)
            {
                comeBack = false;
                if (!Main.gameMenu && GameScreensSettings.Options)
                {
                    IngameOptions.Open();
                    Main.playerInventory = false;
                }
            }

            if (!Main.ingameOptionsWindow)
            {
                classic = false;
                if (search.Focused) TextBox.Unfocus();
                return;
            }

            if (search.Focused && !Main.gameMenu) TextBox.UpdateFocused();
        }

        #region What is in it

        /// <summary>
        /// The game's own text for a value, without the name that comes before it ("Iluminação: Cores" → "Cores").
        /// </summary>
        private static string After(string text)
        {
            if (text == null) return "";
            var colon = text.LastIndexOf(": ", StringComparison.Ordinal);
            return colon >= 0 ? text.Substring(colon + 2) : text;
        }

        private static Row Slider(string section, string name, string about, Func<float> get, Action<float> set, Func<string> value,
            Action released = null)
        {
            return new Row { Section = section, Name = name, About = about, Kind = Kind.Slider, Get = get, Set = set, Value = value, Released = released };
        }

        private static Row Switch(string section, string name, string about, Func<bool> on, Action flip)
        {
            return new Row { Section = section, Name = name, About = about, Kind = Kind.Switch, On = on, Flip = flip };
        }

        private static Row Choice(string section, string name, string about, Func<string> value, Action next)
        {
            return new Row { Section = section, Name = name, About = about, Kind = Kind.Choice, Value = value, Next = next };
        }

        private static Row Pair(string section, string name, string about, string first, string second, Func<int> chosen, Action flip)
        {
            return new Row { Section = section, Name = name, About = about, Kind = Kind.Pair, Pair = new[] { first, second }, Chosen = chosen, Flip = flip };
        }

        private static readonly Color[] CursorColors =
        {
            new Color(255, 50, 95), new Color(255, 206, 72), new Color(120, 220, 120), new Color(90, 200, 255),
            new Color(170, 120, 255), new Color(255, 140, 60), Color.White, new Color(40, 40, 40)
        };

        private static void Build()
        {
            categories = new[]
            {
                new Category
                {
                    Name = "Geral", Icon = 1, Rows = new[]
                    {
                        Slider("Áudio", "Música", "Trilha dos biomas e dos chefes", () => Main.musicVolume, v => Main.musicVolume = v,
                            () => Percent(Main.musicVolume)),
                        Slider("Áudio", "Som", "Golpes, passos e itens", () => Main.soundVolume, v => Main.soundVolume = v, () => Percent(Main.soundVolume)),
                        Slider("Áudio", "Ambiente", "Vento, chuva e bichos", () => Main.ambientVolume, v => Main.ambientVolume = v,
                            () => Percent(Main.ambientVolume)),
                        Slider("Tela", "Aproximação", "O quanto a câmera chega perto do personagem", () => Main.GameZoomTarget - 1f,
                            v => Main.GameZoomTarget = 1f + (float) Math.Round(v * 100f) / 100f, () => Percent(Main.GameZoomTarget)),
                        Slider("Tela", "Escala da interface", "Tamanho do HUD, do inventário e dos menus. Muda quando você solta",
                            () => ((scaleWhileDragging ?? Main.UIScaleWanted) - 0.5f) / 1.5f,
                            v => scaleWhileDragging = (float) Math.Round((v * 1.5f + 0.5f) * 100f) / 100f,
                            () => Percent(scaleWhileDragging ?? Main.UIScaleWanted),
                            () =>
                            {
                                if (scaleWhileDragging.HasValue) Main.UIScale = scaleWhileDragging.Value;
                                scaleWhileDragging = null;
                            }),
                        Switch("Jogabilidade", "Salvar automaticamente", "Salva o mundo e o personagem de tempos em tempos", () => Main.autoSave,
                            () => Main.autoSave = !Main.autoSave),
                        Switch("Jogabilidade", "Pausa automática", "Pausa com o inventário aberto (só jogando sozinho)", () => Main.autoPause,
                            () => Main.autoPause = !Main.autoPause),
                        Switch("Jogabilidade", "Pausar ao desfocar", "Pausa quando a janela do jogo perde o foco", () => !Main.SettingPlayWhenUnfocused,
                            () => Main.SettingPlayWhenUnfocused = !Main.SettingPlayWhenUnfocused),
                        Pair("Jogabilidade", "Bônus de armadura", "Qual tecla ativa o bônus do conjunto", "Para baixo", "Para cima",
                            () => Main.ReversedUpDownArmorSetBonuses ? 1 : 0, () => Main.ReversedUpDownArmorSetBonuses = !Main.ReversedUpDownArmorSetBonuses),
                        Choice("Jogabilidade", "Portas inteligentes", "Abre e fecha portas sozinho quando você passa", DoorsText,
                            DoorOpeningHelper.CyclePreferences),
                        Pair("Jogabilidade", "Controle para pairar", "Como as asas deixam você parado no ar", "Segurar", "Clicar",
                            () => (int) Player.Settings.HoverControl == 0 ? 0 : 1, Player.Settings.CycleHoverControl),
                        Switch("Jogabilidade", "Disparo automático", "Segurar o botão continua atacando com qualquer item",
                            () => Main.SettingsEnabled_AutoReuseAllItems, () => Main.SettingsEnabled_AutoReuseAllItems = !Main.SettingsEnabled_AutoReuseAllItems),
                    }
                },
                new Category
                {
                    Name = "Interface", Icon = 3611, Rows = new[]
                    {
                        Switch("Textos", "Nomes dos itens pegos", "O nome sobe da cabeça quando você pega algo", () => Main.showItemText,
                            () => Main.showItemText = !Main.showItemText),
                        Switch("Textos", "Caixa atrás das dicas", "Fundo escuro atrás do texto que segue o mouse", () => Main.SettingsEnabled_OpaqueBoxBehindTooltips,
                            () => Main.SettingsEnabled_OpaqueBoxBehindTooltips = !Main.SettingsEnabled_OpaqueBoxBehindTooltips),
                        Switch("Textos", "Vida do chefe em números", "Mostra a vida na barra do chefe", () => BigProgressBarSystem.ShowText,
                            BigProgressBarSystem.ToggleShowText),
                        Choice("Textos", "Retratos nas conversas", "Como os moradores aparecem quando falam", () => After(PortraitText()),
                            Main.CycleNPCPortraitMode),
                        Choice("Mapa", "Moldura do minimapa", "A moldura do jogo (o HUD Zênite usa a dele)",
                            () => Language.GetTextValue("UI.MinimapFrame_" + Main.MinimapFrameManagerInstance.ActiveSelectionKeyName),
                            Main.MinimapFrameManagerInstance.CycleSelection),
                        Slider("Mapa", "Tamanho do minimapa", "De metade ao tamanho inteiro", () => (Main.MapScale - 0.5f) / 0.5f,
                            v => Main.MapScale = (float) Math.Round((v * 0.5f + 0.5f) * 100f) / 100f, () => Percent(Main.MapScale)),
                        new Row
                        {
                            Section = "Mapa", Name = "Estilo de vida e mana", About = "Como o jogo desenha corações e estrelas", Kind = Kind.Choice,
                            Value = () => Language.GetTextValue("UI.HealthManaStyle_" + Main.ResourceSetsManager.ActiveSetKeyName),
                            Next = Main.ResourceSetsManager.CycleResourceSet, Shown = () => !GameHud.On
                        },
                        Choice("Mapa", "Progresso de invasões", "Quando aparece a barra de eventos", () => After(Lang.menu[124 + Main.invasionProgressMode].Value),
                            () => Main.invasionProgressMode = (Main.invasionProgressMode + 1) % 3),
                        Switch("Construção", "Prévia ao posicionar", "Mostra o bloco antes de colocar", () => Main.placementPreview,
                            () => Main.placementPreview = !Main.placementPreview),
                        Switch("Construção", "Grade de construção", "Uma grade em volta do mouse", () => Main.MouseShowBuildingGrid,
                            () => Main.MouseShowBuildingGrid = !Main.MouseShowBuildingGrid),
                        Switch("Inventário", "Destacar itens novos", "Brilho nos itens que acabaram de entrar", () => ItemSlot.Options.HighlightNewItems,
                            () => ItemSlot.Options.HighlightNewItems = !ItemSlot.Options.HighlightNewItems),
                        Choice("Inventário", "Lixeira rápida", "O que Ctrl e Shift fazem com um clique", TrashText, NextTrash),
                        Switch("Inventário", "Dicas do controle", "Mostra os botões do controle na tela", () => !Main.GamepadDisableInstructionsDisplay,
                            () => Main.GamepadDisableInstructionsDisplay = !Main.GamepadDisableInstructionsDisplay),
                        Switch("Inventário", "Efeitos chamativos na interface", "Brilhos e piscadas dos menus", () => Main.FlashyEffectsInterface,
                            () => Main.FlashyEffectsInterface = !Main.FlashyEffectsInterface),
                    }
                },
                new Category
                {
                    Name = "Vídeo", Icon = 1071, Rows = new[]
                    {
                        Switch("Tela", "Tela cheia", "Ocupa o monitor inteiro", () => Main.graphics.IsFullScreen, Main.ToggleFullScreen),
                        Choice("Tela", "Resolução", "Tamanho da janela do jogo", () => Main.PendingResolutionWidth + " x " + Main.PendingResolutionHeight,
                            NextResolution),
                        Choice("Tela", "Pular quadros", "Ajuda em computadores lentos", () => After(Lang.menu[247 + (int) Main.FrameSkipMode].Value),
                            Main.CycleFrameSkipMode),
                        Choice("Qualidade", "Iluminação", "Como a luz é calculada", () => After(Language.GetTextValue("UI.LightMode_" + Lighting.Mode)),
                            Lighting.NextLightMode),
                        Choice("Qualidade", "Qualidade", "Detalhe dos efeitos", () => After(Lang.menu[59 + Main.qaStyle].Value),
                            () => Main.qaStyle = (Main.qaStyle + 1) % 4),
                        Slider("Qualidade", "Paralaxe do fundo", "Quanto o fundo se move com você", () => Main.bgScroll / 100f, v =>
                        {
                            Main.bgScroll = (int) (v * 100f);
                            Main.caveParallax = 1f - Main.bgScroll / 500f;
                        }, () => Main.bgScroll + "%"),
                        Choice("Qualidade", "Ondas na água", "Qualidade das ondas", WaveText, () => Main.WaveQuality = (Main.WaveQuality + 1) % 4),
                        Switch("Efeitos", "Fundo", "Desenha o céu e as paisagens", () => Main.BackgroundEnabled, () => Main.BackgroundEnabled = !Main.BackgroundEnabled),
                        Switch("Efeitos", "Sangue e violência", "Sangue e pedaços dos inimigos", () => ChildSafety.Disabled,
                            () => ChildSafety.Disabled = !ChildSafety.Disabled),
                        Switch("Efeitos", "Raios de sol", "Luz do sol entre as árvores", () => Main.ForegroundSunlightEffects,
                            () => Main.ForegroundSunlightEffects = !Main.ForegroundSunlightEffects),
                        Switch("Efeitos", "Distorção do calor", "O ar treme no deserto e no submundo", () => Main.UseHeatDistortion,
                            () => Main.UseHeatDistortion = !Main.UseHeatDistortion),
                        Switch("Efeitos", "Efeitos de tempestade", "Chuva e neve mais fortes na tela", () => Main.UseStormEffects,
                            () => Main.UseStormEffects = !Main.UseStormEffects),
                        Switch("Efeitos", "Plantas com vento", "Grama e árvores balançam", () => Main.SettingsEnabled_TilesSwayInWind,
                            () => Main.SettingsEnabled_TilesSwayInWind = !Main.SettingsEnabled_TilesSwayInWind),
                        Switch("Efeitos", "Tremer a tela", "Explosões e chefes tremem a tela", () => Main.UseScreenShake,
                            () => Main.UseScreenShake = !Main.UseScreenShake),
                        Switch("Efeitos", "Efeitos chamativos no mundo", "Brilhos e flashes no mundo", () => Main.FlashyEffectsWorld,
                            () => Main.FlashyEffectsWorld = !Main.FlashyEffectsWorld),
                    }
                },
                new Category
                {
                    Name = "Cursor", Cursor = true, Rows = new[]
                    {
                        new Row
                        {
                            Section = "Cor", Name = "Cor do cursor", About = "A seta do mouse", Kind = Kind.Colors, Colors = CursorColors,
                            Current = () => Main.mouseColor, Pick = color =>
                            {
                                Main.mouseColor = color;
                                Main.mouseColorSlider.SetHSL(color);
                            }
                        },
                        new Row
                        {
                            Section = "Cor", Name = "Cor da borda", About = "O contorno da seta", Kind = Kind.Colors, Colors = CursorColors,
                            Current = () => Main.MouseBorderColor, Pick = color =>
                            {
                                Main.MouseBorderColor = new Color(color.R, color.G, color.B, Main.MouseBorderColor.A == 0 ? (byte) 255 : Main.MouseBorderColor.A);
                                Main.mouseBorderColorSlider.SetHSL(Main.MouseBorderColor);
                            }
                        },
                        Choice("Mira", "Travar mira", "Como a mira gruda nos inimigos", () => After(LockOnText()), LockOnHelper.CycleUseModes),
                        Switch("Cursor inteligente", "Blocos inteligentes", "Coloca blocos onde faz sentido", () => Player.SmartCursorSettings.SmartBlocksEnabled,
                            () => Player.SmartCursorSettings.SmartBlocksEnabled = !Player.SmartCursorSettings.SmartBlocksEnabled),
                        Pair("Cursor inteligente", "Tecla do cursor inteligente", "Segurar ou apertar para ligar", "Segurar", "Alternar",
                            () => Main.cSmartCursorModeIsToggleAndNotHold ? 1 : 0,
                            () => Main.cSmartCursorModeIsToggleAndNotHold = !Main.cSmartCursorModeIsToggleAndNotHold),
                        Switch("Cursor inteligente", "Machado depois da picareta", "Troca para o machado nas árvores", () => Player.SmartCursorSettings.SmartAxeAfterPickaxe,
                            () => Player.SmartCursorSettings.SmartAxeAfterPickaxe = !Player.SmartCursorSettings.SmartAxeAfterPickaxe),
                    }
                },
                new Category
                {
                    Name = "Idioma", Icon = 531, TitleOnly = true, Rows = Languages()
                },
                new Category
                {
                    Name = "Controles", Icon = 3229, Rows = new Row[0], Open = () =>
                    {
                        if (Main.gameMenu)
                        {
                            // The game's own controls screen at the title, which leads to its keys.
                            TitleClassic = true;
                            CloseAtTitle(1127);
                            return;
                        }

                        IngameOptions.Close(true);
                        IngameFancyUI.OpenKeybinds();
                        comeBack = true;
                    }
                },
                new Category
                {
                    Name = "Conquistas", Icon = 149, Rows = new Row[0], Open = () =>
                    {
                        if (Main.gameMenu)
                        {
                            CloseAtTitle(888);
                            Main.MenuUI.SetState(Main.AchievementsMenu);
                            return;
                        }

                        IngameOptions.Close(true);
                        IngameFancyUI.OpenAchievements();
                        comeBack = true;
                    }
                },
            };
        }

        /// <summary>
        /// The game's languages, one switch each, the one in use on.
        /// </summary>
        private static Row[] Languages()
        {
            var rows = new List<Row>();
            for (var id = 1; id <= 10; id++)
            {
                GameCulture culture;
                try
                {
                    culture = GameCulture.FromLegacyId(id);
                }
                catch (Exception)
                {
                    continue;
                }

                if (culture == null) continue;
                var each = culture;
                // In Portuguese: the game's lettering has no Cyrillic or Chinese letters for the languages' own names.
                var names = new[] { "", "Inglês", "Alemão", "Italiano", "Francês", "Espanhol", "Russo", "Chinês", "Português (Brasil)", "Polonês", "Japonês" };
                var name = id < names.Length ? names[id] : each.CultureInfo.EnglishName;
                rows.Add(Switch("Idioma do jogo", name, "Os textos do jogo. O mod fica em português.",
                    () => Language.ActiveCulture == each, () => LanguageManager.Instance.SetLanguage(each)));
            }

            return rows.ToArray();
        }

        private static float? scaleWhileDragging;

        private static string Percent(float value)
        {
            return (int) Math.Round(value * 100f) + "%";
        }

        private static string DoorsText()
        {
            switch ((int) DoorOpeningHelper.PreferenceSettings)
            {
                case 0: return "Desligadas";
                case 1: return "Só no controle";
                default: return "Ligadas";
            }
        }

        private static string PortraitText()
        {
            switch ((int) Main.DialoguePortraitPreference)
            {
                case 0: return Language.GetTextValue("UI.PortraitsDetailed");
                case 1: return Language.GetTextValue("UI.PortraitsCloseUp");
                case 2: return Language.GetTextValue("UI.PortraitsFullBody");
                default: return Language.GetTextValue("UI.PortraitsDisabled");
            }
        }

        private static string WaveText()
        {
            switch (Main.WaveQuality)
            {
                case 1: return After(Language.GetTextValue("GameUI.QualityLow"));
                case 2: return After(Language.GetTextValue("GameUI.QualityMedium"));
                case 3: return After(Language.GetTextValue("GameUI.QualityHigh"));
                default: return After(Language.GetTextValue("GameUI.QualityOff"));
            }
        }

        private static string LockOnText()
        {
            switch ((int) LockOnHelper.UseMode)
            {
                case 0: return Lang.menu[232].Value;
                case 1: return Lang.menu[233].Value;
                default: return Lang.menu[234].Value;
            }
        }

        private static string TrashText()
        {
            if (ItemSlot.Options.DisableQuickTrash) return "Desligada";
            return ItemSlot.Options.DisableLeftShiftTrashCan ? "Só Ctrl" : "Ctrl e Shift";
        }

        private static void NextTrash()
        {
            if (ItemSlot.Options.DisableQuickTrash)
            {
                ItemSlot.Options.DisableQuickTrash = false;
                ItemSlot.Options.DisableLeftShiftTrashCan = true;
            }
            else if (ItemSlot.Options.DisableLeftShiftTrashCan) ItemSlot.Options.DisableLeftShiftTrashCan = false;
            else
            {
                ItemSlot.Options.DisableQuickTrash = true;
                ItemSlot.Options.DisableLeftShiftTrashCan = false;
            }
        }

        private static void NextResolution()
        {
            var at = 0;
            for (var i = 0; i < Main.numDisplayModes; i++)
                if (Main.displayWidth[i] == Main.PendingResolutionWidth && Main.displayHeight[i] == Main.PendingResolutionHeight)
                {
                    at = i;
                    break;
                }

            at = (at + 1) % Math.Max(1, Main.numDisplayModes);
            Main.PendingResolutionWidth = Main.displayWidth[at];
            Main.PendingResolutionHeight = Main.displayHeight[at];
            Main.SetResolution(Main.PendingResolutionWidth, Main.PendingResolutionHeight);
        }

        #endregion

        #region Drawing

        /// <summary>
        /// Drawn in place of the game's settings window, with the minimap still under it as the game does.
        /// </summary>
        /// <summary>
        /// The item picked in the hotbar when the window was last drawn.
        /// </summary>
        private static int selectedBefore = -1;

        public static void Draw()
        {
            if (categories == null) Build();

            Main.instance.DrawInterface_16_MapOrMinimap();
            PlayerInput.SetZoom_UI();
            Main.spriteBatch.End();
            Paint.Begin();

            Main.LocalPlayer.mouseInterface = true;
            try
            {
                Window(Main.screenWidth, Main.screenHeight, 0);
            }
            finally
            {
                selectedBefore = Main.LocalPlayer.selectedItem;
            }

            // The game's settings window draws the mouse itself, since every layer after it is skipped.
            Main.spriteBatch.End();
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.SamplerStateForCursor, DepthStencilState.None,
                RasterizerState.CullCounterClockwise, null, Main.UIScaleMatrix);
            Main.DrawCursor(Main.DrawThickCursor(false), false);
        }

        #region At the title

        /// <summary>
        /// The same window at the title, in place of the game's lists of settings.
        /// </summary>
        public static bool TitleOpen;

        /// <summary>
        /// Set when the game's own settings were asked for from here; until the title is back, they stay the game's.
        /// </summary>
        public static bool TitleClassic;

        private static readonly UIState blank = new UIState();
        private static bool escapeWasDown = true;

        public static bool TitleWanted
        {
            get { return !Broken && !TitleClassic && GameScreensSettings.Look && GameScreensSettings.Options; }
        }

        public static void OpenAtTitle()
        {
            if (categories == null) Build();
            TitleOpen = true;
            category = 0;
            scroll = 0;
            search.Text = "";
            escapeWasDown = true;
            Main.menuMode = 888;
            Main.MenuUI.SetState(blank);
        }

        private static void CloseAtTitle(int menuMode)
        {
            TitleOpen = false;
            if (search.Focused) TextBox.Unfocus();
            Main.SaveSettings();
            Main.MenuUI.SetState(null);
            Main.menuMode = menuMode;
            SoundEngine.PlaySound(11, -1, -1, 1, 1f, 0f);
        }

        /// <summary>
        /// Called on every update at the title: the window goes when another screen took its place, and the game's own
        /// settings are the Zênite's again once the title is back.
        /// </summary>
        public static void UpdateAtTitle()
        {
            if (!Main.gameMenu)
            {
                TitleOpen = false;
                TitleClassic = false;
                return;
            }

            if (Main.menuMode == 0) TitleClassic = false;
            if (TitleOpen && (Main.menuMode != 888 || !ReferenceEquals(Main.MenuUI.CurrentState, blank))) TitleOpen = false;
            if (TitleOpen && search.Focused) TextBox.UpdateFocused();
        }

        public static void DrawAtTitle(int screenWidth, int screenHeight)
        {
            var escape = Main.keyState.IsKeyDown(Microsoft.Xna.Framework.Input.Keys.Escape);
            var pressed = escape && !escapeWasDown;
            escapeWasDown = escape;
            if (pressed && !search.Focused)
            {
                CloseAtTitle(0);
                return;
            }

            Window(screenWidth, screenHeight, 180);
        }

        #endregion

        private static void Window(int screenWidth, int screenHeight, int top)
        {
            Paint.Rect(new Rectangle(0, 0, screenWidth, screenHeight), new Color(10, 6, 22) * 0.55f);

            var width = Math.Min(1300, screenWidth - 60);
            var height = Math.Min(860, screenHeight - 60 - top);
            var window = new Rectangle((screenWidth - width) / 2, top + (screenHeight - top - height) / 2, width, height);
            Paint.Shine(window, new Color(110, 70, 200) * 0.35f, 20);
            Paint.Box(window, Paint.Back * 0.97f, Paint.Edge, 18);
            Paint.Fade(new Rectangle(window.X + 20, window.Y + 1, window.Width - 40, 2), Paint.Gold, Paint.Purple, true);

            Header(window);

            var side = new Rectangle(window.X + 18, window.Y + 92, 280, window.Height - 110);
            Sidebar(side);

            var content = new Rectangle(side.Right + 22, window.Y + 92, window.Right - 22 - (side.Right + 22), window.Height - 110);
            Content(content);

            if (dragging != null && !Main.mouseLeft) Release();
        }

        private static void Header(Rectangle window)
        {
            var icon = Paint.Picture("Images/UI/Camera_1");
            Main.spriteBatch.Draw(icon, new Vector2(window.X + 26, window.Y + 24), Color.White);
            Paint.Title("Configurações", window.X + 70, window.Y + 42, 0.6f);

            var box = new Rectangle(window.X + window.Width / 2 - 230, window.Y + 22, 460, 40);
            Paint.SearchBox(box, search.Text, "Procurar opção  (ex.: volume, zoom, mapa)", search.Focused);
            if (Paint.Clicked(box)) search.Focus();
            else if (Main.mouseLeft && Main.mouseLeftRelease && search.Focused && !Paint.Over(box)) TextBox.Unfocus();

            var close = new Rectangle(window.Right - 70, window.Y + 22, 48, 40);
            if (Paint.Button(close, "X", false, 0.9f))
            {
                if (Main.gameMenu) CloseAtTitle(0);
                else IngameOptions.Close();
            }

            var zenite = new Rectangle(close.X - 10 - 170, window.Y + 22, 170, 40);

            if (!Main.gameMenu && Paint.Button(zenite, "Menu Zênite", false, 0.8f))
            {
                IngameOptions.Close(true);
                Main.playerInventory = false;
                OpenZeniteMenu = true;
            }

            Paint.Rect(new Rectangle(window.X + 16, window.Y + 80, window.Width - 32, 2), Paint.Line);
        }

        /// <summary>
        /// Asked of the menu by the settings window's button; the menu opens it on its next update.
        /// </summary>
        public static bool OpenZeniteMenu;

        private static void Sidebar(Rectangle side)
        {
            Paint.Box(side, new Color(18, 12, 34), new Color(50, 38, 88), 14);
            var searching = search.Text.Length > 0;
            var slot = 0;
            for (var i = 0; i < categories.Length; i++)
            {
                if (categories[i].TitleOnly && !Main.gameMenu) continue;
                var row = new Rectangle(side.X + 10, side.Y + 12 + slot++ * 58, side.Width - 20, 50);
                var on = i == category && !searching;
                var hot = Paint.Over(row);
                if (on)
                {
                    Paint.Box(row, new Color(70, 46, 120), Paint.Gold, 12);
                    Paint.Rect(new Rectangle(row.X + 3, row.Y + 10, 4, row.Height - 20), Paint.Gold);
                }
                else if (hot) Paint.Box(row, Paint.Raised, Paint.Edge, 12);

                Icon(categories[i], new Vector2(row.X + 36, row.Center.Y));
                Paint.Text(categories[i].Name, row.X + 70, row.Center.Y, on || hot ? Color.White : Paint.Soft, 0.92f);
                if (categories[i].Open != null) Paint.TextRight("›", row.Right - 16, row.Center.Y, Paint.Dim, 1f);

                if (!Paint.Clicked(row)) continue;
                if (categories[i].Open != null) categories[i].Open();
                else
                {
                    category = i;
                    scroll = 0;
                    search.Text = "";
                }
            }

            var bottom = side.Bottom - 12;
            var save = new Rectangle(side.X + 12, bottom - 46, side.Width - 24, 46);
            var close = new Rectangle(side.X + 12, save.Y - 54, side.Width - 24, 46);
            var old = new Rectangle(side.X + 12, close.Y - 54, side.Width - 24, 46);
            Paint.Rect(new Rectangle(side.X + 16, (Main.gameMenu ? close.Y : old.Y) - 14, side.Width - 32, 2), Paint.Line);

            if (Main.gameMenu)
            {
                // At the title: the game's own lists, and back to the title; there is nothing to save and leave.
                if (Paint.Button(close, "Menu clássico", false, 0.82f))
                {
                    TitleClassic = true;
                    CloseAtTitle(11);
                }

                if (Paint.Button(save, "Voltar", false, 0.9f)) CloseAtTitle(0);
                return;
            }

            if (Paint.Button(old, "Menu clássico", false, 0.82f)) classic = true;
            if (Paint.Button(close, "Fechar menu", false, 0.82f)) IngameOptions.Close();

            var hotSave = Paint.Over(save);
            Paint.FadeBox(save, hotSave ? new Color(230, 90, 110) : new Color(200, 70, 90), new Color(140, 30, 60), false, 12);
            Paint.Box(save, Color.Transparent, new Color(255, 150, 160), 12);
            Paint.TextCentered("Salvar e sair", save.Center.X, save.Center.Y, Color.White, 0.9f);
            if (Paint.Clicked(save))
            {
                IngameOptions.Close();
                Main.menuMode = 10;
                Main.gameMenu = true;
                WorldGen.SaveAndQuit(null);
            }
        }

        private static void Icon(Category each, Vector2 center)
        {
            if (each.Cursor)
            {
                var cursor = TextureAssets.Cursors[0].Value;
                Paint.Draw(cursor, center, null, 1.4f, Main.mouseColor);
                return;
            }

            Main.instance.LoadItem(each.Icon);
            var texture = TextureAssets.Item[each.Icon].Value;
            var frame = Main.itemAnimations[each.Icon] != null ? Main.itemAnimations[each.Icon].GetFrame(texture) : texture.Bounds;
            var scale = Math.Min(1f, 32f / Math.Max(frame.Width, frame.Height));
            Paint.Draw(texture, center, frame, scale);
        }

        private static void Content(Rectangle content)
        {
            var query = search.Text.Trim().ToLowerInvariant();
            List<Row> rows;
            if (query.Length > 0)
                rows = categories.SelectMany(each => each.Rows)
                    .Where(row => (row.Name + " " + row.About + " " + row.Section).ToLowerInvariant().Contains(query)).ToList();
            else rows = categories[category].Rows.ToList();
            rows = rows.Where(row => row.Shown == null || row.Shown()).ToList();

            // How tall it all is, for the scroll.
            var total = 0;
            string section = null;
            foreach (var row in rows)
            {
                if (row.Section != section)
                {
                    section = row.Section;
                    total += 44;
                }

                total += 62;
            }

            var room = content.Height;
            if (Paint.Over(content) && PlayerInput.ScrollWheelDeltaForUI != 0)
            {
                scroll -= PlayerInput.ScrollWheelDeltaForUI / 120f * 62f;
                PlayerInput.ScrollWheelDeltaForUI = 0;

                // The game has already spent the wheel on the hotbar: the item goes back to the one picked before.
                var player = Main.LocalPlayer;
                if (!Main.gameMenu && selectedBefore >= 0 && selectedBefore < 10 && player.itemAnimation == 0) player.selectedItemState.Select(selectedBefore);
            }

            scroll = MathHelper.Clamp(scroll, 0f, Math.Max(0, total - room));

            var listWidth = total > room ? content.Width - 18 : content.Width;
            Paint.BeginClip(content);
            var y = content.Y - (int) scroll;
            section = null;
            if (rows.Count == 0) Paint.TextCentered("Nada com esse nome aqui.", content.Center.X, content.Y + 40, Paint.Dim, 0.9f);

            foreach (var row in rows)
            {
                if (row.Section != section)
                {
                    section = row.Section;
                    Paint.Title(section, content.X + 4, y + 22, 0.45f);
                    y += 44;
                }

                if (y + 56 >= content.Y && y <= content.Bottom) DrawRow(new Rectangle(content.X, y, listWidth, 56), row);
                y += 62;
            }

            Paint.EndClip();

            if (total > room)
            {
                var track = new Rectangle(content.Right - 8, content.Y, 8, content.Height);
                Paint.Box(track, new Color(18, 12, 34), Color.Transparent, 4, 0);
                var thumb = Math.Max(40, (int) (track.Height * room / (float) total));
                var at = (int) ((track.Height - thumb) * (scroll / Math.Max(1f, total - room)));
                Paint.Box(new Rectangle(track.X, track.Y + at, 8, thumb), new Color(110, 80, 180), Color.Transparent, 4, 0);
            }
        }

        private static void DrawRow(Rectangle area, Row row)
        {
            var hot = Paint.Over(area);
            Paint.Box(area, hot ? new Color(46, 34, 84) : new Color(28, 20, 52), hot ? new Color(110, 80, 180) : new Color(44, 34, 78), 12);
            Paint.Text(row.Name, area.X + 18, area.Y + 18, Color.White, 0.88f);
            Paint.Text(row.About, area.X + 18, area.Y + 39, Paint.Dim, 0.66f);

            var right = area.Right - 18;
            switch (row.Kind)
            {
                case Kind.Slider:
                {
                    var pill = new Rectangle(right - 66, area.Y + 12, 66, 32);
                    Paint.Box(pill, Paint.Field, new Color(80, 62, 136), 10);
                    Paint.TextCentered(row.Value(), pill.Center.X, pill.Center.Y, Color.White, 0.78f);
                    var bar = new Rectangle(pill.X - 20 - 260, area.Y + 22, 260, 12);
                    Slider(bar, row);
                    break;
                }
                case Kind.Switch:
                {
                    var on = row.On();
                    var toggle = new Rectangle(right - 56, area.Y + 14, 56, 28);
                    if (Paint.Toggle(toggle, on) || (Paint.Clicked(area))) row.Flip();
                    Paint.TextRight(on ? "Ligado" : "Desligado", toggle.X - 12, area.Center.Y, on ? Paint.Good : Paint.Dim, 0.74f);
                    break;
                }
                case Kind.Choice:
                {
                    var text = row.Value();
                    var width = Math.Max(150, (int) Paint.Measure(text, 0.78f).X + 60);
                    var box = new Rectangle(right - width, area.Y + 11, width, 34);
                    var hotBox = Paint.Over(box);
                    Paint.Box(box, Paint.Field, hotBox ? Paint.Gold : new Color(80, 62, 136), 17);
                    Paint.TextCentered(text, box.Center.X, box.Center.Y, Color.White, 0.78f);
                    Paint.Text("‹", box.X + 12, box.Center.Y, Paint.Dim, 0.9f);
                    Paint.TextRight("›", box.Right - 12, box.Center.Y, Paint.Dim, 0.9f);
                    if (Paint.Clicked(box)) row.Next();
                    break;
                }
                case Kind.Pair:
                {
                    var widths = row.Pair.Select(each => (int) Paint.Measure(each, 0.75f).X + 32).ToArray();
                    var whole = new Rectangle(right - widths.Sum() - 8, area.Y + 10, widths.Sum() + 8, 36);
                    Paint.Box(whole, Paint.Field, new Color(80, 62, 136), 18);
                    var x = whole.X + 4;
                    for (var i = 0; i < 2; i++)
                    {
                        var part = new Rectangle(x, whole.Y + 4, widths[i], 28);
                        var chosen = row.Chosen() == i;
                        if (chosen) Paint.Box(part, Paint.Purple, Paint.Gold, 14);
                        Paint.TextCentered(row.Pair[i], part.Center.X, part.Center.Y, chosen ? Color.White : Paint.Soft, 0.75f);
                        if (!chosen && Paint.Clicked(part)) row.Flip();
                        x += widths[i];
                    }

                    break;
                }
                case Kind.Colors:
                {
                    var current = row.Current();
                    for (var i = row.Colors.Length - 1; i >= 0; i--)
                    {
                        var swatch = new Rectangle(right - (row.Colors.Length - i) * 38, area.Y + 12, 32, 32);
                        var same = Math.Abs(current.R - row.Colors[i].R) + Math.Abs(current.G - row.Colors[i].G) + Math.Abs(current.B - row.Colors[i].B) < 30;
                        Paint.Box(swatch, row.Colors[i], same ? Paint.Gold : Paint.Over(swatch) ? Color.White : new Color(80, 62, 136), 16, same ? 3 : 2);
                        if (Paint.Clicked(swatch)) row.Pick(row.Colors[i]);
                    }

                    break;
                }
            }
        }

        private static void Slider(Rectangle bar, Row row)
        {
            var id = row.Name;
            var grab = new Rectangle(bar.X - 10, bar.Y - 10, bar.Width + 20, bar.Height + 20);
            if (dragging == null && Paint.Over(grab) && Main.mouseLeft && Main.mouseLeftRelease)
            {
                dragging = id;
                Main.mouseLeftRelease = false;
            }

            if (dragging == id && Main.mouseLeft)
            {
                var share = MathHelper.Clamp((Main.mouseX - bar.X) / (float) bar.Width, 0f, 1f);
                row.Set(share);
                if (id == "Música" || id == "Som" || id == "Ambiente") SoundEngine.PlaySound(12, -1, -1, 1, 1f, 0f);
            }

            var value = MathHelper.Clamp(row.Get(), 0f, 1f);
            Paint.Box(bar, new Color(16, 10, 30), new Color(60, 46, 100), 6);
            var fill = Math.Max(8, (int) ((bar.Width - 4) * value));
            Paint.FadeBox(new Rectangle(bar.X + 2, bar.Y + 2, fill, bar.Height - 4), new Color(150, 90, 230), Paint.Gold, true, 4);
            var knob = new Rectangle(bar.X + 2 + (int) ((bar.Width - 4) * value) - 12, bar.Center.Y - 12, 24, 24);
            Main.spriteBatch.Draw(Paint.Dot, knob, new Color(120, 80, 40));
            Main.spriteBatch.Draw(Paint.Dot, new Rectangle(knob.X + 2, knob.Y + 2, 20, 20), dragging == id || Paint.Over(grab) ? Color.White : new Color(255, 240, 200));
        }

        private static void Release()
        {
            var row = categories.SelectMany(each => each.Rows).FirstOrDefault(each => each.Name == dragging);
            dragging = null;
            if (row != null && row.Released != null) row.Released();
        }

        #endregion
    }
}
