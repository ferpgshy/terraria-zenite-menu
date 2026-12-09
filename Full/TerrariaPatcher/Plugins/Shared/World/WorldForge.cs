using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI.States;
using Terraria.GameInput;
using Terraria.IO;
using Terraria.WorldBuilding;
using TranscendPlugins.Shared.UI;
using TranscendPlugins.Shared.UI.Game;

namespace TranscendPlugins.Shared.World
{
    /// <summary>
    /// The Forja de Mundos: the Zênite's own screen for making a world, in place of the game's. A live picture of
    /// the world as it is chosen, one-click presets, and what the game never let anyone choose: the ores, the moon,
    /// the hour it starts at, and a chest by the spawn.
    /// </summary>
    public static class WorldForge
    {
        public static bool Broken;

        #region What is chosen

        /// <summary>
        /// For each ore pair: 0 left to chance, 1 the first, 2 the second, 3 both.
        /// </summary>
        /// Both by default, as the player asked: more to find.
        public static readonly int[] Ores = { OresBoth, OresBoth, OresBoth, OresBoth };

        public const int OresBoth = 3;

        /// <summary>
        /// -1 left to chance, or one of the game's nine moons.
        /// </summary>
        public static int Moon = -1;

        public const int TimeDefault = 0, TimeDawn = 1, TimeNoon = 2, TimeDusk = 3, TimeNight = 4;
        public static int Start = TimeDefault;

        public const int KitNone = 0, KitExplorer = 1, KitBuilder = 2, KitFisher = 3;
        public static int Kit = KitNone;

        private static int tab;
        private static int preset = -1;
        private static string hint;

        private static readonly string[] OrePairs = { "Cobre ou Estanho", "Ferro ou Chumbo", "Prata ou Tungstênio", "Ouro ou Platina" };
        private static readonly string[,] OreNames = { { "Cobre", "Estanho" }, { "Ferro", "Chumbo" }, { "Prata", "Tungstênio" }, { "Ouro", "Platina" } };
        private static readonly int[,] OreItems = { { 12, 699 }, { 11, 700 }, { 14, 701 }, { 13, 702 } };
        private static readonly int[,] OreTiles = { { 7, 166 }, { 6, 167 }, { 9, 168 }, { 8, 169 } };
        private static readonly int[,] OreBars = { { 20, 703 }, { 22, 704 }, { 21, 705 }, { 19, 706 } };

        private static readonly string[] Times = { "Padrão", "Amanhecer", "Meio-dia", "Entardecer", "Noite" };
        private static readonly string[] TimesAbout =
        {
            "Começa como o jogo começa, de manhã.",
            "Começa às 4:30, com o sol nascendo.",
            "Começa ao meio-dia, com o dia inteiro pela frente.",
            "Começa no fim da tarde: pouco tempo até a primeira noite.",
            "Começa à noite, com zumbis e olhos demoníacos. Para quem gosta de começar apertado."
        };

        private static readonly string[] Kits = { "Nenhum", "Explorador", "Construtor", "Pescador" };
        private static readonly string[] KitsAbout =
        {
            "Sem baú: começa só com o que o jogo dá.",
            "Baú ao lado do spawn com tochas, cordas, poções de cura, de mineração e de retorno, e bombas.",
            "Baú ao lado do spawn com madeira, pedra, plataformas, portas, bancada, fornalha e tochas para a primeira casa.",
            "Baú ao lado do spawn com vara de pesca, iscas, poções de pesca e de sonar e uma caixa de madeira."
        };

        private static readonly int[][] KitItems =
        {
            new int[0],
            new[] { 8, 99, 965, 150, 28, 15, 2350, 5, 2322, 3, 296, 2, 166, 15, 282, 30 },
            new[] { 9, 500, 3, 500, 94, 200, 8, 99, 36, 1, 33, 1, 25, 3, 34, 2, 32, 1, 2, 300 },
            new[] { 2289, 1, 2674, 40, 2354, 3, 4877, 2, 2334, 2 }
        };

        private sealed class Preset
        {
            public string Name, About;
            public int Size, Mode, Evil, Start, Kit;
            public int Icon;
        }

        private static readonly Preset[] Presets =
        {
            new Preset { Name = "Aventura", About = "O mundo como o jogo pensa: Médio, Clássico, infecção sorteada.", Size = BigWorlds.Medium, Mode = WorldModes.Classic, Evil = WorldScreen.EvilRandom, Icon = 3507 },
            new Preset { Name = "Primeira vez", About = "Pequeno e Tranquilo, com um baú de explorador ao lado do spawn.", Size = BigWorlds.Small, Mode = WorldModes.Calm, Evil = WorldScreen.EvilRandom, Kit = KitExplorer, Icon = 29 },
            new Preset { Name = "Construtor", About = "Grande, Jornada, sem infecção, começando ao meio-dia e com material para construir.", Size = BigWorlds.Large, Mode = WorldModes.Journey, Evil = WorldScreen.EvilNone, Start = TimeNoon, Kit = KitBuilder, Icon = 1 },
            new Preset { Name = "Desafio", About = "Médio no Mestre, com Corrupção e Carmim no mesmo mundo.", Size = BigWorlds.Medium, Mode = WorldModes.Master, Evil = WorldScreen.EvilMixed, Icon = 3601 },
            new Preset { Name = "Lendário", About = "Grande, Lendário, tudo infectado e começando à noite. Boa sorte.", Size = BigWorlds.Large, Mode = WorldModes.Legendary, Evil = WorldScreen.EvilEverywhere, Start = TimeNight, Icon = 4956 },
            new Preset { Name = "Surpresa", About = "Tudo sorteado agora: tamanho, dificuldade, infecção, minérios, lua e hora.", Size = -1, Icon = 3062 }
        };

        #endregion

        /// <summary>
        /// Whether the Forja takes the game's screen: with the Zênite's look and its title screen on.
        /// </summary>
        public static bool Wanted
        {
            get
            {
                if (Broken || !GameScreensSettings.Look) return false;
                var title = PluginLoader.Loader.GetPlugin("TitleScreen");
                return title != null && title.Enabled;
            }
        }

        public static bool Active
        {
            get { return Wanted && Main.gameMenu && Main.MenuUI != null && Main.MenuUI.CurrentState is UIWorldCreation && WorldScreen.ForgeShown; }
        }

        #region Drawing

        private static bool wasDown = true;

        private static UIWorldCreation State { get { return Main.MenuUI.CurrentState as UIWorldCreation; } }

        /// <summary>
        /// Drawn after the game, under the logo, in the UI's own scale. Clicks are read here too, as drawn.
        /// </summary>
        public static void Draw()
        {
            var state = State;
            if (state == null) return;

            Paint.MenuMouse(() =>
            {
                hint = null;
                DrawScreen(state);
            });
        }

