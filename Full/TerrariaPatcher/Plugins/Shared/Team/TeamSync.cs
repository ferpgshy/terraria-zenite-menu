using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Xna.Framework;
using Newtonsoft.Json.Linq;
using Terraria;
using Terraria.ID;
using TranscendPlugins.Shared.Storage;
using TranscendPlugins.Shared.UI;

namespace TranscendPlugins.Shared.Team
{
    /// <summary>
    /// The Modo Zênite: everyone with the menu in the same world, in one room on the Zênite server, where whatever
    /// each of them follows is kept the same for all, as it changes. The room keeps every change in order; the state
    /// is what those changes add up to, so anyone can change it and everyone gets the same result.
    ///
    /// Each thing followed is a channel, and its state a list of short texts: the protected rectangles, the chests
    /// with their kinds, the trash's items. A change is a few of them taken out ("-") and put in ("+"). A chest is
    /// one per place, so putting one in replaces whatever that place had. Nothing is there twice.
    /// </summary>
    public static class TeamSync
    {
        public const int Protection = 0, Chests = 1, Trash = 2;

        /// <summary>
        /// The Zênite server. A line "Servidor" in the section "Time" of ZeniteMenu.ini takes its place, to test.
        /// </summary>
        public const string DefaultServer = "wss://sala-zenite.sala-zenite.workers.dev";

        private static readonly string[] Codes = { "p", "b", "l" };
        public static readonly string[] Names = { "a proteção da base", "a Pilha Rápida", "a lista do lixo" };

        /// <summary>
        /// When a channel has this many changes, its whole state is sent in their place.
        /// </summary>
        private const int TooManyChanges = 150;

        private const int CheckEvery = 20;

        public sealed class Member
        {
            public string Id, Name, Edition, Version;
            public int Team;

            /// <summary>
            /// What they have on that only their own game would show: see <see cref="TeamLook"/>.
            /// </summary>
            public JObject Look;

            /// <summary>
            /// Where their cursor is, for the light they carry on it, and when that was heard.
            /// </summary>
            public Vector2? Aim;
            public uint AimAt;
        }

        /// <summary>
        /// Someone else in the room, by the name their character has in this world.
        /// </summary>
        public static Member MemberNamed(string name)
        {
            foreach (var member in Members)
                if (member.Id != me && member.Name == name) return member;

            return null;
        }

        private sealed class Change
        {
            public long Seq;
            public int Channel;
            public string Text;
            public string From;
            public string Who;
            public int Nonce;
        }

        /// <summary>
        /// Which channels the player follows. Set by the plugin from its settings.
        /// </summary>
        public static readonly bool[] Follow = new bool[3];

        /// <summary>
        /// This game's mark in the room, new every time the game starts.
        /// </summary>
        private static readonly string me = Guid.NewGuid().ToString("N").Substring(0, 16);

        private static readonly List<Change> log = new List<Change>();
        private static readonly List<Change> waiting = new List<Change>();
        private static readonly List<string>[] bases = new List<string>[3];
        private static readonly bool[] merged = new bool[3];
        private static readonly bool[] followed = new bool[3];
        private static readonly uint[] toldAt = new uint[3];

        private static TeamLink link;
        private static string room;
        private static bool ready;
        private static int nonce;
        private static int lastTeam = -1;
        private static uint checkedAt, compactedAt, aimedAt;
        private static string lastLook;
        private static Vector2 lastAim;
        private static string problem;

        public static List<Member> Members = new List<Member>();

        #region State for the menu

        public static bool Configured
        {
            get { return Server.Length > 0; }
        }

        public static bool Connected
        {
            get { return ready; }
        }

        public static string Status
        {
            get
            {
                if (!Configured) return "O servidor do Modo Zênite ainda não foi configurado nesta versão.";
                if (room == null) return Main.gameMenu ? "Entre num mundo para entrar na sala dele." : "Desligado.";
                if (ready) return Members.Count <= 1 ? "Conectado. Só você na sala deste mundo por enquanto." :
                    "Conectado. " + Members.Count + " na sala deste mundo.";
                if (problem != null) return "Sem conexão (" + problem + "). Tentando de novo…";
                return "Conectando…";
            }
        }

        private static string server;
        private static uint serverReadAt;

