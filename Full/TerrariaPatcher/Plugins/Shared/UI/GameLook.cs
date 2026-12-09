using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.UI;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// Drawing in the game's own style: the panels of the Bestiary and the achievements, the game's lettering with its
    /// dark outline, and the item slots of the inventory.
    /// </summary>
    public static class GameLook
    {
        /// <summary>
        /// The colors the game gives its panels.
        /// </summary>
        public static readonly Color Back = new Color(33, 43, 79) * 0.8f;
        public static readonly Color Card = new Color(63, 82, 151) * 0.7f;
        public static readonly Color Hot = new Color(73, 94, 171);
        public static readonly Color Edge = Color.Black;

        public static readonly Color Gold = new Color(255, 231, 69);
        public static readonly Color Good = new Color(150, 235, 120);
        public static readonly Color Gray = new Color(165, 170, 190);
        public static readonly Color Soft = new Color(205, 215, 255);
        public static readonly Color Warn = new Color(255, 160, 100);

        private const int Corner = 12;
        private const int Bar = 4;

        private static Asset<Texture2D> background;
        private static Asset<Texture2D> border;

        #region Panels

        /// <summary>
        /// A panel the way the game's UIPanel draws one: corners, edges and middle cut from its two pictures.
        /// </summary>
        /// <summary>
        /// Inside a world with the Zênite's game screens on, the windows that draw with these pieces (Pilha Rápida,
        /// base protection, chest picking, the trash marking) take the look of those screens. The title screens keep
        /// their own.
        /// </summary>
        private static bool Zenite
        {
            get { return Game.GameScreensSettings.Look; }
        }

        private static Color ZeniteBack(Color back)
        {
            var share = back.A / 255f;
            var light = (back.R + back.G + back.B) / 3f / Math.Max(share, 0.01f);
            var color = light < 70 ? Game.Paint.Back : light < 120 ? Game.Paint.Back2 : Game.Paint.Raised;
            return color * Math.Max(share, 0.85f);
        }

        private static Color ZeniteEdge(Color edge)
        {
            if (edge == Gold) return Game.Paint.Gold;
            if (edge == Edge) return Game.Paint.EdgeSoft;
            if (edge == Soft) return Game.Paint.Edge;
            return edge;
        }

        public static void Panel(Rectangle area, Color back, Color edge)
        {
            if (Zenite)
            {
                Game.Paint.Box(area, ZeniteBack(back), ZeniteEdge(edge), Math.Min(12, Math.Min(area.Width, area.Height) / 2));
                return;
            }

            if (background == null) background = Main.Assets.Request<Texture2D>("Images/UI/PanelBackground", AssetRequestMode.ImmediateLoad);
            if (border == null) border = Main.Assets.Request<Texture2D>("Images/UI/PanelBorder", AssetRequestMode.ImmediateLoad);

            if (area.Width < Corner * 2 || area.Height < Corner * 2)
            {
                Gui.Fill(area, back);
                return;
            }

            Cut(background.Value, area, back);
            Cut(border.Value, area, edge);
        }

        private static void Cut(Texture2D texture, Rectangle area, Color color)
        {
            var batch = Main.spriteBatch;
            var right = area.Right - Corner;
            var bottom = area.Bottom - Corner;
            var width = right - area.X - Corner;
            var height = bottom - area.Y - Corner;
            const int far = Corner + Bar;

            batch.Draw(texture, new Rectangle(area.X, area.Y, Corner, Corner), new Rectangle(0, 0, Corner, Corner), color);
            batch.Draw(texture, new Rectangle(right, area.Y, Corner, Corner), new Rectangle(far, 0, Corner, Corner), color);
            batch.Draw(texture, new Rectangle(area.X, bottom, Corner, Corner), new Rectangle(0, far, Corner, Corner), color);
            batch.Draw(texture, new Rectangle(right, bottom, Corner, Corner), new Rectangle(far, far, Corner, Corner), color);
            batch.Draw(texture, new Rectangle(area.X + Corner, area.Y, width, Corner), new Rectangle(Corner, 0, Bar, Corner), color);
            batch.Draw(texture, new Rectangle(area.X + Corner, bottom, width, Corner), new Rectangle(Corner, far, Bar, Corner), color);
            batch.Draw(texture, new Rectangle(area.X, area.Y + Corner, Corner, height), new Rectangle(0, Corner, Corner, Bar), color);
            batch.Draw(texture, new Rectangle(right, area.Y + Corner, Corner, height), new Rectangle(far, Corner, Corner, Bar), color);
            batch.Draw(texture, new Rectangle(area.X + Corner, area.Y + Corner, width, height), new Rectangle(Corner, Corner, Bar, Bar), color);
        }

        /// <summary>
        /// A button like the game's: a panel that lights up under the mouse, with a golden edge when it is chosen.
        /// </summary>
        public static bool Button(Rectangle area, string label, bool chosen = false, bool enabled = true, float scale = 0.85f)
        {
            var hovered = enabled && Gui.Hover(area);

            if (Zenite)
            {
                Game.Paint.Box(area, chosen ? new Color(70, 46, 120) : hovered ? Game.Paint.Raised : Game.Paint.Back2,
                    chosen ? Game.Paint.Gold : hovered ? Game.Paint.Edge : new Color(80, 62, 136), Math.Min(10, area.Height / 2));
                Game.Paint.TextCentered(label, area.Center.X, area.Center.Y, !enabled ? Gray : Color.White, scale);
                return enabled && Gui.Click(area);
            }

            Panel(area, chosen || hovered ? Hot : Card, chosen ? Gold : hovered ? Soft : Edge);

            var color = !enabled ? Gray : chosen ? Gold : Color.White;
            var size = Measure(label, scale);
            Say(label, area.X + (area.Width - size.X) / 2f, area.Y + (area.Height - size.Y) / 2f + 2, color, scale);

            return enabled && Gui.Click(area);
        }

        public static int ButtonWidth(string label, float scale = 0.85f)
        {
            return (int) Math.Ceiling(Measure(label, scale).X) + 28;
        }

        /// <summary>
        /// A bar that fills, as the game shows how far along the Bestiary is.
        /// </summary>
        public static void Progress(Rectangle area, float done)
        {
            if (Zenite)
            {
                Game.Paint.Bar(area, done, new Color(200, 140, 30), Game.Paint.Gold);
                return;
            }

            Panel(area, new Color(20, 25, 50) * 0.9f, Edge);

            var inside = new Rectangle(area.X + 4, area.Y + 4, area.Width - 8, area.Height - 8);
            var filled = (int) (inside.Width * MathHelper.Clamp(done, 0f, 1f));

            if (filled > 0)
            {
                Gui.Fill(new Rectangle(inside.X, inside.Y, filled, inside.Height), new Color(200, 160, 40));
                Gui.Fill(new Rectangle(inside.X, inside.Y, filled, inside.Height / 2), Gold);
            }
        }

        #endregion

        #region Lettering

        public static Vector2 Measure(string text, float scale)
        {
            return FontAssets.MouseText.Value.MeasureString(text ?? "") * scale;
        }

        public static int LineHeight(float scale)
        {
            return (int) Math.Ceiling(FontAssets.MouseText.Value.MeasureString("Ag").Y * scale * 0.82f);
        }

        /// <summary>
        /// Text in the game's lettering, with its dark outline.
        /// </summary>
        public static void Say(string text, float x, float y, Color color, float scale = 0.9f)
        {
            Utils.DrawBorderString(Main.spriteBatch, text ?? "", new Vector2(x, y), color, scale);
        }

        /// <summary>
        /// The big lettering of the game's titles.
        /// </summary>
        public static void Title(string text, float x, float y, Color color, float scale = 0.6f)
        {
            Utils.DrawBorderStringBig(Main.spriteBatch, text ?? "", new Vector2(x, y), color, scale);
        }

        public static int TitleHeight(float scale = 0.6f)
        {
            return (int) Math.Ceiling(FontAssets.DeathText.Value.MeasureString("Ag").Y * scale * 0.8f);
        }

        public static List<string> Wrap(string text, float width, float scale)
        {
            var lines = new List<string>();
            var line = "";

            foreach (var word in (text ?? "").Split(' '))
            {
                var tried = line.Length == 0 ? word : line + " " + word;

                if (line.Length > 0 && Measure(tried, scale).X > width)
                {
                    lines.Add(line);
                    line = word;
                }
                else
                {
                    line = tried;
                }
            }

            if (line.Length > 0) lines.Add(line);
            return lines;
        }

        /// <summary>
        /// Wrapped text, measured and, when asked to, drawn. Returns the height.
        /// </summary>
        public static int Paragraph(string text, int x, int y, int width, bool draw, Color color, float scale = 0.85f)
        {
            var lines = Wrap(text, width, scale);
            var step = LineHeight(scale);

            if (draw)
                for (var i = 0; i < lines.Count; i++)
                    Say(lines[i], x, y + i * step, color, scale);

            return lines.Count * step;
        }

        public static string Fit(string text, float width, float scale)
        {
            if (Measure(text, scale).X <= width) return text;

            while (text.Length > 1 && Measure(text + "...", scale).X > width) text = text.Substring(0, text.Length - 1);
            return text + "...";
        }

        #endregion

        #region Items

        private static readonly Dictionary<long, Item> shown = new Dictionary<long, Item>();

        public static int SlotSize(float scale)
        {
            return (int) (TextureAssets.InventoryBack.Width() * scale);
        }

        /// <summary>
        /// An item in a chest slot, with its amount, and its tooltip under the mouse. Returns whether it was clicked.
        /// </summary>
        public static bool Slot(int type, int stack, int x, int y, float scale)
        {
            Item item;
            var id = (long) type << 32 | (uint) stack;

            if (!shown.TryGetValue(id, out item))
            {
                item = new Item();
                item.SetDefaults(type);
                item.stack = stack;
                shown[id] = item;
            }

            var size = SlotSize(scale);
            var area = new Rectangle(x, y, size, size);

            if (Zenite) Game.Paint.Slot(area, item);
            else
            {
                var before = Main.inventoryScale;
                Main.inventoryScale = scale;

                try
                {
                    ItemSlot.Draw(Main.spriteBatch, ref item, ItemSlot.Context.ChestItem, new Vector2(x, y));
                }
                finally
                {
                    Main.inventoryScale = before;
                }

                TranscendPlugins.Shared.Content.Relics.Icon(item, area.Center.ToVector2(), area.Width * 0.7f, Color.White);
            }

            if (!Gui.Hover(area)) return false;

            Main.HoverItem = item.Clone();
            Main.hoverItemName = item.Name;
            // With the Zênite's screens on, its own card draws the item from the hovered one; the game's as well made two.
            if (!Game.GameTooltip.Wanted(item)) Main.instance.MouseText(item.Name, item.rare, 0);

            return Gui.Click(area);
        }

        /// <summary>
        /// Only the picture of an item, as the game draws it in a slot.
        /// </summary>
        /// <summary>
        /// A button like the game's own beside the trash, the Bestiary's and the emotes': only a picture, a little
        /// smaller and dimmer until the mouse is over it, with its name in the game's mouse text. Unlike a slot, it
        /// has no background and no number. Returns whether it was clicked.
        /// </summary>
        public static bool IconButton(int type, Rectangle area, string tip, bool lit = false)
        {
            var hovered = Gui.Hover(area);
            var size = (int) (Math.Min(area.Width, area.Height) * (hovered || lit ? 1f : 0.85f));
            var box = new Rectangle(area.X + (area.Width - size) / 2, area.Y + (area.Height - size) / 2, size, size);

            Icon(type, box, hovered || lit ? Color.White : new Color(205, 205, 205));

            if (!hovered) return false;

            Main.LocalPlayer.cursorItemIconEnabled = false;
            Main.instance.MouseText(tip);
            return Gui.Click(area);
        }

        public static void Icon(int type, Rectangle area)
        {
            Icon(type, area, Color.White);
        }

        public static void Icon(int type, Rectangle area, Color color)
        {
            Item item;
            if (type <= 0 || !ContentSamples.ItemsByType.TryGetValue(type, out item)) return;

            Main.instance.LoadItem(type);
            if (!TextureAssets.Item[type].IsLoaded) return;

            TranscendPlugins.Shared.Content.Relics.DrawIcon(item, ItemSlot.Context.InventoryItem, Main.spriteBatch,
                new Vector2(area.X + area.Width * 0.5f, area.Y + area.Height * 0.5f), 1f, Math.Min(area.Width, area.Height),
                color);
        }

        #endregion
    }
}