        private static void DrawScreen(UIWorldCreation state)
        {
            // The screen in the menu's own units, as the title screen measures it.
            var device = Main.graphics == null ? null : Main.graphics.GraphicsDevice;
            var pixels = device == null ? new Vector2(Main.screenWidth, Main.screenHeight)
                : new Vector2(device.PresentationParameters.BackBufferWidth, device.PresentationParameters.BackBufferHeight);
            var sw = (int) (pixels.X / Main.UIScale);
            var sh = (int) (pixels.Y / Main.UIScale);
            var width = Math.Min(1320, sw - 40);
            // Under the logo's ZÊNITE, as the other screens are.
            var top = (int) Math.Min(232, sh * 0.25f);
            var height = Math.Min(780, sh - top - 14);
            var window = new Rectangle((sw - width) / 2, top, width, height);

            Paint.Shine(window, new Color(120, 84, 200) * 0.35f, 18);
            Paint.Box(window, Paint.Back, Paint.Edge, 16);

            // Title strip.
            var titleY = window.Y + 30;
            Paint.Title("Forja de Mundos", window.X + 24, titleY, 0.62f);
            Paint.TextRight("Seu mundo, do seu jeito", window.Right - 24, titleY, Paint.Dim, 0.85f);
            Paint.Line_(window.X + 18, window.Y + 56, window.Width - 36, Paint.Line);

            var bottom = window.Bottom - 64;
            var inner = new Rectangle(window.X + 18, window.Y + 68, window.Width - 36, bottom - window.Y - 76);
            var leftWidth = (int) (inner.Width * 0.37f);
            var left = new Rectangle(inner.X, inner.Y, leftWidth, inner.Height);
            var right = new Rectangle(left.Right + 18, inner.Y, inner.Right - left.Right - 18, inner.Height);

            DrawLeft(state, left);
            DrawRight(right);
            DrawBottom(state, new Rectangle(window.X + 18, bottom, window.Width - 36, 50));
        }

        #endregion

        #region The world's picture and name

        private static void DrawLeft(UIWorldCreation state, Rectangle area)
        {
            var fields = 2 * 44 + 8;
            var facts = 74;
            var preview = new Rectangle(area.X, area.Y, area.Width, area.Height - fields - facts - 16);
            DrawPreview(preview);

            var y = preview.Bottom + 10;
            var name = WorldScreen.NameOf(state);
            var nameBox = new Rectangle(area.X, y, area.Width - 52, 40);
            if (Field(nameBox, "Nome", name, "Clique para escrever o nome do mundo."))
                WorldScreen.Run(state, "Click_SetName");
            if (IconButton(new Rectangle(nameBox.Right + 8, y, 44, 40), 3062, "Sortear outro nome."))
                WorldScreen.SetName(state, WorldNames.Next());

            y += 48;
            var seed = WorldScreen.SeedOf(state);
            var seedBox = new Rectangle(area.X, y, area.Width - 52, 40);
            var specials = SpecialSeeds();
            var seedShown = seed.Length > 0 ? seed : specials.Count > 0 ? "Seed aleatória + " + specials.Count + " especiais" : "Aleatória";
            if (Field(seedBox, "Seed", seedShown, "Clique para digitar uma seed e repetir um mundo."))
                WorldScreen.ClickSeed(state, 1);
            if (IconButton(new Rectangle(seedBox.Right + 8, y, 44, 40), 4956, "Seeds famosas e secretas: Not the Bees, For the Worthy, Zenith e as 38 secretas."))
                WorldScreen.ClickSeed(state, 2);

            y += 52;
            var size = BigWorlds.All[Math.Max(0, BigWorlds.IndexOf(Main.maxTilesX, Main.maxTilesY))];
            Fact(area.X, y, "Tamanho", size.Width + " × " + size.Height + " blocos");
            Fact(area.X, y + 24, "Para criar", Estimate(size.Width * size.Height));
            Fact(area.X, y + 48, "Abre", BigWorlds.IsBeyondGame(Main.maxTilesX, Main.maxTilesY) ? "com o Zênite, solo ou online" : "em qualquer Terraria");
        }

        private static void Fact(int x, int y, string label, string value)
        {
            Paint.Text(label, x + 4, y + 10, Paint.Dim, 0.78f);
            Paint.Text(value, x + 120, y + 10, Paint.Ink, 0.78f);
        }

        private static string Estimate(int blocks)
        {
            if (blocks < 1500000) return "uns 5 segundos";
            if (blocks < 3000000) return "uns 10 segundos";
            if (blocks < 6000000) return "uns 20 segundos";
            if (blocks < 13000000) return "uns 40 segundos";
            if (blocks < 21000000) return "cerca de 1 minuto";
            if (blocks < 27000000) return "1 a 2 minutos";
            if (blocks < 40000000) return "2 a 3 minutos";
            if (blocks < 52000000) return "uns 3 minutos";
            return "uns 4 minutos";
        }

        private static bool Field(Rectangle area, string label, string value, string about)
        {
            var hot = Paint.Over(area);
            if (hot) hint = about;
            Paint.Box(area, Paint.Field, hot ? Paint.Gold : Paint.EdgeSoft, 10);
            Paint.Text(label, area.X + 14, area.Center.Y, Paint.Gold, 0.8f);
            var labelWidth = Paint.Measure(label, 0.8f).X + 26;
            Paint.Text(Paint.Fit(value, area.Width - labelWidth - 14, 0.85f), area.X + labelWidth, area.Center.Y, Paint.Ink, 0.85f);
            return Paint.Clicked(area);
        }

        private static bool IconButton(Rectangle area, int item, string about)
        {
            var hot = Paint.Over(area);
            if (hot) hint = about;
            Paint.Box(area, hot ? Paint.Raised : Paint.Back2, hot ? Paint.Gold : Paint.EdgeSoft, 10);
            ItemIcon(item, area.Center.ToVector2(), 28);
            return Paint.Clicked(area);
        }

        private static List<string> SpecialSeeds()
        {
            var list = new List<string>();
            try
            {
                foreach (var seed in WorldGen.SecretSeed.AllSecretSeeds)
                    if (seed != null && seed.Enabled && !WorldScreen.IsOurs(seed)) list.Add(seed.Localization);
                foreach (var option in WorldGenerationOptions.Options)
                    if (option.Enabled && option.GetType() != typeof(WorldSeedOption_Normal)) list.Add(option.GetType().Name);
            }
            catch (Exception)
            {
                // Only a count is shown; without it, none.
            }

            return list;
        }

