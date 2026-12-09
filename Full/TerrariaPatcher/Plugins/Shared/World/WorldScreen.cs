using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.GameContent.UI.States;
using Terraria.IO;
using Terraria.Localization;
using Terraria.Social;
using Terraria.UI;
using Terraria.WorldBuilding;

namespace TranscendPlugins.Shared.World
{
    /// <summary>
    /// The game's own world creation screen, with more in it, made of the game's own buttons: short names, a seed
    /// row (random, typed, or the famous and secret ones, all of them), six sizes, six difficulties and seven kinds
    /// of evil. Whatever needs the Zênite says so where it is chosen.
    /// </summary>
    public static class WorldScreen
    {
        private const BindingFlags Inside = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private const float Row = 48f;

        /// <summary>
        /// The window's width. The game's is 500; wider, a size or difficulty row fits all six in one line.
        /// </summary>
        private const float Width = 800f;

        /// <summary>
        /// Rows this screen has more than the game's three: the seed row, and a second one for the evils.
        /// </summary>
        private const int ExtraRows = 2;

        public const int EvilRandom = 0, EvilCorruption = 1, EvilCrimson = 2, EvilMixed = 3, EvilNone = 4, EvilHallow = 5,
            EvilEverywhere = 6;

        private static readonly string[] EvilNames =
            { "Aleatória", "Corrupção", "Carmim", "Mesclado", "Sem infecção", "Sagrado", "Tudo infectado" };

        private static readonly string[] EvilAbout =
        {
            "Aleatória: Corrupção ou Carmim, por sorteio.",
            "Corrupção: o mal roxo, com abismos e Devoradores.",
            "Carmim: o mal vermelho, com carne e Rostos de Carne.",
            "Mesclado (Zênite): Corrupção e Carmim no mesmo mundo, com as duas pedras e os dois chefes. O resto do mundo é normal, e " +
            "ele abre em qualquer lugar, até sem o mod.",
            "Sem infecção: nenhum mal no mundo (seed secreta do jogo). Mais tranquilo, mas sem os itens deles até o Hardmode.",
            "Sagrado: o Sagrado já na superfície desde o começo (seed secreta do jogo), além do mal sorteado.",
            "Tudo infectado: o mundo nasce tomado pela infecção (seed secreta do jogo). Para quem quer sofrer."
        };

        private static readonly Color[] EvilColors =
        {
            Color.White, Color.MediumPurple, Color.IndianRed, Color.Lerp(Color.MediumPurple, Color.IndianRed, 0.5f),
            Color.LightGreen, Color.HotPink, Color.OrangeRed
        };

        private static readonly string[] EvilIcons =
        {
            "IconEvilRandom", "IconEvilCorruption", "IconEvilCrimson", "zenite:EvilMixed", "zenite:EvilNone", "zenite:EvilHallow",
            "zenite:EvilEverywhere"
        };

        /// <summary>
        /// The secret seeds three of the evils are, by name in <see cref="WorldGen.SecretSeed"/>.
        /// </summary>
        private static readonly string[] EvilSeeds = { null, null, null, null, "noInfection", "hallowOnTheSurface", "worldIsInfected" };

        private static UIWorldCreation prepared;
        private static UIText description;

        private static readonly List<GroupOptionButton<int>> seedButtons = new List<GroupOptionButton<int>>();
        private static readonly List<GroupOptionButton<int>> sizeButtons = new List<GroupOptionButton<int>>();
        private static readonly List<GroupOptionButton<int>> modeButtons = new List<GroupOptionButton<int>>();
        private static readonly List<GroupOptionButton<int>> evilButtons = new List<GroupOptionButton<int>>();

        private static int mode = WorldModes.Classic;
        private static int evil = EvilRandom;

        /// <summary>
        /// The secret seeds this screen switched on for an evil, to switch off again when another is picked.
        /// </summary>
        private static readonly HashSet<string> ourSeeds = new HashSet<string>();

