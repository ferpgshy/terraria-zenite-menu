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
                GuardPicker.Stop(false);
                return;
            }

            if (Main.hideUI || Main.mapFullscreen || Main.ingameOptionsWindow || menuOpen) return;

            Gui.BeginFrame("protecao");

            try
            {
                if (GuardPicker.IsActive) GuardPicker.Draw();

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
            if (Gui.Zenite)
            {
                var pillWidth = (int) Game.Paint.Measure(text, 0.8f).X + 36;
                var pill = new Rectangle(Main.screenWidth / 2 - pillWidth / 2, 70, pillWidth, 34);
                Game.Paint.Box(pill, Game.Paint.Back * 0.94f, GameLook.Warn, 17);
                Game.Paint.TextCentered(text, pill.Center.X, pill.Center.Y, GameLook.Warn, 0.8f);
                return;
            }

            var width = GameLook.Measure(text, 0.8f).X;
            GameLook.Say(text, Main.screenWidth / 2f - width / 2f, 82, GameLook.Warn, 0.8f);
        }
    }

    /// <summary>
    /// A line hugging the protected blocks and walls, on the sides where protection ends, in the team's colour. Drawn in
    /// a layer of the game's own, just above its ruler, so the minimap, the inventory and every window cover it.
    /// </summary>
    public static class GuardOutline
    {
        /// <summary>
        /// Draws in world pixels, the way the game's layers at its zoom are drawn.
        /// </summary>
        public static void Draw()
        {
            if (Main.gameMenu || Main.dedServ || Main.mapFullscreen) return;

            var areas = Guard.Areas;
            if (areas.Count == 0) return;

            // The game's zoom grows the picture around the middle of the screen, so what is seen is a smaller part in the
            // middle when zoomed in, and a larger one when zoomed out. Taking it from the corner cut the outline off on
            // the right and at the bottom.
            var zoom = Math.Max(0.1f, Main.GameViewMatrix.Zoom.X);
            var seenWidth = Main.screenWidth / zoom;
            var seenHeight = Main.screenHeight / zoom;
            var seenX = Main.screenPosition.X + (Main.screenWidth - seenWidth) / 2f;
            var seenY = Main.screenPosition.Y + (Main.screenHeight - seenHeight) / 2f;
            var left = (int) Math.Floor(seenX / 16f) - 2;
            var top = (int) Math.Floor(seenY / 16f) - 2;
            var view = new Rectangle(left, top, (int) (seenWidth / 16f) + 5, (int) (seenHeight / 16f) + 5);

            var color = GuardView.Shade * (Guard.BuildMode ? 0.35f : 0.95f);
            var originX = (int) Math.Floor(Main.screenPosition.X);
            var originY = (int) Math.Floor(Main.screenPosition.Y);

            // One badge for each base: the areas that touch are one base, however many pieces freeing parts of it left.
            var bases = Bases(areas);
            var badges = new Dictionary<int, Point>();

            for (var index = 0; index < areas.Count; index++)
            {
                var area = areas[index];
                var part = Rectangle.Intersect(area, view);
                if (part.Width <= 0 || part.Height <= 0) continue;

                for (var x = part.X; x < part.Right; x++)
                    for (var y = part.Y; y < part.Bottom; y++)
                    {
                        if (!Filled(x, y)) continue;

                        // The badge sits over the base's highest protected block, the leftmost of that row.
                        Point first;
                        if (!badges.TryGetValue(bases[index], out first) || y < first.Y || y == first.Y && x < first.X)
                            badges[bases[index]] = new Point(x, y);

                        var box = new Rectangle(x * 16 - originX, y * 16 - originY, 16, 16);

                        if (Gui.Zenite)
                        {
                            // The look of the Zênite's game screens: a soft glow outside the line, as the gold edges have.
                            var glow = color * 0.22f;
                            if (!Kept(areas, x, y - 1)) Gui.Fill(new Rectangle(box.X, box.Y - 4, 16, 4), glow);
                            if (!Kept(areas, x, y + 1)) Gui.Fill(new Rectangle(box.X, box.Bottom, 16, 4), glow);
                            if (!Kept(areas, x - 1, y)) Gui.Fill(new Rectangle(box.X - 4, box.Y, 4, 16), glow);
                            if (!Kept(areas, x + 1, y)) Gui.Fill(new Rectangle(box.Right, box.Y, 4, 16), glow);
                        }

                        if (!Kept(areas, x, y - 1)) Gui.Fill(new Rectangle(box.X, box.Y, 16, 2), color);
                        if (!Kept(areas, x, y + 1)) Gui.Fill(new Rectangle(box.X, box.Bottom - 2, 16, 2), color);
                        if (!Kept(areas, x - 1, y)) Gui.Fill(new Rectangle(box.X, box.Y, 2, 16), color);
                        if (!Kept(areas, x + 1, y)) Gui.Fill(new Rectangle(box.Right - 2, box.Y, 2, 16), color);
                    }

            }

            if (Gui.Zenite)
                foreach (var spot in badges.Values)
                    Badge(spot, originX, originY, color);
        }

        /// <summary>
        /// Which base each area belongs to: areas that overlap or touch are one.
        /// </summary>
        private static int[] Bases(List<Rectangle> areas)
        {
            var owner = new int[areas.Count];
            for (var i = 0; i < owner.Length; i++) owner[i] = i;

            for (var i = 0; i < areas.Count; i++)
            {
                var grown = areas[i];
                grown.Inflate(1, 1);

                for (var j = i + 1; j < areas.Count; j++)
                {
                    if (!grown.Intersects(areas[j])) continue;

                    var a = Root(owner, i);
                    var b = Root(owner, j);
                    if (a != b) owner[b] = a;
                }
            }

            for (var i = 0; i < owner.Length; i++) owner[i] = Root(owner, i);
            return owner;
        }

        private static int Root(int[] owner, int i)
        {
            while (owner[i] != i) i = owner[i] = owner[owner[i]];
            return i;
        }

        /// <summary>
        /// A pill over the protected area's corner, saying what the line is, in the team's colour.
        /// </summary>
        private static void Badge(Point block, int originX, int originY, Color color)
        {
            const string text = "Base protegida";
            var width = (int) Game.Paint.Measure(text, 0.66f).X + 40;
            var pill = new Rectangle(block.X * 16 - originX, block.Y * 16 - originY - 30, width, 24);
            if (pill.Right < 0 || pill.Bottom < 0 || pill.X > Main.screenWidth || pill.Y > Main.screenHeight) return;

            Game.Paint.Box(pill, Game.Paint.Back * 0.9f, color, 12);
            var shield = Game.Paint.Picture("Images/UI/Bestiary/Stat_Defense");
            Main.spriteBatch.Draw(shield, new Vector2(pill.X + 15, pill.Center.Y), new Rectangle(4, 4, 24, 24), Color.White, 0f,
                new Vector2(12f, 12f), 0.6f, Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0f);
            Game.Paint.Text(text, pill.X + 28, pill.Center.Y, Color.White, 0.66f);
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