        /// <summary>
        /// The world as it will be, cut through: its sky at the hour it starts, its surface with the biomes and the
        /// evil chosen, the layers down to the Underworld, in the shape and size chosen, glowing in the difficulty's
        /// colour.
        /// </summary>
        private static void DrawPreview(Rectangle area)
        {
            Paint.Box(area, Paint.Field, Paint.EdgeSoft, 12);
            // The tags along the bottom keep their own strip, under the picture.
            var frame = new Rectangle(area.X + 10, area.Y + 10, area.Width - 20, area.Height - 20 - 34);

            var sizeIndex = Math.Max(0, BigWorlds.IndexOf(Main.maxTilesX, Main.maxTilesY));
            var size = BigWorlds.All[sizeIndex];
            var wShare = 0.45f + 0.55f * size.Width / (float) BigWorlds.Largest;
            var hShare = 0.5f + 0.5f * size.Height / (float) BigWorlds.Tallest;
            var world = new Rectangle(0, 0, (int) (frame.Width * wShare), (int) (frame.Height * hShare));
            world.X = frame.Center.X - world.Width / 2;
            world.Y = frame.Center.Y - world.Height / 2;

            var mode = WorldModes.All[WorldScreen.Mode];
            var glow = ModeColor(WorldScreen.Mode);
            Paint.Shine(world, glow * 0.45f, 14);

            var time = (float) Main.GlobalTimeWrappedHourly;
            var surface = world.Y + (int) (world.Height * 0.36f);
            var underground = world.Y + (int) (world.Height * 0.55f);
            var cavern = world.Y + (int) (world.Height * 0.72f);
            var hell = world.Y + (int) (world.Height * 0.88f);

            // Sky.
            Color skyTop, skyLow;
            Sky(out skyTop, out skyLow);
            Paint.Fade(new Rectangle(world.X, world.Y, world.Width, surface - world.Y), skyTop, skyLow, false);
            if (Start == TimeNight)
            {
                var rand = new Random(7);
                for (var i = 0; i < 40; i++)
                {
                    var sx = world.X + rand.Next(world.Width);
                    var sy = world.Y + rand.Next(Math.Max(1, surface - world.Y - 20));
                    var twinkle = 0.4f + 0.6f * (float) Math.Abs(Math.Sin(time * 2f + i));
                    Paint.Rect(new Rectangle(sx, sy, 2, 2), Color.White * twinkle);
                }
            }

            DrawSunOrMoon(world, surface);

            // Clouds drifting by.
            for (var i = 0; i < 4; i++)
            {
                var span = world.Width + 120;
                var cx = world.X - 60 + (int) ((time * (8 + i * 3) + i * 97) % span);
                var cy = world.Y + 14 + i * 13;
                var cloud = new Rectangle(cx, cy, 46 + i * 8, 12);
                cloud = Rectangle.Intersect(cloud, new Rectangle(world.X, world.Y, world.Width, surface - world.Y));
                if (cloud.Width > 6) Paint.Box(cloud, Color.White * (Start == TimeNight ? 0.12f : 0.55f), Color.Transparent, 6, 0);
            }

            // The ground, column by column.
            var hash = Hash(WorldScreen.SeedText + WorldScreen.Evil + sizeIndex);
            var biomes = Biomes();
            const int step = 3;
            for (var x = world.X; x < world.Right; x += step)
            {
                var share = (x - world.X) / (float) world.Width;
                var biome = BiomeAt(biomes, share);
                var bump = (int) (Math.Sin(share * 23f + hash) * 3 + Math.Sin(share * 61f + hash * 0.3f) * 2 + Math.Sin(share * 7f + hash * 1.7f) * 4);
                if (biome.Ocean) bump = 6;
                var top = surface + bump;
                var w = Math.Min(step, world.Right - x);

                if (biome.Ocean)
                {
                    Paint.Rect(new Rectangle(x, surface - 2, w, top - surface + 8), new Color(40, 110, 220));
                    Paint.Rect(new Rectangle(x, top + 6, w, underground - top - 6), new Color(210, 190, 120));
                }
                else
                {
                    Paint.Rect(new Rectangle(x, top, w, 3), biome.Top);
                    Paint.Rect(new Rectangle(x, top + 3, w, underground - top - 3), biome.Ground);
                }

                Paint.Rect(new Rectangle(x, underground, w, cavern - underground), Color.Lerp(new Color(84, 82, 96), biome.Deep, 0.35f));
                Paint.Rect(new Rectangle(x, cavern, w, hell - cavern), Color.Lerp(new Color(58, 56, 70), biome.Deep, 0.25f));
                Paint.Rect(new Rectangle(x, hell, w, world.Bottom - hell), new Color(70, 22, 24));
            }

            // Lava and ash at the bottom.
            for (var x = world.X; x < world.Right; x += 6)
            {
                var wave = (int) (Math.Sin(x * 0.15f + time * 2f) * 2);
                Paint.Rect(new Rectangle(x, world.Bottom - 8 + wave, Math.Min(6, world.Right - x), 8 - wave), new Color(255, 110, 30) * 0.9f);
            }

            // A few caves.
            var caves = new Random(hash);
            for (var i = 0; i < 12; i++)
            {
                var cx = world.X + caves.Next(world.Width - 20);
                var cy = underground + caves.Next(Math.Max(1, hell - underground - 8));
                Paint.Box(new Rectangle(cx, cy, 10 + caves.Next(18), 5 + caves.Next(5)), new Color(20, 16, 30) * 0.7f, Color.Transparent, 3, 0);
            }

            // Trees, cacti and the spawn, on top of the ground.
            for (var x = world.X + 8; x < world.Right - 8; x += 13)
            {
                var share = (x - world.X) / (float) world.Width;
                var biome = BiomeAt(biomes, share);
                if (biome.Ocean || biome.Plant == 0 || (x * 7 + hash) % 3 == 0) continue;
                var bump = (int) (Math.Sin(share * 23f + hash) * 3 + Math.Sin(share * 61f + hash * 0.3f) * 2 + Math.Sin(share * 7f + hash * 1.7f) * 4);
                Plant(biome.Plant, x, surface + bump, (x + hash) % 5);
            }

            var spawnX = world.Center.X;
            var spawnBump = (int) (Math.Sin(0.5f * 23f + hash) * 3 + Math.Sin(0.5f * 61f + hash * 0.3f) * 2 + Math.Sin(0.5f * 7f + hash * 1.7f) * 4);
            var bob = (int) (Math.Sin(time * 3f) * 2);
            Paint.Box(new Rectangle(spawnX - 3, surface + spawnBump - 16 + bob, 6, 6), Paint.Gold, Color.Transparent, 3, 0);
            Paint.Rect(new Rectangle(spawnX - 1, surface + spawnBump - 9 + bob, 2, 6), Paint.Gold * 0.8f);
            if (Kit != KitNone) Paint.Box(new Rectangle(spawnX + 6, surface + spawnBump - 5, 7, 5), new Color(150, 100, 50), new Color(230, 190, 80), 1, 1);

            Paint.Box(world, Color.Transparent, glow, 4);

            // What is chosen, as tags over the picture.
            var tagY = area.Bottom - 32;
            var x0 = area.X + 16;
            x0 = Tag(x0, tagY, size.Name, new Color(120, 220, 255));
            x0 = Tag(x0, tagY, mode.Name, glow);
            Tag(x0, tagY, WorldScreen.EvilName, WorldScreen.EvilColor);
        }