        /// <summary>
        /// Read from the settings file once a second at most, as the menu asks on every frame.
        /// </summary>
        private static string Server
        {
            get
            {
                if (server != null && Main.GameUpdateCount - serverReadAt < 60) return server;

                serverReadAt = Main.GameUpdateCount;
                var custom = MenuStore.Read("Time", "Servidor", "").Trim();
                server = custom.Length > 0 ? custom : DefaultServer;
                return server;
            }
        }

        #endregion

        #region The room

        /// <summary>
        /// Called on every update, by the plugin. Joins the room of the world being played while on, and keeps up.
        /// </summary>
        public static void Update(bool on)
        {
            // An old version stays out of the room until it is updated.
            var wanted = on && Configured && !ModUpdate.IsOutdated ? RoomOf() : null;

            if (wanted != room)
            {
                Leave();
                if (wanted != null) Join(wanted);
            }

            if (link == null) return;

            string text;
            var handled = 0;
            while (handled++ < 200 && (text = link.Next()) != null)
            {
                try
                {
                    Handle(text);
                }
                catch (Exception)
                {
                    // A message that makes no sense is left out.
                }
            }

            SendAim();

            if (Main.GameUpdateCount - checkedAt < CheckEvery) return;
            checkedAt = Main.GameUpdateCount;

            for (var channel = 0; channel < Codes.Length; channel++)
            {
                if (Follow[channel] && !followed[channel]) merged[channel] = false;
                followed[channel] = Follow[channel];

                if (!Follow[channel]) continue;

                if (ready && !merged[channel]) Merge(channel);
                else if (merged[channel]) Notice(channel);
            }

            // The team and what this player has on, whenever they change.
            var team = Main.LocalPlayer.team;
            var look = TeamLook.Mine();
            var lookText = look.ToString(Newtonsoft.Json.Formatting.None);
            if (ready && (team != lastTeam || lookText != lastLook))
            {
                lastTeam = team;
                lastLook = lookText;
                link.Send(new JObject { { "t", "eu" }, { "time", team }, { "fx", look } }.ToString(Newtonsoft.Json.Formatting.None));
            }

            if (ready && Main.GameUpdateCount - compactedAt > 600)
            {
                compactedAt = Main.GameUpdateCount;
                Compact();
            }
        }

        /// <summary>
        /// The room of the world being played: every world has an id of its own, which a server sends to whoever
        /// joins, so the same world always has the same room, alone or online.
        /// </summary>
        private static string RoomOf()
        {
            if (Main.gameMenu || Main.ActiveWorldFileData == null) return null;

            var id = Main.ActiveWorldFileData.UniqueId;
            var text = id != Guid.Empty ? id.ToString("N") : Main.worldID + ":" + Main.worldName;

            using (var sha = SHA256.Create())
            {
                var hash = sha.ComputeHash(Encoding.UTF8.GetBytes("zenite-sala:" + text));
                return string.Concat(hash.Select(part => part.ToString("x2")).ToArray());
            }
        }

        private static void Join(string id)
        {
            room = id;
            ready = false;
            problem = null;
            log.Clear();
            waiting.Clear();
            Members = new List<Member>();
            for (var channel = 0; channel < bases.Length; channel++)
            {
                bases[channel] = null;
                merged[channel] = false;
            }

            Uri address;
            if (!Uri.TryCreate(Server.TrimEnd('/') + "/sala/" + id, UriKind.Absolute, out address))
            {
                problem = "endereço do servidor errado";
                return;
            }

            link = new TeamLink(address);
        }

        private static void Leave()
        {
            if (link != null) link.Dispose();

            link = null;
            room = null;
            ready = false;
            problem = null;
            lastTeam = -1;
            lastLook = null;
            Members = new List<Member>();
            TeamLook.ShrinkAll();
        }

