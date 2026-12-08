using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.UI;
using Terraria.UI.Chat;

namespace TranscendPlugins.Shared.UI.Game
{
    /// <summary>
    /// Talking to a resident, in the look of the Zênite's screens: a card at the top with the resident's face, name
    /// and mood, what they say, and a button for each thing the game lets you do with them. The buttons are the
    /// game's own interactions, so the shop, the nurse, the angler's quest and the rest work as in the game. Signs and
    /// a gamepad's keyboard keep the game's own box.
    /// </summary>
    public static class GameChat
    {
        public static bool Broken;
        private static int lastHovered = -1;

        public static bool Wanted()
        {
            var player = Main.LocalPlayer;
            if (player == null || player.talkNPC < 0 || player.sign != -1 || Main.editSign || Main.editChest) return false;
            if (string.IsNullOrEmpty(Main.npcChatText) || PlayerInput.UsingGamepad) return false;
            return player.talkNPC < Main.npc.Length && Main.npc[player.talkNPC].active;
        }

        public static void Draw()
        {
            var player = Main.LocalPlayer;
            var npc = Main.npc[player.talkNPC];

            Main.spriteBatch.End();
            Paint.Begin();

            var font = FontAssets.MouseText.Value;
            const float scale = 0.92f;
            var width = Math.Min(880, Main.screenWidth - 40);
            var textWidth = width - 190;
            int count;
            var lines = Utils.WordwrapString(Main.npcChatText, font, (int) (textWidth / scale), 12, out count);
            var shownLines = lines.Where(each => !string.IsNullOrEmpty(each)).ToList();
            var lineHeight = 28;

            var actions = Terraria.GameContent.NPCInteractions.All.Where(each => each.Condition()).ToList();
            var rows = Math.Max(1, (int) Math.Ceiling(actions.Count / 4f));
            var textHeight = Math.Max(130, 62 + shownLines.Count * lineHeight + 10);
            var height = 24 + textHeight + 20 + rows * 58 + 8;
            var card = new Rectangle(Main.screenWidth / 2 - width / 2, 30, width, height);

            Paint.Shine(card, new Color(110, 70, 200) * 0.35f, 18);
            Paint.Box(card, Paint.Back * 0.97f, Paint.Edge, 18);
            Paint.Fade(new Rectangle(card.X + 20, card.Y + 1, card.Width - 40, 2), Paint.Gold, Paint.Purple, true);
            if (card.Contains(Main.mouseX, Main.mouseY) && !PlayerInput.IgnoreMouseInterface) player.mouseInterface = true;

            // The face.
            var face = new Rectangle(card.X + 24, card.Y + 24, 120, 120);
            Paint.FadeBox(face, new Color(70, 44, 120), new Color(30, 20, 56), false, 14);
            Paint.Box(face, Color.Transparent, Paint.Gold, 14);
            var head = TownNPCProfiles.GetHeadIndexSafe(npc);
            if (head > 0 && head < TextureAssets.NpcHead.Length)
            {
                var texture = TextureAssets.NpcHead[head].Value;
                var zoom = Math.Max(1, Math.Min(4, 96 / Math.Max(texture.Width, texture.Height)));
                Paint.Draw(texture, face.Center.ToVector2(), null, zoom, Color.White);
            }

            // The name, what they are, and how they feel.
            var x = face.Right + 22;
            var name = npc.GivenOrTypeName;
            Paint.Title(Paint.Fit(name, 320, 0.6f), x, card.Y + 46, 0.6f);
            var chipX = x + (int) Paint.MeasureTitle(Paint.Fit(name, 320, 0.6f), 0.6f).X + 16;
            if (!string.IsNullOrEmpty(npc.GivenName) && npc.TypeName != npc.GivenName) chipX = Chip(chipX, card.Y + 32, npc.TypeName, false);
            var mood = Mood(player, npc);
            if (mood != null) Chip(chipX, card.Y + 32, mood, mood == "Feliz");

            var y = card.Y + 86;
            foreach (var line in shownLines)
            {
                ChatManager.DrawColorCodedStringWithShadow(Main.spriteBatch, font, line, new Vector2(x, y), Color.White, 0f, Vector2.Zero,
                    new Vector2(scale));
                y += lineHeight;
            }

            if (Main.npcChatCornerItem > 0)
            {
                var item = new Item();
                item.SetDefaults(Main.npcChatCornerItem);
                var corner = new Rectangle(card.Right - 24 - 56, card.Y + 24 + textHeight - 60, 56, 56);
                Paint.Slot(corner, item);
                if (Paint.Over(corner))
                {
                    Main.HoverItem = item.Clone();
                    Main.hoverItemName = item.Name;
                }
            }

            var line2 = card.Y + 24 + textHeight + 6;
            Paint.Rect(new Rectangle(card.X + 20, line2, card.Width - 40, 2), Paint.Line);
            Buttons(actions, new Rectangle(card.X + 24, line2 + 16, card.Width - 48, rows * 58));
        }