        private static int Tag(int x, int y, string text, Color color)
        {
            var width = (int) Paint.Measure(text, 0.72f).X + 20;
            Paint.Box(new Rectangle(x, y, width, 22), Paint.Back * 0.85f, color * 0.8f, 11);
            Paint.TextCentered(text, x + width / 2f, y + 11, color, 0.72f);
            return x + width + 6;
        }

        private static void Sky(out Color top, out Color low)
        {
            switch (Start)
            {
                case TimeDawn: top = new Color(90, 120, 200); low = new Color(255, 170, 130); break;
                case TimeNoon: top = new Color(60, 140, 255); low = new Color(170, 215, 255); break;
                case TimeDusk: top = new Color(70, 40, 120); low = new Color(250, 120, 80); break;
                case TimeNight: top = new Color(8, 8, 30); low = new Color(30, 26, 70); break;
                default: top = new Color(80, 150, 250); low = new Color(190, 225, 255); break;
            }
        }

        private static void DrawSunOrMoon(Rectangle world, int surface)
        {
            var spot = new Vector2(world.X + world.Width * 0.78f, world.Y + (surface - world.Y) * 0.35f);
            if (Start == TimeNight)
            {
                var moon = Moon < 0 ? (int) (Main.GlobalTimeWrappedHourly / 2f) % 9 : Moon;
                MoonIcon(moon, spot, 26);
                return;
            }

            if (Start == TimeDawn) spot.Y = world.Y + (surface - world.Y) * 0.8f;
            if (Start == TimeDusk) spot = new Vector2(world.X + world.Width * 0.18f, world.Y + (surface - world.Y) * 0.75f);
            Paint.Draw(TextureAssets.Sun.Value, spot, null, 0.35f);
        }

        private sealed class Biome
        {
            public float From, To;
            public Color Top, Ground, Deep;
            public bool Ocean;
            public int Plant;
        }

        private static List<Biome> Biomes()
        {
            var forest = new Biome { Top = new Color(70, 180, 60), Ground = new Color(120, 82, 50), Deep = new Color(90, 80, 70), Plant = 1 };
            var list = new List<Biome>();
            Action<float, float, Biome> add = (from, to, kind) =>
                list.Add(new Biome { From = from, To = to, Top = kind.Top, Ground = kind.Ground, Deep = kind.Deep, Ocean = kind.Ocean, Plant = kind.Plant });

            var ocean = new Biome { Ocean = true, Deep = new Color(60, 90, 140) };
            var snow = new Biome { Top = new Color(235, 245, 255), Ground = new Color(190, 215, 240), Deep = new Color(120, 170, 220), Plant = 2 };
            var desert = new Biome { Top = new Color(235, 205, 120), Ground = new Color(215, 180, 100), Deep = new Color(170, 130, 70), Plant = 3 };
            var jungle = new Biome { Top = new Color(40, 150, 50), Ground = new Color(90, 70, 40), Deep = new Color(60, 110, 40), Plant = 4 };
            var corruption = new Biome { Top = new Color(130, 100, 190), Ground = new Color(90, 70, 130), Deep = new Color(110, 70, 160), Plant = 5 };
            var crimson = new Biome { Top = new Color(210, 60, 70), Ground = new Color(140, 50, 60), Deep = new Color(170, 40, 50), Plant = 6 };
            var hallow = new Biome { Top = new Color(120, 220, 255), Ground = new Color(240, 160, 220), Deep = new Color(220, 140, 230), Plant = 7 };

            var evil = WorldScreen.Evil;
            var first = evil == WorldScreen.EvilCrimson ? crimson : evil == WorldScreen.EvilRandom ? Mix(corruption, crimson) : corruption;

            add(0f, 0.05f, ocean);
            add(0.05f, 0.18f, forest);
            add(0.18f, 0.28f, snow);
            add(0.28f, 0.4f, forest);
            if (evil == WorldScreen.EvilHallow) add(0.33f, 0.39f, hallow);
            if (evil != WorldScreen.EvilNone) add(0.4f, 0.47f, first);
            else add(0.4f, 0.47f, forest);
            add(0.47f, 0.5f, forest);
            add(0.5f, 0.6f, desert);
            add(0.6f, 0.68f, forest);
            if (evil == WorldScreen.EvilMixed || evil == WorldScreen.EvilEverywhere) add(0.68f, 0.74f, evil == WorldScreen.EvilMixed ? crimson : first);
            else add(0.68f, 0.74f, forest);
            add(0.74f, 0.92f, jungle);
            add(0.92f, 0.95f, forest);
            add(0.95f, 1.01f, ocean);

            if (evil == WorldScreen.EvilEverywhere)
            {
                // Almost everything taken: only the oceans and the jungle's heart hold out.
                foreach (var biome in list)
                    if (!biome.Ocean && !(biome.From >= 0.78f && biome.To <= 0.9f))
                    {
                        var other = biome.From < 0.5f ? first : crimson;
                        biome.Top = Color.Lerp(biome.Top, other.Top, 0.8f);
                        biome.Ground = Color.Lerp(biome.Ground, other.Ground, 0.8f);
                        biome.Deep = other.Deep;
                    }
            }

            return list;
        }

        private static void Plant(int kind, int x, int ground, int variety)
        {
            var tall = 8 + variety * 2;
            switch (kind)
            {
                case 1: // forest
                case 4: // jungle
                case 5: // corruption
                case 6: // crimson
                case 7: // hallow
                    var trunk = kind == 5 ? new Color(90, 70, 110) : kind == 6 ? new Color(120, 60, 60) : kind == 7 ? new Color(200, 180, 220) : new Color(110, 75, 45);
                    var leaves = kind == 4 ? new Color(30, 130, 40) : kind == 5 ? new Color(120, 90, 180) : kind == 6 ? new Color(200, 50, 60) :
                        kind == 7 ? new Color(120, 220, 255) : new Color(60, 160, 60);
                    if (kind == 4) tall += 4;
                    Paint.Rect(new Rectangle(x, ground - tall, 2, tall), trunk);
                    Paint.Box(new Rectangle(x - 4, ground - tall - 6, 10, 8), leaves, Color.Transparent, 4, 0);
                    break;
                case 2: // snow: a pine
                    Paint.Rect(new Rectangle(x, ground - 4, 2, 4), new Color(100, 70, 50));
                    for (var i = 0; i < 3; i++)
                        Paint.Rect(new Rectangle(x - 4 + i, ground - 6 - i * 3, 10 - i * 2, 3), new Color(40, 110, 80));
                    Paint.Rect(new Rectangle(x - 1, ground - 15, 4, 2), Color.White);
                    break;
                case 3: // desert: a cactus
                    Paint.Rect(new Rectangle(x, ground - tall + 2, 3, tall - 2), new Color(80, 150, 60));
                    Paint.Rect(new Rectangle(x - 3, ground - tall + 6, 3, 2), new Color(80, 150, 60));
                    Paint.Rect(new Rectangle(x - 3, ground - tall + 3, 2, 4), new Color(80, 150, 60));
                    break;
            }
        }

