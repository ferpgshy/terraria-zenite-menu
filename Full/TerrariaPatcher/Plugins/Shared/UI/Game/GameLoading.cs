using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.UI.States;
using Terraria.WorldBuilding;

namespace TranscendPlugins.Shared.UI.Game
{
    /// <summary>
    /// The waits at the title in the Zênite's look: the world being made, and the game loading or saving. A card
    /// with what is happening, a bar for the whole and one for the step, and a tip while it runs.
    /// </summary>
    public static class GameLoading
    {
        public static bool Broken;

        private static readonly string[] Tips =
        {
            "Insert abre o menu do Zênite em qualquer mundo.",
            "Na Forja de Mundos dá para escolher os minérios, a lua e a hora em que o mundo começa.",
            "O baú inicial da Forja aparece ao lado do spawn na primeira vez que o mundo abre.",
            "Esc no inventário Zênite abre e fecha tudo de uma vez.",
            "No mapa, clique com o botão direito para pôr um marcador e dar um nome a ele.",
            "A Pilha Rápida guarda tudo nos baús certos com um clique.",
            "Proteção da base: marque a área e ninguém quebra nada nela sem querer.",
            "Mundos Imenso e Mega precisam de mais memória: crie logo depois de abrir o jogo."
        };

        /// <summary>
        /// Whether a wait is on screen now that the card covers.
        /// </summary>
        public static bool Showing
        {
            get
            {
                if (Broken || !Main.gameMenu || !GameScreensSettings.Look) return false;
                if (Main.menuMode == 10) return true;
                return Main.menuMode == 888 && Main.MenuUI != null && Main.MenuUI.CurrentState is UIWorldLoad;
            }
        }

        /// <summary>
        /// The game's own bar and title on the world screen go far off the screen; the card takes their place.
        /// </summary>
        public static void Update()
        {
            if (!Showing || Main.MenuUI == null) return;
            var state = Main.MenuUI.CurrentState as UIWorldLoad;
            if (state == null) return;

            var moved = false;
            foreach (var child in state.Children)
                if (child.Left.Pixels > -30000f)
                {
                    child.Left.Set(-40000f, 0f);
                    moved = true;
                }

            if (moved) state.Recalculate();
        }

        /// <summary>
        /// How far along the game's own message says it is: its percentage, or all done.
        /// </summary>
        private static float? ShareOf(string message)
        {
            if (string.IsNullOrEmpty(message)) return null;
            var match = System.Text.RegularExpressions.Regex.Match(message, @"(\d+([.,]\d+)?)\s*%");
            if (match.Success)
            {
                float value;
                if (float.TryParse(match.Groups[1].Value.Replace(',', '.'), System.Globalization.NumberStyles.Float,
                        System.Globalization.CultureInfo.InvariantCulture, out value))
                    return MathHelper.Clamp(value / 100f, 0f, 1f);
            }

            var done = Terraria.Localization.Language.GetTextValue("Net.Done");
            if (message.IndexOf("Concluído", StringComparison.OrdinalIgnoreCase) >= 0 ||
                (!string.IsNullOrEmpty(done) && message.IndexOf(done.TrimEnd('!'), StringComparison.OrdinalIgnoreCase) >= 0)) return 1f;
            return null;
        }

        public static void Draw(int screenWidth, int screenHeight)
        {
            var generating = Main.menuMode == 888;
            var progress = generating ? WorldGenerator.CurrentGenerationProgress : null;

            var width = Math.Min(900, screenWidth - 80);
            const int height = 236;
            // The game writes the same message big, at about 28% of the height; the card covers it, under the logo, at
            // the same height as the other screens' cards, raised only as far as it takes to start above that message.
            var top = generating ? Math.Max(screenHeight / 2 - height / 2, (int) Math.Min(232, screenHeight * 0.25f))
                : Math.Min((int) Math.Min(232, screenHeight * 0.25f), (int) (screenHeight * 0.28f) - 30);
            var card = new Rectangle((screenWidth - width) / 2, top, width, height);
            Paint.Shine(card, new Color(120, 84, 200) * 0.4f, 18);
            Paint.Box(card, Paint.Back, Paint.Edge, 16);
            Paint.Fade(new Rectangle(card.X + 20, card.Y + 1, card.Width - 40, 2), Paint.Gold, Paint.Purple, true);

            // The Zenith, turning, as the world is forged.
            var time = (float) Main.GlobalTimeWrappedHourly;
            Main.instance.LoadItem(4956);
            var sword = TextureAssets.Item[4956].Value;
            Main.spriteBatch.Draw(sword, new Vector2(card.X + 62, card.Y + 70), null, Color.White, time * 2.2f,
                new Vector2(sword.Width / 2f, sword.Height / 2f), 1.1f, Microsoft.Xna.Framework.Graphics.SpriteEffects.None, 0f);

            var title = generating ? "Forjando " + (string.IsNullOrEmpty(Main.worldName) ? "o mundo" : Main.worldName) : "Um momento";
            Paint.Title(Paint.Fit(title, card.Width - 150, 0.6f), card.X + 112, card.Y + 46, 0.6f);

            var message = progress != null ? progress.Message : Main.statusText;
            message = (message ?? "").Trim();
            Paint.Text(Paint.Fit(message, card.Width - 150, 0.9f), card.X + 112, card.Y + 86, Paint.Ink, 0.9f);

            var bar = new Rectangle(card.X + 30, card.Y + 120, card.Width - 140, 22);
            if (progress != null)
            {
                var total = (float) MathHelper.Clamp((float) progress.TotalProgress, 0f, 1f);
                Paint.Bar(bar, total, Paint.Purple, Paint.Gold);
                Paint.TextRight((int) (total * 100) + "%", card.Right - 30, bar.Center.Y, Paint.Gold, 0.9f);

                var step = new Rectangle(bar.X, bar.Bottom + 10, bar.Width, 8);
                Paint.Bar(step, (float) MathHelper.Clamp((float) progress.Value, 0f, 1f), new Color(80, 62, 136), new Color(170, 140, 240));
            }
            else
            {
                var share = ShareOf(message);
                if (share.HasValue)
                {
                    Paint.Bar(bar, share.Value, Paint.Purple, Paint.Gold);
                    Paint.TextRight((int) (share.Value * 100) + "%", card.Right - 30, bar.Center.Y, Paint.Gold, 0.9f);
                }
                else
                {
                    // No measure of how much is left: a light running along the bar, always inside it.
                    Paint.Box(bar, Paint.Field, Paint.EdgeSoft, 11);
                    const int glowWidth = 140;
                    var room = bar.Width - 6 - glowWidth;
                    var run = (float) Math.Abs(Math.Sin(time * 1.4f));
                    var glow = new Rectangle(bar.X + 3 + (int) (run * room), bar.Y + 3, glowWidth, bar.Height - 6);
                    Paint.FadeBox(glow, Paint.Purple, Paint.Gold, true, 8);
                }
            }

            Paint.Line_(card.X + 24, card.Bottom - 62, card.Width - 48, Paint.Line);
            var tip = Tips[(int) (time / 7f) % Tips.Length];
            Paint.Text("Dica", card.X + 30, card.Bottom - 34, Paint.Gold, 0.8f);
            Paint.Text(Paint.Fit(tip, card.Width - 120, 0.8f), card.X + 82, card.Bottom - 34, Paint.Soft, 0.8f);
        }
    }
}
