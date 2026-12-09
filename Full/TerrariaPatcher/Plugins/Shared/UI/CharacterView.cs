using System;
using System.Collections.Generic;
using System.IO;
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
using Terraria.IO;
using Terraria.Localization;
using Terraria.UI;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// The game's character selection in the Zênite's look. Its own list, cards and buttons stay and keep doing what
    /// they do (play, favourite, cloud, rename, and delete with its confirmation); each card gets a face drawn over it
    /// that picks the character, and a panel beside the list shows the one picked, large, with buttons that press the
    /// card's own.
    /// </summary>
    public static class CharacterView
    {
        private const BindingFlags Inside = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        /// <summary>
        /// How much of the width the list takes; the panel of the picked character the rest.
        /// </summary>
        private const float ListShare = 0.62f;

        private static UICharacterSelect prepared;
        private static Preview preview;
        public static PlayerFileData Picked;
        public static Card PickedCard;

        public static readonly Color Gold = new Color(255, 210, 90);
        public static readonly Color Edge = new Color(20, 20, 40);

        /// <summary>
        /// The back of a character or world card: brighter with a purple edge under the mouse, gold when picked.
        /// </summary>
        public static void CardBack(Rectangle box, bool picked, bool hot)
        {
            if (Game.GameScreensSettings.Look)
            {
                var fill = picked ? new Color(66, 48, 120) : hot ? new Color(52, 38, 94) : Game.Paint.Back2;
                var line = picked ? Game.Paint.Gold : hot ? Game.Paint.Purple : Game.Paint.EdgeSoft;
                Game.Paint.Box(box, fill, line, 12);
                return;
            }

            var back = picked ? new Color(96, 120, 210) : hot ? new Color(80, 104, 190) : new Color(63, 82, 151);
            GameLook.Panel(box, back, picked ? Gold : hot ? Color.White : Edge);
        }

        /// <summary>
        /// A small sign on a card, a picture with its word, so what a card says needs no guessing. Gives where the next one starts.
        /// </summary>
        public static float Badge(SpriteBatch spriteBatch, string picture, string word, float x, float y, Color color)
        {
            var font = FontAssets.MouseText.Value;
            var width = font.MeasureString(word).X * 0.72f;
            var texture = picture == null ? null : Main.Assets.Request<Texture2D>(picture, AssetRequestMode.ImmediateLoad).Value;
            var iconWidth = texture == null ? 0 : texture.Width * 0.8f + 4;
            var area = new Rectangle((int) x, (int) y, (int) (iconWidth + width + 16), 26);
            if (Game.GameScreensSettings.Look) Game.Paint.Box(area, Game.Paint.Back, Game.Paint.Line, 8);
            else GameLook.Panel(area, new Color(40, 52, 110), Edge);
            if (texture != null)
                spriteBatch.Draw(texture, new Vector2(area.X + 6, area.Y + (area.Height - texture.Height * 0.8f) / 2f), null, Color.White, 0f,
                    Vector2.Zero, 0.8f, SpriteEffects.None, 0f);
            Utils.DrawBorderString(spriteBatch, word, new Vector2(area.X + 8 + iconWidth, area.Y + 5), color, 0.72f);
            return area.Right + 6;
        }
        /// <summary>
        /// Draws a button of the character and world panels. Under the mouse it lights up with a gold edge, its
        /// picture rises and its name turns gold; held down it sinks a little, so every button answers the mouse.
        /// </summary>
        public static void PaintButton(SpriteBatch spriteBatch, Rectangle box, bool on, bool hovering, string label, string picture,
            Color back, Color edge, bool big, bool? active = null)
        {
            var hot = on && hovering;
            var lit = active == true;
            var down = hot && Main.mouseLeft;
            var sink = down ? 2 : 0;

            if (Game.GameScreensSettings.Look)
            {
                var fill = !on ? Game.Paint.Back : down ? new Color(44, 32, 82) : hot ? new Color(84, 60, 146) : lit ? new Color(62, 44, 112) : Game.Paint.Back2;
                var line = !on ? Game.Paint.Line : hot ? Game.Paint.Gold : lit ? Game.Paint.Purple : big ? edge : Game.Paint.EdgeSoft;
                Game.Paint.Box(box, fill, line, Math.Min(12, Math.Min(box.Width, box.Height) / 2));
                if (hot && !down)
                    spriteBatch.Draw(TextureAssets.MagicPixel.Value, new Rectangle(box.X + 10, box.Y + 3, box.Width - 20, 2), Game.Paint.Gold * 0.35f);
            }
            else
            {
                var color = !on ? new Color(50, 50, 70) : down ? Color.Lerp(back, Color.Black, 0.15f) : hot ? Color.Lerp(back, Color.White, 0.25f) : lit ? Color.Lerp(back, Color.White, 0.12f) : back;
                GameLook.Panel(box, color, hot ? Gold : lit ? Color.White : edge);
            }

            var textColor = !on ? new Color(130, 130, 150) : hot && !big ? Gold : active == false ? new Color(180, 170, 215) : Color.White;
            if (big)
            {
                Utils.DrawBorderStringBig(spriteBatch, label, new Vector2(box.Center.X, box.Center.Y + 4 + sink), textColor, hot ? 0.68f : 0.65f, 0.5f, 0.5f);
                return;
            }

            if (picture != null)
            {
                var texture = Main.Assets.Request<Texture2D>(picture, AssetRequestMode.ImmediateLoad).Value;
                var lift = hot && !down ? -3 : sink;
                var scale = hot ? 1.12f : 1f;
                var origin = new Vector2(texture.Width / 2f, texture.Height / 2f);
                var shade = !on ? 0.4f : active == false && !hot ? 0.55f : 1f;
                spriteBatch.Draw(texture, new Vector2(box.Center.X, box.Y + 8 + texture.Height / 2f + lift), null, Color.White * shade,
                    0f, origin, scale, SpriteEffects.None, 0f);
            }

            Utils.DrawBorderString(spriteBatch, label, new Vector2(box.Center.X, box.Y + 36 + sink), textColor, 0.8f, 0.5f);
        }
        /// <summary>
        /// Called on every update at the title. Prepares the screen each time it is a new one, and gives a face to
        /// any card the game has just made.
        /// </summary>
        public static void Update(bool enabled)
        {
            if (!enabled || !Main.gameMenu || Main.MenuUI == null) return;

            var state = Main.MenuUI.CurrentState as UICharacterSelect;
            if (state == null) return;

            if (!ReferenceEquals(state, prepared))
            {
                prepared = state;
                Prepare(state);
            }

            Decorate(state);
        }

        /// <summary>
        /// The game keeps one character screen; it is made ready at the title, before it is first opened, so it never
        /// shows in the game's own look for a moment.
        /// </summary>
        public static void Preload()
        {
            var state = Main._characterSelectMenu;
            if (state == null || ReferenceEquals(state, prepared)) return;

            UiTools.EnsureInitialized(state);
            prepared = state;
            Prepare(state);
        }

        /// <summary>
        /// Gives a face to any card the game has just made. Also called while drawing, before the list is drawn, as
        /// the game remakes its cards the moment the screen opens.
        /// </summary>
        private static void Decorate(UICharacterSelect state)
        {
            var list = Get<UIList>(state, "_playerList");
            if (list == null) return;

            var cards = Items(list).ToList();
            var changed = false;
            foreach (var item in cards)
            {
                if (item.Children.OfType<Card>().Any()) continue;

                item.Height.Set(114f, 0f);
                item.Append(new Card(item));
                changed = true;
            }

            var faces = cards.Select(item => item.Children.OfType<Card>().FirstOrDefault()).Where(card => card != null).ToList();
            if (PickedCard == null || !faces.Contains(PickedCard))
            {
                var last = TitleView.Continue.LastPlayerPath();
                PickedCard = faces.FirstOrDefault(card => string.Equals(card.Data.Path, last, StringComparison.OrdinalIgnoreCase)) ??
                             faces.FirstOrDefault();
                Picked = PickedCard == null ? null : PickedCard.Data;
                if (preview != null) preview.Show(Picked);
            }

            if (CenterTitle(state)) changed = true;
            if (changed) state.Recalculate();
        }

        private static UIElement title;

        /// <summary>
        /// The game's title sits in the middle of its window; here it goes over the list, clear of the panel beside it.
        /// </summary>
        private static bool CenterTitle(UICharacterSelect state)
        {
            if (title == null || title.Parent == null) return false;

            var room = title.Parent.GetInnerDimensions().Width * ListShare;
            var left = (float) Math.Round((room - title.GetOuterDimensions().Width) / 2f);
            if (title.HAlign == 0f && Math.Abs(title.Left.Pixels - left) < 1f) return false;

            title.HAlign = 0f;
            title.Left.Set(left, 0f);
            return true;
        }

        private static IEnumerable<UICharacterListItem> Items(UIElement element)
        {
            foreach (var child in element.Children)
            {
                var item = child as UICharacterListItem;
                if (item != null)
                {
                    yield return item;
                    continue;
                }

                foreach (var inner in Items(child)) yield return inner;
            }
        }

        public static void Pick(Card card)
        {
            if (card == null || ReferenceEquals(card, PickedCard)) return;

            PickedCard = card;
            Picked = card.Data;
            SoundEngine.PlaySound(12, -1, -1, 1, 1f, 0f);
            if (preview != null) preview.Show(Picked);
        }

        /// <summary>
        /// The game's screen made wider, with the list on the left, the picked character on the right, and the title
        /// and bottom buttons in the Zênite's colours.
        /// </summary>
        private static void Prepare(UICharacterSelect state)
        {
            var container = Get<UIPanel>(state, "_containerPanel");
            var outer = container == null ? null : container.Parent;
            if (outer == null) return;

            outer.Width.Set(0f, 0.94f);
            outer.MaxWidth.Set(1240f, 0f);
            outer.Top.Set(250f, 0f);
            outer.Height.Set(-250f, 1f);

            container.Width.Set(0f, ListShare);
            container.HAlign = 0f;

            title = null;
            foreach (var each in outer.Children.OfType<UITextPanel<LocalizedText>>())
            {
                // The title hangs from the top; the Back and New buttons, also pulled up, sit at the bottom.
                if (each.VAlign > 0.5f || each.Top.Pixels > -30f) continue;

                each.BackgroundColor = new Color(90, 50, 150);
                each.BorderColor = Gold;
                title = each;
            }

            var back = Get<UITextPanel<LocalizedText>>(state, "_backPanel");
            var create = Get<UITextPanel<LocalizedText>>(state, "_newPanel");
            if (back != null)
            {
                back.Width.Set(-10f, ListShare * 0.42f);
                back.HAlign = 0f;
            }

            if (create != null)
            {
                create.Width.Set(-6f, ListShare * 0.58f);
                create.HAlign = 0f;
                create.Left.Set(4f, ListShare * 0.42f);
                create.SetText(Text("+  Novo personagem"), 0.7f, true);
                create.TextColor = new Color(255, 226, 120);
                create.BorderColor = Gold;

                // The game makes its creation screen on the click and shows it at once; here it is made, in the
                // Zênite's look, before it is first drawn.
                UiTools.ClearClick(create);
                create.OnLeftClick += (evt, element) => CreationView.NewCharacter();
            }

            preview = new Preview();
            preview.Width.Set(-14f, 1f - ListShare);
            preview.Height.Set(-110f, 1f);
            preview.HAlign = 1f;
            outer.Append(preview);
            preview.Show(Picked);

            UiTools.InsertFirst(outer, new UiTools.Watcher(() =>
            {
                if (Main.MenuUI != null && ReferenceEquals(Main.MenuUI.CurrentState, state)) Decorate(state);
            }));

            PickedCard = null;
            state.Recalculate();
        }

        #region Drawing pixel art sharp

        /// <summary>
        /// The game draws its menus with a smoothing filter; anything drawn at twice its size is drawn here without
        /// it, so its pixels stay square, and the filter is put back.
        /// </summary>
        public static void Sharp(SpriteBatch batch, Action draw)
        {
            // Inside a list the game clips to the list's box with a scissor; the same clipping goes on after the restart,
            // or what scrolled out of the list would be drawn over the rest of the screen.
            var rasterizer = batch.GraphicsDevice.RasterizerState != null && batch.GraphicsDevice.RasterizerState.ScissorTestEnable
                ? batch.GraphicsDevice.RasterizerState : Main.Rasterizer;
            batch.End();
            batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None, rasterizer,
                null, Main.UIScaleMatrix);
            try
            {
                draw();
            }
            finally
            {
                batch.End();
                batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, rasterizer,
                    null, Main.UIScaleMatrix);
            }
        }

        #endregion

        #region A card in the list

        /// <summary>
        /// The face of one of the game's character cards: drawn over it, and taking its clicks. A click picks the
        /// character, two play it.
        /// </summary>
        public sealed class Card : UIElement
        {
            public readonly UICharacterListItem Item;
            public readonly PlayerFileData Data;
            private readonly List<UIImageButton> buttons;

            public Card(UICharacterListItem item)
            {
                Item = item;
                Data = Get<PlayerFileData>(item, "_data");
                buttons = item.Children.OfType<UIImageButton>().ToList();

                Width.Set(12f, 1f);
                Height.Set(12f, 1f);
                Left.Set(-6f, 0f);
                Top.Set(-6f, 0f);

                OnLeftClick += (evt, element) => Pick(this);
                OnLeftDoubleClick += (evt, element) => Play();
            }

            private UIImageButton PlayButton { get { return buttons.Count > 0 ? buttons[0] : null; } }
            private UIImageButton FavoriteButton { get { return buttons.Count > 1 ? buttons[1] : null; } }
            private UIImageButton CloudButton { get { return buttons.Count == 5 ? buttons[2] : null; } }
            private UIImageButton RenameButton { get { return buttons.Count >= 4 ? buttons[buttons.Count - 2] : null; } }
            private UIImageButton DeleteButton { get { return buttons.Count >= 4 ? buttons[buttons.Count - 1] : null; } }

            public bool HasCloud { get { return CloudButton != null; } }

            /// <summary>
            /// The mouse anywhere on the game's card is on this face.
            /// </summary>
            public override bool ContainsPoint(Vector2 point)
            {
                return Item.GetOuterDimensions().ToRectangle().Contains((int) point.X, (int) point.Y);
            }

            public void Play() { Press(PlayButton); }
            public void Favorite() { Press(FavoriteButton); }
            public void Cloud() { Press(CloudButton); }
            public void Rename() { Press(RenameButton); }

            /// <summary>
            /// The game asks before deleting; a favourite cannot be deleted, as in the game.
            /// </summary>
            public void Delete()
            {
                if (!Data.IsFavorite) Press(DeleteButton);
            }

            private static void Press(UIElement button)
            {
                if (button == null) return;
                button.LeftClick(new UIMouseEvent(button, Main.MouseScreen));
            }

            protected override void DrawSelf(SpriteBatch spriteBatch)
            {
                Safe(() => Paint(spriteBatch));
            }

            private void Paint(SpriteBatch spriteBatch)
            {
                var player = Data == null ? null : Data.Player;
                if (player == null) return;

                // The whole of the game's card, edge to edge, so nothing of it shows.
                var box = Item.GetOuterDimensions().ToRectangle();
                var picked = ReferenceEquals(this, PickedCard);
                CardBack(box, picked, IsMouseHovering);

                var head = new Rectangle(box.X + 14, box.Y + 14, 86, 86);
                GameLook.Panel(head, new Color(45, 58, 120), Edge);
                Sharp(spriteBatch, () =>
                {
                    try
                    {
                        Main.PlayerRenderer.DrawPlayerHead(Main.Camera, player, new Vector2(head.Center.X, head.Center.Y), 1f, 2f, Color.Black);
                    }
                    catch
                    {
                        // A head that cannot be drawn leaves the box empty.
                    }
                });

                var x = head.Right + 16;
                Utils.DrawBorderString(spriteBatch, Data.Name, new Vector2(x, box.Y + 14), Color.White, 1.1f);
                var badge = x + FontAssets.MouseText.Value.MeasureString(Data.Name).X * 1.1f + 12;
                if (Data.IsFavorite) badge = Badge(spriteBatch, "Images/UI/ButtonFavoriteActive", "Favorito", badge, box.Y + 13, Gold);
                if (Data.IsCloudSave) Badge(spriteBatch, "Images/UI/ButtonCloudActive", "Na nuvem", badge, box.Y + 13, new Color(170, 210, 255));

                var chipY = box.Y + 58;
                var extraLife = Bonus.Life();
                var extraMana = Bonus.Mana();
                Chip(spriteBatch, new Rectangle(x, chipY, 104, 34), TextureAssets.Heart.Value, (player.statLifeMax + extraLife).ToString(),
                    extraLife > 0 ? new Color(255, 226, 120) : Color.White);
                Chip(spriteBatch, new Rectangle(x + 112, chipY, 104, 34), TextureAssets.Mana.Value, (player.statManaMax + extraMana).ToString(),
                    extraMana > 0 ? new Color(255, 226, 120) : Color.White);
                Chip(spriteBatch, new Rectangle(x + 224, chipY, 120, 34), null, Difficulty(player), DifficultyColor(player));
                Chip(spriteBatch, new Rectangle(x + 352, chipY, 120, 34), null, Clock(Data.GetPlayTime()), new Color(210, 215, 255));

                var world = LastWorld(Data);
                if (world == null) return;

                var font = FontAssets.MouseText.Value;
                var label = "Último mundo";
                var name = world[0];
                Utils.DrawBorderString(spriteBatch, label, new Vector2(box.Right - 16 - font.MeasureString(label).X * 0.75f, box.Y + 14),
                    new Color(140, 150, 200), 0.75f);
                Utils.DrawBorderString(spriteBatch, name, new Vector2(box.Right - 16 - font.MeasureString(name).X * 0.8f, box.Y + 32),
                    new Color(170, 180, 230), 0.8f);
            }

            private static void Chip(SpriteBatch spriteBatch, Rectangle area, Texture2D icon, string text, Color color)
            {
                GameLook.Panel(area, new Color(40, 52, 110), Edge);
                var font = FontAssets.MouseText.Value;
                if (icon != null)
                {
                    spriteBatch.Draw(icon, new Vector2(area.X + 8, area.Y + (area.Height - icon.Height) / 2), Color.White);
                    Utils.DrawBorderString(spriteBatch, text, new Vector2(area.X + 38, area.Y + 7), color, 0.95f);
                    return;
                }

                var size = font.MeasureString(text) * 0.9f;
                Utils.DrawBorderString(spriteBatch, text, new Vector2(area.X + (area.Width - size.X) / 2f, area.Y + 7), color, 0.9f);
            }
        }

        #endregion

        #region The picked character

        /// <summary>
        /// The picked character, large, with its life, mana and last world, the Play button and the card's others.
        /// </summary>
        private sealed class Preview : UIElement
        {
            private UICharacter figure;
            private readonly Button play, favorite, rename, cloud, delete;

            public Preview()
            {
                play = new Button("Jogar", null, new Color(60, 170, 90), (Game.GameScreensSettings.Look ? new Color(255, 206, 72) : new Color(170, 255, 180)), true, () => Act(card => card.Play()));
                favorite = new Button("Favoritar", "Images/UI/ButtonFavoriteInactive", new Color(63, 82, 151), Edge, false,
                    () => Act(card => card.Favorite()));
                rename = new Button("Renomear", "Images/UI/ButtonRename", new Color(63, 82, 151), Edge, false, () => Act(card => card.Rename()));
                cloud = new Button("No PC", "Images/UI/ButtonCloudInactive", new Color(63, 82, 151), Edge, false, () => Act(card => card.Cloud()));
                delete = new Button("Excluir", "Images/UI/ButtonDelete", new Color(130, 50, 60), Edge, false, () => Act(card => card.Delete()));
                delete.Enabled = () => Picked != null && !Picked.IsFavorite;
                favorite.Active = () => Picked != null && Picked.IsFavorite;
                favorite.PictureOn = "Images/UI/ButtonFavoriteActive";
                favorite.LabelOn = "Favorito";
                cloud.Active = () => Picked != null && Picked.IsCloudSave;
                cloud.PictureOn = "Images/UI/ButtonCloudActive";
                cloud.LabelOn = "Na nuvem";
                cloud.Enabled = () => PickedCard != null && PickedCard.HasCloud;

                foreach (var button in new[] { play, favorite, rename, cloud, delete }) Append(button);
            }

            private static void Act(Action<Card> action)
            {
                if (PickedCard != null) action(PickedCard);
            }

            public void Show(PlayerFileData data)
            {
                if (figure != null) RemoveChild(figure);
                figure = null;

                if (data != null && data.Player != null)
                {
                    figure = new UICharacter(data.Player, true, false, 2f, true);
                    figure.HAlign = 0.5f;
                    figure.Top.Set(150f, 0f);
                    Append(figure);
                }

                Recalculate();
            }

            public override void Recalculate()
            {
                // From the bottom up: the card's buttons, then Play.
                var buttons = new[] { favorite, rename, cloud, delete };
                for (var i = 0; i < buttons.Length; i++)
                {
                    // Four in a row inside 12 pixels of edge, 6 apart.
                    buttons[i].Width.Set(-12f, 0.25f);
                    buttons[i].Height.Set(60f, 0f);
                    buttons[i].Left.Set(12f - 6f * i, 0.25f * i);
                    buttons[i].VAlign = 1f;
                    buttons[i].Top.Set(-12f, 0f);
                }

                play.Width.Set(-24f, 1f);
                play.Height.Set(54f, 0f);
                play.Left.Set(12f, 0f);
                play.VAlign = 1f;
                play.Top.Set(-80f, 0f);

                base.Recalculate();
            }

            protected override void DrawSelf(SpriteBatch spriteBatch)
            {
                Safe(() => Paint(spriteBatch));
            }

            private void Paint(SpriteBatch spriteBatch)
            {
                var box = GetDimensions().ToRectangle();
                GameLook.Panel(box, new Color(40, 30, 90) * 0.95f, Edge);

                var data = Picked;
                if (data == null || data.Player == null)
                {
                    Utils.DrawBorderStringBig(spriteBatch, "Crie seu personagem", new Vector2(box.Center.X, box.Y + 40), Gold, 0.6f, 0.5f);
                    return;
                }

                var player = data.Player;
                Utils.DrawBorderStringBig(spriteBatch, data.Name, new Vector2(box.Center.X, box.Y + 14), Gold, 0.7f, 0.5f);
                Utils.DrawBorderString(spriteBatch, Difficulty(player) + "  ·  jogando há " + Clock(data.GetPlayTime()),
                    new Vector2(box.Center.X, box.Y + 56), new Color(200, 210, 255), 0.85f, 0.5f);

                // A warm light behind the figure, and a step under it.
                var sun = TextureAssets.Sun.Value;
                spriteBatch.Draw(sun, new Vector2(box.Center.X, box.Y + 140), null, new Color(255, 200, 110) * 0.35f, 0f,
                    new Vector2(sun.Width, sun.Height) / 2f, new Vector2(2.6f, 1.8f), SpriteEffects.None, 0f);
                GameLook.Panel(new Rectangle(box.Center.X - 70, box.Y + 196, 140, 14), new Color(90, 70, 150), Edge);

                var y = box.Y + 222;
                var rowHeight = 40;
                // What the character has, with what the Zênite adds while Mais vida and Mais mana are on.
                var extraLife = Bonus.Life();
                var extraMana = Bonus.Mana();
                var life = player.statLifeMax + extraLife;
                var mana = player.statManaMax + extraMana;
                Row(spriteBatch, new Rectangle(box.X + 12, y, box.Width - 24, rowHeight), TextureAssets.Heart.Value,
                    extraLife > 0 ? "Vida  (+" + extraLife + ")" : "Vida", life + " / " + (500 + extraLife), life / (500f + extraLife),
                    new Color(220, 60, 70));
                y += rowHeight + 6;
                Row(spriteBatch, new Rectangle(box.X + 12, y, box.Width - 24, rowHeight), TextureAssets.Mana.Value,
                    extraMana > 0 ? "Mana  (+" + extraMana + ")" : "Mana", mana + " / " + (200 + extraMana), mana / (200f + extraMana),
                    new Color(70, 110, 240));
                y += rowHeight + 6;

                var world = LastWorld(data);
                var area = new Rectangle(box.X + 12, y, box.Width - 24, 58);
                GameLook.Panel(area, new Color(40, 52, 110), Edge);
                Utils.DrawBorderString(spriteBatch, "Último mundo", new Vector2(area.X + 14, area.Y + 8), new Color(170, 180, 230), 0.85f);
                var font = FontAssets.MouseText.Value;
                var name = world == null ? "nenhum ainda" : world[0];
                Utils.DrawBorderString(spriteBatch, name, new Vector2(area.Right - 14 - font.MeasureString(name).X, area.Y + 6), Color.White, 1f);
                if (world != null && world[1].Length > 0)
                {
                    var info = world[1];
                    Utils.DrawBorderString(spriteBatch, info, new Vector2(area.Right - 14 - font.MeasureString(info).X * 0.8f, area.Y + 32),
                        new Color(255, 190, 120), 0.8f);
                }
            }

            private static void Row(SpriteBatch spriteBatch, Rectangle area, Texture2D icon, string label, string value, float done, Color bar)
            {
                GameLook.Panel(area, new Color(40, 52, 110), Edge);
                spriteBatch.Draw(icon, new Vector2(area.X + 10, area.Y + (area.Height - icon.Height) / 2), Color.White);
                Utils.DrawBorderString(spriteBatch, label, new Vector2(area.X + 42, area.Y + 10), new Color(170, 180, 230), 0.85f);

                var font = FontAssets.MouseText.Value;
                var valueWidth = font.MeasureString(value).X;
                Utils.DrawBorderString(spriteBatch, value, new Vector2(area.Right - 12 - valueWidth, area.Y + 9), Color.White, 1f);

                var pixel = TextureAssets.MagicPixel.Value;
                var labelWidth = font.MeasureString(label).X * 0.85f;
                var start = (int) Math.Max(100, 42 + labelWidth + 14);
                var track = new Rectangle(area.X + start, area.Y + area.Height / 2 - 3, (int) (area.Width - start - valueWidth - 30), 6);
                if (track.Width < 20) return;
                spriteBatch.Draw(pixel, track, new Color(20, 20, 40));
                spriteBatch.Draw(pixel, new Rectangle(track.X, track.Y, (int) (track.Width * MathHelper.Clamp(done, 0f, 1f)), track.Height), bar);
            }

            protected override void DrawChildren(SpriteBatch spriteBatch)
            {
                // The figure is twice its size: drawn without smoothing. The buttons' words keep the game's.
                foreach (var child in Children.ToList())
                {
                    var each = child;
                    if (ReferenceEquals(each, figure)) Safe(() => Sharp(spriteBatch, () => each.Draw(spriteBatch)));
                    else Safe(() => each.Draw(spriteBatch));
                }
            }
        }

        /// <summary>
        /// A button of the panel, in the game's panels, with a picture above its name or only its name.
        /// </summary>
        private sealed class Button : UIElement
        {
            private readonly string label;
            private readonly string picture;
            private readonly Color back, edge;
            private readonly bool big;
            public Func<bool> Enabled = () => Picked != null;
            /// <summary>For a switch: whether it is on, with the picture and name it shows then.</summary>
            public Func<bool> Active;
            public string PictureOn, LabelOn;

            public Button(string label, string picture, Color back, Color edge, bool big, Action click)
            {
                this.label = label;
                this.picture = picture;
                this.back = back;
                this.edge = edge;
                this.big = big;
                OnLeftClick += (evt, element) =>
                {
                    if (!Enabled()) return;
                    SoundEngine.PlaySound(10, -1, -1, 1, 1f, 0f);
                    click();
                };
                OnMouseOver += (evt, element) =>
                {
                    if (Enabled()) SoundEngine.PlaySound(12, -1, -1, 1, 1f, 0f);
                };
            }

            protected override void DrawSelf(SpriteBatch spriteBatch)
            {
                Safe(() => Paint(spriteBatch));
            }

            private void Paint(SpriteBatch spriteBatch)
            {
                var on = Enabled();
                bool? active = null;
                if (Active != null) active = on && Active();
                CharacterView.PaintButton(spriteBatch, GetDimensions().ToRectangle(), on, IsMouseHovering, active == true && LabelOn != null ? LabelOn : label,
                    active == true && PictureOn != null ? PictureOn : picture, back, edge, big, active);
            }
        }

        #endregion

        #region Never closing the game

        /// <summary>
        /// Small reaches into the game's interface, shared by the screens.
        /// </summary>
        public static class UiTools
        {
            private static readonly FieldInfo Initialized = typeof(UIElement).GetField("_isInitialized", Inside);
            private static readonly FieldInfo ElementsField = typeof(UIElement).GetField("Elements", Inside);
            private static readonly FieldInfo ClickField = typeof(UIElement).GetField("OnLeftClick", Inside);

            /// <summary>
            /// Builds a screen of the game's that has not been opened yet, as opening it would.
            /// </summary>
            public static void EnsureInitialized(UIElement element)
            {
                if (Initialized != null && !(bool) Initialized.GetValue(element)) element.Initialize();
            }

            /// <summary>
            /// Puts an element first among its parent's, so it is drawn before the others.
            /// </summary>
            public static void InsertFirst(UIElement parent, UIElement child)
            {
                parent.Append(child);
                var elements = ElementsField == null ? null : ElementsField.GetValue(parent) as List<UIElement>;
                if (elements == null) return;

                elements.Remove(child);
                elements.Insert(0, child);
            }

            /// <summary>
            /// Takes away what a button of the game's does on a click, for this to do instead.
            /// </summary>
            public static void ClearClick(UIElement element)
            {
                if (ClickField != null) ClickField.SetValue(element, null);
            }

            /// <summary>
            /// Invisible; runs something each time its screen is drawn, before what comes after it.
            /// </summary>
            public sealed class Watcher : UIElement
            {
                private readonly Action action;

                public Watcher(Action action)
                {
                    this.action = action;
                    IgnoresMouseInteraction = true;
                    Width.Set(0f, 0f);
                    Height.Set(0f, 0f);
                }

                protected override void DrawSelf(SpriteBatch spriteBatch)
                {
                    Safe(action);
                }
            }
        }

        private static bool reported;

        /// <summary>
        /// What is drawn here is drawn inside the game's own drawing, where anything thrown closes the game: it is
        /// written to ZeniteMenu.log instead, once.
        /// </summary>
        public static void Safe(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                if (reported) return;

                reported = true;
                try { File.AppendAllText("ZeniteMenu.log", DateTime.Now.ToString("s") + " CharacterView: " + ex + Environment.NewLine); }
                catch { }
            }
        }

        #endregion

        /// <summary>
        /// What the Survival plugin adds to every character's life and mana while its Mais vida and Mais mana are on,
        /// read from its own settings.
        /// </summary>
        public static class Bonus
        {
            public static int Life() { return Extra("MoreLife", "ExtraLife", 5000); }
            public static int Mana() { return Extra("MoreMana", "ExtraMana", 400); }

            private static int Extra(string on, string amount, int most)
            {
                try
                {
                    var plugin = PluginLoader.Loader.GetPlugin("Survival");
                    if (plugin == null || !plugin.Enabled) return 0;

                    var type = plugin.GetType();
                    if (!(bool) Setting(type, on)) return 0;
                    return Math.Max(0, Math.Min((int) Setting(type, amount), most));
                }
                catch
                {
                    return 0;
                }
            }

            private static object Setting(Type type, string name)
            {
                var field = type.GetField(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
                var setting = field == null ? null : field.GetValue(null);
                var value = setting == null ? null : setting.GetType().GetProperty("Value");
                return value == null ? null : value.GetValue(setting, null);
            }
        }

        #region What is said

        public static string Difficulty(Player player)
        {
            switch (player.difficulty)
            {
                case 1: return Language.GetTextValue("UI.Mediumcore");
                case 2: return Language.GetTextValue("UI.Hardcore");
                case 3: return Language.GetTextValue("UI.Creative");
                default: return Language.GetTextValue("UI.Softcore");
            }
        }

        public static Color DifficultyColor(Player player)
        {
            switch (player.difficulty)
            {
                case 1: return Main.mcColor;
                case 2: return Main.hcColor;
                case 3: return Main.creativeModeColor;
                default: return Color.White;
            }
        }

        public static string Clock(TimeSpan time)
        {
            return string.Format("{0:00}:{1:00}:{2:00}", (int) time.TotalHours, time.Minutes, time.Seconds);
        }

        /// <summary>
        /// The last world a character played alone, as written down then: its name, and its size and mode.
        /// </summary>
        public static string[] LastWorld(PlayerFileData data)
        {
            if (data == null || string.IsNullOrEmpty(data.Path)) return null;

            var saved = MenuStore.Read("UltimoMundo", Path.GetFileName(data.Path), "");
            if (saved.Length == 0) return null;

            var parts = saved.Split('|');
            return new[] { parts[0], parts.Length > 1 ? parts[1] : "" };
        }

        #endregion

        #region Reaching into the game's screen

        private static readonly Dictionary<string, LocalizedText> texts = new Dictionary<string, LocalizedText>();

        public static LocalizedText Text(string text)
        {
            LocalizedText made;
            if (texts.TryGetValue(text, out made)) return made;

            var constructor = typeof(LocalizedText).GetConstructor(Inside, null, new[] { typeof(string), typeof(string) }, null);
            made = (LocalizedText) constructor.Invoke(new object[] { "Zenite.Text." + text.GetHashCode(), text });
            texts[text] = made;
            return made;
        }

        public static T Get<T>(object owner, string name) where T : class
        {
            for (var type = owner.GetType(); type != null; type = type.BaseType)
            {
                var field = type.GetField(name, Inside);
                if (field != null) return field.GetValue(owner) as T;
            }

            return null;
        }

        #endregion
    }
}