        private static Biome Mix(Biome a, Biome b)
        {
            var share = (float) (Math.Sin(Main.GlobalTimeWrappedHourly * 1.5f) * 0.5 + 0.5);
            return new Biome { Top = Color.Lerp(a.Top, b.Top, share), Ground = Color.Lerp(a.Ground, b.Ground, share), Deep = Color.Lerp(a.Deep, b.Deep, share) };
        }

        private static Biome BiomeAt(List<Biome> list, float share)
        {
            Biome found = list[0];
            foreach (var biome in list)
                if (share >= biome.From && share < biome.To) found = biome;
            return found;
        }

        private static int Hash(string text)
        {
            unchecked
            {
                var hash = 17;
                foreach (var c in text ?? "") hash = hash * 31 + c;
                return Math.Abs(hash % 1000);
            }
        }

        public static Color ModeColor(int mode)
        {
            switch (mode)
            {
                case WorldModes.Journey: return Main.creativeModeColor;
                case WorldModes.Calm: return new Color(140, 235, 140);
                case WorldModes.Expert: return Main.mcColor;
                case WorldModes.Master: return Main.hcColor;
                case WorldModes.Legendary: return new Color(255, 60, 60);
                default: return new Color(230, 230, 255);
            }
        }

        #endregion

        #region Choices

        private static void DrawRight(Rectangle area)
        {
            var tabs = new[] { "Essencial", "Personalizar" };
            var x = area.X;
            for (var i = 0; i < tabs.Length; i++)
            {
                var width = Paint.ChipWidth(tabs[i], 0.85f, 26);
                if (Paint.Chip(new Rectangle(x, area.Y, width, 34), tabs[i], tab == i, 0.85f)) tab = i;
                x += width + 8;
            }

            var specials = SpecialSeeds().Count;
            if (specials > 0) Paint.TextRight(specials + " seeds especiais ligadas", area.Right, area.Y + 17, Paint.Gold, 0.78f);

            var body = new Rectangle(area.X, area.Y + 46, area.Width, area.Height - 46);
            if (tab == 0) Essentials(body);
            else Custom(body);
        }

        private static void Essentials(Rectangle area)
        {
            var y = area.Y;
            var gap = Math.Max(6, (area.Height - (4 * 22 + 62 + 78 + 62 + 62)) / 3);

            Section(area.X, y, "Começo rápido");
            y += 22;
            Row(area, y, 62, Presets.Length, (box, i) =>
            {
                var p = Presets[i];
                if (Card(box, preset == i, p.About))
                {
                    preset = i;
                    Use(p);
                }

                ItemIcon(p.Icon, new Vector2(box.Center.X, box.Y + 22), 26);
                Label(p.Name, box, preset == i ? Paint.Gold : Paint.Ink, 0.8f);
            });
            y += 62 + gap;

            Section(area.X, y, "Tamanho");
            y += 22;
            var sizeNow = BigWorlds.IndexOf(Main.maxTilesX, Main.maxTilesY);
            Row(area, y, 78, BigWorlds.All.Length, (box, i) =>
            {
                var size = BigWorlds.All[i];
                if (Card(box, sizeNow == i, size.About))
                {
                    WorldScreen.ClickSize(State, i);
                    preset = -1;
                }

                // The world's shape, to scale.
                var w = (int) ((box.Width - 24) * size.Width / (float) BigWorlds.Largest);
                var h = Math.Max(2, (int) (30 * size.Height / (float) BigWorlds.Tallest));
                var shape = new Rectangle(box.Center.X - w / 2, box.Y + 26 - h / 2 + 4, Math.Max(6, w), Math.Max(4, h));
                Paint.Fade(shape, new Color(90, 170, 90), new Color(90, 70, 60), false);
                Paint.Box(shape, Color.Transparent, sizeNow == i ? Paint.Gold : Paint.Edge, 2, 1);
                Paint.TextCentered(size.Name, box.Center.X, box.Bottom - 16, sizeNow == i ? Paint.Gold : Paint.Ink, 0.8f);
            });
            y += 78 + gap;

            Section(area.X, y, "Dificuldade");
            y += 22;
            Row(area, y, 62, WorldModes.All.Length, (box, i) =>
            {
                var mode = WorldModes.All[i];
                if (Card(box, WorldScreen.Mode == i, ModeAbout(i)))
                {
                    WorldScreen.ClickMode(State, i);
                    preset = -1;
                }

                WorldIcon(ModeIcons[i], new Vector2(box.Center.X, box.Y + 22));
                Label(mode.Name, box, ModeColor(i), 0.8f);
            });
            y += 62 + gap;

            Section(area.X, y, "Infecção");
            y += 22;
            Row(area, y, 62, WorldScreen.EvilCount, (box, i) =>
            {
                if (Card(box, WorldScreen.Evil == i, WorldScreen.EvilAboutOf(i)))
                {
                    WorldScreen.ClickEvil(State, i);
                    preset = -1;
                }

                WorldIcon(WorldScreen.EvilIconOf(i), new Vector2(box.Center.X, box.Y + 22));
                Label(WorldScreen.EvilNameOf(i), box, WorldScreen.EvilColorOf(i), 0.78f);
            });
        }

        private static readonly string[] ModeIcons =
        {
            "IconDifficultyCreative", "zenite:ModeCalm", "IconDifficultyNormal", "IconDifficultyExpert", "IconDifficultyMaster", "zenite:ModeLegendary"
        };

        private static string ModeAbout(int mode)
        {
            switch (mode)
            {
                case WorldModes.Journey: return "Jornada: criação liberada e os poderes de Jornada (tempo, clima, dificuldade e mais).";
                case WorldModes.Classic: return "Clássico: o jogo como ele é.";
                case WorldModes.Expert: return "Perito: inimigos mais fortes e espertos, e os chefes soltam bolsas com itens só deles.";
                case WorldModes.Master: return "Mestre: ainda mais difícil que o Perito, com relíquias e mascotes dos chefes.";
                default: return WorldModes.All[mode].About;
            }
        }

