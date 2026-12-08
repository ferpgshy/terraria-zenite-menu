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
using Terraria.UI;
using TranscendPlugins.Shared.UI.Game;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// The Ateliê de Heróis: the Zênite's own screen for making a character, in place of the game's. A large figure
    /// to try armour on, ready-made looks with their own figures, every outfit and hairstyle shown on the character,
    /// colours with bars and a palette, and a starting kit by class.
    /// </summary>
    public static class HeroForge
    {
        public static bool Broken;

        private const BindingFlags Inside = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private static UICharacterCreation taken;
        private static int tab;
        private static int colorSlot;
        private static int hairPage;
        private static int armor;
        private static int kit;
        private static bool walking = true;
        private static bool createWhenNamed;
        private static string hint;
        private static int dragging = -1;

        private static UICharacter bigFigure;
        private static Player bigOwner;
        private static readonly Dictionary<int, Player> clothFigures = new Dictionary<int, Player>();
        private static readonly Dictionary<int, UICharacter> clothViews = new Dictionary<int, UICharacter>();
        private static readonly Dictionary<int, Player> presetFigures = new Dictionary<int, Player>();
        private static readonly Dictionary<int, UICharacter> presetViews = new Dictionary<int, UICharacter>();
        private static Player hairHead;

        #region What can be chosen

        private static readonly string[] Armors = { "Nenhuma", "Ouro", "Prata", "Funeral", "Sagrada", "Formal", "Banho" };
        private static readonly string[] ArmorMethods =
            { "EquipArmorNone", "EquipArmorGold", "EquipArmorSilver", "EquipArmorFuneral", "EquipArmorHallowed", "EquipArmorFormal", "EquipArmorSwimming" };

        private static readonly string[] Slots = { "Cabelo", "Olhos", "Pele", "Camisa", "Camiseta", "Calça", "Sapatos" };

        private static readonly Color[] Palette =
        {
            new Color(20, 20, 24), new Color(90, 60, 40), new Color(160, 100, 50), new Color(230, 190, 120), new Color(245, 240, 230),
            new Color(200, 40, 50), new Color(240, 120, 40), new Color(250, 210, 60), new Color(90, 180, 70), new Color(40, 120, 80),
            new Color(60, 170, 220), new Color(50, 80, 200), new Color(120, 70, 200), new Color(200, 90, 200), new Color(250, 150, 190),
            new Color(130, 130, 140), new Color(255, 206, 72), new Color(110, 220, 220)
        };

        private static readonly Color[] Skins =
        {
            new Color(255, 205, 170), new Color(240, 180, 140), new Color(215, 150, 110), new Color(180, 120, 80),
            new Color(140, 90, 60), new Color(100, 65, 45), new Color(70, 45, 35), new Color(160, 210, 140)
        };

        private sealed class Look
        {
            public string Name, About;
            public int Cloth, Hair;
            public Color HairColor, Eyes, Skin, Shirt, Under, Pants, Shoes;
            public int Kit;
        }

        private static readonly Look[] Looks =
        {
            new Look { Name = "Aventureiro", About = "Cabelo castanho, roupa de estrada e um kit de explorador.", Cloth = 0, Hair = 0,
                HairColor = new Color(120, 70, 40), Eyes = new Color(60, 110, 160), Skin = new Color(240, 180, 140),
                Shirt = new Color(170, 120, 60), Under = new Color(220, 210, 180), Pants = new Color(80, 70, 60), Shoes = new Color(60, 40, 30), Kit = 5 },
            new Look { Name = "Maga", About = "Roxo e dourado, com uma varinha de faíscas no kit.", Cloth = 4, Hair = 5,
                HairColor = new Color(230, 230, 250), Eyes = new Color(170, 90, 230), Skin = new Color(255, 205, 170),
                Shirt = new Color(110, 60, 180), Under = new Color(255, 206, 72), Pants = new Color(70, 40, 120), Shoes = new Color(40, 25, 70), Kit = 2 },
            new Look { Name = "Guerreiro", About = "Vermelho e aço, com armadura de madeira no kit.", Cloth = 2, Hair = 1,
                HairColor = new Color(30, 25, 25), Eyes = new Color(120, 70, 40), Skin = new Color(180, 120, 80),
                Shirt = new Color(170, 40, 40), Under = new Color(150, 150, 160), Pants = new Color(60, 60, 70), Shoes = new Color(40, 40, 45), Kit = 1 },
            new Look { Name = "Arqueira", About = "Verde de floresta, com arco e flechas no kit.", Cloth = 6, Hair = 81,
                HairColor = new Color(200, 120, 40), Eyes = new Color(70, 150, 70), Skin = new Color(240, 180, 140),
                Shirt = new Color(50, 120, 60), Under = new Color(140, 100, 60), Pants = new Color(90, 70, 40), Shoes = new Color(70, 50, 30), Kit = 3 },
            new Look { Name = "Sombra", About = "Todo de preto, com estrelas ninja no kit.", Cloth = 3, Hair = 2,
                HairColor = new Color(25, 25, 30), Eyes = new Color(220, 40, 60), Skin = new Color(215, 150, 110),
                Shirt = new Color(30, 30, 40), Under = new Color(60, 20, 30), Pants = new Color(25, 25, 30), Shoes = new Color(20, 20, 20), Kit = 4 },
            new Look { Name = "Construtora", About = "Macacão e capacete de obra na cabeça, com materiais no kit.", Cloth = 8, Hair = 28,
                HairColor = new Color(250, 210, 60), Eyes = new Color(90, 60, 40), Skin = new Color(140, 90, 60),
                Shirt = new Color(240, 150, 40), Under = new Color(240, 240, 240), Pants = new Color(50, 80, 160), Shoes = new Color(90, 60, 40), Kit = 6 },
            new Look { Name = "Druida", About = "Pele verde, cabelo de folhas e cores da mata.", Cloth = 7, Hair = 18,
                HairColor = new Color(90, 180, 70), Eyes = new Color(250, 210, 60), Skin = new Color(160, 210, 140),
                Shirt = new Color(70, 110, 50), Under = new Color(150, 110, 60), Pants = new Color(80, 60, 40), Shoes = new Color(60, 45, 30), Kit = 0 },
            new Look { Name = "Zênite", About = "As cores do Zênite: roxo profundo e ouro.", Cloth = 9, Hair = 68,
                HairColor = new Color(255, 206, 72), Eyes = new Color(120, 84, 200), Skin = new Color(255, 205, 170),
                Shirt = new Color(60, 40, 110), Under = new Color(255, 206, 72), Pants = new Color(34, 24, 62), Shoes = new Color(255, 206, 72), Kit = 0 }
        };

        private static readonly string[] Kits = { "Nenhum", "Guerreiro", "Mago", "Arqueiro", "Ninja", "Explorador", "Construtor" };
        private static readonly string[] KitsAbout =
        {
            "Só o que o jogo dá: espada, picareta e machado de cobre.",
            "Elmo, peitoral e grevas de madeira e 5 poções de cura.",
            "Varinha de faíscas, um cristal de mana e 5 poções de mana.",
            "Arco de madeira e 100 flechas.",
            "100 estrelas ninja e 50 facas de arremesso.",
            "Bumerangue, 50 cordas e 30 bastões luminosos.",
            "Bancada, 200 de madeira e 200 de pedra."
        };

        private static readonly int[][] KitItems =
        {
            new int[0],
            new[] { 727, 1, 728, 1, 729, 1, 28, 5 },
            new[] { 3069, 1, 109, 1, 110, 5 },
            new[] { 39, 1, 40, 100 },
            new[] { 42, 100, 279, 50 },
            new[] { 284, 1, 965, 50, 282, 30 },
            new[] { 36, 1, 9, 200, 3, 200 }
        };

        private static readonly int[] KitIcons = { 0, 728, 3069, 39, 42, 284, 36 };

        private static readonly string[] Difficulties = { "Jornada", "Clássico", "Médio", "Difícil" };
        private static readonly byte[] DifficultyValues = { 3, 0, 1, 2 };
        private static readonly string[] DifficultiesAbout =
        {
            "Jornada: criação livre e os poderes de Jornada. Só entra em mundos de Jornada.",
            "Clássico: ao morrer, deixa um pouco do dinheiro.",
            "Médio: ao morrer, deixa todos os itens no chão.",
            "Difícil: morreu, acabou. O personagem se perde."
        };

        #endregion

        #region Taking the screen

        public static bool Wanted
        {
            get
            {
                if (Broken || !Game.GameScreensSettings.Look) return false;
                var title = PluginLoader.Loader.GetPlugin("TitleScreen");
                return title != null && title.Enabled;
            }
        }

        public static bool Active
        {
            get
            {
                return Wanted && Main.gameMenu && Main.MenuUI != null && taken != null &&
                       ReferenceEquals(Main.MenuUI.CurrentState, taken);
            }
        }

        /// <summary>
        /// The game's pieces go far off the screen, as its own drawing and controller support still read them.
        /// </summary>
        public static void Take(UICharacterCreation state)
        {
            if (!Wanted) return;

            taken = state;
            tab = 0;
            colorSlot = 0;
            hairPage = 0;
            armor = 0;
            kit = 0;
            createWhenNamed = false;
            bigFigure = null;
            clothFigures.Clear();
            clothViews.Clear();
            presetFigures.Clear();
            presetViews.Clear();

            lefts.Clear();
            foreach (var child in state.Children)
            {
                lefts[child] = child.Left;
                child.Left.Set(-40000f, 0f);
                child.IgnoresMouseInteraction = true;
            }

            state.Recalculate();
            var player = PlayerOf(state);
            if (player != null && string.IsNullOrEmpty(player.name)) player.name = HeroNames.Next();
        }

        private static readonly Dictionary<UIElement, StyleDimension> lefts = new Dictionary<UIElement, StyleDimension>();

        /// <summary>
        /// After a failure: the game's own pieces come back where they were, so the screen is never left empty.
        /// </summary>
        public static void Restore()
        {
            Broken = true;
            if (taken == null) return;
            foreach (var pair in lefts)
            {
                pair.Key.Left = pair.Value;
                pair.Key.IgnoresMouseInteraction = false;
            }

            taken.Recalculate();
            taken = null;
        }

        private static Player PlayerOf(UICharacterCreation state)
        {
            var field = typeof(UICharacterCreation).GetField("_player", Inside);
            return field == null ? null : field.GetValue(state) as Player;
        }

        private static void Run(string method)
        {
            var found = typeof(UICharacterCreation).GetMethods(Inside).FirstOrDefault(each => each.Name == method);
            if (found == null) return;
            var parameters = found.GetParameters();
            found.Invoke(taken, parameters.Length == 2 ? new object[] { new UIMouseEvent(null, Vector2.Zero), null } : new object[0]);
        }

        private static void SetField(string name, object value)
        {
            var field = typeof(UICharacterCreation).GetField(name, Inside);
            if (field != null) field.SetValue(taken, value);
        }

        #endregion

        #region Drawing

        public static void Draw()
        {
            var player = PlayerOf(taken);
            if (player == null) return;

            // Back from the keyboard with a name: the character is made as asked.
            if (createWhenNamed)
            {
                createWhenNamed = false;
                if (!string.IsNullOrEmpty(player.name))
                {
                    Create(player);
                    return;
                }
            }

            Paint.MenuMouse(() =>
            {
                hint = null;
                DrawScreen(player);
            });
        }

        private static void DrawScreen(Player player)
        {
            var device = Main.graphics == null ? null : Main.graphics.GraphicsDevice;
            var pixels = device == null ? new Vector2(Main.screenWidth, Main.screenHeight)
                : new Vector2(device.PresentationParameters.BackBufferWidth, device.PresentationParameters.BackBufferHeight);
            var sw = (int) (pixels.X / Main.UIScale);
            var sh = (int) (pixels.Y / Main.UIScale);
            var width = Math.Min(1320, sw - 40);
            var top = (int) Math.Min(232, sh * 0.25f);
            var height = Math.Min(780, sh - top - 14);
            var window = new Rectangle((sw - width) / 2, top, width, height);

            Paint.Shine(window, new Color(120, 84, 200) * 0.35f, 18);
            Paint.Box(window, Paint.Back, Paint.Edge, 16);
            Paint.Title("Ateliê de Heróis", window.X + 24, window.Y + 30, 0.62f);
            Paint.TextRight("Crie quem vai explorar o mundo", window.Right - 24, window.Y + 30, Paint.Dim, 0.85f);
            Paint.Line_(window.X + 18, window.Y + 56, window.Width - 36, Paint.Line);

            var bottom = window.Bottom - 64;
            var inner = new Rectangle(window.X + 18, window.Y + 68, window.Width - 36, bottom - window.Y - 76);
            var leftWidth = (int) (inner.Width * 0.33f);
            var left = new Rectangle(inner.X, inner.Y, leftWidth, inner.Height);
            var right = new Rectangle(left.Right + 18, inner.Y, inner.Right - left.Right - 18, inner.Height);

            DrawLeft(player, left);
            DrawRight(player, right);
            DrawBottom(player, new Rectangle(window.X + 18, bottom, window.Width - 36, 50));

            if (dragging >= 0 && !Main.mouseLeft) dragging = -1;
        }

        private static void DrawLeft(Player player, Rectangle area)
        {
            var buttons = 2 * 40 + 8;
            var name = 44;
            var stage = new Rectangle(area.X, area.Y, area.Width, area.Height - buttons - name - 24);
            Paint.Box(stage, Paint.Field, Paint.EdgeSoft, 12);
            Paint.Fade(new Rectangle(stage.X + 2, stage.Y + 2, stage.Width - 4, stage.Height / 2), new Color(60, 40, 110) * 0.6f, Color.Transparent, false);

            // The pedestal and the figure on it.
            var floor = new Rectangle(stage.Center.X - 70, stage.Bottom - 46, 140, 16);
            Paint.Box(floor, new Color(70, 50, 120), Paint.Gold * 0.6f, 8, 1);
            Paint.Shine(new Rectangle(floor.X + 20, floor.Y - 8, floor.Width - 40, 8), Paint.Gold * 0.2f, 10);

            const float scale = 4f;
            if (bigFigure == null || !ReferenceEquals(bigOwner, player))
            {
                bigOwner = player;
                bigFigure = new UICharacter(player, true, false, scale, false);
            }

            DrawFigure(bigFigure, new Vector2(stage.Center.X, floor.Y + 2), scale);

            // Turning and walking.
            var turn = new Rectangle(stage.X + 12, stage.Y + 12, 40, 32);
            if (Small(turn, player.direction == 1 ? "◀" : "▶", "Virar o personagem para o outro lado.")) player.direction = -player.direction;
            var walk = new Rectangle(turn.Right + 6, stage.Y + 12, 92, 32);
            if (Chip(walk, walking ? "Andando" : "Parado", walking, "Ver o personagem andando ou parado.")) walking = !walking;

            // Trying armour on.
            var y = stage.Bottom + 10;
            var per = 4;
            var w = (area.Width - (per - 1) * 6) / per;
            for (var i = 0; i < Armors.Length; i++)
            {
                var box = new Rectangle(area.X + i % per * (w + 6), y + i / per * 44, w, 38);
                if (Chip(box, Armors[i], armor == i, "Provar " + Armors[i].ToLowerInvariant() + ": só para ver, o personagem começa sem armadura."))
                {
                    armor = i;
                    Run(ArmorMethods[i]);
                    Run("UpdatePreviewItems");
                }
            }

            y += buttons;
            var nameBox = new Rectangle(area.X, y + 4, area.Width - 52, 40);
            var hot = Paint.Over(nameBox);
            if (hot) hint = "Clique para escrever o nome do personagem.";
            Paint.Box(nameBox, Paint.Field, hot ? Paint.Gold : Paint.EdgeSoft, 10);
            Paint.Text("Nome", nameBox.X + 14, nameBox.Center.Y, Paint.Gold, 0.8f);
            Paint.Text(Paint.Fit(player.name ?? "", nameBox.Width - 90, 0.85f), nameBox.X + 74, nameBox.Center.Y, Paint.Ink, 0.85f);
            if (Paint.Clicked(nameBox)) Run("Click_Naming");
            if (IconButton(new Rectangle(nameBox.Right + 8, nameBox.Y, 44, 40), 3062, "Sortear outro nome.")) player.name = HeroNames.Next();
        }

        private static void DrawFigure(UICharacter view, Vector2 feet, float scale)
        {
            // The game draws a character from the top left of a box 60 by 80 times its scale; the feet go here.
            var width = 60f * scale;
            var height = 80f * scale;
            view.Left.Set(feet.X - width / 2f, 0f);
            // Measured in the game: the feet land 57 pixels under the box's top, at any scale.
            view.Top.Set(feet.Y - 57f * scale + (scale - 2f) * 18f, 0f);
            view.Width.Set(width, 0f);
            view.Height.Set(height, 0f);
            view.Recalculate();
            if (walking) view.Update(Main.gameTimeCache);
            view.Draw(Main.spriteBatch);
        }

        private static void DrawRight(Player player, Rectangle area)
        {
            var tabs = new[] { "Estilos prontos", "Corpo e roupa", "Cores", "Ficha" };
            var x = area.X;
            for (var i = 0; i < tabs.Length; i++)
            {
                var width = Paint.ChipWidth(tabs[i], 0.85f, 26);
                if (Paint.Chip(new Rectangle(x, area.Y, width, 34), tabs[i], tab == i, 0.85f)) tab = i;
                x += width + 8;
            }

            var body = new Rectangle(area.X, area.Y + 46, area.Width, area.Height - 46);
            switch (tab)
            {
                case 0: Presets(player, body); break;
                case 1: Clothes(player, body); break;
                case 2: Colors(player, body); break;
                default: Sheet(player, body); break;
            }
        }

        #endregion

        #region Ready-made looks

        private static void Presets(Player player, Rectangle area)
        {
            Section(area.X, area.Y, "Escolha um começo e ajuste o que quiser depois");
            var top = area.Y + 26;
            const int per = 4;
            const int gap = 10;
            var w = (area.Width - gap * (per - 1)) / per;
            var h = (area.Height - 26 - 56 - gap) / 2;
            for (var i = 0; i < Looks.Length; i++)
            {
                var box = new Rectangle(area.X + i % per * (w + gap), top + i / per * (h + gap), w, h);
                if (Card(box, false, Looks[i].About)) Apply(player, Looks[i]);

                Player figure;
                if (!presetFigures.TryGetValue(i, out figure))
                {
                    figure = new Player();
                    Dress(figure, Looks[i]);
                    presetFigures[i] = figure;
                    presetViews[i] = new UICharacter(figure, true, false, 2f, false);
                }

                DrawFigure(presetViews[i], new Vector2(box.Center.X, box.Bottom - 34), 2f);
                Label(Looks[i].Name, box, Paint.Ink, 0.85f);
            }

            var row = new Rectangle(area.X, area.Bottom - 46, area.Width, 46);
            var half = (row.Width - 20) / 3;
            if (Paint.Button(new Rectangle(row.X, row.Y, half, 44), "Sortear tudo", false, 0.85f)) Run("Click_RandomizePlayer");
            if (Paint.Button(new Rectangle(row.X + half + 10, row.Y, half, 44), "Sortear cores", false, 0.85f)) RandomColors(player);
            var copy = new Rectangle(row.X + (half + 10) * 2, row.Y, (half - 10) / 2, 44);
            if (Paint.Button(copy, "Copiar", false, 0.8f)) Run("Click_CopyPlayerTemplate");
            if (Paint.Over(copy)) hint = "Copia o visual do personagem para colar em outro.";
            var paste = new Rectangle(copy.Right + 10, row.Y, (half - 10) / 2, 44);
            if (Paint.Button(paste, "Colar", false, 0.8f)) Run("Click_PastePlayerTemplate");
            if (Paint.Over(paste)) hint = "Cola um visual copiado antes, deste ou de outro personagem.";
        }

        private static void Dress(Player figure, Look look)
        {
            figure.skinVariant = look.Cloth;
            figure.hair = look.Hair;
            figure.hairColor = look.HairColor;
            figure.eyeColor = look.Eyes;
            figure.skinColor = look.Skin;
            figure.shirtColor = look.Shirt;
            figure.underShirtColor = look.Under;
            figure.pantsColor = look.Pants;
            figure.shoeColor = look.Shoes;
            figure.direction = 1;
        }

        private static void Apply(Player player, Look look)
        {
            Dress(player, look);
            player.direction = 1;
            kit = look.Kit;
            SetField("_lastSelectedHairstyle", (int?) look.Hair);
            Run("TryChangingVoice");
            Run("UpdatePreviewItems");
        }

        private static void RandomColors(Player player)
        {
            var random = new Random();
            Func<Color> any = () => Main.hslToRgb((float) random.NextDouble(), 0.4f + (float) random.NextDouble() * 0.5f, 0.25f + (float) random.NextDouble() * 0.5f);
            player.hairColor = any();
            player.eyeColor = any();
            player.shirtColor = any();
            player.underShirtColor = any();
            player.pantsColor = any();
            player.shoeColor = any();
            SoundEngine.PlaySound(12, -1, -1, 1, 1f, 0f);
        }

        #endregion

        #region Body and clothes

        private static void Clothes(Player player, Rectangle area)
        {
            var styles = typeof(UICharacterCreation).GetField("_validClothStyles", Inside);
            var valid = styles == null ? new[] { 0, 2, 1, 3, 8, 7, 4, 6, 5, 9 } : (int[]) styles.GetValue(taken);

            Section(area.X, area.Y, "Roupa");
            var top = area.Y + 24;
            const int gap = 8;
            var per = valid.Length;
            var w = (area.Width - gap * (per - 1)) / per;
            const int h = 118;
            for (var i = 0; i < valid.Length; i++)
            {
                var style = valid[i];
                var box = new Rectangle(area.X + i * (w + gap), top, w, h);
                if (Card(box, player.skinVariant == style, "Roupa " + (i + 1) + (IsMale(style) ? " (masculina)" : " (feminina)") + "."))
                {
                    player.skinVariant = style;
                    Run("TryAutoAssigningHair");
                    Run("TryChangingVoice");
                    Run("UpdatePreviewItems");
                }

                Player figure;
                if (!clothFigures.TryGetValue(style, out figure))
                {
                    figure = new Player();
                    clothFigures[style] = figure;
                    clothViews[style] = new UICharacter(figure, false, false, 1.5f, false);
                }

                Copy(player, figure);
                figure.skinVariant = style;
                DrawFigure(clothViews[style], new Vector2(box.Center.X, box.Bottom - 10), 1.5f);
            }

            // Hairstyles, on the character's own head.
            var hairTop = top + h + 18;
            var list = Main.Hairstyles.AvailableHairstyles;
            Section(area.X, hairTop, "Cabelo");
            const int cell = 64;
            var perRow = Math.Max(1, (area.Width + gap) / (cell + gap));
            var rows = Math.Max(1, (area.Bottom - hairTop - 24 - 44) / (cell + gap));
            var perPage = perRow * rows;
            var pages = Math.Max(1, (list.Count + perPage - 1) / perPage);
            hairPage = Math.Min(hairPage, pages - 1);

            if (hairHead == null) hairHead = new Player();
            Copy(player, hairHead);

            var start = hairPage * perPage;
            var gridLeft = area.X + (area.Width - (perRow * (cell + gap) - gap)) / 2;
            for (var i = 0; i < perPage && start + i < list.Count; i++)
            {
                var hair = list[start + i];
                var box = new Rectangle(gridLeft + i % perRow * (cell + gap), hairTop + 24 + i / perRow * (cell + gap), cell, cell);
                if (Card(box, player.hair == hair, "Cabelo " + (start + i + 1) + " de " + list.Count + "."))
                {
                    player.hair = hair;
                    SetField("_lastSelectedHairstyle", (int?) hair);
                }

                hairHead.hair = hair;
                Main.PlayerRenderer.DrawPlayerHead(Main.Camera, hairHead, box.Center.ToVector2(), 1f, 1.2f, Color.Black);
            }

            var pager = new Rectangle(area.X, area.Bottom - 40, area.Width, 40);
            if (Small(new Rectangle(pager.X, pager.Y, 48, 38), "◀", "Cabelos anteriores.") && hairPage > 0) hairPage--;
            Paint.TextCentered("Página " + (hairPage + 1) + " de " + pages, pager.Center.X, pager.Center.Y, Paint.Soft, 0.8f);
            if (Small(new Rectangle(pager.Right - 48, pager.Y, 48, 38), "▶", "Mais cabelos.") && hairPage < pages - 1) hairPage++;
        }

        private static readonly Dictionary<int, bool> males = new Dictionary<int, bool>();

        private static bool IsMale(int style)
        {
            bool male;
            if (!males.TryGetValue(style, out male))
            {
                var probe = new Player { skinVariant = style };
                male = probe.Male;
                males[style] = male;
            }

            return male;
        }

        private static void Copy(Player from, Player to)
        {
            to.hair = from.hair;
            to.hairColor = from.hairColor;
            to.eyeColor = from.eyeColor;
            to.skinColor = from.skinColor;
            to.shirtColor = from.shirtColor;
            to.underShirtColor = from.underShirtColor;
            to.pantsColor = from.pantsColor;
            to.shoeColor = from.shoeColor;
            to.skinVariant = from.skinVariant;
            to.direction = 1;
        }

        #endregion

        #region Colours

        private static Color Get(Player player, int slot)
        {
            switch (slot)
            {
                case 0: return player.hairColor;
                case 1: return player.eyeColor;
                case 2: return player.skinColor;
                case 3: return player.shirtColor;
                case 4: return player.underShirtColor;
                case 5: return player.pantsColor;
                default: return player.shoeColor;
            }
        }

        private static void Set(Player player, int slot, Color color)
        {
            color.A = 255;
            switch (slot)
            {
                case 0: player.hairColor = color; break;
                case 1: player.eyeColor = color; break;
                case 2: player.skinColor = color; break;
                case 3: player.shirtColor = color; break;
                case 4: player.underShirtColor = color; break;
                case 5: player.pantsColor = color; break;
                default: player.shoeColor = color; break;
            }
        }

        private static void Colors(Player player, Rectangle area)
        {
            Section(area.X, area.Y, "O que pintar");
            var top = area.Y + 24;
            const int gap = 8;
            var w = (area.Width - gap * (Slots.Length - 1)) / Slots.Length;
            for (var i = 0; i < Slots.Length; i++)
            {
                var box = new Rectangle(area.X + i * (w + gap), top, w, 70);
                if (Card(box, colorSlot == i, "Pintar " + Slots[i].ToLowerInvariant() + ".")) colorSlot = i;
                Paint.Box(new Rectangle(box.Center.X - 18, box.Y + 10, 36, 26), Get(player, i), Paint.Ink * 0.6f, 8, 2);
                Label(Slots[i], box, colorSlot == i ? Paint.Gold : Paint.Ink, 0.8f);
            }

            var color = Get(player, colorSlot);
            var hsl = Main.rgbToHsl(color);
            var y = top + 70 + 22;
            Section(area.X, y, Slots[colorSlot]);
            y += 26;

            var labels = new[] { "Tom", "Intensidade", "Brilho" };
            for (var bar = 0; bar < 3; bar++)
            {
                var row = new Rectangle(area.X + 120, y + bar * 44, area.Width - 120 - 110, 26);
                Paint.Text(labels[bar], area.X + 4, row.Center.Y, Paint.Soft, 0.82f);
                const int slices = 48;
                for (var s = 0; s < slices; s++)
                {
                    var share = s / (float) (slices - 1);
                    var shown = bar == 0 ? Main.hslToRgb(share, 0.9f, 0.55f) : bar == 1 ? Main.hslToRgb(hsl.X, share, hsl.Z) : Main.hslToRgb(hsl.X, hsl.Y, share);
                    var x0 = row.X + (int) (row.Width * s / (float) slices);
                    var x1 = row.X + (int) (row.Width * (s + 1) / (float) slices);
                    Paint.Rect(new Rectangle(x0, row.Y + 4, x1 - x0, row.Height - 8), shown);
                }

                Paint.Box(row, Color.Transparent, Paint.EdgeSoft, 8, 2);
                var value = bar == 0 ? hsl.X : bar == 1 ? hsl.Y : hsl.Z;
                var knob = new Rectangle(row.X + (int) (row.Width * value) - 7, row.Y - 3, 14, row.Height + 6);
                Paint.Box(knob, Paint.Ink, Paint.Gold, 6, 2);
                Paint.TextRight((int) Math.Round(value * 100) + "%", area.Right - 8, row.Center.Y, Paint.Ink, 0.8f);

                if (Paint.Over(row)) hint = labels[bar] + " de " + Slots[colorSlot].ToLowerInvariant() + ": clique ou arraste.";
                if (Paint.Over(row) && Main.mouseLeft && Main.mouseLeftRelease) dragging = bar;
                if (dragging == bar && Main.mouseLeft)
                {
                    var share = MathHelper.Clamp((Main.mouseX - row.X) / (float) row.Width, 0f, 1f);
                    if (bar == 0) hsl.X = share;
                    else if (bar == 1) hsl.Y = share;
                    else hsl.Z = share;
                    Set(player, colorSlot, Main.hslToRgb(hsl.X, hsl.Y, hsl.Z));
                }
            }

            y += 3 * 44 + 10;
            Section(area.X, y, colorSlot == 2 ? "Tons de pele" : "Paleta");
            y += 26;
            var swatches = colorSlot == 2 ? Skins : Palette;
            var size = Math.Min(44, (area.Width - gap * (swatches.Length - 1)) / swatches.Length);
            for (var i = 0; i < swatches.Length; i++)
            {
                var box = new Rectangle(area.X + i * (size + gap), y, size, size);
                var hot = Paint.Over(box);
                Paint.Box(box, swatches[i], hot ? Paint.Gold : Paint.EdgeSoft, 8, 2);
                if (hot) hint = "Usar esta cor.";
                if (Paint.Clicked(box)) Set(player, colorSlot, swatches[i]);
            }

            y += size + 16;
            var hex = "#" + color.R.ToString("X2") + color.G.ToString("X2") + color.B.ToString("X2");
            Paint.Box(new Rectangle(area.X, y, 140, 38), Paint.Field, Paint.EdgeSoft, 10);
            Paint.Text(hex, area.X + 16, y + 19, Paint.Ink, 0.85f);
            var copy = new Rectangle(area.X + 150, y, 110, 38);
            if (Paint.Button(copy, "Copiar", false, 0.8f)) Clipboard(hex);
            if (Paint.Over(copy)) hint = "Copia o código da cor.";
            var paste = new Rectangle(copy.Right + 8, y, 110, 38);
            if (Paint.Button(paste, "Colar", false, 0.8f))
            {
                var pasted = FromHex(Clipboard(null));
                if (pasted.HasValue) Set(player, colorSlot, pasted.Value);
            }

            if (Paint.Over(paste)) hint = "Cola um código de cor, como #FFCE48.";
            var random = new Rectangle(paste.Right + 8, y, 130, 38);
            if (Paint.Button(random, "Aleatória", false, 0.8f))
                Set(player, colorSlot, Main.hslToRgb((float) Main.rand.NextDouble(), 0.4f + (float) Main.rand.NextDouble() * 0.5f, 0.25f + (float) Main.rand.NextDouble() * 0.5f));
        }

        private static string Clipboard(string text)
        {
            try
            {
                if (text != null)
                {
                    System.Windows.Forms.Clipboard.SetText(text);
                    return text;
                }

                return System.Windows.Forms.Clipboard.GetText();
            }
            catch (Exception)
            {
                return "";
            }
        }

        private static Color? FromHex(string text)
        {
            text = (text ?? "").Trim().TrimStart('#');
            int value;
            if (text.Length != 6 || !int.TryParse(text, System.Globalization.NumberStyles.HexNumber, null, out value)) return null;
            return new Color((value >> 16) & 255, (value >> 8) & 255, value & 255);
        }

        #endregion

        #region Sheet

        private static void Sheet(Player player, Rectangle area)
        {
            Section(area.X, area.Y, "Dificuldade");
            var top = area.Y + 24;
            const int gap = 10;
            var w = (area.Width - gap * 3) / 4;
            int count;
            for (var i = 0; i < 4; i++)
            {
                var box = new Rectangle(area.X + i * (w + gap), top, w, 96);
                var chosen = player.difficulty == DifficultyValues[i];
                if (Card(box, chosen, DifficultiesAbout[i])) player.difficulty = DifficultyValues[i];
                var color = i == 0 ? Main.creativeModeColor : i == 1 ? Color.White : i == 2 ? Main.mcColor : Main.hcColor;
                Paint.TextCentered(Difficulties[i], box.Center.X, box.Y + 26, color, 0.95f);
                var about = DifficultiesAbout[i].Substring(DifficultiesAbout[i].IndexOf(':') + 2);
                about = char.ToUpper(about[0]) + about.Substring(1);
                var lines = Terraria.Utils.WordwrapString(about, FontAssets.MouseText.Value,
                    (int) ((box.Width - 16) / 0.7f), 3, out count);
                for (var l = 0; l <= count && l < 3; l++)
                    if (!string.IsNullOrEmpty(lines[l])) Paint.TextCentered(lines[l].Trim(), box.Center.X, box.Y + 52 + l * 16, Paint.Soft, 0.7f);
            }

            var y = top + 96 + 22;
            Section(area.X, y, "Voz");
            y += 24;
            var voices = new[] { "Voz 1", "Voz 2", "Voz 3" };
            for (var i = 0; i < 3; i++)
            {
                var box = new Rectangle(area.X + i * 130, y, 120, 38);
                if (Chip(box, voices[i], player.voiceVariant == i + 1, "Usar a voz " + (i + 1) + " ao levar dano."))
                {
                    player.voiceVariant = i + 1;
                    Run("PlayVoicePreview");
                }
            }

            var listen = new Rectangle(area.X + 3 * 130, y, 120, 38);
            if (Paint.Button(listen, "Ouvir", false, 0.8f)) Run("PlayVoicePreview");

            y += 38 + 22;
            Section(area.X, y, "Kit inicial");
            Paint.TextRight("vai para a mochila além do que o jogo dá", area.Right, y + 9, Paint.Dim, 0.7f);
            y += 24;
            const int per = 4;
            var kw = (area.Width - gap * (per - 1)) / per;
            for (var i = 0; i < Kits.Length; i++)
            {
                var box = new Rectangle(area.X + i % per * (kw + gap), y + i / per * 70, kw, 62);
                if (Card(box, kit == i, KitsAbout[i])) kit = i;
                if (KitIcons[i] > 0) ItemIcon(KitIcons[i], new Vector2(box.Center.X, box.Y + 22), 26);
                Label(Kits[i], box, kit == i ? Paint.Gold : Paint.Ink, 0.8f);
            }
        }

        #endregion

        #region Bottom

        private static void DrawBottom(Player player, Rectangle area)
        {
            Paint.Line_(area.X, area.Y - 6, area.Width, Paint.Line);
            var back = new Rectangle(area.X, area.Y + 6, 170, 44);
            var create = new Rectangle(area.Right - 260, area.Y + 6, 260, 44);
            if (Paint.Button(back, "Voltar", false, 0.95f)) Run("Click_GoBack");
            if (Paint.Button(create, "Criar herói", true, 1f))
            {
                if (string.IsNullOrEmpty(player.name))
                {
                    createWhenNamed = true;
                    Run("Click_Naming");
                }
                else Create(player);
            }

            var text = hint ?? "Passe o mouse em qualquer opção para saber o que ela faz.";
            var room = create.X - back.Right - 40;
            int count;
            var lines = Terraria.Utils.WordwrapString(text, FontAssets.MouseText.Value, (int) (room / 0.78f), 2, out count);
            for (var i = 0; i <= count && i < 2; i++)
                if (!string.IsNullOrEmpty(lines[i]))
                    Paint.Text(lines[i].Trim(), back.Right + 20, area.Y + (count > 0 ? 18 : 28) + i * 20, hint != null ? Paint.Soft : Paint.Dim, 0.78f);
        }

        /// <summary>
        /// As the game makes a character, with the chosen kit in the bag after what the game gives.
        /// </summary>
        private static void Create(Player player)
        {
            SoundEngine.PlaySound(10, -1, -1, 1, 1f, 0f);
            Run("TryAutoAssigningHair");
            Run("SetupPlayerStatsAndInventoryBasedOnDifficulty");

            var items = KitItems[kit];
            var slot = 0;
            for (var i = 0; i + 1 < items.Length; i += 2)
            {
                while (slot < 50 && player.inventory[slot] != null && !player.inventory[slot].IsAir) slot++;
                if (slot >= 50) break;
                player.inventory[slot] = new Item();
                player.inventory[slot].SetDefaults(items[i]);
                player.inventory[slot].stack = Math.Min(items[i + 1], Math.Max(1, player.inventory[slot].maxStack));
            }

            PlayerFileData.CreateAndSave(player);
            Content.Relics.Prepare(Content.Relics.On);
            Main.LoadPlayers();
            Main.menuMode = 1;
            taken = null;
        }

        #endregion

        #region Small pieces

        private static void Section(int x, int y, string text)
        {
            Paint.Text(text, x + 2, y + 9, Paint.Gold, 0.82f);
        }

        private static bool Card(Rectangle area, bool chosen, string about)
        {
            var hot = Paint.Over(area);
            if (hot) hint = about;
            if (chosen) Paint.Shine(area, Paint.Gold * 0.25f, 8);
            Paint.Box(area, chosen ? new Color(70, 46, 120) : hot ? Paint.Raised : Paint.Back2, chosen ? Paint.Gold : hot ? Paint.Edge : Paint.EdgeSoft, 10);
            return Paint.Clicked(area);
        }

        private static bool Chip(Rectangle area, string text, bool on, string about)
        {
            if (Paint.Over(area)) hint = about;
            var scale = 0.78f;
            while (scale > 0.62f && Paint.Measure(text, scale).X > area.Width - 12) scale -= 0.02f;
            return Paint.Chip(area, Paint.Fit(text, area.Width - 12, scale), on, scale);
        }

        private static bool Small(Rectangle area, string text, string about)
        {
            if (Paint.Over(area)) hint = about;
            return Paint.Button(area, text, false, 0.9f);
        }

        private static bool IconButton(Rectangle area, int item, string about)
        {
            var hot = Paint.Over(area);
            if (hot) hint = about;
            Paint.Box(area, hot ? Paint.Raised : Paint.Back2, hot ? Paint.Gold : Paint.EdgeSoft, 10);
            ItemIcon(item, area.Center.ToVector2(), 28);
            return Paint.Clicked(area);
        }

        private static void Label(string text, Rectangle box, Color color, float scale)
        {
            var room = box.Width - 10;
            while (scale > 0.62f && Paint.Measure(text, scale).X > room) scale -= 0.02f;
            Paint.TextCentered(Paint.Fit(text, room, scale), box.Center.X, box.Bottom - 15, color, scale);
        }

        private static void ItemIcon(int type, Vector2 center, int box)
        {
            Main.instance.LoadItem(type);
            var texture = TextureAssets.Item[type].Value;
            var animation = Main.itemAnimations[type];
            var frame = animation != null ? animation.GetFrame(texture) : texture.Bounds;
            var largest = Math.Max(frame.Width, frame.Height);
            Paint.Draw(texture, center, frame, largest > box ? box / (float) largest : 1f);
        }

        #endregion
    }

    /// <summary>
    /// Names for heroes, from Portuguese-sounding pieces.
    /// </summary>
    public static class HeroNames
    {
        private static readonly string[] Starts = { "Ari", "Bel", "Cai", "Dan", "Eli", "Fla", "Gael", "Iri", "Jade", "Lua", "Mar", "Nico", "Oli", "Rafa", "Sol", "Tai", "Vic", "Yara", "Zé", "Bru" };
        private static readonly string[] Ends = { "", "", "na", "no", "ra", "lo", "ndo", "sa", "to", "nia" };
        private static readonly string[] Titles = { "", "", "", " da Aurora", " do Vale", " Brasa", " Estrela", " das Pedras", " do Mar", " Zênite" };
        private static readonly Random random = new Random();

        public static string Next()
        {
            var name = Starts[random.Next(Starts.Length)] + Ends[random.Next(Ends.Length)] + Titles[random.Next(Titles.Length)];
            return name.Length > 20 ? name.Substring(0, 20) : name;
        }
    }
}
