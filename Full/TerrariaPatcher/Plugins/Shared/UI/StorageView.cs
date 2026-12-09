using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.UI;
using TranscendPlugins.Shared.Storage;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// Everything the Pilha Rápida shows: two buttons beside the game's own in the open inventory, the window that
    /// keeps chests for kinds of item, picking chests out in the world, and the label over each kept chest.
    /// </summary>
    public static class StorageView
    {
        private const string Plugin = "ChestStacker";

        /// <summary>
        /// Draws all of it. Not while the menu is open, which has the screen then.
        /// </summary>
        public static void Draw(bool menuOpen)
        {
            if (Main.gameMenu || Main.dedServ)
            {
                StorageWindow.Close(false);
                ChestPicker.Cancel(false);
                return;
            }

            if (Main.hideUI || Main.mapFullscreen || Main.ingameOptionsWindow) return;

            ChestLabels.Draw();
            if (menuOpen) return;

            Gui.BeginFrame("pilha");

            try
            {
                if (ChestPicker.IsActive) ChestPicker.Draw();
                else
                {
                    InventoryButtons.Draw();
                    if (StorageWindow.IsOpen) StorageWindow.Draw();
                }
            }
            finally
            {
                Gui.EndFrame();
            }
        }

        /// <summary>
        /// Hands a request to the plugin, which does the putting away so that only one copy of it ever runs.
        /// </summary>
        public static void Ask(params string[] args)
        {
            var plugin = Loader.GetPlugin(Plugin) as IPluginChatCommand;
            if (plugin != null) plugin.OnChatCommand("pilharapida", args);
        }

        /// <summary>
        /// Whether the full version's automatic putting away is on, and switching it.
        /// </summary>
        public static bool Automatic
        {
            get
            {
                var plugin = Loader.GetPlugin(Plugin);
                var setting = plugin == null ? null : plugin.GetSetting("AutoDeposit");
                return setting != null && setting.Serialize() == "true";
            }
            set
            {
                var plugin = Loader.GetPlugin(Plugin);
                var setting = plugin == null ? null : plugin.GetSetting("AutoDeposit");
                if (setting != null) setting.SetFrom(value ? "true" : "false");
            }
        }

        public static bool HasAutomatic
        {
            get
            {
                var plugin = Loader.GetPlugin(Plugin);
                return plugin != null && plugin.GetSetting("AutoDeposit") != null;
            }
        }

        /// <summary>
        /// The blocks a chest covers, in screen terms.
        /// </summary>
        public static Rectangle OnScreen(Point chest)
        {
            var width = 2;
            if (WorldGen.InWorld(chest.X, chest.Y) && Main.tile[chest.X, chest.Y] != null &&
                TileID.Sets.BasicDresser[Main.tile[chest.X, chest.Y].type]) width = 3;

            var topLeft = ToScreen(new Vector2(chest.X * 16, chest.Y * 16));
            var bottomRight = ToScreen(new Vector2((chest.X + width) * 16, (chest.Y + 2) * 16));

            return new Rectangle((int) topLeft.X, (int) topLeft.Y, (int) (bottomRight.X - topLeft.X),
                (int) (bottomRight.Y - topLeft.Y));
        }

        /// <summary>
        /// A place in the world as it shows in the interface, with the game's zoom and the interface's scale.
        /// </summary>
        public static Vector2 ToScreen(Vector2 world)

        {
            var screen = Vector2.Transform(world - Main.screenPosition, Main.GameViewMatrix.ZoomMatrix);
            return screen / Main.UIScale;
        }

        /// <summary>
        /// The block under the mouse, worked out the same way back, so it matches what is drawn at any zoom.
        /// </summary>
        public static Point MouseTile()
        {
            return MouseTileAt(new Vector2(Main.mouseX, Main.mouseY));
        }

        /// <summary>
        /// The block under a point of the interface.
        /// </summary>
        public static Point MouseTileAt(Vector2 point)
        {
            var screen = point * Main.UIScale;

            var world = Vector2.Transform(screen, Matrix.Invert(Main.GameViewMatrix.ZoomMatrix)) + Main.screenPosition;
            return new Point((int) Math.Floor(world.X / 16f), (int) Math.Floor(world.Y / 16f));
        }

        /// <summary>
        /// A little picture of a kind: a slot in its colour with its item in it.
        /// </summary>
        public static void Badge(StorageCategory category, Rectangle area)
        {
            GameLook.Panel(area, category.Color * 0.85f, GameLook.Edge);
            GameLook.Icon(category.Icon, new Rectangle(area.X + 4, area.Y + 4, area.Width - 8, area.Height - 8));
        }
    }

    /// <summary>
    /// [Configurar] and [Depositar], left of the trash under the last row of the open inventory, lined up with the
    /// inventory's columns, drawn as the game draws its own buttons there.
    /// </summary>
    internal static class InventoryButtons
    {
        /// <summary>
        /// Where the game puts its trash slot, and how far apart it puts the inventory's columns.
        /// </summary>
        private const int TrashX = 448;
        private const int TrashY = 258;
        private const float Scale = 0.85f;
        private const float Column = 56f * Scale;

        public static void Draw()
        {
            var player = Main.LocalPlayer;
            if (!Main.playerInventory || player.chest != -1 || Main.npcShop != 0 || Main.InReforgeMenu ||
                Main.InGuideCraftMenu || player.ghost) return;

            var size = (int) (TextureAssets.InventoryBack.Width() * Scale);
            var depositX = (int) (TrashX - Column);
            var configureX = (int) (TrashX - Column * 2);
            var deposit = new Rectangle(depositX, TrashY, size, size);
            var configure = new Rectangle(configureX, TrashY, size, size);

            // The Zênite's inventory keeps them in the backpack's header.
            if (Game.GameInventory.Showing && Game.GameInventory.StorageButtons.Length == 2)
            {
                deposit = Game.GameInventory.StorageButtons[0];
                configure = Game.GameInventory.StorageButtons[1];
            }

            if (GameLook.IconButton(ItemID.Chest, deposit,
                    "Depositar: guarda os itens nos baús de cada categoria"))
                StorageView.Ask("depositar");

            if (GameLook.IconButton(ItemID.Sign, configure,
                    "Configurar a Pilha Rápida: escolha os baús de cada categoria"))
                StorageWindow.Toggle();
        }
    }

    /// <summary>
    /// The window that keeps chests for kinds of item, in the look of the quests window.
    /// </summary>
    public static class StorageWindow
    {
        private const int Inset = 14;
        private const int RowHeight = 40;
        private const int WheelStep = 60;

        private static Rectangle area;
        private static int wheelNotches;
        private static int picked = 1;
        private static float scroll;
        private static int clearArmed = -1;

        public static bool IsOpen { get; private set; }

        public static void Open()
        {
            if (IsOpen) return;

            IsOpen = true;
            QuestWindow.Close();

            // The window takes the middle of the screen, so the inventory is put away rather than left under it.
            Main.playerInventory = false;

            SoundEngine.PlaySound(SoundID.MenuOpen);
        }

        public static void Close(bool sound = true)
        {
            if (!IsOpen) return;

            IsOpen = false;
            area = Rectangle.Empty;
            if (sound) SoundEngine.PlaySound(SoundID.MenuClose);
        }

        public static void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        /// <summary>
        /// Opens on a kind, for coming back from picking chests.
        /// </summary>
        public static void Show(int kind)
        {
            picked = kind;
            IsOpen = true;
        }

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

        public static void Draw()
        {
            // Opening the inventory again, with its key or Esc, is taken as leaving the window.
            if (Main.playerInventory)
            {
                Close();
                return;
            }

            var width = Math.Min(980, Main.screenWidth - 60);

            var height = Math.Min(680, Main.screenHeight - 150);
            area = new Rectangle((Main.screenWidth - width) / 2, Math.Max(90, (Main.screenHeight - height) / 2), width, height);

            if (area.Contains(Main.mouseX, Main.mouseY)) Main.LocalPlayer.mouseInterface = true;

            GameLook.Panel(area, GameLook.Back, GameLook.Edge);

            var inside = new Rectangle(area.X + Inset, area.Y + Inset, area.Width - Inset * 2, area.Height - Inset * 2);

            GameLook.Title("Pilha Rápida", inside.X + 4, inside.Y, GameLook.Gold, 0.8f);
            if (GameLook.Button(new Rectangle(inside.Right - 40, inside.Y, 40, 36), "X")) Close();

            var buttonsRight = inside.Right - 52;

            // The full version's automatic putting away, switched from here.
            if (StorageView.HasAutomatic)
            {
                var label = "Depósito automático: " + (StorageView.Automatic ? "ligado" : "desligado");
                var buttonWidth = GameLook.ButtonWidth(label);
                if (GameLook.Button(new Rectangle(buttonsRight - buttonWidth, inside.Y, buttonWidth, 36), label,
                        StorageView.Automatic))
                    StorageView.Automatic = !StorageView.Automatic;
            }

            var top = inside.Y + 50;

            var listWidth = Math.Max(300, Math.Min(380, inside.Width * 40 / 100));
            var list = new Rectangle(inside.X, top, listWidth, inside.Bottom - top);
            var details = new Rectangle(list.Right + 10, top, inside.Right - list.Right - 10, inside.Bottom - top);

            DrawList(list);
            DrawDetails(details);
            wheelNotches = 0;
        }

        private static void DrawList(Rectangle list)
        {
            GameLook.Panel(list, GameLook.Card * 0.6f, GameLook.Edge);

            var row = RowHeight;
            var room = (list.Height - 16) / StorageCategories.All.Length;
            if (room < row) row = Math.Max(30, room);

            for (var i = 0; i < StorageCategories.All.Length; i++)
            {
                var category = StorageCategories.All[i];
                var box = new Rectangle(list.X + 8, list.Y + 8 + i * row, list.Width - 16, row - 4);
                var on = category.Number == picked;
                var hovered = Gui.Hover(box);

                GameLook.Panel(box, on || hovered ? GameLook.Hot : GameLook.Card, on ? category.Color : GameLook.Edge);
                StorageView.Badge(category, new Rectangle(box.X + 5, box.Y + (box.Height - 28) / 2, 28, 28));

                var count = ChestLinks.Count(category.Number);
                var countText = count == 0 ? "sem baú" : count == 1 ? "1 baú" : count + " baús";
                var countWidth = GameLook.Measure(countText, 0.75f).X;
                GameLook.Say(countText, box.Right - 10 - countWidth, box.Y + (box.Height - GameLook.LineHeight(0.75f)) / 2f + 2,
                    count == 0 ? GameLook.Gray : GameLook.Soft, 0.75f);

                var name = category.Number + ". " + category.Name;
                GameLook.Say(GameLook.Fit(name, box.Width - 50 - countWidth, 0.85f), box.X + 40,
                    box.Y + (box.Height - GameLook.LineHeight(0.85f)) / 2f + 2, on ? category.Color : Color.White, 0.85f);

                if (Gui.Click(box) && picked != category.Number)
                {
                    picked = category.Number;
                    scroll = 0;
                    clearArmed = -1;
                }
            }
        }

        private static void DrawDetails(Rectangle details)
        {
            GameLook.Panel(details, GameLook.Card * 0.6f, GameLook.Edge);

            var category = StorageCategories.Get(picked);
            if (category == null) return;

            var inside = new Rectangle(details.X + Inset, details.Y + Inset, details.Width - Inset * 2, details.Height - Inset * 2);

            var most = Math.Max(0, Place(category, inside.X, 0, inside.Width, false) - inside.Height);
            if (wheelNotches != 0 && Gui.Contains(details)) scroll -= wheelNotches * WheelStep;
            scroll = MathHelper.Clamp(scroll, 0, most);

            Gui.BeginClip(inside);

            try
            {
                Place(category, inside.X, inside.Y - (int) scroll, inside.Width, true);
            }
            finally
            {
                Gui.EndClip();
            }
        }

        private static int Place(StorageCategory category, int x, int y, int width, bool draw)
        {
            var top = y;
            var slot = GameLook.SlotSize(1f);

            if (draw)
            {
                StorageView.Badge(category, new Rectangle(x, y, slot, slot));
                GameLook.Title(GameLook.Fit(category.Name, width - slot - 14, 0.6f), x + slot + 12, y + 2, category.Color);
            }

            var chests = ChestLinks.ChestsFor(category.Number);
            var count = chests.Count == 0 ? "Nenhum baú ainda." : chests.Count == 1 ? "1 baú." : chests.Count + " baús.";
            if (draw) GameLook.Say("Categoria " + category.Number + "  -  " + count, x + slot + 12, y + GameLook.TitleHeight() + 6,
                GameLook.Soft, 0.8f);

            y += slot + 14;
            y += GameLook.Paragraph(category.About, x, y, width, draw, Color.White, 0.85f);
            y += 14;

            const int buttonHeight = 38;
            var pick = "Selecionar baús";
            var pickWidth = GameLook.ButtonWidth(pick, 0.9f) + 20;

            if (draw && GameLook.Button(new Rectangle(x, y, pickWidth, buttonHeight), pick, true, true, 0.9f))
            {
                Close(false);
                ChestPicker.Start(category.Number);
            }

            if (chests.Count > 0)
            {
                var clear = clearArmed == category.Number ? "Clique de novo para limpar" : "Limpar categoria";
                var clearWidth = GameLook.ButtonWidth(clear, 0.85f) + 10;

                if (draw && GameLook.Button(new Rectangle(x + pickWidth + 10, y, clearWidth, buttonHeight), clear,
                        clearArmed == category.Number))
                {
                    if (clearArmed == category.Number)
                    {
                        ChestLinks.Clear(category.Number);
                        clearArmed = -1;
                        Main.NewText("Pilha Rápida: " + category.Name + " ficou sem baús.", 170, 170, 170);
                    }
                    else
                    {
                        clearArmed = category.Number;
                    }
                }
            }

            y += buttonHeight + 16;

            if (chests.Count == 0)
            {
                y += GameLook.Paragraph("Clique em Selecionar baús e depois nos baús do mundo que vão guardar esta categoria.",
                    x, y, width, draw, GameLook.Gray, 0.8f);
                return y - top;
            }

            y += Heading("Baús desta categoria", x, y, draw);

            var player = Main.LocalPlayer;
            for (var i = 0; i < chests.Count; i++)
            {
                var chest = chests[i];
                var far = (int) Math.Round(Vector2.Distance(player.Center / 16f, new Vector2(chest.X + 1, chest.Y + 1)));
                var text = (i + 1) + ". Baú em " + chest.X + ", " + chest.Y + "  (a " + far + " blocos)";

                if (draw)
                {
                    GameLook.Say(GameLook.Fit(text, width - 90, 0.8f), x, y + 6, Color.White, 0.8f);
                    if (GameLook.Button(new Rectangle(x + width - 76, y, 76, 30), "Tirar", false, true, 0.8f))
                        ChestLinks.Remove(chest);
                }

                y += 36;
            }

            return y - top;
        }

        private static int Heading(string text, int x, int y, bool draw)
        {
            if (draw) GameLook.Say(text, x, y, GameLook.Gold, 0.95f);
            return GameLook.LineHeight(0.95f) + 6;
        }
    }

    /// <summary>
    /// Picking chests out in the world for one kind, which is always chosen first. A click marks a chest and another
    /// unmarks it; confirming keeps them, and Escape or Cancelar leaves everything as it was.
    /// </summary>
    public static class ChestPicker
    {
        private static readonly HashSet<Point> marked = new HashSet<Point>();
        private static int kind;
        private static bool asking;

        /// <summary>
        /// The inventory is closed while picking, so the world is clear to click and nothing sits under the bar, and
        /// opened again after.
        /// </summary>
        private static bool inventoryWasOpen;

        private static void Finish()
        {
            kind = StorageCategories.None;
            marked.Clear();
            asking = false;

            if (inventoryWasOpen) Main.playerInventory = true;
            inventoryWasOpen = false;
        }

        public static bool IsActive
        {
            get { return kind != StorageCategories.None; }
        }

        public static bool IsMarked(Point chest)
        {
            return IsActive && marked.Contains(chest);
        }

        public static IEnumerable<Point> Marked
        {
            get { return marked; }
        }

        public static int Kind
        {
            get { return kind; }
        }

        public static void Start(int category)
        {
            kind = category;
            asking = false;
            marked.Clear();
            foreach (var chest in ChestLinks.ChestsFor(category)) marked.Add(chest);

            inventoryWasOpen = Main.playerInventory;
            Main.playerInventory = false;

            SoundEngine.PlaySound(SoundID.MenuOpen);
        }

        public static void Cancel(bool backToWindow)
        {
            if (!IsActive) return;

            var was = kind;
            Finish();

            if (backToWindow)
            {
                SoundEngine.PlaySound(SoundID.MenuClose);
                StorageWindow.Show(was);
            }
        }

        private static void Confirm(bool takeOthers)
        {
            var keep = new List<Point>();

            foreach (var chest in marked)
            {
                var other = ChestLinks.KindOf(chest);
                if (other != StorageCategories.None && other != kind && !takeOthers) continue;

                keep.Add(chest);
            }

            ChestLinks.SetChests(kind, keep);

            var category = StorageCategories.Get(kind);
            Main.NewText("Pilha Rápida: " + category.Name + " agora tem " + (keep.Count == 1 ? "1 baú." : keep.Count + " baús."),
                category.Color.R, category.Color.G, category.Color.B);

            var was = kind;
            Finish();
            StorageWindow.Show(was);
        }

        /// <summary>
        /// The marked chests kept now for another kind, which only change over once the player says so.
        /// </summary>
        private static List<string> TakenByOthers()
        {
            var names = new List<string>();

            foreach (var chest in marked)
            {
                var other = ChestLinks.KindOf(chest);
                if (other == StorageCategories.None || other == kind) continue;

                var name = StorageCategories.Get(other).Name;
                if (!names.Contains(name)) names.Add(name);
            }

            return names;
        }

        private static int CountTaken()
        {
            var count = 0;
            foreach (var chest in marked)
            {
                var other = ChestLinks.KindOf(chest);
                if (other != StorageCategories.None && other != kind) count++;
            }

            return count;
        }

        public static void Draw()
        {
            var player = Main.LocalPlayer;
            var category = StorageCategories.Get(kind);

            if (Main.keyState.IsKeyDown(Keys.Escape) && !Main.oldKeyState.IsKeyDown(Keys.Escape))
            {
                Cancel(true);
                return;
            }

            // The inventory stays shut until the picking is over.
            Main.playerInventory = false;

            // The bar at the top says what is being picked, with the buttons to finish.
            var bar = new Rectangle(Main.screenWidth / 2 - 330, 110, 660, asking ? 150 : 104);
            GameLook.Panel(bar, GameLook.Back, category.Color);
            StorageView.Badge(category, new Rectangle(bar.X + 14, bar.Y + 14, 44, 44));

            GameLook.Say("Selecionando baús para: " + category.Name, bar.X + 70, bar.Y + 14, category.Color, 0.95f);
            GameLook.Say("Clique num baú para marcar ou desmarcar. Marcados: " + marked.Count + ".   Esc cancela.",
                bar.X + 70, bar.Y + 40, GameLook.Soft, 0.78f);

            var onBar = bar.Contains(Main.mouseX, Main.mouseY);

            if (!asking)
            {
                if (GameLook.Button(new Rectangle(bar.Right - 250, bar.Bottom - 44, 120, 34), "Confirmar", true))
                {
                    if (CountTaken() > 0) asking = true;
                    else Confirm(false);
                }

                if (GameLook.Button(new Rectangle(bar.Right - 124, bar.Bottom - 44, 110, 34), "Cancelar"))
                {
                    Cancel(true);
                    return;
                }
            }
            else
            {
                GameLook.Say(CountTaken() + " dos marcados já são de: " + string.Join(", ", TakenByOthers()) + ". Trocar para " +
                             category.Name + "?", bar.X + 70, bar.Y + 66, GameLook.Warn, 0.78f);

                if (GameLook.Button(new Rectangle(bar.X + 70, bar.Bottom - 44, 110, 34), "Trocar", true)) Confirm(true);
                if (GameLook.Button(new Rectangle(bar.X + 186, bar.Bottom - 44, 190, 34), "Manter onde estão")) Confirm(false);
                if (GameLook.Button(new Rectangle(bar.X + 382, bar.Bottom - 44, 90, 34), "Voltar")) asking = false;
            }

            if (onBar || asking) return;

            // Over the world, the click is the picker's alone.
            player.mouseInterface = true;
            player.cursorItemIconEnabled = false;

            var tile = StorageView.MouseTile();
            var chest = ChestLinks.ChestAt(tile.X, tile.Y);
            if (!chest.HasValue) return;

            var box = StorageView.OnScreen(chest.Value);
            Gui.Border(box, category.Color, 2);

            var other = ChestLinks.KindOf(chest.Value);
            Main.instance.MouseText(marked.Contains(chest.Value)
                ? "Clique para desmarcar"
                : other != StorageCategories.None && other != kind
                    ? "Já é de " + StorageCategories.Get(other).Name + ". Clique para marcar"
                    : "Clique para marcar");

            if (!Main.mouseLeft || !Main.mouseLeftRelease) return;

            Main.mouseLeftRelease = false;

            if (!marked.Remove(chest.Value)) marked.Add(chest.Value);
            SoundEngine.PlaySound(SoundID.MenuTick);
        }
    }

    /// <summary>
    /// A label over each kept chest on the screen, with the colour, the picture and the name of its kind.
    /// </summary>
    internal static class ChestLabels
    {
        private const float TextSize = 0.7f;

        public static void Draw()
        {
            // They are drawn on top of the game's windows, so they stay out of the way while any of them is open:
            // the inventory, the crafting window with it, the Bestiary and the like, the quests, a resident's chat,
            // a sign and the settings. Picking chests closes the inventory, so they are always there then.

            var player = Main.LocalPlayer;
            var covered = Main.playerInventory || Main.InGameUI.CurrentState != null || QuestWindow.IsOpen ||
                          player.talkNPC != -1 || !string.IsNullOrEmpty(Main.npcChatText) || player.sign != -1 ||
                          Main.editSign || Main.editChest || Main.ingameOptionsWindow;


            if (!covered)
                foreach (var pair in ChestLinks.All())
                    DrawOne(pair.Key, StorageCategories.Get(pair.Value));


            if (!ChestPicker.IsActive) return;

            var picking = StorageCategories.Get(ChestPicker.Kind);

            // While picking, what is marked shows in the colour of the kind being picked.
            foreach (var pair in ChestLinks.All())
                if (!ChestPicker.IsMarked(pair.Key) && pair.Value == ChestPicker.Kind)
                    Gui.Border(StorageView.OnScreen(pair.Key), GameLook.Gray, 1);

            MarkedOutlines(picking);
        }

        private static void MarkedOutlines(StorageCategory picking)
        {
            var screen = new Rectangle(0, 0, Main.screenWidth, Main.screenHeight);

            foreach (var chest in ChestPicker.Marked)
            {
                var box = StorageView.OnScreen(chest);
                if (!box.Intersects(screen)) continue;

                Gui.Fill(box, picking.Color * 0.25f);
                Gui.Border(box, picking.Color, 2);
            }
        }

        private static void DrawOne(Point chest, StorageCategory category)
        {
            if (category == null) return;

            var box = StorageView.OnScreen(chest);
            if (box.Right < 0 || box.Bottom < 0 || box.X > Main.screenWidth || box.Y > Main.screenHeight) return;

            // Only the picture of the kind, no wider than the chest, so that chests side by side never overlap. Its
            // name shows while the mouse is over the chest.
            var size = Math.Max(16, Math.Min(26, box.Width - 6));
            var badge = new Rectangle(box.X + (box.Width - size) / 2, box.Y - size - 3, size, size);

            if (Gui.Zenite)
            {
                // The look of the Zênite's game screens: a round badge in the kind's colour with a point to its chest,
                // and the name in a pill over it while the mouse is there.
                badge.Inflate(2, 2);
                badge.Y -= 4;
                Game.Paint.Box(badge, Game.Paint.Back * 0.92f, category.Color, badge.Width / 2);
                for (var row = 0; row < 4; row++)
                    Game.Paint.Rect(new Rectangle(badge.Center.X - 3 + row, badge.Bottom + row, 7 - row * 2, 1), category.Color);
                GameLook.Icon(category.Icon, new Rectangle(badge.X + 4, badge.Y + 4, badge.Width - 8, badge.Height - 8));

                if (!box.Contains(Main.mouseX, Main.mouseY) && !badge.Contains(Main.mouseX, Main.mouseY)) return;

                Corners(box, category.Color);
                var label = category.Name;
                var width = (int) Game.Paint.Measure(label, 0.72f).X + 24;
                var pill = new Rectangle(box.Center.X - width / 2, badge.Y - 32, width, 28);
                Game.Paint.Box(pill, Game.Paint.Back * 0.95f, category.Color, 14);
                Game.Paint.TextCentered(label, pill.Center.X, pill.Center.Y, Color.White, 0.72f);
                return;
            }

            Gui.Fill(badge, new Color(10, 14, 30) * 0.75f);
            Gui.Border(badge, category.Color, 1);
            GameLook.Icon(category.Icon, new Rectangle(badge.X + 2, badge.Y + 2, size - 4, size - 4));

            if (!box.Contains(Main.mouseX, Main.mouseY) && !badge.Contains(Main.mouseX, Main.mouseY)) return;

            Corners(box, category.Color);

            var name = category.Name;
            var nameWidth = GameLook.Measure(name, TextSize).X;
            GameLook.Say(name, box.X + box.Width / 2f - nameWidth / 2f, badge.Y - GameLook.LineHeight(TextSize) - 2,
                category.Color, TextSize);

        }
        /// <summary>
        /// Four small corners in the kind's colour around the chest under the mouse. A whole frame doubled the game's
        /// own highlight of the chest and spilled over its neighbours; the corners mark it and leave the chest clear.
        /// </summary>
        private static void Corners(Rectangle box, Color color)
        {
            var arm = Math.Max(5, Math.Min(9, box.Width / 4));
            const int thick = 2;
            var left = box.X - 1;
            var top = box.Y - 1;
            var right = box.Right + 1;
            var bottom = box.Bottom + 1;

            Gui.Fill(new Rectangle(left, top, arm, thick), color);
            Gui.Fill(new Rectangle(left, top, thick, arm), color);
            Gui.Fill(new Rectangle(right - arm, top, arm, thick), color);
            Gui.Fill(new Rectangle(right - thick, top, thick, arm), color);
            Gui.Fill(new Rectangle(left, bottom - thick, arm, thick), color);
            Gui.Fill(new Rectangle(left, bottom - arm, thick, arm), color);
            Gui.Fill(new Rectangle(right - arm, bottom - thick, arm, thick), color);
            Gui.Fill(new Rectangle(right - thick, bottom - arm, thick, arm), color);
        }
    }
}