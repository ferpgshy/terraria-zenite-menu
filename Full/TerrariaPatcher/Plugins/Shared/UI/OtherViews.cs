using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Achievements;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.UI.Elements;
using Terraria.GameContent.UI.States;
using Terraria.Localization;
using Terraria.Social;
using Terraria.UI;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// The achievements in the Zênite's look: how many are done, the categories as named buttons with their counts,
    /// and the cards gold when done. The game's list and filters stay and do the work.
    /// </summary>
    public static class AchievementsView
    {
        private const BindingFlags Inside = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        private static readonly string[] Names = { "Matador", "Colecionador", "Explorador", "Desafiador" };

        /// <summary>
        /// As the title's Achievements button does, with the look put in before the screen is drawn. The game remakes
        /// the screen each time it opens.
        /// </summary>
        public static void Open()
        {
            SoundEngine.PlaySound(10, -1, -1, 1, 1f, 0f);
            Main.menuMode = 888;
            Main.MenuUI.SetState(Main.AchievementsMenu);
            CharacterView.Safe(() => Prepare(Main.AchievementsMenu));
        }

        /// <summary>
        /// The same look inside a world, where the game opens the achievements over the game. Done once for each
        /// time the game builds the screen.
        /// </summary>
        public static void PrepareInGame(UIAchievementsMenu state)
        {
            Prepare(state, 220f);
        }

        private static void Prepare(UIAchievementsMenu state)
        {
            Prepare(state, 250f);
        }

        private static void Prepare(UIAchievementsMenu state, float top)
        {
            var outer = CharacterView.Get<UIElement>(state, "_outerContainer");
            var list = CharacterView.Get<UIList>(state, "_achievementsList");
            var toggles = CharacterView.Get<List<UIToggleImage>>(state, "_categoryButtons");
            var items = CharacterView.Get<List<UIAchievementListItem>>(state, "_achievementElements");
            if (outer == null || list == null || toggles == null || toggles.Count < 4 || items == null) return;
            if (list.Parent != null && list.Parent.Children.OfType<Header>().Any()) return;

            outer.Top.Set(top, 0f);
            outer.Height.Set(-top, 1f);
            outer.MaxWidth.Set(1100f, 0f);

            foreach (var title in outer.Children.OfType<UITextPanel<LocalizedText>>())
            {
                if (title.VAlign > 0.5f || title.Top.Pixels > -20f) continue;
                title.BackgroundColor = new Color(90, 50, 150);
                title.BorderColor = CharacterView.Gold;
            }

            // The game's small category switches give way to named buttons with counts, over the list.
            var row = toggles[0].Parent;
            var panel = list.Parent;
            if (row != null && row.Parent != null) row.Parent.RemoveChild(row);
            list.Top.Set(112f, 0f);
            list.Height.Set(-112f, 1f);
            foreach (var bar in panel.Children.OfType<UIScrollbar>())
            {
                bar.Top.Set(112f, 0f);
                bar.Height.Set(-112f, 1f);
            }

            var header = new Header(state, toggles);
            header.Width.Set(0f, 1f);
            header.Height.Set(108f, 0f);
            panel.Append(header);

            // Done cards in gold, the rest darker, kept so as the game repaints them on the mouse.
            CharacterView.UiTools.InsertFirst(outer, new CharacterView.UiTools.Watcher(() =>
            {
                foreach (var item in items)
                {
                    if (item.IsMouseHovering) continue;
                    var done = item.GetAchievement().IsCompleted;
                    item.BackgroundColor = done ? new Color(63, 82, 151) * 0.9f : new Color(38, 46, 92) * 0.9f;
                    item.BorderColor = done ? CharacterView.Gold : new Color(20, 20, 40);
                }
            }));

            state.Recalculate();
        }

        private sealed class Header : UIElement
        {
            private static readonly MethodInfo Filter = typeof(UIAchievementsMenu).GetMethod("FilterList", Inside);
            private readonly UIAchievementsMenu state;
            private readonly List<UIToggleImage> toggles;
            private readonly Chip[] chips = new Chip[5];

            public Header(UIAchievementsMenu state, List<UIToggleImage> toggles)
            {
                this.state = state;
                this.toggles = toggles;
                for (var i = 0; i < 5; i++)
                {
                    var index = i;
                    chips[i] = new Chip(this, i);
                    chips[i].Width.Set(-8f, 0.2f);
                    chips[i].Height.Set(48f, 0f);
                    chips[i].Left.Set(4f, 0.2f * i);
                    chips[i].Top.Set(54f, 0f);
                    chips[i].OnLeftClick += (evt, element) => Show(index);
                    Append(chips[i]);
                }
            }

            /// <summary>
            /// All of them, or one category only, through the game's own switches.
            /// </summary>
            private void Show(int index)
            {
                for (var i = 0; i < 4; i++) toggles[i].SetState(index == 0 || i == index - 1);
                if (Filter != null) Filter.Invoke(state, new object[] { null, null });
            }

            public bool Chosen(int index)
            {
                var on = toggles.Take(4).Select(toggle => toggle.IsOn).ToArray();
                if (index == 0) return on.All(each => each);
                return on.Count(each => each) == 1 && on[index - 1];
            }

            public static int[] Count(int category)
            {
                var all = Main.Achievements == null ? new List<Achievement>() : Main.Achievements.CreateAchievementsList();
                var mine = category < 0 ? all : all.Where(each => (int) each.Category == category).ToList();
                return new[] { mine.Count(each => each.IsCompleted), mine.Count };
            }

            protected override void DrawSelf(SpriteBatch spriteBatch)
            {
                CharacterView.Safe(() =>
                {
                    var box = GetDimensions().ToRectangle();
                    var total = Count(-1);
                    var share = total[1] == 0 ? 0f : total[0] / (float) total[1];
                    Utils.DrawBorderString(spriteBatch, total[0] + " de " + total[1] + " conquistas  ·  " + (int) (share * 100) + "%",
                        new Vector2(box.X + 16, box.Y + 12), Color.White, 1f);
                    var pixel = TextureAssets.MagicPixel.Value;
                    var bar = new Rectangle(box.X + 16, box.Y + 38, box.Width - 32, 8);
                    spriteBatch.Draw(pixel, bar, new Color(20, 20, 40));
                    spriteBatch.Draw(pixel, new Rectangle(bar.X, bar.Y, (int) (bar.Width * share), bar.Height), CharacterView.Gold);
                });
            }

            private sealed class Chip : UIElement
            {
                private readonly Header header;
                private readonly int index;

                public Chip(Header header, int index)
                {
                    this.header = header;
                    this.index = index;
                    OnMouseOver += (evt, element) => SoundEngine.PlaySound(12, -1, -1, 1, 1f, 0f);
                }

                protected override void DrawSelf(SpriteBatch spriteBatch)
                {
                    CharacterView.Safe(() =>
                    {
                        var box = GetDimensions().ToRectangle();
                        var chosen = header.Chosen(index);
                        GameLook.Panel(box, chosen ? new Color(96, 120, 210) : IsMouseHovering ? new Color(76, 98, 178) : new Color(63, 82, 151),
                            chosen ? CharacterView.Gold : CharacterView.Edge);

                        var x = box.X + 14;
                        if (index > 0)
                        {
                            var sheet = Main.Assets.Request<Texture2D>("Images/UI/Achievement_Categories", AssetRequestMode.ImmediateLoad).Value;
                            spriteBatch.Draw(sheet, new Vector2(box.X + 8, box.Y + 8), new Rectangle((index - 1) * 34, 0, 32, 32), Color.White);
                            x = box.X + 46;
                        }

                        Utils.DrawBorderString(spriteBatch, index == 0 ? "Todas" : Names[index - 1], new Vector2(x, box.Y + 14), Color.White, 0.85f);
                        var count = Count(index - 1);
                        var text = count[0] + "/" + count[1];
                        var width = FontAssets.MouseText.Value.MeasureString(text).X * 0.75f;
                        Utils.DrawBorderString(spriteBatch, text, new Vector2(box.Right - 10 - width, box.Y + 16), new Color(170, 180, 230), 0.75f);
                    });
                }
            }
        }
    }

    /// <summary>
    /// The workshop's hub in the Zênite's look: wider, its title and buttons in the Zênite's colours.
    /// </summary>
    public static class WorkshopView
    {
        /// <summary>
        /// As the title's Workshop button does, with the look put in before the screen is drawn.
        /// </summary>
        public static void Open()
        {
            SoundEngine.PlaySound(10, -1, -1, 1, 1f, 0f);
            if (SocialAPI.Workshop == null)
            {
                Main.OpenResourcePacksMenu(null);
                return;
            }

            Main.menuMode = 888;
            var hub = new UIWorkshopHub(null);
            hub.EnterHub();
            Main.MenuUI.SetState(hub);
            CharacterView.Safe(() => Prepare(hub));
        }

        private static void Prepare(UIWorkshopHub hub)
        {
            var back = CharacterView.Get<UIElement>(hub, "_buttonBack");
            var outer = back == null ? null : back.Parent;
            if (outer == null) return;

            outer.Width.Set(900f, 0f);
            outer.Top.Set(outer.Top.Pixels + 30f, 0f);

            foreach (var title in outer.Children.OfType<UITextPanel<LocalizedText>>())
            {
                if (title.VAlign > 0.5f || title.Top.Pixels > -20f) continue;
                title.BackgroundColor = new Color(90, 50, 150);
                title.BorderColor = CharacterView.Gold;
            }

            hub.Recalculate();
        }
    }
}