        private static void Custom(Rectangle area)
        {
            var y = area.Y;

            Section(area.X, y, "Minérios");
            Paint.TextRight("o jogo sorteia um de cada par; aqui você escolhe", area.Right, y + 9, Paint.Dim, 0.7f);
            y += 24;
            for (var pair = 0; pair < 4; pair++)
            {
                var row = new Rectangle(area.X, y, area.Width, 36);
                Paint.Text(OrePairs[pair], row.X + 4, row.Center.Y, Paint.Soft, 0.78f);
                var x = row.X + (int) (area.Width * 0.34f);
                var width = (row.Right - x - 24) / 4;
                for (var choice = 0; choice < 4; choice++)
                {
                    var box = new Rectangle(x + choice * (width + 8), y, width, 34);
                    var label = choice == 0 ? "Sorteio" : choice == OresBoth ? "Os dois" : OreNames[pair, choice - 1];
                    var about = choice == 0
                        ? "Deixa o jogo sortear, como sempre."
                        : choice == OresBoth
                            ? "Este mundo terá " + OreNames[pair, 0] + " e " + OreNames[pair, 1] + ", metade dos veios de cada um."
                            : "Este mundo terá " + OreNames[pair, choice - 1] + " no lugar de " + OreNames[pair, 2 - choice] + ".";
                    if (Card(box, Ores[pair] == choice, about)) Ores[pair] = choice;
                    if (choice == 0)
                    {
                        Paint.TextCentered(label, box.Center.X, box.Center.Y, Ores[pair] == choice ? Paint.Gold : Paint.Ink, 0.78f);
                    }
                    else if (choice == OresBoth)
                    {
                        ItemIcon(OreItems[pair, 0], new Vector2(box.X + 16, box.Center.Y), 18);
                        ItemIcon(OreItems[pair, 1], new Vector2(box.X + 32, box.Center.Y), 18);
                        Paint.Text(Paint.Fit(label, box.Width - 52, 0.78f), box.X + 46, box.Center.Y, Ores[pair] == choice ? Paint.Gold : Paint.Ink, 0.78f);
                    }
                    else
                    {
                        ItemIcon(OreItems[pair, choice - 1], new Vector2(box.X + 20, box.Center.Y), 20);
                        Paint.Text(Paint.Fit(label, box.Width - 42, 0.78f), box.X + 36, box.Center.Y, Ores[pair] == choice ? Paint.Gold : Paint.Ink, 0.78f);
                    }
                }

                y += 40;
            }

            y += 6;
            Section(area.X, y, "Lua");
            y += 24;
            Row(area, y, 50, 10, (box, i) =>
            {
                var chosen = Moon == i - 1;
                if (Card(box, chosen, i == 0 ? "Lua sorteada, como o jogo faz." : "Este mundo terá sempre esta lua.")) Moon = i - 1;
                if (i == 0) Paint.TextCentered("?", box.Center.X, box.Center.Y, chosen ? Paint.Gold : Paint.Ink, 1.1f);
                else MoonIcon(i - 1, box.Center.ToVector2(), 30);
            });
            y += 58;

            Section(area.X, y, "Começar");
            y += 24;
            Row(area, y, 36, Times.Length, (box, i) =>
            {
                if (Card(box, Start == i, TimesAbout[i])) Start = i;
                Paint.TextCentered(Times[i], box.Center.X, box.Center.Y, Start == i ? Paint.Gold : Paint.Ink, 0.78f);
            });
            y += 44;

            Section(area.X, y, "Baú inicial");
            y += 24;
            Row(area, y, 40, Kits.Length, (box, i) =>
            {
                if (Card(box, Kit == i, KitsAbout[i])) Kit = i;
                if (i > 0) ItemIcon(KitItems[i][0], new Vector2(box.X + 22, box.Center.Y), 22);
                var textX = box.X + (i > 0 ? 40 : 14);
                Paint.Text(Paint.Fit(Kits[i], box.Right - textX - 8, 0.78f), textX, box.Center.Y, Kit == i ? Paint.Gold : Paint.Ink, 0.78f);
            });
        }

        /// <summary>
        /// A card's name under its picture, whole: smaller if it must be, cut only past the smallest size.
        /// </summary>
        private static void Label(string text, Rectangle box, Color color, float scale)
        {
            var room = box.Width - 10;
            while (scale > 0.62f && Paint.Measure(text, scale).X > room) scale -= 0.02f;
            Paint.TextCentered(Paint.Fit(text, room, scale), box.Center.X, box.Bottom - 15, color, scale);
        }

        private static void Section(int x, int y, string text)
        {
            Paint.Text(text, x + 2, y + 9, Paint.Gold, 0.82f);
        }

        private static void Row(Rectangle area, int y, int height, int count, Action<Rectangle, int> each)
        {
            const int gap = 8;
            var width = (area.Width - gap * (count - 1)) / count;
            for (var i = 0; i < count; i++) each(new Rectangle(area.X + i * (width + gap), y, width, height), i);
        }

        private static bool Card(Rectangle area, bool chosen, string about)
        {
            var hot = Paint.Over(area);
            if (hot) hint = about;
            if (chosen) Paint.Shine(area, Paint.Gold * 0.25f, 8);
            Paint.Box(area, chosen ? new Color(70, 46, 120) : hot ? Paint.Raised : Paint.Back2, chosen ? Paint.Gold : hot ? Paint.Edge : Paint.EdgeSoft, 10);
            return Paint.Clicked(area);
        }

        private static void Use(Preset p)
        {
            var state = State;
            var random = new Random();
            if (p.Size < 0)
            {
                WorldScreen.ClickSize(state, random.Next(BigWorlds.Small, BigWorlds.Large + 1));
                WorldScreen.ClickMode(state, random.Next(1, 5));
                WorldScreen.ClickEvil(state, random.Next(0, WorldScreen.EvilCount));
                for (var i = 0; i < Ores.Length; i++) Ores[i] = random.Next(1, 3);
                Moon = random.Next(0, 9);
                Start = random.Next(1, Times.Length);
                Kit = random.Next(0, Kits.Length);
                return;
            }

            WorldScreen.ClickSize(state, p.Size);
            WorldScreen.ClickMode(state, p.Mode);
            WorldScreen.ClickEvil(state, p.Evil);
            Start = p.Start;
            Kit = p.Kit;
        }

        #endregion

        #region Bottom