        private static int Chip(int x, int y, string text, bool on)
        {
            var chip = new Rectangle(x, y, Paint.ChipWidth(text, 0.7f, 12), 30);
            Paint.Box(chip, on ? new Color(70, 46, 120) : Paint.Back2, on ? Paint.Gold : Paint.EdgeSoft, 15);
            Paint.TextCentered(text, chip.Center.X, chip.Center.Y, on ? Color.White : Paint.Soft, 0.7f);
            return chip.Right + 8;
        }

        private static string Mood(Player player, Terraria.NPC npc)
        {
            try
            {
                if (!npc.townNPC) return null;
                var price = Main.ShopHelper.GetShoppingSettings(player, npc).PriceAdjustment;
                return price <= 0.93f ? "Feliz" : price >= 1.07f ? "Triste" : "Normal";
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// One button for each of the game's interactions, four to a row, the first one in gold.
        /// </summary>
        private static void Buttons(List<Terraria.GameContent.NPCInteraction> actions, Rectangle area)
        {
            var hovered = -1;
            var perRow = Math.Min(4, Math.Max(1, actions.Count));
            for (var row = 0; row * 4 < actions.Count; row++)
            {
                var inRow = actions.Skip(row * 4).Take(4).ToList();
                var width = (area.Width - (perRow - 1) * 12) / perRow;
                for (var i = 0; i < inRow.Count; i++)
                {
                    var index = row * 4 + i;
                    var action = inRow[i];
                    var button = new Rectangle(area.X + i * (width + 12), area.Y + row * 58, width, 50);
                    var text = action.GetText() ?? "";
                    var color = Color.White;
                    int coins;
                    var paid = false;
                    try { paid = action.TryAddCoins(ref color, out coins) && coins > 0; }
                    catch { coins = 0; }
                    if (paid) text += "  (" + CoinText(coins) + ")";

                    var hot = Paint.Over(button);
                    if (hot) hovered = index;
                    if (index == 0)
                    {
                        Paint.FadeBox(button, hot ? new Color(255, 228, 130) : new Color(255, 214, 96), Paint.GoldDark, false, 12);
                        Paint.Box(button, Color.Transparent, new Color(120, 70, 10), 12);
                        Paint.Plain(Paint.Fit(text, button.Width - 20, 0.9f), button.Center.X, button.Center.Y, new Color(50, 26, 0), 0.9f);
                    }
                    else
                    {
                        Paint.Box(button, hot ? Paint.Raised : Paint.Back2, hot ? Paint.Gold : new Color(80, 62, 136), 12);
                        Paint.TextCentered(Paint.Fit(text, button.Width - 20, 0.86f), button.Center.X, button.Center.Y, Color.White, 0.86f);
                    }

                    if (action.ShowExclamation) Main.spriteBatch.Draw(Paint.Dot, new Rectangle(button.Right - 14, button.Y + 6, 10, 10), Paint.Gold);

                    if (!hot || PlayerInput.IgnoreMouseInterface) continue;
                    Main.LocalPlayer.mouseInterface = true;
                    Main.LocalPlayer.releaseUseItem = false;
                    if (!Main.mouseLeft || !Main.mouseLeftRelease) continue;
                    Main.mouseLeftRelease = false;
                    action.Interact();
                    return;
                }
            }

            if (hovered != lastHovered && hovered >= 0) SoundEngine.PlaySound(12, -1, -1, 1, 1f, 0f);
            lastHovered = hovered;
        }

        private static string CoinText(int copper)
        {
            var parts = new List<string>();
            if (copper >= 1000000) parts.Add(copper / 1000000 + " platina");
            if (copper / 10000 % 100 > 0) parts.Add(copper / 10000 % 100 + " ouro");
            if (copper / 100 % 100 > 0) parts.Add(copper / 100 % 100 + " prata");
            if (copper % 100 > 0) parts.Add(copper % 100 + " cobre");
            return string.Join(" ", parts.ToArray());
        }
    }
}
