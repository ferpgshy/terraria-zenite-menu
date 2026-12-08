using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;

using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.UI;
using TranscendPlugins.Shared.Quests;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// The quests window, drawn like the game's own screens: its title, the ways to show them and the groups along the
    /// top, the quests on the left and the one picked on the right.
    /// </summary>
    public sealed class QuestView
    {
        public static readonly QuestView Instance = new QuestView();

        private const int ButtonHeight = 34;
        private const int RowHeight = 44;
        private const int Gap = 10;
        private const int Inset = 14;
        private const int WheelStep = 70;
        private const float TextSize = 0.85f;
        private const float SlotScale = 0.85f;

        private const string AllGroups = "Tudo";

        private readonly List<int> shown = new List<int>();

        private string group = AllGroups;
        private int picked = -1;
        private int listTop;
        private float detailScroll;
        private int shownVersion = -1;
        private int shownMode = -1;
        private string shownGroup;

        private QuestView()
        {
        }

        #region Drawing

        public void Draw(Rectangle area, int wheelNotches)
        {
            // With the Zênite's game screens on, the same window in their look.
            if (Game.GameHud.On)
            {
                Main.spriteBatch.End();
                Game.Paint.Begin();
                try
                {
                    DrawZenite(area, wheelNotches);
                }
                finally
                {
                    if (Game.Paint.Clip.HasValue) Game.Paint.EndClip();
                    Main.spriteBatch.End();
                    Main.spriteBatch.Begin(SpriteSortMode.Deferred, null, null, null, null, null, Main.UIScaleMatrix);
                }

                return;
            }

            GameLook.Panel(area, GameLook.Back, GameLook.Edge);

            var inside = new Rectangle(area.X + Inset, area.Y + Inset, area.Width - Inset * 2, area.Height - Inset * 2);

            // The title in the game's big lettering, and a button to close, as in the game's own windows.
            GameLook.Title("Missões", inside.X + 4, inside.Y, GameLook.Gold, 0.8f);
            if (GameLook.Button(new Rectangle(inside.Right - 40, inside.Y, 40, 36), "X")) QuestWindow.Close();

            inside = new Rectangle(inside.X, inside.Y + 48, inside.Width, inside.Height - 48);
            var y = DrawTop(inside);
            y = DrawGroups(new Rectangle(inside.X, y, inside.Width, 0)) + Gap;

            Refresh();

            var listWidth = Math.Max(260, Math.Min(400, inside.Width * 40 / 100));
            var list = new Rectangle(inside.X, y, listWidth, inside.Bottom - y);
            var details = new Rectangle(list.Right + Gap, y, inside.Right - list.Right - Gap, inside.Bottom - y);

            DrawList(list, wheelNotches);
            DrawDetails(details, wheelNotches);
        }

        #region The Zênite's look

        private void DrawZenite(Rectangle area, int wheelNotches)
        {
            Game.QuestLook.Window(area);

            var all = QuestList.All.Where(QuestState.Shows).ToList();
            Game.QuestLook.Header(area, all.Count(QuestState.IsReached), all.Count, QuestWindow.Close);

            // The ways to show them, the box on the screen and the button for every reward.
            var y = area.Y + 96;
            var mode = Game.QuestLook.Modes(area.X + 24, y, QuestState.ModeNames, QuestState.Mode);
            if (mode >= 0)
            {
                QuestState.Mode = mode;
                group = AllGroups;
            }

            var right = area.Right - 24;
            var toClaim = QuestState.ToClaim;
            if (toClaim > 0)
            {
                var label = "Pegar todas  (" + toClaim + ")";
                var width = (int) Game.Paint.Measure(label, 0.82f).X + 44;
                right -= width;
                if (Game.Paint.Button(new Rectangle(right, y, width, 40), label, true, 0.82f))
                    Main.NewText("Missões: " + QuestState.ClaimAll() + " recompensas entregues. Veja aos seus pés.", 255, 231, 69);
                right -= 20;
            }

            var toggle = new Rectangle(right - 56, y + 6, 56, 28);
            if (Game.Paint.Toggle(toggle, QuestState.Tracker)) QuestState.Tracker = !QuestState.Tracker;
            Game.Paint.TextRight("Quadro na tela", toggle.X - 10, y + 20, Game.Paint.Soft, 0.75f);
            y += 54;

            // The groups, as chips.
            if (QuestState.Mode != QuestState.StoryOnly)
            {
                var names = new List<string> { AllGroups, QuestList.Story };
                names.AddRange(QuestList.SideGroups);
                var x = area.X + 24;
                foreach (var name in names)
                {
                    var width = Game.Paint.ChipWidth(name, 0.72f, 13);
                    if (x + width > area.Right - 24)
                    {
                        x = area.X + 24;
                        y += 40;
                    }

                    if (Game.Paint.Chip(new Rectangle(x, y, width, 32), name, group == name, 0.72f)) group = name;
                    x += width + 8;
                }

                y += 48;
            }

            Refresh();

            var listWidth = Math.Max(320, Math.Min(480, area.Width * 38 / 100));
            var list = new Rectangle(area.X + 20, y, listWidth, area.Bottom - 20 - y);
            var details = new Rectangle(list.Right + 18, y, area.Right - 20 - (list.Right + 18), list.Height);

            ZeniteList(list, wheelNotches);
            ZeniteDetails(details, wheelNotches);
        }

        private void ZeniteList(Rectangle area, int wheelNotches)
        {
            Game.QuestLook.ListBack(area);
            var visible = Game.QuestLook.RowsThatFit(area.Height);
            var most = Math.Max(0, shown.Count - visible);
            if (wheelNotches != 0 && Game.Paint.Over(area)) listTop -= Math.Sign(wheelNotches) * 2;
            listTop = Math.Max(0, Math.Min(most, listTop));

            if (shown.Count == 0) Game.Paint.TextCentered("Nenhuma missão aqui.", area.Center.X, area.Y + 40, Game.Paint.Dim, 0.85f);

            var numbers = StoryNumbers();
            for (var line = 0; line < visible && listTop + line < shown.Count; line++)
            {
                var index = shown[listTop + line];
                var quest = QuestList.All[index];
                string status;
                Color statusColor, nameColor;
                Status(quest, out status, out statusColor, out nameColor);

                var name = quest.Title;
                int number;
                if (QuestState.Mode != QuestState.Free && numbers.TryGetValue(index, out number)) name = number + ". " + name;

                var row = new Rectangle(area.X + 10, area.Y + 10 + line * 52, area.Width - 34, 46);
                var claim = QuestState.CanClaim(quest) && QuestState.Rewards;
                var done = QuestState.IsReached(quest) || QuestState.IsClaimed(quest);
                var locked = !done && QuestState.WaitsFor(quest) != null;
                if (Game.QuestLook.Row(row, quest, name, status, index == picked, claim, done, locked) && picked != index)
                {
                    picked = index;
                    detailScroll = 0;
                }
            }

            Game.QuestLook.Scrollbar(new Rectangle(area.Right - 18, area.Y + 10, 8, area.Height - 20), listTop, visible, shown.Count);
        }

        private void ZeniteDetails(Rectangle area, int wheelNotches)
        {
            Game.QuestLook.ListBack(area);
            if (picked < 0) return;

            var quest = QuestList.All[picked];
            var buttons = new Rectangle(area.X + 24, area.Bottom - 76, area.Width - 48, 52);
            var inside = new Rectangle(area.X + 24, area.Y + 20, area.Width - 48, buttons.Y - 12 - (area.Y + 20));

            var most = Math.Max(0, ZenitePlace(quest, inside.X, 0, inside.Width, false) - inside.Height);
            if (wheelNotches != 0 && Game.Paint.Over(inside)) detailScroll -= wheelNotches * WheelStep;
            detailScroll = MathHelper.Clamp(detailScroll, 0, most);

            Game.Paint.BeginClip(inside);
            try
            {
                ZenitePlace(quest, inside.X, inside.Y - (int) detailScroll, inside.Width, true);
            }
            finally
            {
                Game.Paint.EndClip();
            }

            ZeniteButtons(quest, buttons);
        }

        private int ZenitePlace(Quest quest, int x, int y, int width, bool draw)
        {
            var top = y;
            string status;
            Color statusColor, nameColor;
            Status(quest, out status, out statusColor, out nameColor);

            if (draw)
            {
                var icon = new Rectangle(x, y + 4, 84, 84);
                Game.Paint.Shine(icon, Game.Paint.Gold * 0.3f, 10);
                Game.Paint.Box(icon, Game.Paint.Raised, Game.Paint.Gold, 14);
                GameLook.Icon(quest.Icon, new Rectangle(icon.X + 14, icon.Y + 14, 56, 56));
                Game.Paint.Title(Game.Paint.Fit(quest.Title, width - 110, 0.62f), x + 104, y + 30, 0.62f);

                var cx = x + 104;
                var labels = new List<string> { quest.Group };
                var numbers = StoryNumbers();
                int number;
                if (numbers.TryGetValue(picked, out number)) labels.Add("Missão " + number + " de " + numbers.Count);
                if (status.Length > 0) labels.Add(status);
                foreach (var label in labels)
                {
                    var chip = new Rectangle(cx, y + 58, Game.Paint.ChipWidth(label, 0.68f, 12), 28);
                    Game.Paint.Box(chip, Game.Paint.Back2, Game.Paint.EdgeSoft, 14);
                    Game.Paint.TextCentered(label, chip.Center.X, chip.Center.Y, Game.Paint.Soft, 0.68f);
                    cx = chip.Right + 8;
                }
            }

            y += 108;
            y += Game.QuestLook.Heading("Objetivo", x, y, width, draw);
            y += Game.QuestLook.Paragraph(quest.Goal, x, y, width, draw, Color.White, 0.9f);

            if (quest.Count != null && QuestState.InWorld)
            {
                var done = QuestState.Progress(quest);
                y += 10;
                if (draw)
                {
                    Game.Paint.Bar(new Rectangle(x, y, width - 120, 18), done / (float) Math.Max(1, quest.Target), new Color(200, 140, 30), Game.Paint.Gold);
                    Game.Paint.TextRight(done + " de " + quest.Target, x + width, y + 9, Color.White, 0.8f);
                }

                y += 26;
            }

            var waits = QuestState.WaitsFor(quest);
            if (waits != null)
            {
                y += 8;
                y += Game.QuestLook.Paragraph("Na história, esta vem depois de: " + waits.Title + ".", x, y, width, draw, GameLook.Warn, 0.8f);
            }

            y += 16;
            y += Game.QuestLook.Heading("Dica", x, y, width, draw);
            var hintHeight = Game.QuestLook.Paragraph(quest.Hint, x + 18, 0, width - 36, false, Game.Paint.Soft, 0.8f) + 24;
            if (draw)
            {
                Game.Paint.Box(new Rectangle(x, y, width, hintHeight), new Color(40, 30, 70), new Color(80, 62, 136), 12);
                Game.QuestLook.Paragraph(quest.Hint, x + 18, y + 12, width - 36, true, Game.Paint.Soft, 0.8f);
            }

            y += hintHeight;

            if (QuestState.Rewards && quest.Reward != null && quest.Reward.Length >= 2)
            {
                y += 16;
                y += Game.QuestLook.Heading("Recompensa", x, y, width, draw);
                var count = quest.Reward.Length / 2;
                var size = 60;
                var columns = Math.Max(1, (width + 8) / (size + 8));
                for (var i = 0; i < count && draw; i++)
                {
                    var item = new Item();
                    item.SetDefaults(quest.Reward[i * 2]);
                    item.stack = quest.Reward[i * 2 + 1];
                    var slot = new Rectangle(x + i % columns * (size + 8), y + i / columns * (size + 8), size, size);
                    Game.Paint.Slot(slot, item);
                    if (Game.Paint.Over(slot))
                    {
                        Main.LocalPlayer.mouseInterface = true;
                        Main.HoverItem = item.Clone();
                        Main.hoverItemName = item.Name;
                    }

                    if (Game.Paint.Clicked(slot))
                    {
                        QuestWindow.Close();
                        GuideView.Instance.OpenRecipe(quest.Reward[i * 2]);
                        Panel.Request(RecipeView.TabId);
                    }

                    if (count == 1)
                    {
                        Game.Paint.Text(item.Name, slot.Right + 16, slot.Y + 20, Game.Paint.Rarity(item), 0.85f);
                        Game.Paint.Text(item.stack > 1 ? item.stack + " unidades" : "1 unidade", slot.Right + 16, slot.Y + 44, Game.Paint.Dim, 0.7f);
                    }
                }

                y += (count + columns - 1) / columns * (size + 8);
            }

            return y - top + 8;
        }

        private static void ZeniteButtons(Quest quest, Rectangle area)
        {
            if (!QuestState.InWorld)
            {
                Game.Paint.Text("Entre num mundo para fazer as missões.", area.X, area.Center.Y, Game.Paint.Dim, 0.8f);
                return;
            }

            var x = area.X;
            if (!QuestState.Rewards)
            {
                if (QuestState.IsReached(quest)) Game.Paint.Text("Missão feita!", x, area.Center.Y, Game.Paint.Good, 0.9f);
            }
            else if (QuestState.IsClaimed(quest))
            {
                Game.Paint.Text("Recompensa já pega.", x, area.Center.Y, Game.Paint.Good, 0.85f);
                x += (int) Game.Paint.Measure("Recompensa já pega.", 0.85f).X + 24;
            }
            else
            {
                var can = QuestState.CanClaim(quest);
                if (Game.Paint.Button(new Rectangle(x, area.Y, 240, area.Height), "Pegar recompensa", can, 0.9f, can) && QuestState.Claim(quest))
                    Main.NewText("Missões: recompensa entregue. Veja aos seus pés.", 255, 231, 69);
                x += 254;
            }

            if (QuestState.IsReached(quest)) return;

            var following = QuestState.IsFollowed(quest);
            var label = following ? "Parar de acompanhar" : "Acompanhar na tela";
            var width = Math.Min(area.Right - x, 260);
            if (Game.Paint.Button(new Rectangle(x, area.Y, width, area.Height), label, false, 0.85f))
                QuestState.Follow(following ? null : quest);
        }

        #endregion

        /// <summary>
        /// The ways to show the quests, the switch for the box on the screen and the button for every reward.
        /// </summary>
        private int DrawTop(Rectangle area)
        {
            var x = area.X;

            for (var i = 0; i < QuestState.ModeNames.Length; i++)
            {
                var label = QuestState.ModeNames[i];
                var width = GameLook.ButtonWidth(label);

                if (GameLook.Button(new Rectangle(x, area.Y, width, ButtonHeight), label, QuestState.Mode == i))
                {
                    QuestState.Mode = i;
                    group = AllGroups;
                }

                x += width + 6;
            }

            var right = area.Right;

            var tracker = "Quadro na tela: " + (QuestState.Tracker ? "sim" : "não");
            var trackerWidth = GameLook.ButtonWidth(tracker);
            right -= trackerWidth;
            if (GameLook.Button(new Rectangle(right, area.Y, trackerWidth, ButtonHeight), tracker, QuestState.Tracker))
                QuestState.Tracker = !QuestState.Tracker;

            var toClaim = QuestState.ToClaim;
            if (toClaim > 0)
            {
                var claim = "Pegar todas (" + toClaim + ")";
                var claimWidth = GameLook.ButtonWidth(claim);
                right -= claimWidth + 6;

                if (GameLook.Button(new Rectangle(right, area.Y, claimWidth, ButtonHeight), claim, true))
                    Main.NewText("Missões: " + QuestState.ClaimAll() + " recompensas entregues. Veja aos seus pés.", 255, 231, 69);
            }

            return area.Y + ButtonHeight + 8;
        }

        private int DrawGroups(Rectangle area)
        {
            if (QuestState.Mode == QuestState.StoryOnly) return area.Y;

            var names = new List<string> { AllGroups, QuestList.Story };
            names.AddRange(QuestList.SideGroups);

            var x = area.X;
            var y = area.Y;
            const int height = 30;

            foreach (var name in names)
            {
                var width = GameLook.ButtonWidth(name, 0.8f) - 6;
                if (x + width > area.Right && x > area.X)
                {
                    x = area.X;
                    y += height + 6;
                }

                if (GameLook.Button(new Rectangle(x, y, width, height), name, group == name, true, 0.8f)) group = name;
                x += width + 6;
            }

            return y + height;
        }

        /// <summary>
        /// Works out again which quests to list when something changed.
        /// </summary>
        private void Refresh()
        {
            if (shownVersion == QuestState.Version && shownMode == QuestState.Mode && shownGroup == group) return;

            var groupChanged = shownGroup != group || shownMode != QuestState.Mode;

            shownVersion = QuestState.Version;
            shownMode = QuestState.Mode;
            shownGroup = group;
            shown.Clear();

            for (var i = 0; i < QuestList.All.Count; i++)
            {
                var quest = QuestList.All[i];
                if (!QuestState.Shows(quest)) continue;
                if (group != AllGroups && quest.Group != group) continue;

                shown.Add(i);
            }

            // In the free list, what is left to do comes first.
            if (QuestState.Mode == QuestState.Free)
                shown.Sort((left, right) =>
                {
                    var leftDone = QuestState.IsReached(QuestList.All[left]);
                    var rightDone = QuestState.IsReached(QuestList.All[right]);
                    return leftDone == rightDone ? left.CompareTo(right) : leftDone ? 1 : -1;
                });

            if (groupChanged) listTop = 0;

            if (!shown.Contains(picked))
            {
                var current = QuestState.Current;
                picked = current != null && shown.Contains(QuestList.All.IndexOf(current))
                    ? QuestList.All.IndexOf(current)
                    : shown.Count > 0 ? shown[0] : -1;

                detailScroll = 0;
            }
        }

        private void DrawList(Rectangle area, int wheelNotches)
        {
            GameLook.Panel(area, GameLook.Card * 0.6f, GameLook.Edge);

            var inside = new Rectangle(area.X + 8, area.Y + 8, area.Width - 16, area.Height - 16);
            var visible = Math.Max(1, inside.Height / RowHeight);
            var most = Math.Max(0, shown.Count - visible);

            if (wheelNotches != 0 && Gui.Contains(area)) listTop -= Math.Sign(wheelNotches) * 2;
            listTop = Math.Max(0, Math.Min(most, listTop));

            if (shown.Count == 0) GameLook.Say("Nenhuma missão aqui.", inside.X + 6, inside.Y + 6, GameLook.Gray, TextSize);

            var number = StoryNumbers();

            for (var line = 0; line < visible && listTop + line < shown.Count; line++)
            {
                var index = shown[listTop + line];
                DrawRow(index, number, new Rectangle(inside.X, inside.Y + line * RowHeight, inside.Width - 10, RowHeight - 4));
            }

            // A thin bar on the right, as in the game's lists.
            if (most > 0)
            {
                var track = new Rectangle(inside.Right - 6, inside.Y, 6, visible * RowHeight - 4);
                Gui.Fill(track, new Color(0, 0, 0, 120));

                var length = Math.Max(24, track.Height * visible / shown.Count);
                var thumbY = track.Y + (track.Height - length) * listTop / most;
                Gui.Fill(new Rectangle(track.X, thumbY, track.Width, length), GameLook.Soft * 0.8f);
            }
        }

        private static Dictionary<int, int> StoryNumbers()
        {
            var numbers = new Dictionary<int, int>();
            var number = 0;

            for (var i = 0; i < QuestList.All.Count; i++)
                if (QuestList.All[i].IsStory) numbers[i] = ++number;

            return numbers;
        }

        private void DrawRow(int index, Dictionary<int, int> numbers, Rectangle row)
        {
            var quest = QuestList.All[index];
            var on = index == picked;
            var hovered = Gui.Hover(row);

            GameLook.Panel(row, on || hovered ? GameLook.Hot : GameLook.Card, on ? GameLook.Gold : GameLook.Edge);

            GameLook.Icon(quest.Icon, new Rectangle(row.X + 8, row.Y + (row.Height - 28) / 2, 28, 28));

            string status;
            Color statusColor;
            Color nameColor;
            Status(quest, out status, out statusColor, out nameColor);

            var statusWidth = GameLook.Measure(status, 0.75f).X;
            GameLook.Say(status, row.Right - 10 - statusWidth, row.Y + (row.Height - GameLook.LineHeight(0.75f)) / 2f + 2,
                statusColor, 0.75f);

            var name = quest.Title;
            int number;
            if (QuestState.Mode != QuestState.Free && numbers.TryGetValue(index, out number)) name = number + ". " + name;

            var nameX = row.X + 44;
            var room = row.Right - 18 - statusWidth - nameX;
            GameLook.Say(GameLook.Fit(name, room, TextSize), nameX, row.Y + (row.Height - GameLook.LineHeight(TextSize)) / 2f + 2,
                nameColor, TextSize);

            if (Gui.Click(row) && picked != index)
            {
                picked = index;
                detailScroll = 0;
            }
        }

        private static void Status(Quest quest, out string text, out Color color, out Color name)
        {
            name = Color.White;

            if (QuestState.IsClaimed(quest))
            {
                text = "Concluída";
                color = GameLook.Good;
                name = GameLook.Gray;
            }
            else if (QuestState.CanClaim(quest))
            {
                text = "Recompensa!";
                color = GameLook.Gold;
                name = GameLook.Gold;
            }
            else if (QuestState.IsReached(quest))
            {
                text = "Feita";
                color = GameLook.Good;
            }
            else if (QuestState.WaitsFor(quest) != null)
            {
                text = "Bloqueada";
                color = GameLook.Gray;
                name = GameLook.Gray;
            }
            else if (quest.Count != null && QuestState.InWorld)
            {
                text = QuestState.Progress(quest) + "/" + quest.Target;
                color = GameLook.Soft;
            }
            else
            {
                text = "";
                color = GameLook.Soft;
            }
        }

        private void DrawDetails(Rectangle area, int wheelNotches)
        {
            GameLook.Panel(area, GameLook.Card * 0.6f, GameLook.Edge);

            if (picked < 0) return;

            var inside = new Rectangle(area.X + Inset, area.Y + Inset, area.Width - Inset * 2, area.Height - Inset * 2);
            var quest = QuestList.All[picked];

            var most = Math.Max(0, Place(quest, inside.X, 0, inside.Width, false) - inside.Height);
            if (wheelNotches != 0 && Gui.Contains(area)) detailScroll -= wheelNotches * WheelStep;
            detailScroll = MathHelper.Clamp(detailScroll, 0, most);

            Gui.BeginClip(inside);

            try
            {
                Place(quest, inside.X, inside.Y - (int) detailScroll, inside.Width, true);
            }
            finally
            {
                Gui.EndClip();
            }
        }

        /// <summary>
        /// Measures and, when asked to, draws one quest. Returns the height.
        /// </summary>
        private int Place(Quest quest, int x, int y, int width, bool draw)
        {
            var top = y;
            var slot = GameLook.SlotSize(1f);

            // The quest's picture in a slot, its name in the big lettering and where it stands.
            if (draw)
            {
                GameLook.Panel(new Rectangle(x, y, slot, slot), GameLook.Hot, GameLook.Edge);
                GameLook.Icon(quest.Icon, new Rectangle(x + 8, y + 8, slot - 16, slot - 16));
                GameLook.Title(GameLook.Fit(quest.Title, width - slot - 14, 0.6f), x + slot + 12, y + 2, GameLook.Gold);
            }

            string status;
            Color statusColor;
            Color nameColor;
            Status(quest, out status, out statusColor, out nameColor);

            var line = quest.Group + (status.Length > 0 ? "  -  " + status : "");
            if (draw) GameLook.Say(line, x + slot + 12, y + GameLook.TitleHeight() + 6, statusColor == GameLook.Soft ? GameLook.Gray : statusColor, 0.8f);

            y += slot + 14;

            y += Heading("Objetivo", x, y, draw);
            y += GameLook.Paragraph(quest.Goal, x, y, width, draw, Color.White, TextSize);

            if (quest.Count != null && QuestState.InWorld)
            {
                var done = QuestState.Progress(quest);
                y += 8;
                if (draw) GameLook.Progress(new Rectangle(x, y, width, 22), done / (float) Math.Max(1, quest.Target));
                y += 22;

                var count = done + " de " + quest.Target;
                if (draw) GameLook.Say(count, x + width - GameLook.Measure(count, 0.8f).X, y + 4, GameLook.Soft, 0.8f);
                y += GameLook.LineHeight(0.8f) + 6;
            }

            var waits = QuestState.WaitsFor(quest);
            if (waits != null)
                y += 6 + GameLook.Paragraph("Na história, esta vem depois de: " + waits.Title + ".", x, y + 6, width, draw,
                    GameLook.Warn, 0.8f);

            y += 14;
            y += Heading("Dica", x, y, draw);
            y += GameLook.Paragraph(quest.Hint, x, y, width, draw, GameLook.Soft, TextSize);

            if (QuestState.Rewards)
            {
                y += 14;
                y += Heading("Recompensa", x, y, draw);
                y += Rewards(quest, x, y, width, draw);
            }

            y += 12;
            y += Buttons(quest, x, y, width, draw);

            return y - top;
        }

        private static int Heading(string text, int x, int y, bool draw)
        {
            if (draw) GameLook.Say(text, x, y, GameLook.Gold, 0.95f);
            return GameLook.LineHeight(0.95f) + 6;
        }

        /// <summary>
        /// The reward in chest slots. Clicking one opens it in the guide's recipes.
        /// </summary>
        private int Rewards(Quest quest, int x, int y, int width, bool draw)
        {
            var size = GameLook.SlotSize(SlotScale);
            var columns = Math.Max(1, (width + 6) / (size + 6));
            var count = quest.Reward.Length / 2;

            for (var i = 0; i < count && draw; i++)
            {
                var slotX = x + i % columns * (size + 6);
                var slotY = y + i / columns * (size + 6);

                if (GameLook.Slot(quest.Reward[i * 2], quest.Reward[i * 2 + 1], slotX, slotY, SlotScale))
                {
                    // The recipe opens in the menu's guide, in place of this window.
                    QuestWindow.Close();
                    GuideView.Instance.OpenRecipe(quest.Reward[i * 2]);
                    Panel.Request(RecipeView.TabId);
                }
            }

            return (count + columns - 1) / columns * (size + 6);
        }

        private static int Buttons(Quest quest, int x, int y, int width, bool draw)
        {
            if (!QuestState.InWorld)
                return GameLook.Paragraph("Entre num mundo para fazer as missões.", x, y, width, draw, GameLook.Gray, 0.8f);

            var top = y;

            if (!QuestState.Rewards)
            {
                if (QuestState.IsReached(quest)) y += GameLook.Paragraph("Missão feita!", x, y, width, draw, GameLook.Good, 0.85f);
            }
            else if (QuestState.IsClaimed(quest))
            {
                y += GameLook.Paragraph("Recompensa já pega.", x, y, width, draw, GameLook.Good, 0.8f);
            }
            else
            {
                var label = "Pegar recompensa";
                var buttonWidth = Math.Min(width, GameLook.ButtonWidth(label, 0.9f) + 20);

                if (draw && GameLook.Button(new Rectangle(x, y, buttonWidth, 40), label, QuestState.CanClaim(quest),
                        QuestState.CanClaim(quest), 0.9f) && QuestState.Claim(quest))
                    Main.NewText("Missões: recompensa entregue. Veja aos seus pés.", 255, 231, 69);

                y += 40;
            }

            if (!QuestState.IsReached(quest))
            {
                var following = QuestState.IsFollowed(quest);
                var label = following ? "Parar de acompanhar" : "Acompanhar na tela";
                var buttonWidth = Math.Min(width, GameLook.ButtonWidth(label, 0.85f) + 20);

                y += 8;
                if (draw && GameLook.Button(new Rectangle(x, y, buttonWidth, 36), label, following))
                    QuestState.Follow(following ? null : quest);

                y += 36;
            }

            return y - top;
        }

        #endregion
    }

    /// <summary>
    /// The quests in a window of their own, over the game like the Bestiary, opened from a slot beside the hotbar.
    /// </summary>
    public static class QuestWindow
    {
        /// <summary>
        /// The item drawn in the slot beside the hotbar.
        /// </summary>
        private const int ButtonIcon = ItemID.Book;

        private const float ButtonScale = 0.75f;

        private static Rectangle area;
        private static int wheelNotches;

        public static bool IsOpen { get; private set; }

        /// <summary>
        /// Whether the inventory was open on the last frame drawn, to put it back after Esc.
        /// </summary>
        private static bool inventoryBefore;


        public static void Open()
        {
            if (IsOpen) return;

            IsOpen = true;
            StorageWindow.Close(false);
            SoundEngine.PlaySound(SoundID.MenuOpen);
        }

        public static void Close()
        {
            if (!IsOpen) return;

            IsOpen = false;
            area = Rectangle.Empty;
            SoundEngine.PlaySound(SoundID.MenuClose);
        }

        public static void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        /// <summary>
        /// Takes the wheel while the mouse is over the window, so that it scrolls the quests and not the hotbar.
        /// Called at the start of the player's update.
        /// </summary>
        public static void TakeScrollWheel()
        {
            if (!IsOpen || !area.Contains(Main.mouseX, Main.mouseY))
            {
                wheelNotches = 0;
                return;
            }

            wheelNotches = PlayerInput.ScrollWheelDelta / 120;
            PlayerInput.ScrollWheelDelta = 0;
            PlayerInput.ScrollWheelDeltaForUI = 0;
        }

        /// <summary>
        /// Draws the slot beside the hotbar and, when open, the window. Not while the menu is open, which has the
        /// screen then.
        /// </summary>
        public static void Draw(bool menuOpen)
        {
            if (Main.gameMenu || Main.dedServ || !QuestState.InWorld)
            {
                IsOpen = false;
                return;
            }

            if (menuOpen || Main.hideUI || Main.mapFullscreen || Main.ingameOptionsWindow) return;

            Gui.BeginFrame("missoes");

            try
            {
                DrawSlot();

                // Esc closes the window. The game also opens or closes the inventory with it, which is put back.
                var escape = Main.keyState.IsKeyDown(Keys.Escape) && !Main.oldKeyState.IsKeyDown(Keys.Escape);
                if (IsOpen && escape && !Main.drawingPlayerChat && !Main.editSign && !Main.editChest)
                {
                    Close();
                    Main.playerInventory = inventoryBefore;
                }

                inventoryBefore = Main.playerInventory;

                if (IsOpen)
                {
                    // The Zênite's look has room for more, so nothing is cut.
                    var zenite = Game.GameHud.On;
                    var width = Math.Min(zenite ? 1280 : 1100, Main.screenWidth - 60);
                    var height = Math.Min(zenite ? 900 : 720, Main.screenHeight - (zenite ? 60 : 150));
                    area = new Rectangle((Main.screenWidth - width) / 2, Math.Max(90, (Main.screenHeight - height) / 2),
                        width, height);

                    if (area.Contains(Main.mouseX, Main.mouseY)) Main.LocalPlayer.mouseInterface = true;

                    QuestView.Instance.Draw(area, wheelNotches);
                    wheelNotches = 0;
                }
            }
            finally
            {
                Gui.EndFrame();
            }
        }

        /// <summary>
        /// A slot just after the tenth of the hotbar, the way the game draws the hotbar with the inventory closed.
        /// </summary>
        private static void DrawSlot()
        {
            var player = Main.LocalPlayer;
            if (Main.playerInventory || player.ghost || player.spectating >= 0) return;

            // The bar of the tool for marking areas takes the bottom of the screen, where the button sits.
            var tool = PluginLoader.Loader.GetPlugin("EasyBuild") as IAreaTool;
            if (tool != null && tool.Work != AreaWork.None) return;

            var slot = TextureAssets.InventoryBack.Width();
            var x = 20;
            for (var i = 0; i < 10; i++) x += (int) (slot * Main.hotbarScale[i]) + 4;

            // An item held from beyond the hotbar is drawn in one more slot there.
            if ((player.selectedItemState.HasActiveOverride || player.selectedItem >= 10) && player.selectedItem != 58 &&
                !player.HeldItem.IsAir)
                x += slot + 4;

            var size = (int) (slot * ButtonScale);
            var y = (int) (20f + 22f * (1f - ButtonScale));
            var box = new Rectangle(x, y, size, size);

            // With the Zênite's HUD the hotbar is at the bottom, and the button sits over its left end.
            if (Game.GameHud.On && Game.GameHud.HotbarArea.Width > 0)
                box = new Rectangle(Game.GameHud.HotbarArea.X, Game.GameHud.HotbarArea.Y - size - 8, size, size);

            var toClaim = QuestState.ToClaim;
            var tip = toClaim > 0 ? "Missões (" + toClaim + (toClaim == 1 ? " recompensa)" : " recompensas)") : "Missões";

            // A button like the game's own, not a slot: it should not pass for an item in the hotbar.
            var clicked = GameLook.IconButton(ButtonIcon, box, tip, IsOpen);

            // A golden mark while a reward waits, as the game marks something new.
            if (toClaim > 0) GameLook.Say("!", box.Right - 10, box.Y - 4, GameLook.Gold, 1f);

            if (clicked) Toggle();
        }

    }

    /// <summary>
    /// The quest being followed, over the game, on the left, in a panel like the game's.
    /// </summary>
    public static class QuestTracker
    {
        private const int Width = 290;
        private const float TextSize = 0.8f;

        public static void Draw(Rectangle window)
        {
            if (!QuestState.Tracker || !QuestState.InWorld || QuestWindow.IsOpen || Main.hideUI || Main.mapFullscreen ||
                Main.playerInventory)
                return;

            var quest = QuestState.Current;
            var toClaim = QuestState.ToClaim;
            if (quest == null && toClaim == 0) return;

            var step = GameLook.LineHeight(TextSize);
            var inner = Width - 24;
            var goal = quest == null ? new List<string>() : GameLook.Wrap(quest.Goal, inner, TextSize);

            var height = 14 + GameLook.LineHeight(0.9f) + 4;
            if (quest != null) height += GameLook.LineHeight(0.85f) + goal.Count * step + (quest.Count != null ? 22 : 0);
            if (toClaim > 0) height += step + 4;
            height += 10;

            if (Game.GameHud.On)
            {
                var counted = quest != null && quest.Count != null;
                Game.GameHud.QuestCard(quest == null ? null : quest.Title, quest == null ? null : quest.Goal,
                    counted ? QuestState.Progress(quest) : 0, quest == null ? 0 : quest.Target, counted, toClaim);
                return;
            }

            var box = new Rectangle(16, Math.Max(260, Main.screenHeight / 2 - height / 2), Width, height);
            if (box.Intersects(window)) return;

            GameLook.Panel(box, GameLook.Back, GameLook.Edge);

            var x = box.X + 12;
            var y = box.Y + 10;

            GameLook.Say("Missão", x, y, GameLook.Gold, 0.9f);
            y += GameLook.LineHeight(0.9f) + 4;

            if (quest != null)
            {
                GameLook.Say(GameLook.Fit(quest.Title, inner, 0.85f), x, y, Color.White, 0.85f);
                y += GameLook.LineHeight(0.85f);

                foreach (var line in goal)
                {
                    GameLook.Say(line, x, y, GameLook.Soft, TextSize);
                    y += step;
                }

                if (quest.Count != null)
                {
                    var done = QuestState.Progress(quest);
                    GameLook.Progress(new Rectangle(x, y + 4, inner - 60, 16), done / (float) Math.Max(1, quest.Target));
                    GameLook.Say(done + "/" + quest.Target, x + inner - 52, y + 2, GameLook.Soft, 0.75f);
                    y += 22;
                }
            }

            if (toClaim > 0)
                GameLook.Say(toClaim == 1 ? "1 recompensa para pegar em Missões" : toClaim + " recompensas para pegar em Missões",
                    x, y + 4, GameLook.Gold, 0.75f);
        }
    }
}
