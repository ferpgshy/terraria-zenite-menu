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
using Terraria.GameContent.UI.Elements;
using Terraria.GameContent.UI.States;
using Terraria.IO;
using Terraria.Localization;
using Terraria.UI;
using TranscendPlugins.Shared.World;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// The game's world selection in the Zênite's look, as <see cref="CharacterView"/> is for characters: the game's
    /// list, cards and buttons stay and keep doing what they do; each card gets a face that picks the world, and a
    /// panel beside the list shows the one picked, with its size, seed and what it needs, and buttons that press the
    /// card's own.
    /// </summary>
    public static class WorldView
    {
        private const float ListShare = 0.62f;

        private static UIWorldSelect prepared;
        private static Preview preview;
        private static UIElement title;
        public static WorldFileData Picked;
        public static Card PickedCard;

        private static Color Gold { get { return CharacterView.Gold; } }
        private static Color Edge { get { return CharacterView.Edge; } }

        /// <summary>
        /// Called on every update at the title.
        /// </summary>
        public static void Update(bool enabled)
        {
            if (!enabled || !Main.gameMenu || Main.MenuUI == null) return;

            var state = Main.MenuUI.CurrentState as UIWorldSelect;
            if (state == null) return;

            if (!ReferenceEquals(state, prepared))
            {
                prepared = state;
                Prepare(state);
            }

            Decorate(state);
        }

        /// <summary>
        /// The game keeps one world screen; made ready at the title, before it is first opened.
        /// </summary>
        public static void Preload()
        {
            var state = Main._worldSelectMenu;
            if (state == null || ReferenceEquals(state, prepared)) return;

            CharacterView.UiTools.EnsureInitialized(state);
            prepared = state;
            Prepare(state);
        }

        private static void Decorate(UIWorldSelect state)
        {
            var list = CharacterView.Get<UIList>(state, "_worldList");
            if (list == null) return;

            var items = Items(list).ToList();
            var changed = false;
            foreach (var item in items)
            {
                if (item.Children.OfType<Card>().Any()) continue;

                item.Height.Set(114f, 0f);
                item.Append(new Card(item));
                changed = true;
            }

            var faces = items.Select(item => item.Children.OfType<Card>().FirstOrDefault()).Where(card => card != null).ToList();
            if (PickedCard == null || !faces.Contains(PickedCard))
            {
                var last = TitleView.Continue.LastWorldPath();
                PickedCard = faces.FirstOrDefault(card => card.Data != null &&
                                                          string.Equals(card.Data.Path, last, StringComparison.OrdinalIgnoreCase)) ??
                             faces.FirstOrDefault();
                Picked = PickedCard == null ? null : PickedCard.Data;
            }

            if (CenterTitle()) changed = true;
            if (changed) state.Recalculate();
        }

        private static IEnumerable<UIWorldListItem> Items(UIElement element)
        {
            foreach (var child in element.Children)
            {
                var item = child as UIWorldListItem;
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
        }

        private static bool CenterTitle()
        {
            if (title == null || title.Parent == null) return false;

            var room = title.Parent.GetInnerDimensions().Width * ListShare;
            var left = (float) Math.Round((room - title.GetOuterDimensions().Width) / 2f);
            if (title.HAlign == 0f && Math.Abs(title.Left.Pixels - left) < 1f) return false;

            title.HAlign = 0f;
            title.Left.Set(left, 0f);
            return true;
        }

        private static void Prepare(UIWorldSelect state)
        {
            var container = CharacterView.Get<UIPanel>(state, "_containerPanel");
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
                // The title hangs from the top; Back and New, also pulled up, sit at the bottom.
                if (each.VAlign > 0.5f || each.Top.Pixels > -30f) continue;

                each.BackgroundColor = new Color(90, 50, 150);
                each.BorderColor = Gold;
                title = each;
            }

            var back = CharacterView.Get<UITextPanel<LocalizedText>>(state, "_backPanel");
            var create = CharacterView.Get<UITextPanel<LocalizedText>>(state, "_newPanel");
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
                create.SetText(CharacterView.Text("+  Novo mundo"), 0.7f, true);
                create.TextColor = new Color(255, 226, 120);
                create.BorderColor = Gold;

                // The game makes its world creation screen on the click and shows it at once; here it is made, and
                // given the Zênite's rows, before it is first drawn.
                CharacterView.UiTools.ClearClick(create);
                create.OnLeftClick += (evt, element) => NewWorld();
            }

            preview = new Preview();
            preview.Width.Set(-14f, 1f - ListShare);
            preview.Height.Set(-110f, 1f);
            preview.HAlign = 1f;
            outer.Append(preview);

            CharacterView.UiTools.InsertFirst(outer, new CharacterView.UiTools.Watcher(() =>
            {
                if (Main.MenuUI != null && ReferenceEquals(Main.MenuUI.CurrentState, state)) Decorate(state);
            }));

            PickedCard = null;
            state.Recalculate();
        }

        /// <summary>
        /// As the game's New button does, and the Zênite's rows put in before the screen is drawn.
        /// </summary>
        private static void NewWorld()
        {
            SoundEngine.PlaySound(10, -1, -1, 1, 1f, 0f);
            Main.newWorldName = Lang.gen[57].Value + " " + (Main.WorldList.Count + 1);
            Main.menuMode = 888;
            Main.MenuUI.SetState(new UIWorldCreation());

            var creator = PluginLoader.Loader.GetPlugin("WorldCreator");
            if (creator != null && creator.Enabled) CharacterView.Safe(WorldScreen.Update);
        }

        #region What is said of a world

        public static string Mode(WorldFileData data)
        {
            var zenite = WorldModes.ModeOf(data.UniqueId);
            if (zenite >= 0) return WorldModes.All[zenite].Name;
            return data.GameMode == 3 ? "Jornada" : data.GameMode == 2 ? "Mestre" : data.GameMode == 1 ? "Perito" : "Clássico";
        }

        public static Color ModeColor(WorldFileData data)
        {
            var zenite = WorldModes.ModeOf(data.UniqueId);
            if (zenite == WorldModes.Calm) return Color.LightGreen;
            if (zenite == WorldModes.Legendary) return Main.legendaryModeColor;
            return data.GameMode == 3 ? Main.creativeModeColor : data.GameMode == 2 ? Main.hcColor : data.GameMode == 1 ? Main.mcColor : Color.White;
        }

        /// <summary>
        /// The size's own name, or the game's for a world whose size is not one of them (or not known).
        /// </summary>
        public static string Size(WorldFileData data)
        {
            foreach (var size in BigWorlds.All)
                if (size.Width == data.WorldSizeX && size.Height == data.WorldSizeY) return size.Name;

            return data.WorldSizeName;
        }

        public static string Evil(WorldFileData data)
        {
            return WorldModes.EvilOf(data.UniqueId) ?? (data.DrunkWorld ? "Mesclado" : data.HasCrimson ? "Carmim" : "Corrupção");
        }

        public static Color EvilColor(string evil)
        {
            switch (evil)
            {
                case "Corrupção": return new Color(220, 170, 255);
                case "Carmim": return new Color(255, 150, 150);
                case "Sagrado": return new Color(255, 170, 230);
                case "Sem infecção": return new Color(160, 255, 160);
                default: return new Color(255, 190, 120);
            }
        }

        public static string Created(WorldFileData data)
        {
            return data.CreationTime.Year < 2000 ? "" : data.CreationTime.ToString("dd/MM/yyyy");
        }

        /// <summary>
        /// The game's seeds the world was made with, by name, as said on the world creation screen.
        /// </summary>
        public static string Seeds(WorldFileData data)
        {
            var names = new List<string>();
            if (data.ZenithWorld) names.Add("Zenith");
            else
            {
                if (data.DrunkWorld) names.Add("Mundo Bêbado");
                if (data.ForTheWorthy) names.Add("For the Worthy");
                if (data.NotTheBees) names.Add("Not the Bees");
                if (data.Anniversary) names.Add("Aniversário");
                if (data.DontStarve) names.Add("The Constant");
                if (data.RemixWorld) names.Add("Remix");
                if (data.NoTrapsWorld) names.Add("No Traps");
            }

            var secrets = (data.SeedText ?? "").Split('|').Length - 1;
            if (secrets > 0) names.Add(secrets == 1 ? "1 secreta" : secrets + " secretas");
            return string.Join(", ", names.ToArray());
        }

        #endregion

        #region A card in the list

        public sealed class Card : UIElement
        {
            private static readonly FieldInfo ButtonTexture = typeof(UIImageButton).GetField("_texture", BindingFlags.Instance | BindingFlags.NonPublic);
            private static readonly MethodInfo IconMethod = typeof(AWorldListItem).GetMethod("GetIcon", BindingFlags.Instance | BindingFlags.NonPublic);

            public readonly UIWorldListItem Item;
            public readonly WorldFileData Data;
            private readonly Dictionary<string, UIImageButton> buttons = new Dictionary<string, UIImageButton>();
            private readonly bool playedHere, newlyMade;
            private Asset<Texture2D> icon;

            public Card(UIWorldListItem item)
            {
                Item = item;
                Data = CharacterView.Get<WorldFileData>(item, "_data");
                playedHere = Flag(item, "_hasBeenPlayedByActivePlayer");
                newlyMade = Flag(item, "_isNewlyGenerated");

                // The card's buttons, known by their pictures, as some are only there now and then.
                foreach (var button in item.Children.OfType<UIImageButton>())
                {
                    var texture = ButtonTexture == null ? null : ButtonTexture.GetValue(button) as Asset<Texture2D>;
                    var name = texture == null ? "" : texture.Name ?? "";
                    foreach (var kind in new[] { "Play", "Favorite", "Cloud", "Seed", "Rename", "Delete" })
                        if (name.Contains("Button" + kind) && !buttons.ContainsKey(kind)) buttons[kind] = button;
                }

                // The game's crown for a world whose Moon Lord fell, and its mark for mixed seeds, stand out of its
                // card; this face draws the crown itself.
                // They can sit inside the world's picture rather than on the card itself, so every level is looked at.
                RemoveBadges(item);

                Width.Set(12f, 1f);
                Height.Set(12f, 1f);
                Left.Set(-6f, 0f);
                Top.Set(-6f, 0f);

                OnLeftClick += (evt, element) => Pick(this);
                OnLeftDoubleClick += (evt, element) => Play();
            }

            private static readonly FieldInfo ImageTexture = typeof(UIImage).GetField("_texture", BindingFlags.Instance | BindingFlags.NonPublic);

            private static void RemoveBadges(UIElement parent)
            {
                foreach (var child in parent.Children.ToList())
                {
                    var image = child as UIImage;
                    if (image != null)
                    {
                        var asset = ImageTexture == null ? null : ImageTexture.GetValue(image) as Asset<Texture2D>;
                        var name = asset == null ? "" : asset.Name ?? "";
                        if (name.Contains("IconCompletion") || name.Contains("IconMixedSeed"))
                        {
                            parent.RemoveChild(image);
                            continue;
                        }
                    }

                    RemoveBadges(child);
                }
            }

            private static bool Flag(object owner, string name)
            {
                var field = owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
                return field != null && field.GetValue(owner) is bool && (bool) field.GetValue(owner);
            }

            public bool Has(string kind) { return buttons.ContainsKey(kind); }

            public void Press(string kind)
            {
                UIImageButton button;
                if (!buttons.TryGetValue(kind, out button)) return;
                if (kind == "Delete" && Data.IsFavorite) return;
                button.LeftClick(new UIMouseEvent(button, Main.MouseScreen));
            }

            public void Play() { Press("Play"); }

            public Texture2D Icon()
            {
                if (icon == null && IconMethod != null) icon = IconMethod.Invoke(Item, null) as Asset<Texture2D>;
                return icon == null ? null : icon.Value;
            }

            public override bool ContainsPoint(Vector2 point)
            {
                return Item.GetOuterDimensions().ToRectangle().Contains((int) point.X, (int) point.Y);
            }

            protected override void DrawSelf(SpriteBatch spriteBatch)
            {
                CharacterView.Safe(() => Paint(spriteBatch));
            }

            private void Paint(SpriteBatch spriteBatch)
            {
                if (Data == null) return;

                var box = Item.GetOuterDimensions().ToRectangle();
                var picked = ReferenceEquals(this, PickedCard);
                CharacterView.CardBack(box, picked, IsMouseHovering);

                var frame = new Rectangle(box.X + 14, box.Y + 14, 86, 86);
                GameLook.Panel(frame, new Color(45, 58, 120), Data.DefeatedMoonlord ? Gold : Edge);
                if (Data.DefeatedMoonlord)
                {
                    var crown = Main.Assets.Request<Texture2D>("Images/UI/IconCompletion", AssetRequestMode.ImmediateLoad).Value;
                    spriteBatch.Draw(crown, new Vector2(frame.Center.X - crown.Width / 2, frame.Center.Y - crown.Height / 2 - 2), Color.White);
                }

                var picture = Icon();
                if (picture != null)
                {
                    var source = new Rectangle(0, 0, picture.Width, Math.Min(picture.Height, 58));
                    spriteBatch.Draw(picture, new Vector2(frame.Center.X - source.Width / 2, frame.Center.Y - source.Height / 2), source, Color.White);
                }

                var x = frame.Right + 16;
                var font = FontAssets.MouseText.Value;
                var name = Data.GetWorldName(true);
                Utils.DrawBorderString(spriteBatch, name, new Vector2(x, box.Y + 14), Data.IsValid ? Color.White : Color.Gray, 1.1f);
                var after = x + font.MeasureString(name).X * 1.1f + 12;
                if (Data.IsFavorite) after = CharacterView.Badge(spriteBatch, "Images/UI/ButtonFavoriteActive", "Favorito", after, box.Y + 13, Gold);
                if (Data.IsCloudSave) after = CharacterView.Badge(spriteBatch, "Images/UI/ButtonCloudActive", "Na nuvem", after, box.Y + 13, new Color(170, 210, 255));

                // The game's flag and sparkle, with what they mean: made just now, or the picked character has played here.
                var marker = newlyMade ? "Images/UI/IconNewlyGenerated" : playedHere ? "Images/UI/IconPlayedBefore" : null;
                if (marker != null)
                {
                    var word = newlyMade ? "Novo" : "Você já jogou aqui";
                    var wide = FontAssets.MouseText.Value.MeasureString(word).X * 0.72f;
                    var mark = Main.Assets.Request<Texture2D>(marker, AssetRequestMode.ImmediateLoad).Value;
                    var start = box.Right - 16 - (mark.Width * 0.8f + 4 + wide + 16);
                    CharacterView.Badge(spriteBatch, marker, word, start, box.Y + 13, newlyMade ? Gold : new Color(150, 230, 150));
                }

                var chipY = box.Y + 58;
                Chip(spriteBatch, new Rectangle(x, chipY, 120, 34), Mode(Data), ModeColor(Data));
                Chip(spriteBatch, new Rectangle(x + 128, chipY, 110, 34), Size(Data), Color.White);
                var evil = Evil(Data);
                Chip(spriteBatch, new Rectangle(x + 246, chipY, 160, 34), evil, EvilColor(evil));

                var created = Created(Data);
                if (created.Length == 0) return;
                var text = "Criado em " + created;
                var size = font.MeasureString(text) * 0.8f;
                Utils.DrawBorderString(spriteBatch, text, new Vector2(box.Right - 16 - size.X, box.Bottom - 14 - size.Y),
                    new Color(170, 180, 230), 0.8f);
            }

            private static void Chip(SpriteBatch spriteBatch, Rectangle area, string text, Color color)
            {
                GameLook.Panel(area, new Color(40, 52, 110), Edge);
                var size = FontAssets.MouseText.Value.MeasureString(text) * 0.9f;
                var scale = size.X > area.Width - 10 ? 0.9f * (area.Width - 10) / size.X : 0.9f;
                size = FontAssets.MouseText.Value.MeasureString(text) * scale;
                Utils.DrawBorderString(spriteBatch, text, new Vector2(area.X + (area.Width - size.X) / 2f, area.Y + 7), color, scale);
            }
        }

        #endregion

        #region The picked world

        private sealed class Preview : UIElement
        {
            private readonly Button play, favorite, rename, seed, cloud, delete;

            public Preview()
            {
                play = new Button("Jogar", null, new Color(60, 170, 90), (Game.GameScreensSettings.Look ? new Color(255, 206, 72) : new Color(170, 255, 180)), true, () => Act("Play"));
                favorite = new Button("Favoritar", "Images/UI/ButtonFavoriteInactive", new Color(63, 82, 151), Edge, false, () => Act("Favorite"));
                rename = new Button("Renomear", "Images/UI/ButtonRename", new Color(63, 82, 151), Edge, false, () => Act("Rename"));
                seed = new Button("Seed", "Images/UI/ButtonSeed", new Color(63, 82, 151), Edge, false, () => Act("Seed"));
                cloud = new Button("No PC", "Images/UI/ButtonCloudInactive", new Color(63, 82, 151), Edge, false, () => Act("Cloud"));
                delete = new Button("Excluir", "Images/UI/ButtonDelete", new Color(130, 50, 60), Edge, false, () => Act("Delete"));
                seed.Enabled = () => PickedCard != null && PickedCard.Has("Seed");
                seed.Done = "Copiada!";
                cloud.Enabled = () => PickedCard != null && PickedCard.Has("Cloud");
                delete.Enabled = () => Picked != null && !Picked.IsFavorite;
                favorite.Active = () => Picked != null && Picked.IsFavorite;
                favorite.PictureOn = "Images/UI/ButtonFavoriteActive";
                favorite.LabelOn = "Favorito";
                cloud.Active = () => Picked != null && Picked.IsCloudSave;
                cloud.PictureOn = "Images/UI/ButtonCloudActive";
                cloud.LabelOn = "Na nuvem";
                play.Enabled = () => Picked != null && Picked.IsValid;

                foreach (var button in new[] { play, favorite, rename, seed, cloud, delete }) Append(button);
            }

            private static void Act(string kind)
            {
                if (PickedCard != null) PickedCard.Press(kind);
            }

            public override void Recalculate()
            {
                var buttons = new[] { favorite, rename, seed, cloud, delete };
                for (var i = 0; i < buttons.Length; i++)
                {
                    // Five in a row inside 12 pixels of edge, 5 apart.
                    buttons[i].Width.Set(-8.8f, 0.2f);
                    buttons[i].Height.Set(60f, 0f);
                    buttons[i].Left.Set(12f - 3.8f * i, 0.2f * i);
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
                CharacterView.Safe(() => Paint(spriteBatch));
            }

            private void Paint(SpriteBatch spriteBatch)
            {
                var box = GetDimensions().ToRectangle();
                GameLook.Panel(box, new Color(40, 30, 90) * 0.95f, Edge);

                var data = Picked;
                if (data == null)
                {
                    Utils.DrawBorderStringBig(spriteBatch, "Crie seu mundo", new Vector2(box.Center.X, box.Y + 40), Gold, 0.6f, 0.5f);
                    return;
                }

                Utils.DrawBorderStringBig(spriteBatch, data.GetWorldName(true), new Vector2(box.Center.X, box.Y + 14), Gold, 0.7f, 0.5f);
                Utils.DrawBorderString(spriteBatch, Size(data) + "  ·  " + Mode(data) + "  ·  " + Evil(data), new Vector2(box.Center.X, box.Y + 54),
                    new Color(200, 210, 255), 0.85f, 0.5f);

                // The world's picture, large, before a light in its evil's colour.
                var sun = TextureAssets.Sun.Value;
                var evil = EvilColor(Evil(data));
                spriteBatch.Draw(sun, new Vector2(box.Center.X, box.Y + 142), null, evil * 0.35f, 0f, new Vector2(sun.Width, sun.Height) / 2f,
                    new Vector2(2.4f, 1.6f), SpriteEffects.None, 0f);
                var picture = PickedCard == null ? null : PickedCard.Icon();
                if (picture != null)
                {
                    var source = new Rectangle(0, 0, picture.Width, Math.Min(picture.Height, 58));
                    CharacterView.Sharp(spriteBatch, () => spriteBatch.Draw(picture,
                        new Vector2(box.Center.X - source.Width, box.Y + 142 - source.Height), source, Color.White, 0f, Vector2.Zero, 2f,
                        SpriteEffects.None, 0f));
                }

                var font = FontAssets.MouseText.Value;
                var y = box.Y + 214;
                y = Row(spriteBatch, box, y, "Tamanho", data.WorldSizeX > 0 ? data.WorldSizeX + " × " + data.WorldSizeY + " blocos" : data.WorldSizeName, null);
                var seeds = Seeds(data);
                var number = (data.SeedText ?? "").Split('|').Last();
                y = Row(spriteBatch, box, y, "Seed", number, seeds.Length > 0 ? seeds : null);
                var created = Created(data);
                if (created.Length > 0) y = Row(spriteBatch, box, y, "Criado em", created, null);

                if (!BigWorlds.IsBeyondGame(data.WorldSizeX, data.WorldSizeY)) return;

                var need = data.WorldSizeX >= 10000 || data.WorldSizeY >= 3600 ? "16 GB recomendados" : "8 GB de RAM";
                var area = new Rectangle(box.X + 12, y, box.Width - 24, 32);
                GameLook.Panel(area, new Color(120, 80, 20), Gold);
                Utils.DrawBorderString(spriteBatch, "Só abre com o Zênite  ·  " + need, new Vector2(area.Center.X, area.Y + 6),
                    new Color(255, 226, 120), 0.82f, 0.5f);
            }

            private static int Row(SpriteBatch spriteBatch, Rectangle box, int y, string label, string value, string extra)
            {
                var height = extra == null ? 36 : 54;
                var area = new Rectangle(box.X + 12, y, box.Width - 24, height);
                GameLook.Panel(area, new Color(40, 52, 110), Edge);
                Utils.DrawBorderString(spriteBatch, label, new Vector2(area.X + 14, area.Y + 8), new Color(170, 180, 230), 0.85f);

                var font = FontAssets.MouseText.Value;
                value = value ?? "";
                Utils.DrawBorderString(spriteBatch, value, new Vector2(area.Right - 14 - font.MeasureString(value).X, area.Y + 6), Color.White, 1f);
                if (extra != null)
                    Utils.DrawBorderString(spriteBatch, extra, new Vector2(area.Right - 14 - font.MeasureString(extra).X * 0.8f, area.Y + 30),
                        new Color(255, 190, 120), 0.8f);

                return y + height + 6;
            }
        }

        /// <summary>
        /// A button of the panel, as on the character screen.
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
            /// <summary>A word shown for a moment after a click, for buttons whose work happens out of sight (Seed copies).</summary>
            public string Done;
            private DateTime clicked = DateTime.MinValue;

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
                    clicked = DateTime.UtcNow;
                    click();
                };
                OnMouseOver += (evt, element) =>
                {
                    if (Enabled()) SoundEngine.PlaySound(12, -1, -1, 1, 1f, 0f);
                };
            }

            protected override void DrawSelf(SpriteBatch spriteBatch)
            {
                CharacterView.Safe(() => Paint(spriteBatch));
            }

            private void Paint(SpriteBatch spriteBatch)
            {
                var on = Enabled();
                bool? active = null;
                if (Active != null) active = on && Active();
                if (Done != null && (DateTime.UtcNow - clicked).TotalSeconds < 1.5)
                {
                    CharacterView.PaintButton(spriteBatch, GetDimensions().ToRectangle(), on, IsMouseHovering, Done, picture, back, edge, big, true);
                    return;
                }
                CharacterView.PaintButton(spriteBatch, GetDimensions().ToRectangle(), on, IsMouseHovering, active == true && LabelOn != null ? LabelOn : label,
                    active == true && PictureOn != null ? PictureOn : picture, back, edge, big, active);
            }
        }

        #endregion
    }
}