        /// <summary>
        /// Called on every update. Prepares the screen once each time it opens, keeps its buttons lit right, and makes
        /// room for big worlds in the list before one is opened.
        /// </summary>
        public static void Update()
        {
            if (Main.MenuUI == null) return;

            var state = Main.MenuUI.CurrentState;

            if (state is UIWorldSelect)
            {
                RoomForListedWorlds();
                return;
            }

            var creation = state as UIWorldCreation;
            if (creation == null) return;

            if (!ReferenceEquals(creation, prepared))
            {
                prepared = creation;
                ForgeShown = WorldForge.Wanted;
                if (ForgeShown) PrepareForge(creation);
                else Prepare(creation);
            }

            // The Forja draws the whole screen itself.
            if (ForgeShown) return;

            Light(creation);
            Center();
        }

        #region Preparing the screen

        /// <summary>
        /// Whether the screen open now is the Forja de Mundos, decided as it opened.
        /// </summary>
        public static bool ForgeShown;

        private static void PrepareForge(UIWorldCreation state)
        {
            ourSeeds.Clear();
            mode = ModeOfGame(Main.GameMode);
            evil = WorldGen.WorldGenParam_Evil == 0 ? EvilCorruption : WorldGen.WorldGenParam_Evil == 1 ? EvilCrimson : EvilRandom;
            if (BigWorlds.IndexOf(Main.maxTilesX, Main.maxTilesY) < 0) ClickSize(state, BigWorlds.Medium);

            SetName(state, WorldNames.Next());
            UnlockAllSecretSeeds();

            // The game's own pieces stay, as its drawing and controller support read them, but far off the screen
            // and deaf to the mouse; its state stays too, for the keyboard, the seeds menu and going back.
            foreach (var child in state.Children)
            {
                child.Left.Set(-40000f, 0f);
                child.IgnoresMouseInteraction = true;
            }

            state.Recalculate();
        }

        #region For the Forja

        public static int Mode { get { return mode; } }
        public static int Evil { get { return evil; } }
        public static int EvilCount { get { return EvilNames.Length; } }
        public static string EvilName { get { return EvilNames[evil]; } }
        public static Color EvilColor { get { return EvilColorOf(evil); } }
        public static string EvilNameOf(int i) { return EvilNames[i]; }
        public static string EvilAboutOf(int i) { return EvilAbout[i]; }
        public static string EvilIconOf(int i) { return EvilIcons[i]; }

        public static Color EvilColorOf(int i)
        {
            return i == EvilRandom ? new Color(230, 230, 255) : EvilColors[i];
        }

        public static bool IsOurs(WorldGen.SecretSeed seed)
        {
            return ourSeeds.Any(name => ReferenceEquals(SecretSeedNamed(name), seed));
        }

        public static string NameOf(UIWorldCreation state)
        {
            return Get<string>(state, "_optionwWorldName") ?? "";
        }

        public static string SeedOf(UIWorldCreation state)
        {
            return Get<bool>(state, "_isSpecialSeedText") ? "" : Get<string>(state, "_optionSeed") ?? "";
        }

        public static string SeedText
        {
            get { return prepared == null ? "" : Get<string>(prepared, "_optionSeed") ?? ""; }
        }

        public static void SetName(UIWorldCreation state, string name)
        {
            Set(state, "_optionwWorldName", name);
            Call(state, "UpdateInputFields");
        }

        /// <summary>
        /// One of the game's own buttons of this screen, as if clicked.
        /// </summary>
        public static void Run(UIWorldCreation state, string method)
        {
            SoundEngine.PlaySound(10, -1, -1, 1, 1f, 0f);
            Call(state, method, new UIMouseEvent(null, Vector2.Zero), null);
        }

