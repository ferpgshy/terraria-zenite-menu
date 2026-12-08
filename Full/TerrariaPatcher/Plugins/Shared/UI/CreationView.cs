using System;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.GameContent.UI.States;
using Terraria.Localization;
using Terraria.UI;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// The game's character creation in the Zênite's look. Its own pieces stay and keep doing what they do; the
    /// figure moves to a panel of its own on the left, twice as large, with the Random, Copy and Paste buttons named,
    /// and the four difficulties become cards with what each means.
    /// </summary>
    public static class CreationView
    {
        private const BindingFlags Inside = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        private static Color Gold { get { return CharacterView.Gold; } }
        private static Color Edge { get { return CharacterView.Edge; } }

        /// <summary>
        /// As the character screen's New button does, with the Zênite's look put in before the screen is drawn.
        /// </summary>
        public static void NewCharacter()
        {
            SoundEngine.PlaySound(10, -1, -1, 1, 1f, 0f);
            Main.PendingPlayer = new Player();
            Main.menuMode = 888;
            var state = new UICharacterCreation(Main.PendingPlayer);
            Main.MenuUI.SetState(state);
            CharacterView.Safe(() => Prepare(state));
            CharacterView.Safe(() => HeroForge.Take(state));
        }

        private static void Prepare(UICharacterCreation state)
        {
            var top = CharacterView.Get<UIElement>(state, "_topContainer");
            var panel = top == null ? null : top.Parent;
            var outer = panel == null ? null : panel.Parent;
            var info = CharacterView.Get<UIElement>(state, "_infoContainer");
            var middle = CharacterView.Get<UIElement>(state, "_middleContainer");
            if (outer == null || info == null || middle == null) return;

            const float extra = 130f;
            outer.Width.Set(0f, 0.92f);
            outer.MaxWidth.Set(1100f, 0f);
            outer.Top.Set(250f, 0f);
            outer.Height.Set(outer.Height.Pixels + extra, 0f);
            panel.Width.Set(-14f, 0.6f);
            panel.HAlign = 1f;
            panel.Height.Set(panel.Height.Pixels + extra, 0f);
            middle.Height.Set(middle.Height.Pixels + extra, 0f);

            // The figure, out of the main panel into one of its own.
            var figure = panel.Children.OfType<UICharacter>().FirstOrDefault();
            var side = new Side(state, figure);
            side.Width.Set(0f, 0.4f);
            side.Height.Set(panel.Height.Pixels, 0f);
            side.Top.Set(panel.Top.Pixels, 0f);
            outer.Append(side);
            if (figure != null)
            {
                panel.RemoveChild(figure);
                var scale = typeof(UICharacter).GetField("_characterScale", Inside);
                if (scale != null) scale.SetValue(figure, 3f);
                figure.Width.Set(120f, 0f);
                figure.Height.Set(170f, 0f);
                figure.HAlign = 0.5f;
                figure.Top.Set(143f, 0f);
                side.Append(figure);
            }

            // The difficulties: four cards, two by two, each saying what it means; the game's description box goes.
            var buttons = info.Children.SelectMany(child => child.Children).OfType<UIDifficultyButton>().ToList();
            if (buttons.Count == 4)
            {
                var column = buttons[0].Parent;
                column.Width.Set(0f, 1f);
                foreach (var box in info.Children.OfType<UISlicedImage>().ToList()) info.RemoveChild(box);

                foreach (var button in buttons)
                {
                    var difficulty = (byte) typeof(UIDifficultyButton).GetField("_difficulty", Inside).GetValue(button);
                    var place = difficulty == 3 ? 0 : difficulty == 0 ? 1 : difficulty == 1 ? 2 : 3;
                    button.Width.Set(-4f, 0.5f);
                    button.Height.Set(-4f, 0.5f);
                    button.HAlign = place % 2;
                    button.VAlign = place / 2;
                    button.Append(new DifficultyCard(difficulty, state));
                }
            }

            // A title, as the other screens have, and the Create button in gold.
            var title = new UITextPanel<LocalizedText>(CharacterView.Text("Criar Personagem"), 0.8f, true)
            {
                HAlign = 0.5f, BackgroundColor = new Color(90, 50, 150), BorderColor = Gold
            };
            title.Top.Set(-40f, 0f);
            title.SetPadding(15f);
            outer.Append(title);

            foreach (var button in outer.Children.OfType<UITextPanel<LocalizedText>>())
            {
                if (button.HAlign < 0.9f || button.VAlign < 0.5f) continue;

                button.SetText(CharacterView.Text("Criar personagem"), 0.7f, true);
                button.TextColor = new Color(255, 226, 120);
                button.BorderColor = Gold;
            }

            state.Recalculate();
            Refit(state);
            state.Recalculate();
        }

        /// <summary>
        /// The game places its hairstyle buttons ten to a row, and its clothes in a row, at fixed places for its
        /// narrower window; here they fill the wider one, centred.
        /// </summary>
        private static void Refit(UICharacterCreation state)
        {
            var hair = CharacterView.Get<UIElement>(state, "_hairstylesContainer");
            var buttons = hair == null ? new System.Collections.Generic.List<UIHairStyleButton>() : Descendants<UIHairStyleButton>(hair).ToList();
            if (buttons.Count > 0 && buttons[0].Parent != null)
            {
                // The hairstyles are off the screen until their tab is opened, so their room is reckoned from the
                // panel they open in: its width, less the game's margins and scrollbar.
                var holder = buttons[0].Parent;
                var middle = CharacterView.Get<UIElement>(state, "_middleContainer");
                var room = middle == null ? holder.GetInnerDimensions().Width : middle.GetInnerDimensions().Width - 10f - 18f - 6f;
                var perRow = Math.Max(1, (int) ((room - 6f) / 46f));
                var left = (room - perRow * 46f) / 2f;
                for (var i = 0; i < buttons.Count; i++)
                {
                    buttons[i].Left.Set(left + i % perRow * 46f, 0f);
                    buttons[i].Top.Set(i / perRow * 48f + 1f, 0f);
                }

                holder.Height.Set((buttons.Count + perRow - 1) / perRow * 48f + 4f, 0f);
            }

            var clothes = CharacterView.Get<UIElement>(state, "_clothStylesContainer");
            var styles = clothes == null ? new System.Collections.Generic.List<UIClothStyleButton>() : Descendants<UIClothStyleButton>(clothes).ToList();
            if (styles.Count > 0 && styles[0].Parent != null)
            {
                var middle = CharacterView.Get<UIElement>(state, "_middleContainer");
                var room = middle == null ? styles[0].Parent.GetInnerDimensions().Width : middle.GetInnerDimensions().Width;
                var first = styles.Min(each => each.Left.Pixels);
                var last = styles.Max(each => each.Left.Pixels) + 46f;
                var shift = (room - (last - first)) / 2f - first;
                foreach (var each in styles) each.Left.Set(each.Left.Pixels + shift, 0f);
            }
        }

        private static System.Collections.Generic.IEnumerable<T> Descendants<T>(UIElement element) where T : UIElement
        {
            foreach (var child in element.Children)
            {
                var found = child as T;
                if (found != null) yield return found;
                foreach (var inner in Descendants<T>(child)) yield return inner;
            }
        }

        /// <summary>
        /// The figure's panel: its name, a light and a step under it, and the Random, Copy and Paste buttons.
        /// </summary>
        private sealed class Side : UIElement
        {
            private readonly UICharacterCreation state;
            private readonly UIElement figure;

            public Side(UICharacterCreation state, UIElement figure)
            {
                this.state = state;
                this.figure = figure;

                var labels = new[] { "Aleatório", "Copiar", "Colar" };
                var fields = new[] { "_randomizePlayerButton", "_copyTemplateButton", "_pasteTemplateButton" };
                var pictures = new[] { "Images/UI/CharCreation/Randomize", "Images/UI/CharCreation/Copy", "Images/UI/CharCreation/Paste" };
                for (var i = 0; i < 3; i++)
                {
                    var target = CharacterView.Get<UIElement>(state, fields[i]);
                    var button = new SmallButton(labels[i], pictures[i], () =>
                    {
                        if (target != null) target.LeftMouseDown(new UIMouseEvent(target, Main.MouseScreen));
                    });
                    button.Width.Set(-12f, 1f / 3f);
                    button.Height.Set(62f, 0f);
                    button.Left.Set(12f - 6f * i, i / 3f);
                    button.VAlign = 1f;
                    button.Top.Set(-12f, 0f);
                    Append(button);
                }
            }

            protected override void DrawSelf(SpriteBatch spriteBatch)
            {
                CharacterView.Safe(() =>
                {
                    var box = GetDimensions().ToRectangle();
                    GameLook.Panel(box, new Color(40, 30, 90) * 0.95f, Edge);

                    var name = Main.PendingPlayer != null && !string.IsNullOrWhiteSpace(Main.PendingPlayer.name) ? Main.PendingPlayer.name : "Novo herói";
                    Utils.DrawBorderStringBig(spriteBatch, name, new Vector2(box.Center.X, box.Y + 16), Gold, 0.7f, 0.5f);

                    var sun = TextureAssets.Sun.Value;
                    spriteBatch.Draw(sun, new Vector2(box.Center.X, box.Y + 170), null, new Color(255, 200, 110) * 0.35f, 0f,
                        new Vector2(sun.Width, sun.Height) / 2f, new Vector2(2.8f, 2.2f), SpriteEffects.None, 0f);
                    GameLook.Panel(new Rectangle(box.Center.X - 80, box.Y + 252, 160, 16), new Color(90, 70, 150), Edge);
                });
            }

            protected override void DrawChildren(SpriteBatch spriteBatch)
            {
                foreach (var child in Children.ToList())
                {
                    var each = child;
                    if (ReferenceEquals(each, figure)) CharacterView.Safe(() => CharacterView.Sharp(spriteBatch, () => each.Draw(spriteBatch)));
                    else CharacterView.Safe(() => each.Draw(spriteBatch));
                }
            }
        }

        private sealed class SmallButton : UIElement
        {
            private readonly string label, picture;

            public SmallButton(string label, string picture, Action click)
            {
                this.label = label;
                this.picture = picture;
                OnLeftClick += (evt, element) => click();
                OnMouseOver += (evt, element) => SoundEngine.PlaySound(12, -1, -1, 1, 1f, 0f);
            }

            protected override void DrawSelf(SpriteBatch spriteBatch)
            {
                CharacterView.Safe(() =>
                {
                    var box = GetDimensions().ToRectangle();
                    GameLook.Panel(box, IsMouseHovering ? new Color(76, 98, 178) : new Color(63, 82, 151), IsMouseHovering ? Gold : Edge);
                    var texture = Main.Assets.Request<Texture2D>(picture, AssetRequestMode.ImmediateLoad).Value;
                    spriteBatch.Draw(texture, new Vector2(box.Center.X - texture.Width / 2, box.Y + 10), Color.White);
                    Utils.DrawBorderString(spriteBatch, label, new Vector2(box.Center.X, box.Y + 36), Color.White, 0.8f, 0.5f);
                });
            }
        }

        /// <summary>
        /// A difficulty as a card: its name in its colour and what it means. Drawn over the game's button, whose own
        /// click still picks it.
        /// </summary>
        private sealed class DifficultyCard : UIElement
        {
            private static readonly string[] Meaning =
            {
                "Ao morrer, deixa só um pouco do dinheiro.",
                "Ao morrer, deixa todos os itens no chão.",
                "Morreu, acabou: o personagem se perde.",
                "Criação liberada e os poderes de Jornada."
            };

            private static readonly Color[] Backs =
            {
                new Color(63, 82, 151), new Color(40, 110, 130), new Color(130, 40, 50), new Color(150, 70, 140)
            };

            private readonly byte difficulty;
            private readonly UICharacterCreation state;

            public DifficultyCard(byte difficulty, UICharacterCreation state)
            {
                this.difficulty = difficulty;
                this.state = state;
                Width.Set(0f, 1f);
                Height.Set(0f, 1f);
                IgnoresMouseInteraction = true;
            }

            protected override void DrawSelf(SpriteBatch spriteBatch)
            {
                CharacterView.Safe(() =>
                {
                    var box = Parent.GetDimensions().ToRectangle();
                    var chosen = Main.PendingPlayer != null && Main.PendingPlayer.difficulty == difficulty;
                    var hovered = Parent.IsMouseHovering;
                    var back = Backs[difficulty];
                    GameLook.Panel(box, hovered ? Color.Lerp(back, Color.White, 0.15f) : back, chosen ? Gold : Edge);

                    var name = difficulty == 3 ? Language.GetTextValue("UI.Creative") : Lang.menu[26 - difficulty].Value;
                    var color = difficulty == 0 ? Color.White : difficulty == 1 ? Main.mcColor : difficulty == 2 ? Main.hcColor : Main.creativeModeColor;
                    Utils.DrawBorderStringBig(spriteBatch, name, new Vector2(box.X + 16, box.Y + 12), color, 0.55f);

                    var lines = GameLook.Wrap(Meaning[difficulty], box.Width - 32, 0.78f);
                    for (var i = 0; i < lines.Count && i < 3; i++)
                        Utils.DrawBorderString(spriteBatch, lines[i], new Vector2(box.X + 16, box.Y + 52 + i * 20), new Color(215, 220, 255), 0.78f);
                });
            }
        }
    }
}
