using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Xna.Framework;
using Terraria;
using TranscendPlugins.Shared.UI;

namespace TranscendPlugins.Shared.Quests
{
    /// <summary>
    /// Which quests this character has reached in this world, which rewards it has picked up, and how the player wants
    /// the quests shown. Kept in the menu's own settings file, one line per character and world.
    /// </summary>
    public static class QuestState
    {
        public const int StoryAndSide = 0;
        public const int StoryOnly = 1;
        public const int Free = 2;

        /// <summary>
        /// Whether a quest gives a reward. The light version creates nothing, so there the quests only guide.
        /// </summary>
#if LIGHT
        public static readonly bool Rewards = false;

        private const bool Locked = false;
#else
        /// <summary>
        /// The Full's Legit mode gives no rewards either.
        /// </summary>
        public static bool Rewards
        {
            get { return !TranscendPlugins.Shared.Edition.Legit; }
        }

        /// <summary>
        /// The full version gives nothing until its password has been typed.
        /// </summary>
        private static bool Locked
        {
            get { return TranscendPlugins.Shared.UI.FullLock.IsLocked || TranscendPlugins.Shared.UI.ModUpdate.IsOutdated; }
        }
#endif


        public static readonly string[] ModeNames = { "História + paralelas", "Só a história", "Lista livre" };

        private const string Section = "Missoes";
        private const int CheckEvery = 30;

        private static readonly HashSet<string> reached = new HashSet<string>();
        private static readonly HashSet<string> claimed = new HashSet<string>();

        private static string key;
        private static string followed;
        private static uint lastCheck;
        private static int? mode;
        private static bool? tracker;

        /// <summary>
        /// Goes up whenever something changes, so what shows the quests knows to look again.
        /// </summary>
        public static int Version { get; private set; }

        #region What the player chose

        public static int Mode
        {
            get
            {
                if (!mode.HasValue)
                {
                    int read;
                    mode = int.TryParse(MenuStore.Read(Section, "Modo", "0"), out read) && read >= 0 && read <= 2 ? read : 0;
                }

                return mode.Value;
            }
            set
            {
                mode = value;
                MenuStore.Write(Section, "Modo", value.ToString());
                Version++;
            }
        }

        public static bool Tracker
        {
            get { return (tracker ?? (tracker = MenuStore.Read(Section, "Quadro", "1") == "1")).Value; }
            set
            {
                tracker = value;
                MenuStore.Write(Section, "Quadro", value ? "1" : "0");
            }
        }

        /// <summary>
        /// Whether a quest shows with the way the player chose.
        /// </summary>
        public static bool Shows(Quest quest)
        {
            return Mode != StoryOnly || quest.IsStory;
        }

        /// <summary>
        /// In the story, a quest waits for the ones before it. In the free list nothing waits.
        /// </summary>
        public static Quest WaitsFor(Quest quest)
        {
            if (Mode == Free || !quest.IsStory) return null;

            foreach (var other in QuestList.All)
            {
                if (ReferenceEquals(other, quest)) return null;
                if (other.IsStory && !IsReached(other)) return other;
            }

            return null;
        }

        #endregion

        #region Progress

        public static bool InWorld
        {
            get { return !Main.gameMenu && !Main.dedServ && key != null; }
        }

        public static bool IsReached(Quest quest)
        {
            return reached.Contains(quest.Id);
        }

        public static bool IsClaimed(Quest quest)
        {
            return claimed.Contains(quest.Id);
        }

        public static bool CanClaim(Quest quest)
        {
            return Rewards && !Locked && InWorld && IsReached(quest)
 && !IsClaimed(quest) && WaitsFor(quest) == null;
        }

        public static int Progress(Quest quest)
        {
            if (quest.Count == null) return IsReached(quest) ? 1 : 0;
            if (IsReached(quest) || !InWorld) return IsReached(quest) ? quest.Target : 0;

            try
            {
                return Math.Max(0, Math.Min(quest.Target, quest.Count(Main.LocalPlayer)));
            }
            catch (Exception)
            {
                return 0;
            }
        }

        /// <summary>
        /// The quest to show on the screen: the one the player follows, or else the next one of the story.
        /// </summary>
        public static Quest Current
        {
            get
            {
                if (followed != null)
                    foreach (var quest in QuestList.All)
                        if (quest.Id == followed && Shows(quest) && !IsReached(quest)) return quest;

                foreach (var quest in QuestList.All)
                    if (quest.IsStory && !IsReached(quest)) return quest;

                foreach (var quest in QuestList.All)
                    if (Shows(quest) && !IsReached(quest)) return quest;

                return null;
            }
        }

