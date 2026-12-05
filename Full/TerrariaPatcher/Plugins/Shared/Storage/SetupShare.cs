using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.GameContent.UI.Chat;

namespace TranscendPlugins.Shared.Storage
{
    /// <summary>
    /// Shares which chest is kept for which kind with the others in the game, through the chat: a vanilla server
    /// only passes on chat, so the setup goes as a short line of code. Whoever has this mod never sees that line,
    /// only a notice with a button to use it; whoever does not see the code.
    /// </summary>
    public static class SetupShare
    {
        /// <summary>
        /// What starts every line of code, with its version. No brackets or colons, which the chat reads as tags.
        /// </summary>
        private const string Mark = "ZPR1";

        /// <summary>
        /// How much of the setup goes in one chat line: whole chests of seven letters each.
        /// </summary>
        private const int ChestsPerLine = 25;

        /// <summary>
        /// The updates between two lines sent, so the chat is not flooded.
        /// </summary>
        private const int SendEvery = 12;

        private static readonly Regex nameTag = new Regex(@"\[n:([^\]]+)\]");

        public sealed class Offer
        {
            public string From;
            public string World;
            public List<KeyValuePair<Point, int>> Links;
        }

        /// <summary>
        /// The last setup someone shared in this world, waiting for the player to use it or not.
        /// </summary>
        public static Offer Pending { get; private set; }

        private static readonly Queue<string> outgoing = new Queue<string>();
        private static readonly Dictionary<string, string[]> arriving = new Dictionary<string, string[]>();
        private static uint lastSent;

        private static string WorldCode
        {
            get { return Base36((uint) Main.worldID, 7); }
        }

        #region Sending

        public static bool CanSend
        {
            get { return Main.netMode == 1 && outgoing.Count == 0; }
        }

        public static void Send()
        {
            if (Main.netMode != 1) return;

            var links = ChestLinks.All();
            if (links.Count == 0)
            {
                Depositor.Tell("Nada para compartilhar: escolha os baús das categorias primeiro.", new Color(255, 170, 90));
                return;
            }

            var lines = (links.Count + ChestsPerLine - 1) / ChestsPerLine;

            for (var line = 0; line < lines; line++)
            {
                var text = new StringBuilder(Mark + "." + WorldCode + "." + (line + 1) + "." + lines + ".");

                for (var i = line * ChestsPerLine; i < Math.Min(links.Count, (line + 1) * ChestsPerLine); i++)
                    text.Append(Base36((uint) links[i].Key.X, 3)).Append(Base36((uint) links[i].Key.Y, 3))
                        .Append(Base36((uint) links[i].Value, 1));

                outgoing.Enqueue(text.ToString());
            }

            Depositor.Tell("Setup enviado para a partida: " + Chests(links.Count) +
                           ". Quem tem o Zênite recebe um aviso para usar.", new Color(150, 235, 120));
        }

        /// <summary>
        /// Sends what is waiting, one line at a time, and keeps watching the chat. Called on every update.
        /// </summary>
        public static void Update()
        {
            if (Main.dedServ) return;

            // The game makes a new chat monitor when its chat style is changed in the settings.
            if (Main.chatMonitor != null && !(Main.chatMonitor is Watcher)) Main.chatMonitor = new Watcher(Main.chatMonitor);

            if (Main.gameMenu)
            {
                outgoing.Clear();
                arriving.Clear();
                Pending = null;
                return;
            }

            if (Pending != null && Pending.World != WorldCode) Pending = null;

            if (outgoing.Count == 0 || Main.netMode != 1 || Main.GameUpdateCount - lastSent < SendEvery) return;

            lastSent = Main.GameUpdateCount;
            ChatHelper.SendChatMessageFromClient(new ChatMessage(outgoing.Dequeue()));
        }

        #endregion

        #region Receiving

