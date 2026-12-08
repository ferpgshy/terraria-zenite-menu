using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.UI;

namespace TranscendPlugins.Shared.UI.Game
{
    /// <summary>
    /// The item's card that follows the mouse, in the look of the Zênite's screens: the item and its name in its
    /// rarity colour over the game's own lines, each in the colour the game gives it.
    /// </summary>
    public static class GameTooltip
    {
        private static readonly string[] lines = new string[30];
        private static readonly Color[] colors = new Color[30];

        /// <summary>
        /// On after the card failed once: the game's own is drawn from then on.
        /// </summary>
        public static bool Broken;

        public static bool Wanted()
        {
            return (GameScreensSettings.Hud || GameScreensSettings.Inventory) && !string.IsNullOrEmpty(Main.hoverItemName) &&
                   Main.MouseDisplayItem.IsAir && Main.HoverItem != null && Main.HoverItem.type > 0;
        }

        /// <summary>
        /// Whether the card would draw an item that a list of the Zênite's is about to hover.
        /// </summary>
        public static bool Wanted(Item item)
        {
            return !Main.gameMenu && !Broken && (GameScreensSettings.Hud || GameScreensSettings.Inventory) &&
                   Main.MouseDisplayItem.IsAir && item != null && item.type > 0;
        }

        public static void Draw()
        {
            Main.spriteBatch.End();
            Paint.Begin();
            try
            {
                DrawCard();
            }
            finally
            {
                Main.spriteBatch.End();
                Main.spriteBatch.Begin(Microsoft.Xna.Framework.Graphics.SpriteSortMode.Deferred, null, null, null, null, null, Main.UIScaleMatrix);
            }
        }

        private static void DrawCard()
        {
            var item = Main.HoverItem;
            var count = 0;
            var yoyo = -1;
            for (var i = 0; i < lines.Length; i++)
            {
                lines[i] = null;
                colors[i] = default(Color);
            }

            Main.MouseText_DrawItemTooltip_GetLinesInfo(TranscendPlugins.Shared.Content.Relics.ForLines(item), ref yoyo, item.knockBack, ref count, lines, colors);

            var name = item.stack > 1 ? item.AffixName() + " (" + item.stack + ")" : item.AffixName();
            var rows = new List<KeyValuePair<string, Color>>();
            // The game's list starts with the damage; the name is not in it.
            for (var i = 0; i < count; i++)
                if (!string.IsNullOrEmpty(lines[i]))
                    rows.Add(new KeyValuePair<string, Color>(lines[i], colors[i] == default(Color) ? Paint.Soft : colors[i]));

            const float scale = 0.8f;
            var width = Paint.Measure(name, 0.95f).X + 60;
            foreach (var row in rows) width = Math.Max(width, Paint.Measure(row.Key, scale).X);
            var box = new Rectangle(Main.mouseX + 18, Main.mouseY + 18, (int) width + 32, 58 + rows.Count * 22 + 10);
            if (box.Right > Main.screenWidth - 8) box.X = Main.mouseX - 12 - box.Width;
            if (box.Bottom > Main.screenHeight - 8) box.Y = Math.Max(8, Main.screenHeight - 8 - box.Height);
            box.X = Math.Max(8, box.X);

            var rarity = Paint.Rarity(item);
            var edge = item.rare > 0 || item.expert ? rarity : Paint.Edge;
            Paint.Box(box, Paint.Back * 0.97f, edge, 12);
            Paint.Fade(new Rectangle(box.X + 14, box.Y + 1, box.Width - 28, 2), Paint.Gold, Paint.Purple, true);

            var icon = new Rectangle(box.X + 12, box.Y + 10, 36, 36);
            Paint.Box(icon, new Color(30, 22, 56), edge * 0.7f, 8);
            TranscendPlugins.Shared.Content.Relics.DrawIcon(item, 0, Main.spriteBatch, icon.Center.ToVector2(), 1f, 30f, Color.White);
            Paint.Text(name, icon.Right + 10, icon.Center.Y, item.rare > 0 || item.expert ? rarity : Color.White, 0.95f);

            Paint.Rect(new Rectangle(box.X + 12, box.Y + 54, box.Width - 24, 1), Paint.Line);
            var y = box.Y + 70;
            foreach (var row in rows)
            {
                Paint.Text(row.Key, box.X + 16, y, row.Value, scale);
                y += 22;
            }
        }
    }
}