        private static void DrawBottom(UIWorldCreation state, Rectangle area)
        {
            Paint.Line_(area.X, area.Y - 6, area.Width, Paint.Line);
            var back = new Rectangle(area.X, area.Y + 6, 170, 44);
            var create = new Rectangle(area.Right - 260, area.Y + 6, 260, 44);
            if (Paint.Button(back, "Voltar", false, 0.95f)) WorldScreen.Back(state);
            if (Paint.Button(create, "Criar mundo", true, 1f)) WorldScreen.Create(state);

            var text = hint ?? WorldScreen.Warning() ?? "Passe o mouse em qualquer opção para saber o que ela faz.";
            var room = create.X - back.Right - 40;
            int count;
            var lines = Terraria.Utils.WordwrapString(text, FontAssets.MouseText.Value, (int) (room / 0.78f), 2, out count);
            for (var i = 0; i < Math.Min(2, count + 1); i++)
                if (!string.IsNullOrEmpty(lines[i]))
                    Paint.Text(lines[i].Trim(), back.Right + 20, area.Y + 18 + i * 20 - (count > 0 ? 0 : -10), hint != null ? Paint.Soft : Paint.Dim, 0.78f);
        }

        #endregion

        #region Pictures

        private static void ItemIcon(int type, Vector2 center, int box)
        {
            if (type <= 0) return;
            Main.instance.LoadItem(type);
            var texture = TextureAssets.Item[type].Value;
            var animation = Main.itemAnimations[type];
            var frame = animation != null ? animation.GetFrame(texture) : texture.Bounds;
            var largest = Math.Max(frame.Width, frame.Height);
            var scale = largest > box ? box / (float) largest : 1f;
            Paint.Draw(texture, center, frame, scale);
        }

        private static void MoonIcon(int moon, Vector2 center, int box)
        {
            if (moon < 0 || moon >= TextureAssets.Moon.Length) return;
            var texture = TextureAssets.Moon[moon].Value;
            var frame = new Rectangle(0, 0, texture.Width, texture.Width);
            Paint.Draw(texture, center, frame, box / (float) texture.Width);
        }

        private static void WorldIcon(string name, Vector2 center)
        {
            Texture2D picture;
            if (name.StartsWith("zenite:")) picture = Shared.UI.PixelArt.Get(name.Substring(7), 2, true);
            else picture = Paint.Picture("Images/UI/WorldCreation/" + name);
            if (picture == null) return;
            Main.spriteBatch.Draw(picture, new Vector2((int) (center.X - picture.Width / 2f), (int) (center.Y - picture.Height / 2f)), Color.White);
        }

        #endregion

        #region While the world is made

        /// <summary>
        /// Adds to the game's making of the world what the Forja chose. With nothing chosen, nothing changes.
        /// </summary>
        public static void Extend(WorldGenerator.Controller controller)
        {
            var ores = (int[]) Ores.Clone();
            var moon = Moon;
            var start = Start;
            var kit = Kit;

            // The game saves a new world at its usual hour, so the hour and the moon are set again as it first opens.
            if (Main.ActiveWorldFileData != null && (start != TimeDefault || moon >= 0 || kit != KitNone))
                MenuStore.Write(FirstOpen, Main.ActiveWorldFileData.UniqueId.ToString("N"), start + "," + moon + "," + kit);

            var oldLoaded = controller.OnPassesLoaded;
            controller.OnPassesLoaded = loaded =>
            {
                if (oldLoaded != null) oldLoaded(loaded);
                var passes = loaded.Passes;

                // The game picks the ores before its first step; the choice goes in right after, before any is placed.
                if (ores.Any(each => each != 0))
                    passes.Insert(0, new AfterPass(new NothingPass("Forja de Mundos: minérios"), () => ChooseOres(ores)));

                // Both ores of a pair: right after the game's ores, half of its veins become the other one.
                if (ores.Any(each => each == OresBoth))
                {
                    var shinies = passes.FindIndex(pass => pass.Name == "Shinies");
                    var both = new AfterPass(new NothingPass("Forja de Mundos: os dois minérios"), () => AddOtherOres(ores));
                    if (shinies >= 0) passes.Insert(shinies + 1, both);
                    else Log("sem o passo Shinies: os dois minérios ficaram de fora");
                }

                if (moon >= 0)
                    passes.Add(new AfterPass(new NothingPass("Forja de Mundos"), () => Finish(moon, TimeDefault, KitNone)));
            };
        }

        private const string FirstOpen = "ForjaComeco";
        private static Guid checkedWorld;

        /// <summary>
        /// The first time a world made in the Forja is played here, its hour and moon are set as chosen.
        /// </summary>
        public static void OnWorldOpen()
        {
            var data = Main.ActiveWorldFileData;
            if (Main.gameMenu || Main.netMode == 1 || data == null || data.UniqueId == checkedWorld) return;

            checkedWorld = data.UniqueId;
            var key = data.UniqueId.ToString("N");
            var saved = MenuStore.Read(FirstOpen, key, "");
            if (saved.Length == 0) return;

            MenuStore.Write(FirstOpen, key, "");
            var parts = saved.Split(',');
            int start, moon, kit = KitNone;
            if (parts.Length < 2 || !int.TryParse(parts[0], out start) || !int.TryParse(parts[1], out moon)) return;
            if (parts.Length > 2) int.TryParse(parts[2], out kit);
            if (kit < 0 || kit >= KitItems.Length) kit = KitNone;
            Finish(moon, start, kit);
            if (Main.netMode == 2) NetMessage.SendData(7);
        }

        private static void Log(string text)
        {
            try { System.IO.File.AppendAllText("ZeniteMenu.log", DateTime.Now.ToString("s") + " Forja: " + text + Environment.NewLine); }
            catch { }
        }

        private static void ChooseOres(int[] ores)
        {
            Log("minérios " + string.Join(",", ores.Select(each => each.ToString()).ToArray()));
            for (var pair = 0; pair < 4; pair++)
            {
                if (ores[pair] == 0 || ores[pair] == OresBoth) continue;
                var tile = OreTiles[pair, ores[pair] - 1];
                var bar = OreBars[pair, ores[pair] - 1];
                switch (pair)
                {
                    case 0: GenVars.copper = tile; GenVars.copperBar = bar; WorldGen.SavedOreTiers.Copper = tile; break;
                    case 1: GenVars.iron = tile; GenVars.ironBar = bar; WorldGen.SavedOreTiers.Iron = tile; break;
                    case 2: GenVars.silver = tile; GenVars.silverBar = bar; WorldGen.SavedOreTiers.Silver = tile; break;
                    default: GenVars.gold = tile; GenVars.goldBar = bar; WorldGen.SavedOreTiers.Gold = tile; break;
                }
            }
        }