        /// <summary>
        /// Reads a chat line. Returns true for a line of shared setup, which is then not shown.
        /// </summary>
        public static bool Take(string line)
        {
            if (string.IsNullOrEmpty(line)) return false;

            var at = line.IndexOf(Mark + ".", StringComparison.Ordinal);
            if (at < 0) return false;

            var fields = line.Substring(at).Trim().Split('.');
            int part, total;
            if (fields.Length != 5 || !int.TryParse(fields[2], out part) || !int.TryParse(fields[3], out total) ||
                part < 1 || total < 1 || part > total || total > 40 || fields[4].Length % 7 != 0)
                return false;

            var match = nameTag.Match(line);
            var from = match.Success ? match.Groups[1].Value : "";

            QuietBubble(from);

            // One's own setup comes back from the server too, and a setup for another world means nothing here.
            if (from.Length == 0 || Main.gameMenu || from == Main.LocalPlayer.name || fields[1] != WorldCode) return true;

            var key = from + "|" + fields[1] + "|" + total;
            string[] pieces;
            if (!arriving.TryGetValue(key, out pieces)) arriving[key] = pieces = new string[total];
            pieces[part - 1] = fields[4];

            if (Array.IndexOf(pieces, null) >= 0) return true;

            arriving.Remove(key);

            var links = new List<KeyValuePair<Point, int>>();
            foreach (var piece in pieces)
                for (var i = 0; i + 7 <= piece.Length; i += 7)
                {
                    int x, y, kind;
                    if (!FromBase36(piece.Substring(i, 3), out x) || !FromBase36(piece.Substring(i + 3, 3), out y) ||
                        !FromBase36(piece.Substring(i + 6, 1), out kind) || StorageCategories.Get(kind) == null)
                        continue;

                    links.Add(new KeyValuePair<Point, int>(new Point(x, y), kind));
                }

            if (links.Count == 0) return true;

            Pending = new Offer { From = from, World = fields[1], Links = links };
            Main.NewText("Pilha Rápida: " + from + " compartilhou o setup dos baús (" + Chests(links.Count) +
                         "). Abra a Pilha Rápida para usar.", 255, 231, 69);
            return true;
        }

        /// <summary>
        /// The game also shows a chat line over the head of who sent it, where the code would show.
        /// </summary>
        private static void QuietBubble(string from)
        {
            if (from.Length == 0) return;

            foreach (var player in Main.player)
                if (player != null && player.active && player.name == from) player.chatOverhead.timeLeft = 0;
        }

        /// <summary>
        /// Keeps the shared setup in place of the player's own, in this world.
        /// </summary>
        public static void Use()
        {
            var offer = Pending;
            if (offer == null) return;

            Pending = null;
            ChestLinks.ReplaceAll(offer.Links);
            Depositor.Tell("Agora você usa o setup de " + offer.From + ": " + Chests(offer.Links.Count) + ".",
                new Color(150, 235, 120));
        }

        public static void Ignore()
        {
            Pending = null;
        }

        #endregion

        private static string Chests(int count)
        {
            return count == 1 ? "1 baú" : count + " baús";
        }

        private const string Digits = "0123456789abcdefghijklmnopqrstuvwxyz";

        private static string Base36(uint value, int width)
        {
            var text = new StringBuilder();
            do
            {
                text.Insert(0, Digits[(int) (value % 36)]);
                value /= 36;
            } while (value > 0);

            while (text.Length < width) text.Insert(0, '0');
            return text.ToString();
        }

        private static bool FromBase36(string text, out int value)
        {
            value = 0;
            foreach (var letter in text)
            {
                var digit = Digits.IndexOf(char.ToLowerInvariant(letter));
                if (digit < 0) return false;
                value = value * 36 + digit;
            }

            return true;
        }

        /// <summary>
        /// Stands in front of the game's chat monitor and holds back the lines of shared setup.
        /// </summary>
        private sealed class Watcher : IChatMonitor
        {
            private readonly IChatMonitor inner;

            public Watcher(IChatMonitor inner)
            {
                this.inner = inner;
            }

            public void NewText(string newText, byte R = 255, byte G = 255, byte B = 255)
            {
                if (!Safe(newText)) inner.NewText(newText, R, G, B);
            }

            public void NewTextMultiline(string text, bool force = false, Color c = default(Color), int WidthLimit = -1)
            {
                if (!Safe(text)) inner.NewTextMultiline(text, force, c, WidthLimit);
            }

            /// <summary>
            /// Never lets a mistake here lose a line of chat.
            /// </summary>
            private static bool Safe(string text)
            {
                try
                {
                    return Take(text);
                }
                catch (Exception)
                {
                    return false;
                }
            }

            public void DrawChat(bool drawingPlayerChat)
            {
                inner.DrawChat(drawingPlayerChat);
            }

            public void Clear()
            {
                inner.Clear();
            }

            public void Update()
            {
                inner.Update();
            }

            public void Offset(int linesOffset)
            {
                inner.Offset(linesOffset);
            }

            public void ResetOffset()
            {
                inner.ResetOffset();
            }
        }
    }
}