        public static bool IsFollowed(Quest quest)
        {
            return followed == quest.Id;
        }

        public static void Follow(Quest quest)
        {
            followed = quest == null ? null : quest.Id;
            if (key != null) MenuStore.Write(Section, key + ".segue", followed ?? "");
            Version++;
        }

        public static int ToClaim
        {
            get
            {
                var count = 0;
                foreach (var quest in QuestList.All)
                    if (Shows(quest) && CanClaim(quest)) count++;

                return count;
            }
        }

        #endregion

        #region Checking, now and then

        /// <summary>
        /// Called on every update. Every half second, marks the quests the player has reached.
        /// </summary>
        public static void Update()
        {
            if (Main.gameMenu || Main.dedServ)
            {
                key = null;
                return;
            }

            var player = Main.LocalPlayer;
            if (player == null || !player.active) return;

            var now = KeyFor(player);
            var arriving = now != key;

            if (arriving)
            {
                Load(now);
                lastCheck = Main.GameUpdateCount;
            }
            else if (Main.GameUpdateCount - lastCheck < CheckEvery)
            {
                return;
            }

            lastCheck = Main.GameUpdateCount;

            var fresh = new List<Quest>();

            foreach (var quest in QuestList.All)
            {
                if (IsReached(quest)) continue;

                bool done;
                try
                {
                    done = quest.Reached(player);
                }
                catch (Exception)
                {
                    done = false;
                }

                if (!done) continue;

                reached.Add(quest.Id);
                fresh.Add(quest);
            }

            if (fresh.Count == 0) return;

            Save();
            Version++;

            // What was already done before the quests were there is not news.
            if (arriving)
            {
                Main.NewText("Missões: " + fresh.Count + (fresh.Count == 1 ? " já estava feita" : " já estavam feitas") +
                             " neste mundo." + (Rewards ? " Pegue as recompensas em Missões, ao lado da barra de itens." : ""),
                    120, 200, 255);
                return;
            }

            foreach (var quest in fresh)
            {
                if (!Shows(quest)) continue;

                Main.NewText("Missão concluída: " + quest.Title + "!" +
                             (Rewards ? " Pegue a recompensa em Missões, ao lado da barra de itens." : ""), 120, 230, 140);
            }

            try
            {
                Terraria.Audio.SoundEngine.PlaySound(Terraria.ID.SoundID.Item4);
            }
            catch (Exception)
            {
                // Only a sound.
            }
        }

        /// <summary>
        /// Gives the reward, dropped at the player's feet as the game does for items it hands out.
        /// </summary>
        public static bool Claim(Quest quest)
        {
            if (!CanClaim(quest)) return false;

#if !LIGHT
            var player = Main.LocalPlayer;

            for (var i = 0; i + 1 < quest.Reward.Length; i += 2)
                player.QuickSpawnItem(null, quest.Reward[i], quest.Reward[i + 1]);
#endif

            claimed.Add(quest.Id);
            Save();
            Version++;

            return true;
        }

        public static int ClaimAll()
        {
            var count = 0;

            foreach (var quest in QuestList.All)
                if (Shows(quest) && Claim(quest)) count++;

            return count;
        }

        #endregion

        #region Keeping

        /// <summary>
        /// One line for each character in each world. Names can hold anything, so only letters and numbers are kept.
        /// </summary>
        private static string KeyFor(Player player)
        {
            var text = new StringBuilder();

            foreach (var letter in (player.name ?? "") + "_" + Main.worldName)
                if (char.IsLetterOrDigit(letter) || letter == '_') text.Append(letter);

            return text + "_" + Main.worldID;
        }

        private static void Load(string now)
        {
            key = now;
            reached.Clear();
            claimed.Clear();

            foreach (var id in MenuStore.Read(Section, key + ".feitas", "").Split(','))
                if (id.Length > 0) reached.Add(id);

            foreach (var id in MenuStore.Read(Section, key + ".pegas", "").Split(','))
                if (id.Length > 0) claimed.Add(id);

            followed = MenuStore.Read(Section, key + ".segue", "");
            if (followed.Length == 0) followed = null;

            Version++;
        }

        private static void Save()
        {
            if (key == null) return;

            MenuStore.Write(Section, key + ".feitas", string.Join(",", reached));
            MenuStore.Write(Section, key + ".pegas", string.Join(",", claimed));
        }

        #endregion
    }
}