        private static void Handle(string text)
        {
            if (text == TeamLink.Opened)
            {
                problem = null;
                lastTeam = Main.LocalPlayer.team;
                var look = TeamLook.Mine();
                lastLook = look.ToString(Newtonsoft.Json.Formatting.None);
                link.Send(new JObject
                {
                    { "t", "oi" }, { "id", me }, { "nome", Main.LocalPlayer.name },
#if LIGHT
                    { "ed", "Light" },
#else
                    { "ed", "Full" },
#endif
                    { "v", ModUpdate.Version }, { "time", lastTeam }, { "fx", look }
                }.ToString(Newtonsoft.Json.Formatting.None));
                return;
            }

            if (text.StartsWith(TeamLink.Closed, StringComparison.Ordinal))
            {
                ready = false;
                problem = text.Substring(TeamLink.Closed.Length);
                return;
            }

            var message = JObject.Parse(text);
            switch ((string) message["t"])
            {
                case "bem":
                    Welcome(message);
                    return;
                case "op":
                    Arrived(ToChange((long) message["s"], (string) message["c"], (string) message["o"], (string) message["de"],
                        (string) message["id"], (int) message["n"]));
                    return;
                case "nao":
                    Refused((int) message["n"]);
                    return;
                case "membros":
                    TakeMembers((JArray) message["lista"]);
                    return;
                case "mira":
                    var aiming = Members.FirstOrDefault(member => member.Id == (string) message["id"]);
                    if (aiming != null)
                    {
                        aiming.Aim = new Vector2((float) message["x"], (float) message["y"]);
                        aiming.AimAt = Main.GameUpdateCount;
                    }

                    return;
                case "erro":
                    problem = (string) message["msg"];
                    return;
            }
        }

        private static Change ToChange(long seq, string code, string text, string from, string who, int number)
        {
            var channel = Array.IndexOf(Codes, code);
            return channel < 0 || text == null
                ? null
                : new Change { Seq = seq, Channel = channel, Text = text, From = from ?? "?", Who = who ?? "", Nonce = number };
        }

        /// <summary>
        /// Everything the room has, when a connection is made: the changes so far, and who is there.
        /// </summary>
        private static void Welcome(JObject message)
        {
            log.Clear();
            foreach (JArray row in (JArray) message["ops"])
            {
                var change = ToChange((long) row[0], (string) row[1], (string) row[2], (string) row[3], (string) row[4],
                    (int) row[5]);
                if (change != null) log.Add(change);
            }

            TakeMembers((JArray) message["membros"], true);
            ready = true;

            // What was sent before the connection fell and did arrive is in the room now.
            waiting.RemoveAll(change => log.Any(done => done.Who == me && done.Nonce == change.Nonce));
            foreach (var change in waiting) SendChange(change, -1);

            for (var channel = 0; channel < Codes.Length; channel++)
            {
                if (!Follow[channel] || !merged[channel]) continue;

                // A room that lost everything (unused for months) gets the player's own again, rather than emptying it.
                if (log.All(change => change.Channel != channel) && waiting.All(change => change.Channel != channel))
                    merged[channel] = false;
                else
                    Apply(channel, null);
            }
        }

        private static void Arrived(Change change)
        {
            if (change == null) return;

            if (change.Who == me) waiting.RemoveAll(mine => mine.Nonce == change.Nonce);

            // A whole state takes the place of every change before it.
            if (change.Text.StartsWith("=", StringComparison.Ordinal))
                log.RemoveAll(old => old.Channel == change.Channel && old.Seq < change.Seq);

            log.Add(change);

            if (!Follow[change.Channel] || !merged[change.Channel]) return;

            Apply(change.Channel, change.Who == me ? null : change.From);
        }

        private static void Refused(int number)
        {
            var refused = waiting.FirstOrDefault(change => change.Nonce == number);
            if (refused == null) return;

            waiting.Remove(refused);

            // A whole state is refused when someone changed something first, and is simply tried later.
            if (!refused.Text.StartsWith("=", StringComparison.Ordinal))
                Main.NewText("Modo Zênite: a sala está cheia e não guardou a sua mudança em " + Names[refused.Channel] + ".",
                    255, 170, 90);

            if (Follow[refused.Channel] && merged[refused.Channel]) Apply(refused.Channel, null);
        }

        private static void TakeMembers(JArray list, bool quiet = false)
        {
            var before = Members;
            var now = new List<Member>();

            foreach (JObject entry in list)
                now.Add(new Member
                {
                    Id = (string) entry["id"], Name = (string) entry["nome"] ?? "?", Edition = (string) entry["ed"] ?? "",
                    Version = (string) entry["v"] ?? "", Team = entry["time"] == null ? 0 : (int) entry["time"],
                    Look = entry["fx"] as JObject
                });

            // Where a cursor was is kept for whoever is still there.
            foreach (var member in now)
            {
                var old = before.FirstOrDefault(other => other.Id == member.Id);
                if (old == null) continue;

                member.Aim = old.Aim;
                member.AimAt = old.AimAt;
            }

            Members = now;
            if (quiet) return;

            foreach (var member in now)
                if (member.Id != me && before.All(old => old.Id != member.Id))
                    Main.NewText("Modo Zênite: " + member.Name + " entrou na sala deste mundo.", 120, 200, 255);

            foreach (var member in before)
                if (member.Id != me && now.All(old => old.Id != member.Id))
                    Main.NewText("Modo Zênite: " + member.Name + " saiu da sala.", 150, 150, 170);
        }