        /// <summary>
        /// For each pair with both ores: half of the veins the game placed, picked at random, become the other ore of
        /// the pair. The game's own drunk seed mixes them the same way, so the total is the game's usual amount.
        /// </summary>
        /// <remarks>
        /// Running more veins of the other ore, as the game places its own, does not work in 1.4.6: the new veins took
        /// the place of the game's, leaving one ore again.
        /// </remarks>
        private static void AddOtherOres(int[] ores)
        {
            var placed = new[] { GenVars.copper, GenVars.iron, GenVars.silver, GenVars.gold };

            for (var pair = 0; pair < 4; pair++)
            {
                if (ores[pair] != OresBoth) continue;

                var mine = placed[pair];
                var other = mine == OreTiles[pair, 0] ? OreTiles[pair, 1] : OreTiles[pair, 0];
                var veins = SwapHalfTheVeins((ushort) mine, (ushort) other);

                Log("os dois minérios: " + OreNames[pair, 0] + " e " + OreNames[pair, 1] + ": " + veins + " veios trocados; tile " +
                    mine + " = " + Count(mine) + ", tile " + other + " = " + Count(other));
            }
        }

        /// <summary>
        /// Goes through every vein of one ore (blocks of it that touch) and turns about half of them into another.
        /// Returns how many were turned.
        /// </summary>
        private static int SwapHalfTheVeins(ushort from, ushort to)
        {
            var width = Main.maxTilesX;
            var height = Main.maxTilesY;
            var seen = new System.Collections.BitArray(width * height);
            var vein = new List<Point>();
            var open = new Stack<Point>();
            var random = WorldGen.genRand;
            var swapped = 0;

            for (var x = 0; x < width; x++)
                for (var y = 0; y < height; y++)
                {
                    if (seen[x * height + y] || !IsOre(x, y, from)) continue;

                    vein.Clear();
                    open.Push(new Point(x, y));
                    seen[x * height + y] = true;

                    while (open.Count > 0)
                    {
                        var at = open.Pop();
                        vein.Add(at);

                        for (var side = 0; side < 4; side++)
                        {
                            var nx = at.X + (side == 0 ? 1 : side == 1 ? -1 : 0);
                            var ny = at.Y + (side == 2 ? 1 : side == 3 ? -1 : 0);
                            if (nx < 0 || ny < 0 || nx >= width || ny >= height || seen[nx * height + ny] || !IsOre(nx, ny, from)) continue;

                            seen[nx * height + ny] = true;
                            open.Push(new Point(nx, ny));
                        }
                    }

                    if (random.Next(2) != 0) continue;

                    foreach (var block in vein) Main.tile[block.X, block.Y].type = to;
                    swapped++;
                }

            return swapped;
        }

        private static bool IsOre(int x, int y, ushort type)
        {
            var tile = Main.tile[x, y];
            return tile != null && tile.active() && tile.type == type;
        }

        private static int Count(int tile)
        {
            var count = 0;
            for (var x = 0; x < Main.maxTilesX; x++)
                for (var y = 0; y < Main.maxTilesY; y++)
                {
                    var each = Main.tile[x, y];
                    if (each != null && each.active() && each.type == tile) count++;
                }

            return count;
        }

        private static void Finish(int moon, int start, int kit)
        {
            if (moon >= 0) Main.moonType = moon;

            switch (start)
            {
                case TimeDawn: Main.dayTime = true; Main.time = 0.0; break;
                case TimeNoon: Main.dayTime = true; Main.time = 27000.0; break;
                case TimeDusk: Main.dayTime = true; Main.time = 48600.0; break;
                case TimeNight: Main.dayTime = false; Main.time = 0.0; break;
            }

            if (kit != KitNone) PlaceKit(KitItems[kit]);
        }

        /// <summary>
        /// A wooden chest on the ground near the spawn, filled with the kit.
        /// </summary>
        private static void PlaceKit(int[] items)
        {
            if (TryPlaceKit(items)) return;
            Log("sem lugar para o baú perto do spawn " + Main.spawnTileX + "," + Main.spawnTileY);
        }

        private static bool TryPlaceKit(int[] items)
        {
            var spawnX = Main.spawnTileX;
            var spawnY = Main.spawnTileY;
            for (var distance = 3; distance < 40; distance++)
                foreach (var side in new[] { 1, -1 })
                {
                    var x = spawnX + side * distance;
                    for (var y = spawnY - 12; y < spawnY + 12; y++)
                    {
                        if (!Fits(x, y)) continue;

                        for (var dx = 0; dx < 2; dx++)
                            for (var dy = -1; dy <= 0; dy++)
                                if (Main.tile[x + dx, y + dy].active()) WorldGen.KillTile(x + dx, y + dy, false, false, true);

                        var index = WorldGen.PlaceChest(x, y, 21, false, 0);
                        if (index < 0) continue;
                        Log("baú em " + x + "," + y + " (spawn " + spawnX + "," + spawnY + ")");
                        if (Main.netMode == 2) NetMessage.SendTileSquare(-1, x, y - 1, 3);

                        var chest = Main.chest[index];
                        for (int i = 0, slot = 0; i + 1 < items.Length && slot < chest.item.Length; i += 2, slot++)
                        {
                            chest.item[slot] = new Item();
                            chest.item[slot].SetDefaults(items[i]);
                            chest.item[slot].stack = Math.Min(items[i + 1], Math.Max(1, chest.item[slot].maxStack));
                        }

                        return true;
                    }
                }

            return false;
        }

        private static bool Fits(int x, int y)
        {
            if (x < 10 || x + 2 >= Main.maxTilesX - 10 || y < 10 || y + 2 >= Main.maxTilesY - 10) return false;
            for (var dx = 0; dx < 2; dx++)
            {
                if (!WorldGen.SolidTile(x + dx, y + 1)) return false;
                for (var dy = -1; dy <= 0; dy++)
                {
                    var tile = Main.tile[x + dx, y + dy];
                    if (tile == null) return false;
                    if (tile.liquid > 0) return false;
                    // Grass, flowers and other small plants are cut to make room, as a player would.
                    if (tile.active() && !Main.tileCut[tile.type]) return false;
                }
            }

            return true;
        }

        private sealed class NothingPass : GenPass
        {
            public NothingPass(string name) : base(name, 1.0)
            {
            }

            protected override void ApplyPass(GenerationProgress progress, GameConfiguration configuration)
            {
            }
        }

        private sealed class AfterPass : GenPass
        {
            private readonly GenPass inner;
            private readonly Action after;

            public AfterPass(GenPass inner, Action after) : base(inner.Name, inner.Weight)
            {
                this.inner = inner;
                this.after = after;
            }

            protected override void ApplyPass(GenerationProgress progress, GameConfiguration configuration)
            {
                inner.Apply(progress, configuration);
                try
                {
                    after();
                }
                catch (Exception ex)
                {
                    // What the Forja adds never stops the world from being made; what went wrong is written down.
                    try { System.IO.File.AppendAllText("ZeniteMenu.log", DateTime.Now.ToString("s") + " Forja: " + ex + Environment.NewLine); }
                    catch { }
                }
            }
        }

        #endregion
    }
}
