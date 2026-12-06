using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using TranscendPlugins.Shared.Storage;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// Everything the base's protection shows: the outline around protected blocks, the window, and marking blocks in
    /// the world.
    /// </summary>
    public static class GuardView
    {
        public static void Draw(bool menuOpen)
        {
            if (Main.gameMenu || Main.dedServ)
            {
                GuardWindow.Close(false);
                GuardPicker.Stop(false);
                return;
            }

            if (Main.hideUI || Main.mapFullscreen || Main.ingameOptionsWindow) return;

            GuardOutline.Draw();
            if (menuOpen) return;

            Gui.BeginFrame("protecao");

            try
            {
                if (GuardPicker.IsActive) GuardPicker.Draw();
                else if (GuardWindow.IsOpen) GuardWindow.Draw();

                if (Guard.BuildMode && !GuardPicker.IsActive) DrawBuildingNotice();
            }
            finally
            {
                Gui.EndFrame();
            }
        }

        /// <summary>
        /// The colour of the outline: the player's team, or grey without one.
        /// </summary>
        public static Color Shade
        {
            get
            {
                var team = Main.LocalPlayer.team;
                return team > 0 && team < Main.teamColor.Length ? Main.teamColor[team] : new Color(170, 170, 180);
            }
        }

        /// <summary>
        /// A line at the top of the screen while protection is set aside, so it is never forgotten on.
        /// </summary>
        private static void DrawBuildingNotice()
        {
            const string text = "Modo obra ligado: os blocos protegidos podem quebrar.";
            var width = GameLook.Measure(text, 0.8f).X;
            GameLook.Say(text, Main.screenWidth / 2f - width / 2f, 82, GameLook.Warn, 0.8f);
        }
    }

    /// <summary>
    /// A line hugging the protected blocks and walls, on the sides where protection ends, in the team's colour.
    /// </summary>
    internal static class GuardOutline
    {
        public static void Draw()
        {
            var areas = Guard.Areas;
            if (areas.Count == 0) return;

            // Over the game's windows it would cover them, so it waits, except while blocks are being marked.
            var player = Main.LocalPlayer;
            var covered = Main.playerInventory || Main.InGameUI.CurrentState != null || QuestWindow.IsOpen ||
                          StorageWindow.IsOpen || GuardWindow.IsOpen || player.talkNPC != -1 ||
                          !string.IsNullOrEmpty(Main.npcChatText) || player.sign != -1 || Main.editSign || Main.editChest;
            if (covered && !GuardPicker.IsActive) return;

            var corner = StorageView.MouseTileAt(Vector2.Zero);
            var far = StorageView.MouseTileAt(new Vector2(Main.screenWidth, Main.screenHeight));
            var view = new Rectangle(corner.X - 1, corner.Y - 1, far.X - corner.X + 3, far.Y - corner.Y + 3);

            var color = GuardView.Shade * (Guard.BuildMode ? 0.35f : 0.95f);

            foreach (var area in areas)
            {
                var part = Rectangle.Intersect(area, view);
                if (part.Width <= 0 || part.Height <= 0) continue;

                for (var x = part.X; x < part.Right; x++)
                    for (var y = part.Y; y < part.Bottom; y++)
                    {
                        if (!Filled(x, y)) continue;

                        var topLeft = StorageView.ToScreen(new Vector2(x * 16, y * 16));
                        var bottomRight = StorageView.ToScreen(new Vector2((x + 1) * 16, (y + 1) * 16));
                        var box = new Rectangle((int) topLeft.X, (int) topLeft.Y, (int) Math.Ceiling(bottomRight.X - topLeft.X),
                            (int) Math.Ceiling(bottomRight.Y - topLeft.Y));

                        if (!Kept(areas, x, y - 1)) Gui.Fill(new Rectangle(box.X, box.Y, box.Width, 2), color);
                        if (!Kept(areas, x, y + 1)) Gui.Fill(new Rectangle(box.X, box.Bottom - 2, box.Width, 2), color);
                        if (!Kept(areas, x - 1, y)) Gui.Fill(new Rectangle(box.X, box.Y, 2, box.Height), color);
                        if (!Kept(areas, x + 1, y)) Gui.Fill(new Rectangle(box.Right - 2, box.Y, 2, box.Height), color);
                    }
            }
        }

        /// <summary>
        /// Whether there is something at a block to protect: the block itself or the wall behind it.
        /// </summary>
        private static bool Filled(int x, int y)
        {
            if (!WorldGen.InWorld(x, y, 1)) return false;

            var tile = Main.tile[x, y];
            return tile != null && (tile.active() || tile.wall > 0);
        }

        private static bool Kept(List<Rectangle> areas, int x, int y)
        {
            if (!Filled(x, y)) return false;

            foreach (var area in areas)
                if (x >= area.X && x < area.Right && y >= area.Y && y < area.Bottom) return true;

            return false;
        }
    }

    /// <summary>
    /// The window of the base's protection, in the game's own look.
    /// </summary>
    public static class GuardWindow
    {
        private const int Inset = 14;

        private static Rectangle area;
        private static bool clearArmed;

        public static bool IsOpen { get; private set; }

        public static void Open()
        {
            if (IsOpen) return;

            IsOpen = true;
            clearArmed = false;
            QuestWindow.Close();
            StorageWindow.Close(false);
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

        public static void Draw()
        {
            // Opening the inventory again, with its key or Esc, is taken as leaving the window.
            if (Main.playerInventory)
            {
                Close();
                return;
            }

            var width = Math.Min(820, Main.screenWidth - 60);
            var height = Math.Min(470, Main.screenHeight - 150);
            area = new Rectangle((Main.screenWidth - width) / 2, Math.Max(90, (Main.screenHeight - height) / 2), width, height);

            if (area.Contains(Main.mouseX, Main.mouseY)) Main.LocalPlayer.mouseInterface = true;

            GameLook.Panel(area, GameLook.Back, GameLook.Edge);

            var inside = new Rectangle(area.X + Inset, area.Y + Inset, area.Width - Inset * 2, area.Height - Inset * 2);

            GameLook.Title("Proteção da base", inside.X + 4, inside.Y, GameLook.Gold, 0.8f);
            if (GameLook.Button(new Rectangle(inside.Right - 40, inside.Y, 40, 36), "X")) Close();

            var y = inside.Y + 54;
            var count = Guard.Count;

            GameLook.Say(count == 0
                    ? "Nenhuma área protegida neste mundo ainda."
                    : (count == 1 ? "1 área protegida" : count + " áreas protegidas") + " neste mundo.",
                inside.X + 4, y, Color.White, 0.9f);
            y += 34;

            // A shared protection, to use, add or leave.
            var offer = SetupShare.PendingOf(SetupShare.Protection);
            if (offer != null)
            {
                var banner = new Rectangle(inside.X, y, inside.Width, 44);
                GameLook.Panel(banner, GameLook.Hot, GameLook.Gold);

                var ignore = new Rectangle(banner.Right - 6 - GameLook.ButtonWidth("Ignorar"), banner.Y + 4,
                    GameLook.ButtonWidth("Ignorar"), 36);
                var add = new Rectangle(ignore.X - 6 - GameLook.ButtonWidth("Juntar"), banner.Y + 4, GameLook.ButtonWidth("Juntar"), 36);
                var use = new Rectangle(add.X - 6 - GameLook.ButtonWidth("Usar"), banner.Y + 4, GameLook.ButtonWidth("Usar"), 36);

                var text = offer.From + " compartilhou a proteção (" + SetupShare.Amount(SetupShare.Protection, offer.Count) + ").";
                GameLook.Say(GameLook.Fit(text, use.X - banner.X - 20, 0.8f), banner.X + 12,
                    banner.Y + (banner.Height - GameLook.LineHeight(0.8f)) / 2f + 2, GameLook.Gold, 0.8f);

                if (GameLook.Button(use, "Usar", true)) SetupShare.UseProtection(false);
                else if (GameLook.Button(add, "Juntar")) SetupShare.UseProtection(true);
                else if (GameLook.Button(ignore, "Ignorar")) SetupShare.Ignore(SetupShare.Protection);

                if (Gui.Hover(use)) Gui.Tooltip("Troca as suas áreas protegidas deste mundo pelas que foram enviadas.");
                if (Gui.Hover(add)) Gui.Tooltip("Soma as áreas enviadas às suas.");

                y = banner.Bottom + 12;
            }

            // What can be done.
            var x = inside.X;
            const string mark = "Marcar blocos";
            var markButton = new Rectangle(x, y, GameLook.ButtonWidth(mark), 38);
            if (GameLook.Button(markButton, mark, true))
            {
                Close(false);
                GuardPicker.Start();
                return;
            }

            x = markButton.Right + 8;

            var building = "Modo obra: " + (Guard.BuildMode ? "ligado" : "desligado");
            var buildButton = new Rectangle(x, y, GameLook.ButtonWidth(building), 38);
            if (GameLook.Button(buildButton, building, Guard.BuildMode)) Guard.BuildMode = !Guard.BuildMode;
            if (Gui.Hover(buildButton)) Gui.Tooltip("Ligado, os blocos protegidos podem quebrar, para mexer na base.");
            x = buildButton.Right + 8;

            if (Main.netMode == 1)
            {
                const string share = "Enviar para a partida";
                var shareButton = new Rectangle(x, y, GameLook.ButtonWidth(share), 38);
                if (GameLook.Button(shareButton, share) && SetupShare.CanSend) SetupShare.SendProtection();
                if (Gui.Hover(shareButton))
                    Gui.Tooltip("Manda as suas áreas protegidas pelo chat. Quem tem o Zênite recebe um aviso para usar.");
                x = shareButton.Right + 8;
            }

            if (count > 0)
            {
                var clearText = clearArmed ? "Clique de novo para tirar tudo" : "Tirar toda a proteção";
                var clearButton = new Rectangle(x, y, GameLook.ButtonWidth(clearText), 38);
                if (clearButton.Right > inside.Right) clearButton = new Rectangle(inside.X, y + 46, clearButton.Width, 38);

                if (GameLook.Button(clearButton, clearText))
                {
                    if (clearArmed)
                    {
                        Guard.Clear();
                        clearArmed = false;
                    }
                    else clearArmed = true;
                }

                y = Math.Max(y + 46, clearButton.Bottom + 8);
            }
            else y += 46;

            y += 6;
            y += 10 + GameLook.Paragraph("Em Marcar blocos, arraste com o botão esquerdo para proteger uma área inteira, ou clique num " +
                               "bloco para protegê-lo sozinho. O botão direito tira a proteção do mesmo jeito. Tudo dentro de uma " +
                               "área fica protegido, blocos e paredes, inclusive o que você colocar depois.",
                inside.X + 4, y, inside.Width - 8, true, GameLook.Soft, 0.8f);

            GameLook.Paragraph(
"Nos blocos protegidos nada quebra: picareta, machado, martelo, Minerar o veio inteiro e " +
                               "Quebrar fácil. Para mexer na base, ligue o Modo obra, aqui ou com a tecla dele em " +
                               "Construir > Proteção da base.", inside.X + 4, y, inside.Width - 8, true, GameLook.Gray, 0.8f);
        }
    }

    /// <summary>
    /// Marking protected blocks in the world: dragging protects or frees an area, a click a single block.
    /// </summary>
    public static class GuardPicker
    {
        private static bool inventoryWasOpen;
        private static Point? start;
        private static bool freeing;
        private static bool leftWas, rightWas;

        public static bool IsActive { get; private set; }

        public static void Start()
        {
            IsActive = true;
            start = null;
            leftWas = rightWas = true;
            inventoryWasOpen = Main.playerInventory;
            Main.playerInventory = false;
            SoundEngine.PlaySound(SoundID.MenuOpen);
        }

        public static void Stop(bool sound)
        {
            if (!IsActive) return;

            IsActive = false;
            start = null;
            if (inventoryWasOpen) Main.playerInventory = true;
            if (sound) SoundEngine.PlaySound(SoundID.MenuClose);
        }

        public static void Draw()
        {
            var player = Main.LocalPlayer;

            if (Main.keyState.IsKeyDown(Keys.Escape) && !Main.oldKeyState.IsKeyDown(Keys.Escape))
            {
                Stop(true);
                return;
            }

            Main.playerInventory = false;

            var shade = GuardView.Shade;
            var bar = new Rectangle(Main.screenWidth / 2 - 360, 110, 720, 104);
            GameLook.Panel(bar, GameLook.Back, shade);

            GameLook.Say("Marcando blocos protegidos", bar.X + 16, bar.Y + 12, shade, 0.95f);
            GameLook.Say("Esquerdo: arraste para proteger uma área, ou clique num bloco. Direito: tira a proteção.",
                bar.X + 16, bar.Y + 40, GameLook.Soft, 0.75f);
            GameLook.Say((Guard.Count == 1 ? "1 área protegida" : Guard.Count + " áreas protegidas") + ".   Esc termina.",
                bar.X + 16, bar.Y + 66, GameLook.Gray, 0.75f);

            if (GameLook.Button(new Rectangle(bar.Right - 124, bar.Bottom - 44, 110, 34), "Pronto", true))
            {
                Stop(true);
                return;
            }

            var left = Main.mouseLeft;
            var right = Main.mouseRight;
            var onBar = bar.Contains(Main.mouseX, Main.mouseY);

            if (!onBar || start.HasValue)
            {
                // Over the world, the clicks are the picker's alone.
                player.mouseInterface = true;
                player.cursorItemIconEnabled = false;

                var tile = StorageView.MouseTile();

                if (!start.HasValue)
                {
                    if (left && !leftWas) Begin(tile, false);
                    else if (right && !rightWas) Begin(tile, true);
                }

                var corner = start ?? tile;
                var marked = new Rectangle(Math.Min(corner.X, tile.X), Math.Min(corner.Y, tile.Y),
                    Math.Abs(tile.X - corner.X) + 1, Math.Abs(tile.Y - corner.Y) + 1);

                var topLeft = StorageView.ToScreen(new Vector2(marked.X * 16, marked.Y * 16));
                var bottomRight = StorageView.ToScreen(new Vector2(marked.Right * 16, marked.Bottom * 16));
                var box = new Rectangle((int) topLeft.X, (int) topLeft.Y, (int) (bottomRight.X - topLeft.X),
                    (int) (bottomRight.Y - topLeft.Y));

                var color = start.HasValue && freeing ? GameLook.Warn : shade;
                if (start.HasValue) Gui.Fill(box, color * 0.2f);
                Gui.Border(box, color, 2);

                if (start.HasValue)
                    Main.instance.MouseText(marked.Width + " x " + marked.Height + (freeing ? "  (tirar)" : "  (proteger)"));

                var released = freeing ? !right : !left;
                if (start.HasValue && released)
                {
                    if (freeing) Guard.Remove(marked);
                    else Guard.Add(marked);

                    start = null;
                    SoundEngine.PlaySound(SoundID.MenuTick);
                }
            }

            leftWas = left;
            rightWas = right;
        }

        private static void Begin(Point tile, bool free)
        {
            start = tile;
            freeing = free;
        }
    }
}