        #endregion

        /// <summary>
        /// With a light on the cursor, where the cursor is, five times a second while it moves, and only online with
        /// someone else in the room to see it.
        /// </summary>
        private static void SendAim()
        {
            if (!ready || Main.netMode != 1 || Members.Count < 2 || lastLook == null || !lastLook.Contains("\"lc\"")) return;
            if (Main.GameUpdateCount - aimedAt < 12) return;

            var aim = Main.MouseWorld;
            if (Vector2.Distance(aim, lastAim) < 8f) return;

            aimedAt = Main.GameUpdateCount;
            lastAim = aim;
            link.Send(new JObject { { "t", "mira" }, { "x", (int) aim.X }, { "y", (int) aim.Y } }.ToString(Newtonsoft.Json.Formatting.None));
        }

        #region Changes

        private static void SendChange(Change change, long since)
        {
            if (link == null || !ready) return;

            var message = new JObject
            {
                { "t", "op" }, { "c", Codes[change.Channel] }, { "o", change.Text }, { "n", change.Nonce }
            };
            if (since >= 0) message["base"] = since;

            link.Send(message.ToString(Newtonsoft.Json.Formatting.None));
        }

        private static void Keep(int channel, string text, long since = -1)
        {
            var change = new Change { Channel = channel, Text = text, Who = me, Nonce = ++nonce };
            waiting.Add(change);
            SendChange(change, since);
        }

        /// <summary>
        /// Sends what the player changed in a followed channel since it was last looked at.
        /// </summary>
        private static void Notice(int channel)
        {
            var mine = ReadLocal(channel);
            var before = bases[channel];
            if (before == null || Same(before, mine)) return;

            var changes = new StringBuilder();
            foreach (var item in Without(before, mine)) Add(changes, "-" + item);
            foreach (var item in Without(mine, before)) Add(changes, "+" + item);

            bases[channel] = mine;
            if (changes.Length > 0) Keep(channel, changes.ToString());
        }

        /// <summary>
        /// The first time a channel is followed in this room: what the player has that the room does not is added to
        /// it, and from then on the player's is the room's. Nothing of the room's is taken away.
        /// </summary>
        private static void Merge(int channel)
        {
            merged[channel] = true;

            var room = State(channel);
            var changes = new StringBuilder();

            foreach (var item in ReadLocal(channel))
            {
                if (room.Contains(item)) continue;

                var key = KeyOf(channel, item);
                if (room.Any(other => KeyOf(channel, other) == key)) continue;

                Add(changes, "+" + item);
            }

            if (changes.Length > 0) Keep(channel, changes.ToString());

            Apply(channel, null);
        }

        /// <summary>
        /// Puts what the room adds up to in place of the player's own, telling who changed it.
        /// </summary>
        private static void Apply(int channel, string by)
        {
            // Whatever the player did in the meantime goes first, so it is not lost.
            if (bases[channel] != null) Notice(channel);

            var state = State(channel);
            var mine = ReadLocal(channel);

            if (!Same(state, mine))
            {
                WriteLocal(channel, state);

                if (by != null && Main.GameUpdateCount - toldAt[channel] > 300)
                {
                    toldAt[channel] = Main.GameUpdateCount;
                    Main.NewText("Modo Zênite: " + by + " mudou " + Names[channel] + ".", 120, 200, 255);
                }
            }

            bases[channel] = ReadLocal(channel);
        }

        /// <summary>
        /// A channel with too many changes is sent whole, which the room keeps in their place.
        /// </summary>
        private static void Compact()
        {
            for (var channel = 0; channel < Codes.Length; channel++)
            {
                if (!Follow[channel] || !merged[channel]) continue;
                if (waiting.Any(change => change.Channel == channel)) continue;

                var changes = log.Where(change => change.Channel == channel).ToList();
                if (changes.Count < TooManyChanges) continue;

                var whole = new StringBuilder("=");
                foreach (var item in State(channel)) Add(whole, "+" + item, whole.Length > 1);
                Keep(channel, whole.ToString(), changes[changes.Count - 1].Seq);
            }
        }

