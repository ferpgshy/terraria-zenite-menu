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
    /// Shares a setup with the others in the game, through the chat: a vanilla server only passes on chat, so it goes
    /// as short lines of code. Whoever has this mod never sees those lines, only a notice and, in the window the
    /// setup belongs to, a choice to use it; whoever does not see the code. Three things can be shared: which chest
    /// keeps which kind, the protected parts of the base, and the automatic trash's list.
    /// </summary>
    public static class SetupShare
    {
        public const int Chests = 0, Protection = 1, Trash = 2;

        /// <summary>
        /// What starts each kind of line, with its version. No brackets or colons, which the chat reads as tags.
        /// </summary>
        private static readonly string[] Marks = { "ZPR1", "ZPB1", "ZLX1" };

        /// <summary>
        /// The letters one chest, one area or one item takes.
        /// </summary>
        private static readonly int[] Widths = { 7, 10, 3 };

        /// <summary>
        /// Whether the setup only means something in the world it was made in.
        /// </summary>
        private static readonly bool[] OfAWorld = { true, true, false };

        private static readonly string[] Things = { "o setup dos baús", "a proteção da base", "a lista do Lixo automático" };

        /// <summary>
        /// How many letters of setup go in one chat line, at most.
        /// </summary>
        private const int LettersPerLine = 180;

        /// <summary>
        /// The updates between two lines sent, so the chat is not flooded.
        /// </summary>
        private const int SendEvery = 12;

        private static readonly Regex nameTag = new Regex(@"\[n:([^\]]+)\]");

        public sealed class Offer
        {
            public string From;
            public int Kind;
            public string World;
            public string Payload;

            public int Count
            {
                get { return Payload.Length / Widths[Kind]; }
            }
        }

        private static readonly Offer[] pending = new Offer[Marks.Length];

        public static Offer PendingOf(int kind)
        {
            return pending[kind];
        }

        /// <summary>
        /// The chests' setup someone shared in this world, waiting for the player to use it or not.
        /// </summary>
        public static Offer Pending
        {
            get { return pending[Chests]; }
        }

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

        /// <summary>
        /// Sends which chest keeps which kind.
        /// </summary>
        public static void Send()
        {
            var links = ChestLinks.All();
            var text = new StringBuilder();
            foreach (var link in links)
                text.Append(Base36((uint) link.Key.X, 3)).Append(Base36((uint) link.Key.Y, 3)).Append(Base36((uint) link.Value, 1));

            Send(Chests, text.ToString(), "Nada para compartilhar: escolha os baús das categorias primeiro.");
        }

        public static void SendProtection()
        {
            var text = new StringBuilder();
            foreach (var area in Guard.Areas)
                text.Append(Base36((uint) area.X, 3)).Append(Base36((uint) area.Y, 3)).Append(Base36((uint) area.Width, 2))
                    .Append(Base36((uint) area.Height, 2));

            Send(Protection, text.ToString(), "Nada para compartilhar: marque os blocos protegidos primeiro.");
        }

        public static void SendTrash(int[] items)
        {
            var text = new StringBuilder();
            foreach (var item in items ?? new int[0])
                if (item > 0) text.Append(Base36((uint) item, 3));

            Send(Trash, text.ToString(), "Nada para compartilhar: a lista do Lixo automático está vazia.");
        }

        private static void Send(int kind, string payload, string empty)
        {
            if (Main.netMode != 1 || !CanSend) return;

            if (payload.Length == 0)
            {
                Depositor.Tell(empty, new Color(255, 170, 90));
                return;
            }

            var width = Widths[kind];
            var perLine = LettersPerLine / width * width;
            var lines = (payload.Length + perLine - 1) / perLine;
            var world = OfAWorld[kind] ? WorldCode : "0";

            for (var line = 0; line < lines; line++)
            {
                var piece = payload.Substring(line * perLine, Math.Min(perLine, payload.Length - line * perLine));
                outgoing.Enqueue(Marks[kind] + "." + world + "." + (line + 1) + "." + lines + "." + piece);
            }

            Main.NewText("Enviado para a partida: " + Things[kind] + " (" + Amount(kind, payload.Length / width) +
                         "). Quem tem o Zênite recebe um aviso para usar.", 150, 235, 120);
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
                for (var kind = 0; kind < pending.Length; kind++) pending[kind] = null;
                return;
            }

            for (var kind = 0; kind < pending.Length; kind++)
                if (pending[kind] != null && OfAWorld[kind] && pending[kind].World != WorldCode) pending[kind] = null;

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

            for (var kind = 0; kind < Marks.Length; kind++)
            {
                var at = line.IndexOf(Marks[kind] + ".", StringComparison.Ordinal);
                if (at >= 0) return Take(line, kind, line.Substring(at));
            }

            return false;
        }

        private static bool Take(string line, int kind, string code)
        {
            var fields = code.Trim().Split('.');
            int part, total;
            if (fields.Length != 5 || !int.TryParse(fields[2], out part) || !int.TryParse(fields[3], out total) ||
                part < 1 || total < 1 || part > total || total > 60 || fields[4].Length % Widths[kind] != 0)
                return false;

            var match = nameTag.Match(line);
            var from = match.Success ? match.Groups[1].Value : "";

            QuietBubble(from);

            // One's own setup comes back from the server too, and a setup for another world means nothing here.
            if (from.Length == 0 || Main.gameMenu || from == Main.LocalPlayer.name) return true;
            if (OfAWorld[kind] && fields[1] != WorldCode) return true;

            var key = kind + "|" + from + "|" + fields[1] + "|" + total;
            string[] pieces;
            if (!arriving.TryGetValue(key, out pieces)) arriving[key] = pieces = new string[total];
            pieces[part - 1] = fields[4];

            if (Array.IndexOf(pieces, null) >= 0) return true;

            arriving.Remove(key);

            var offer = new Offer { From = from, Kind = kind, World = fields[1], Payload = string.Concat(pieces) };
            if (offer.Count == 0) return true;

            pending[kind] = offer;

            var where = kind == Chests ? "Abra a Pilha Rápida" : kind == Protection ? "Abra a Proteção da base" :
                "Abra Itens > Lixo automático > Escolher itens";
            Main.NewText(from + " compartilhou " + Things[kind] + " (" + Amount(kind, offer.Count) + "). " + where +
                         " para usar.", 255, 231, 69);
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

        #endregion

        #region Using

        /// <summary>
        /// Keeps the shared chests' setup in place of the player's own, in this world.
        /// </summary>
        public static void Use()
        {
            var offer = pending[Chests];
            if (offer == null) return;

            pending[Chests] = null;

            var links = new List<KeyValuePair<Point, int>>();
            foreach (var entry in Entries(offer))
            {
                int x, y, kind;
                if (FromBase36(entry.Substring(0, 3), out x) && FromBase36(entry.Substring(3, 3), out y) &&
                    FromBase36(entry.Substring(6, 1), out kind) && StorageCategories.Get(kind) != null)
                    links.Add(new KeyValuePair<Point, int>(new Point(x, y), kind));
            }

            ChestLinks.ReplaceAll(links);
            Depositor.Tell("Agora você usa o setup de " + offer.From + ": " + Amount(Chests, links.Count) + ".",
                new Color(150, 235, 120));
        }

        public static void Ignore()
        {
            pending[Chests] = null;
        }

        public static void Ignore(int kind)
        {
            pending[kind] = null;
        }

        /// <summary>
        /// Takes the shared protected areas, in place of the player's own or as well as them.
        /// </summary>
        public static void UseProtection(bool keepMine)
        {
            var offer = pending[Protection];
            if (offer == null) return;

            pending[Protection] = null;

            var areas = new List<Rectangle>();
            foreach (var entry in Entries(offer))
            {
                int x, y, width, height;
                if (FromBase36(entry.Substring(0, 3), out x) && FromBase36(entry.Substring(3, 3), out y) &&
                    FromBase36(entry.Substring(6, 2), out width) && FromBase36(entry.Substring(8, 2), out height) &&
                    width > 0 && height > 0)
                    areas.Add(new Rectangle(x, y, width, height));
            }

            Guard.Take(areas, keepMine);
            Main.NewText("Proteção da base: agora você " + (keepMine ? "também usa" : "usa") + " as áreas de " +
                         offer.From + " (" + Amount(Protection, areas.Count) + ").", 150, 235, 120);
        }

        /// <summary>
        /// The items of a shared trash list, and forgets the offer.
        /// </summary>
        public static int[] TakeTrash()
        {
            var offer = pending[Trash];
            if (offer == null) return new int[0];

            pending[Trash] = null;

            var items = new List<int>();
            foreach (var entry in Entries(offer))
            {
                int item;
                if (FromBase36(entry, out item) && item > 0 && item < Terraria.ID.ItemID.Count && !items.Contains(item))
                    items.Add(item);
            }

            return items.ToArray();
        }

        private static IEnumerable<string> Entries(Offer offer)
        {
            var width = Widths[offer.Kind];
            for (var i = 0; i + width <= offer.Payload.Length; i += width) yield return offer.Payload.Substring(i, width);
        }

        #endregion

        public static string Amount(int kind, int count)
        {
            if (kind == Chests) return count == 1 ? "1 baú" : count + " baús";
            if (kind == Protection) return count == 1 ? "1 área" : count + " áreas";
            return count == 1 ? "1 item" : count + " itens";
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