        public static void Back(UIWorldCreation state)
        {
            SoundEngine.PlaySound(11, -1, -1, 1, 1f, 0f);
            var back = typeof(UIWorldCreation).GetMethod("GoBack", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (back != null) back.Invoke(null, null);
        }

        /// <summary>
        /// What the chosen options need, said plainly, or nothing.
        /// </summary>
        public static string Warning()
        {
            var needs = new List<string>();
            var size = BigWorlds.IndexOf(Main.maxTilesX, Main.maxTilesY);
            if (size >= 0 && BigWorlds.IsBeyondGame(Main.maxTilesX, Main.maxTilesY))
                needs.Add(BigWorlds.All[size].Name + ": todos do lobby com o Zênite, " + (BigWorlds.All[size].Needs ?? "8 GB de RAM") +
                          ", e só abre com o Zênite");
            if (WorldModes.All[mode].Strength.HasValue) needs.Add(WorldModes.All[mode].Name + ": a força vale no solo");
            return needs.Count == 0 ? null : "Atenção: " + string.Join("; ", needs.ToArray()) + ".";
        }

        #endregion

        private static void Prepare(UIWorldCreation state)
        {
            seedButtons.Clear();
            sizeButtons.Clear();
            modeButtons.Clear();
            evilButtons.Clear();
            ourSeeds.Clear();

            mode = ModeOfGame(Main.GameMode);
            evil = WorldGen.WorldGenParam_Evil == 0 ? EvilCorruption : WorldGen.WorldGenParam_Evil == 1 ? EvilCrimson : EvilRandom;

            // A short name, which the dice beside it also gives from now on.
            Set(state, "_optionwWorldName", WorldNames.Next());
            Call(state, "UpdateInputFields");

            UnlockAllSecretSeeds();

            var namePlate = Get<UIElement>(state, "_namePlate");
            if (namePlate == null || namePlate.Parent == null) return;

            var container = namePlate.Parent;
            foreach (var child in container.Children.OfType<GroupOptionButton<bool>>().Take(1))
                child.OnLeftMouseDown += (evt, element) =>
                {
                    Set(state, "_optionwWorldName", WorldNames.Next());
                    Call(state, "UpdateInputFields");
                };

            // Where the game's rows start: just under the seed.
            var firstSeparator = container.Children.OfType<UIHorizontalSeparator>().FirstOrDefault();
            if (firstSeparator == null) return;
            var top = firstSeparator.Top.Pixels + 6f;

            // The game's rows, which go once ours are all in place. If making ours fails, the game's screen stays.
            var old = container.Children.Where(child =>
            {
                var type = child.GetType();
                var gameRow = type.IsGenericType && type.GetGenericTypeDefinition() == typeof(GroupOptionButton<>) &&
                              type.GetGenericArguments()[0] != typeof(bool);
                return gameRow || child is UIHorizontalSeparator || child is UISlicedImage;
            }).ToList();
            var before = container.Children.ToList();

            try
            {
                Build(state, container, top);
            }
            catch (Exception)
            {
                foreach (var child in container.Children.Except(before).ToList()) child.Remove();
                seedButtons.Clear();
                sizeButtons.Clear();
                modeButtons.Clear();
                evilButtons.Clear();
                throw;
            }

            foreach (var child in old) child.Remove();

            Call(state, "AddDescriptionPanel", container, top + Row * (3 + ExtraRows), "desc");
            description = Get<UIText>(state, "_descriptionText");

            // The window grows by the rows added, and is wider; it is kept centred, under the game's logo.
            var extra = Row * ExtraRows;
            var panel = container.Parent == null ? null : container.Parent.Parent;
            var outer = panel == null ? null : panel.Parent;
            window = null;
            if (panel != null && outer != null)
            {
                panel.Height.Pixels += extra;
                outer.Height.Pixels += extra;
                outer.Width.Pixels = Width;
                gameTop = outer.Top.Pixels;
                window = outer;
                TakeOverCreate(state, outer);

                // Under the Zênite's larger logo, with a title as its other screens have.
                var title = PluginLoader.Loader.GetPlugin("TitleScreen");
                if (title != null && title.Enabled)
                {
                    gameTop = Math.Max(gameTop, 208f);
                    var banner = new UITextPanel<LocalizedText>(Text("Criar Mundo"), 0.8f, true)
                    {
                        HAlign = 0.5f, BackgroundColor = new Color(90, 50, 150), BorderColor = new Color(255, 210, 90)
                    };
                    // The game leaves the top 50 of the window empty, over its panel; the title sits there.
                    banner.Top.Set(2f, 0f);
                    banner.SetPadding(15f);
                    outer.Append(banner);
                }
            }

            state.Recalculate();

            // The name and seed were shortened to the game's narrower window; shown again, they fit the wider one.
            Call(state, "UpdateInputFields");
        }

        private static UIElement window;
        private static float gameTop;

        /// <summary>
        /// In the middle of the screen when there is room under the logo, or as high as the game puts it, or higher
        /// on a short screen so the buttons stay on it.
        /// </summary>
        private static void Center()
        {
            if (window == null) return;

            var screen = Main.screenHeight / Main.UIScale;
            var height = window.Height.Pixels;
            var middle = (screen - height) / 2f;
            var top = middle >= gameTop ? middle : Math.Max(10f, Math.Min(gameTop, screen - height - 10f));
            if (Math.Abs(window.Top.Pixels - top) < 0.5f) return;

            window.Top.Pixels = top;
            window.Recalculate();
        }

        private static void Build(UIWorldCreation state, UIElement container, float top)
        {
            var y = top;
            Separator(container, y + 2f);

            Buttons(state, container, seedButtons, y, 3, new[] { "Aleatória", "Digitar", "Famosas" },
                new[]
                {
                    "Seed aleatória: um mundo novo e diferente a cada vez.",
                    "Digitar: escreva a seed de um mundo que você quer repetir.",
                    "Famosas e secretas: as seeds famosas do jogo (Not the Bees, For the Worthy, Mundo Bêbado, Zenith e outras) " +
                    "e as 38 secretas, cada uma com a explicação. Dá para juntar várias."
                },
                new[] { Color.White, Color.White, Color.Gold },
                new[] { "zenite:SeedRandom", "zenite:SeedTyped", "zenite:SeedFamous" }, option => ClickSeed(state, option), null);
            y += Row;
            Separator(container, y);

            // From the game's cyan to its green, as its three sizes are.
            Buttons(state, container, sizeButtons, y, BigWorlds.All.Length, BigWorlds.All.Select(size => size.Name).ToArray(),
                BigWorlds.All.Select(size => size.About).ToArray(),
                Enumerable.Range(0, BigWorlds.All.Length)
                    .Select(i => Color.Lerp(Color.Cyan, Color.LimeGreen, i / (float) (BigWorlds.All.Length - 1))).ToArray(),
                new[] { "zenite:SizeTiny", "zenite:SizeTiny", "IconSizeSmall", "IconSizeMedium", "IconSizeLarge", "zenite:SizeHuge", "zenite:SizeMega", "zenite:SizeMega" },
                option => ClickSize(state, option), "size");
            y += Row;
            Separator(container, y);

            Buttons(state, container, modeButtons, y, 6, WorldModes.All.Select(each => each.Name).ToArray(),
                new[]
                {
                    Language.GetTextValue("UI.WorldDescriptionCreative"), WorldModes.All[WorldModes.Calm].About,
                    Language.GetTextValue("UI.WorldDescriptionNormal"), Language.GetTextValue("UI.WorldDescriptionExpert"),
                    Language.GetTextValue("UI.WorldDescriptionMaster"), WorldModes.All[WorldModes.Legendary].About
                },
                new[] { Main.creativeModeColor, Color.LightGreen, Color.White, Main.mcColor, Main.hcColor, Color.Crimson },
                new[]
                {
                    "IconDifficultyCreative", "zenite:ModeCalm", "IconDifficultyNormal", "IconDifficultyExpert",
                    "IconDifficultyMaster", "zenite:ModeLegendary"
                },
                option => ClickMode(state, option), "difficulty");
            y += Row;
            Separator(container, y);

            Buttons(state, container, evilButtons, y, 4, EvilNames, EvilAbout, EvilColors, EvilIcons,
                option => ClickEvil(state, option), "evil");
            y += Row * 2;
            Separator(container, y);
        }

        private static void Buttons(UIWorldCreation state, UIElement container, List<GroupOptionButton<int>> list, float top,
            int perRow, string[] names, string[] abouts, Color[] colors, string[] icons, Action<int> click, string snapGroup)
        {
            for (var i = 0; i < names.Length; i++)
            {
                var option = i;
                var row = i / perRow;
                var inRow = Math.Min(perRow, names.Length - row * perRow);
                var column = i % perRow;
                var about = abouts[i];

                // The name takes the room right of the icon, and shrinks to fit there. The Zênite's own icons are
                // drawn where the game draws its own, at their whole size.
                var own = icons[i].StartsWith("zenite:") ? icons[i].Substring(7) : null;
                var button = new GroupOptionButton<int>(option, Text(names[i]), Text(about), colors[i],
                    own == null ? "Images/UI/WorldCreation/" + icons[i] : null, 0.95f, 1f, 34f);
                if (own != null) button.Append(new OwnIcon(own));
                foreach (var title in button.Children.OfType<UIText>()) title.DynamicallyScaleDownToWidth = true;
                button.Width = StyleDimension.FromPixelsAndPercent(-4 * (inRow - 1), 1f / inRow);
                button.HAlign = inRow == 1 ? 0f : column / (float) (inRow - 1);
                button.Top.Set(top + row * Row, 0f);
                button.OnLeftMouseDown += (evt, element) => click(option);
                button.OnMouseOver += (evt, element) =>
                {
                    if (description != null) description.SetText(about);
                };
                button.OnMouseOut += (evt, element) => ShowWarning(state);

                // The game's controller support looks for the size, difficulty and evil rows by these names, and
                // stops with an error if any of them is missing.
                if (snapGroup != null) button.SetSnapPoint(snapGroup, option);

                container.Append(button);
                list.Add(button);
            }
        }

        private static void Separator(UIElement container, float top)
        {
            var separator = new UIHorizontalSeparator(2, true)
            {
                Width = StyleDimension.FromPercent(1f),
                Top = StyleDimension.FromPixels(top - 8f),
                Color = Color.Lerp(Color.White, new Color(63, 65, 151, 255), 0.85f) * 0.9f
            };
            container.Append(separator);
        }

        /// <summary>
        /// The Create button makes the world here, with what this screen adds: room for a big world, the evil's
        /// secret seed, and both evils mixed.
        /// </summary>
        private static void TakeOverCreate(UIWorldCreation state, UIElement outer)
        {
            foreach (var child in outer.Children)
            {
                var button = child as UITextPanel<LocalizedText>;
                if (button == null || button.HAlign < 0.9f) continue;

                var field = typeof(UIElement).GetField("OnLeftMouseDown", BindingFlags.Instance | BindingFlags.NonPublic);
                if (field == null) return;

                field.SetValue(button, null);
                button.OnLeftMouseDown += (evt, element) => Create(state);
                return;
            }
        }

        /// <summary>
        /// The game's secret seeds are only listed once each one's text has been typed. All of them are listed here,
        /// for this session only, without touching what the game saves.
        /// </summary>
        private static void UnlockAllSecretSeeds()
        {
            try
            {
                SecretSeedsTracker.PrepareInterface();
                var list = typeof(SecretSeedsTracker).GetField("_seedsForInterface", BindingFlags.Static | BindingFlags.NonPublic)
                    .GetValue(null) as List<WorldGen.SecretSeed>;
                if (list == null) return;

                foreach (var seed in WorldGen.SecretSeed.AllSecretSeeds)
                {
                    if (seed == null || list.Contains(seed)) continue;

                    // Its name stands in for the text nobody knows: the game only ever uses it to remember which it was.
                    if (string.IsNullOrEmpty(seed.TextThatWasUsedToUnlock))
                        seed.TextThatWasUsedToUnlock = seed.Localization.Substring(seed.Localization.LastIndexOf('.') + 1).ToLowerInvariant();
                    list.Add(seed);
                }

                // Sorted again, as the game does.
                SecretSeedsTracker.PrepareInterface();
            }
            catch (Exception)
            {
                // The game's own list stays as it was.
            }
        }

        #endregion

        #region Choosing

        public static void ClickSeed(UIWorldCreation state, int option)
        {
            var none = new UIMouseEvent(null, Vector2.Zero);
            if (option == 0)
            {
                Call(state, "ClearSeed");
                ourSeeds.Clear();
                ApplyEvilSeed();
            }
            else if (option == 1)
            {
                Call(state, "Click_SetSeed", none, null);
            }
            else
            {
                Call(state, "ClickAdvancedSeedMenu", none, null);
            }
        }

        public static void ClickSize(UIWorldCreation state, int option)
        {
            Main.maxTilesX = BigWorlds.All[option].Width;
            Main.maxTilesY = BigWorlds.All[option].Height;
            Call(state, "UpdatePreviewPlate");
        }

        public static void ClickMode(UIWorldCreation state, int option)
        {
            mode = option;
            SetProperty(state, "_optionDifficulty", WorldModes.All[option].Base);
            Call(state, "UpdatePreviewPlate");
        }

        public static void ClickEvil(UIWorldCreation state, int option)
        {
            evil = option;
            WorldGen.WorldGenParam_Evil = option == EvilCorruption || option == EvilMixed ? 0 : option == EvilCrimson ? 1 : -1;
            ApplyEvilSeed();
            Call(state, "UpdatePreviewPlate");
        }

        /// <summary>
        /// Switches on the secret seed the chosen evil is, and off the one picked here before.
        /// </summary>
        private static void ApplyEvilSeed()
        {
            foreach (var name in ourSeeds.ToList())
            {
                var seed = SecretSeedNamed(name);
                if (seed != null) WorldGen.SecretSeed.Disable(seed);
            }

            ourSeeds.Clear();

            var wanted = EvilSeeds[evil];
            if (wanted == null) return;

            var chosen = SecretSeedNamed(wanted);
            if (chosen == null || chosen.Enabled) return;

            WorldGen.SecretSeed.Enable(chosen, false);
            ourSeeds.Add(wanted);
        }

        private static WorldGen.SecretSeed SecretSeedNamed(string name)
        {
            var field = typeof(WorldGen.SecretSeed).GetField(name, BindingFlags.Static | BindingFlags.Public);
            return field == null ? null : field.GetValue(null) as WorldGen.SecretSeed;
        }

        /// <summary>
        /// Keeps the buttons lit for what is chosen, as the game may change it from elsewhere (a typed seed, the
        /// advanced menu).
        /// </summary>
        private static void Light(UIWorldCreation state)
        {
            var seedText = Get<string>(state, "_optionSeed") ?? "";
            var special = WorldGenerationOptions.Options.Any(option => option.Enabled && option.GetType() != typeof(WorldSeedOption_Normal)) ||
                          WorldGen.SecretSeed.anySecretSeedIsActive && ourSeeds.Count == 0 ||
                          Get<bool>(state, "_isSpecialSeedText");
            var seedChoice = special ? 2 : seedText.Length > 0 ? 1 : 0;
            foreach (var button in seedButtons) button.SetCurrentOption(seedChoice);

            var size = BigWorlds.IndexOf(Main.maxTilesX, Main.maxTilesY);
            foreach (var button in sizeButtons) button.SetCurrentOption(size);

            // A typed special seed can change the game's mode; the Zênite's ones follow their base.
            if (WorldModes.All[mode].Base != Main.GameMode) mode = ModeOfGame(Main.GameMode);
            foreach (var button in modeButtons) button.SetCurrentOption(mode);

            foreach (var button in evilButtons) button.SetCurrentOption(evil);
        }

        private static int ModeOfGame(int gameMode)
        {
            switch (gameMode)
            {
                case 1: return WorldModes.Expert;
                case 2: return WorldModes.Master;
                case 3: return WorldModes.Journey;
                default: return WorldModes.Classic;
            }
        }

        /// <summary>
        /// With nothing under the mouse, what the chosen options need, said plainly, or the game's own line.
        /// </summary>
        private static void ShowWarning(UIWorldCreation state)
        {
            if (description == null) return;

            var needs = new List<string>();
            var size = BigWorlds.IndexOf(Main.maxTilesX, Main.maxTilesY);
            if (BigWorlds.IsBeyondGame(Main.maxTilesX, Main.maxTilesY))
                needs.Add(BigWorlds.All[size].Name + ": todos do lobby com o Zênite, " + (BigWorlds.All[size].Needs ?? "8 GB de RAM") +
                          ", e só abre com o Zênite");
            if (WorldModes.All[mode].Strength.HasValue) needs.Add(WorldModes.All[mode].Name + ": a força vale no solo");

            if (needs.Count == 0) description.SetText(Language.GetText("UI.WorldDescriptionDefault"));
            else description.SetText("Atenção — " + string.Join("; ", needs.ToArray()) + ".");
        }

        #endregion

        #region Creating

        public static void Create(UIWorldCreation state)
        {
            SoundEngine.PlaySound(10, -1, -1, 1, 1f, 0f);

            var name = (Get<string>(state, "_optionwWorldName") ?? "").Trim();
            if (name.Length == 0)
            {
                name = WorldNames.Next();
                Set(state, "_optionwWorldName", name);
            }

            ApplyEvilSeed();

            // A big world needs room before it is made.
            try
            {
                BigWorlds.Ensure(Main.maxTilesX, Main.maxTilesY, true);
            }
            catch (OutOfMemoryException)
            {
                if (description != null)
                    description.SetText("Não há memória para um mundo deste tamanho agora. Feche o jogo, abra de novo e escolha " +
                                        "logo este tamanho, ou um menor.");
                return;
            }

            Main.worldName = name;
            var difficulty = GetProperty(state, "_optionDifficulty");
            Main.ActiveWorldFileData = WorldFile.CreateMetadata(name, SocialAPI.Cloud != null && SocialAPI.Cloud.EnabledByDefault,
                Main.GameMode);
            SetProperty(state, "_optionDifficulty", difficulty);

            var seed = Get<string>(state, "_optionSeed") ?? "";
            if (seed.Length == 0 || Get<bool>(state, "_isSpecialSeedText")) Main.ActiveWorldFileData.SetSeedToRandomWithCurrentEvents();
            else Main.ActiveWorldFileData.SetSeed(seed);

            var secrets = Get<List<string>>(state, "_secretSeedTextsEntered");
            var texts = (secrets ?? new List<string>()).Concat(ourSeeds.Select(each => each.ToLowerInvariant())).Distinct().ToList();
            if (texts.Count > 0) Main.ActiveWorldFileData.SetSeed(string.Join("|", texts.ToArray()) + "|" + Main.ActiveWorldFileData.SeedText);

            WorldModes.Remember(Main.ActiveWorldFileData.UniqueId, mode);
            WorldModes.RememberEvil(Main.ActiveWorldFileData.UniqueId, evil == EvilRandom ? null : EvilNames[evil]);

            var controller = new WorldGenerator.Controller(null);
            if (evil == EvilMixed) controller.OnPassesLoaded = MixEvils;
            WorldForge.Extend(controller);

            WorldGen.CreateNewWorld(null, controller, null);
        }

        /// <summary>
        /// The two passes that make the evil, run as the game runs them for its drunk world, which mixes both, and
        /// only them, so the rest of the world stays as it is.
        /// </summary>
        private static void MixEvils(WorldGenerator.Controller controller)
        {
            var passes = controller.Passes;
            for (var i = 0; i < passes.Count; i++)
                if (passes[i].Name == "Corruption" || passes[i].Name == "Altars") passes[i] = new MixedPass(passes[i]);
        }

        private sealed class MixedPass : GenPass
        {
            private readonly GenPass inner;

            public MixedPass(GenPass inner) : base(inner.Name, inner.Weight)
            {
                this.inner = inner;
            }

            protected override void ApplyPass(GenerationProgress progress, GameConfiguration configuration)
            {
                WorldGen.drunkWorldGen = true;
                try
                {
                    inner.Apply(progress, configuration);
                }
                finally
                {
                    WorldGen.drunkWorldGen = false;
                }
            }
        }

        #endregion

        #region Big worlds in the list

        private static int listCount = -1, listWidth, listHeight, roomFailed;

        /// <summary>
        /// Room for the biggest world in the list, checked every time the list shows: making a world gives back the room a
        /// bigger one left, so the room must come back before that one is opened.
        /// </summary>
        private static void RoomForListedWorlds()
        {
            var worlds = Main.WorldList;
            if (worlds == null) return;

            if (worlds.Count != listCount)
            {
                listCount = worlds.Count;
                listWidth = 0;
                listHeight = 0;
                foreach (var world in worlds)
                {
                    listWidth = Math.Max(listWidth, world.WorldSizeX);
                    listHeight = Math.Max(listHeight, world.WorldSizeY);
                }
            }

            var width = listWidth;
            var height = listHeight;
            if (!BigWorlds.IsBeyondGame(width, height) || width * 10000 + height == roomFailed) return;

            try
            {
                BigWorlds.Ensure(width, height);
            }
            catch (OutOfMemoryException)
            {
                roomFailed = width * 10000 + height;
                // The world list says nothing; opening that world would close the game, which is said where it is made.
            }
        }

        #endregion

        /// <summary>
        /// One of the Zênite's icons on a button, where and as the game draws its own: one pixel in from the corner,
        /// 32 by 32, never stretched.
        /// </summary>
        private sealed class OwnIcon : UIElement
        {
            private readonly string name;

            public OwnIcon(string name)
            {
                this.name = name;
                Width = StyleDimension.FromPercent(1f);
                Height = StyleDimension.FromPercent(1f);
                IgnoresMouseInteraction = true;
            }

            protected override void DrawSelf(SpriteBatch spriteBatch)
            {
                var picture = Shared.UI.PixelArt.Get(name, 2, true);
                if (picture == null || Parent == null) return;

                var box = Parent.GetDimensions();
                spriteBatch.Draw(picture, new Vector2((int) box.X + 1, (int) box.Y + 1), Color.White);
            }
        }

        #region Reaching into the game's screen

        private static LocalizedText Text(string text)
        {
            var constructor = typeof(LocalizedText).GetConstructor(Inside, null, new[] { typeof(string), typeof(string) }, null);
            return (LocalizedText) constructor.Invoke(new object[] { "Zenite." + text.GetHashCode(), text });
        }

        private static T Get<T>(object owner, string name)
        {
            var field = owner.GetType().GetField(name, Inside);
            if (field == null) return default(T);

            var value = field.GetValue(owner);
            return value is T ? (T) value : default(T);
        }

        private static void Set(object owner, string name, object value)
        {
            var field = owner.GetType().GetField(name, Inside);
            if (field != null) field.SetValue(owner, value);
        }

        private static object GetProperty(object owner, string name)
        {
            var property = owner.GetType().GetProperty(name, Inside);
            return property == null ? null : property.GetValue(owner, null);
        }

        private static void SetProperty(object owner, string name, object value)
        {
            var property = owner.GetType().GetProperty(name, Inside);
            if (property == null || value == null) return;

            var type = property.PropertyType;
            property.SetValue(owner, type.IsEnum ? Enum.ToObject(type, value) : value, null);
        }

        private static void Call(object owner, string name, params object[] arguments)
        {
            var method = owner.GetType().GetMethods(Inside).FirstOrDefault(each => each.Name == name &&
                                                                                    each.GetParameters().Length == arguments.Length);
            if (method != null) method.Invoke(owner, arguments);
        }

        #endregion
    }
}