        private static void Add(StringBuilder text, string item, bool separate = true)
        {
            if (separate && text.Length > 0) text.Append(';');
            text.Append(item);
        }

        /// <summary>
        /// What a channel adds up to: the room's changes in order, then the player's that have not come back yet.
        /// </summary>
        private static List<string> State(int channel)
        {
            var state = new List<string>();

            foreach (var change in log.Concat(waiting))
            {
                if (change.Channel != channel) continue;

                var text = change.Text;
                if (text.StartsWith("=", StringComparison.Ordinal))
                {
                    state.Clear();
                    text = text.Substring(1);
                }

                foreach (var part in text.Split(';'))
                {
                    if (part.Length < 2) continue;

                    var item = part.Substring(1);
                    if (!IsValid(channel, item)) continue;

                    if (part[0] == '-')
                    {
                        state.Remove(item);
                        continue;
                    }

                    if (part[0] != '+') continue;

                    var key = KeyOf(channel, item);
                    state.RemoveAll(other => KeyOf(channel, other) == key);
                    state.Add(item);
                }
            }

            return state;
        }

        /// <summary>
        /// What makes two items the same one: the place, for a chest; the whole text, for a rectangle or an item. So
        /// nothing is there twice, even when two players send the same at once.
        /// </summary>
        private static string KeyOf(int channel, string item)
        {
            if (channel != Chests) return item;

            var last = item.LastIndexOf(',');
            return last < 0 ? item : item.Substring(0, last);
        }

        private static bool Same(List<string> left, List<string> right)
        {
            if (left.Count != right.Count) return false;

            var sortedLeft = left.OrderBy(item => item, StringComparer.Ordinal);
            var sortedRight = right.OrderBy(item => item, StringComparer.Ordinal);
            return sortedLeft.SequenceEqual(sortedRight);
        }

        /// <summary>
        /// What one list has more of than the other, counting repeats.
        /// </summary>
        private static List<string> Without(List<string> from, List<string> taking)
        {
            var left = new List<string>(from);
            foreach (var item in taking) left.Remove(item);
            return left;
        }

        #endregion

        #region The player's own

        private static bool IsValid(int channel, string item)
        {
            var numbers = Numbers(item);
            if (numbers == null) return false;

            switch (channel)
            {
                case Protection:
                    return numbers.Length == 4 && numbers[0] >= 0 && numbers[1] >= 0 && numbers[0] < 20000 &&
                           numbers[1] < 20000 && numbers[2] >= 1 && numbers[3] >= 1 && numbers[2] <= Guard.MostSide &&
                           numbers[3] <= Guard.MostSide;
                case Chests:
                    return numbers.Length == 3 && numbers[0] >= 0 && numbers[1] >= 0 && numbers[0] < 20000 &&
                           numbers[1] < 20000 && StorageCategories.Get(numbers[2]) != null;
                default:
                    return numbers.Length == 1 && numbers[0] > 0 && numbers[0] < ItemID.Count;
            }
        }

        private static int[] Numbers(string item)
        {
            var parts = item.Split(',');
            var numbers = new int[parts.Length];
            for (var i = 0; i < parts.Length; i++)
                if (!int.TryParse(parts[i], out numbers[i])) return null;

            return numbers;
        }

        private static List<string> ReadLocal(int channel)
        {
            switch (channel)
            {
                case Protection:
                    return Guard.Areas.Select(area => area.X + "," + area.Y + "," + area.Width + "," + area.Height).ToList();
                case Chests:
                    return ChestLinks.All().Select(link => link.Key.X + "," + link.Key.Y + "," + link.Value).ToList();
                default:
                    return TrashPicker.ListedItems().Select(item => item.ToString()).ToList();
            }
        }

        private static void WriteLocal(int channel, List<string> state)
        {
            switch (channel)
            {
                case Protection:
                    Guard.Take(state.Select(item =>
                    {
                        var numbers = Numbers(item);
                        return new Rectangle(numbers[0], numbers[1], numbers[2], numbers[3]);
                    }).ToList(), false);
                    return;
                case Chests:
                    ChestLinks.ReplaceAll(state.Select(item =>
                    {
                        var numbers = Numbers(item);
                        return new KeyValuePair<Point, int>(new Point(numbers[0], numbers[1]), numbers[2]);
                    }).ToList());
                    return;
                default:
                    TrashPicker.SetListed(state.Select(int.Parse));
                    return;
            }
        }

        #endregion
    }
}
