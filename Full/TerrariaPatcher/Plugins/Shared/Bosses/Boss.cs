using System;
using System.Linq;
using Terraria;
using Terraria.ID;

namespace TranscendPlugins.Shared.Bosses
{
    /// <summary>
    /// The hour a boss has to be fought at.
    /// </summary>
    public enum BossHour
    {
        Any,

        /// <summary>
        /// Main.IsItDay() has to be false. In a remix world it always is.
        /// </summary>
        Night,

        /// <summary>
        /// Main.dayTime itself has to be false, in remix worlds too.
        /// </summary>
        RealNight
    }

    /// <summary>
    /// Where the player has to be for the whole fight.
    /// </summary>
    public enum BossPlace
    {
        Anywhere,

        /// <summary>
        /// Anywhere too, but the game only lets it be summoned in the Hallow, so that is the place to go if there is
        /// one.
        /// </summary>
        Hallow,

        /// <summary>
        /// Beside whoever turns into it. It leaves for good once the player is more than 2000 pixels away, across or
        /// up and down.
        /// </summary>
        Cursed,

        /// <summary>
        /// The Corruption or the Crimson.
        /// </summary>
        Evil,

        Crimson,

        /// <summary>
        /// The Jungle, under the surface and above the Underworld.
        /// </summary>
        Jungle,

        /// <summary>
        /// The Temple, within 20 blocks of the Lihzahrd Altar.
        /// </summary>
        Temple,

        Ocean,
        Snow,

        /// <summary>
        /// The Underworld, away from both ends of the world.
        /// </summary>
        Underworld,

        /// <summary>
        /// The entrance of the Dungeon, though it can be fought anywhere.
        /// </summary>
        Dungeon,

        /// <summary>
        /// Anywhere with a lot of open space.
        /// </summary>
        Sky
    }

    /// <summary>
    /// How a boss is summoned and what it needs.
    /// </summary>
    public sealed class Boss
    {
        public string Id;
        public string About;

        /// <summary>
        /// The heading it is listed under.
        /// </summary>
        public string Group;

        /// <summary>
        /// What is summoned.
        /// </summary>
        public int Type;

        /// <summary>
        /// Any of these being around means that it already is.
        /// </summary>
        public int[] Parts;

        /// <summary>
        /// Which of the heads on the map is its own.
        /// </summary>
        public int Head;

        public BossHour Hour;
        public BossPlace Place;

        /// <summary>
        /// Whether it has been beaten in this world, or null when the game does not keep that.
        /// </summary>
        public Func<bool> Beaten;

        /// <summary>
        /// What to warn about before summoning it, or null when there is nothing right now.
        /// </summary>
        public Func<string> Warning;

        /// <summary>
        /// Why it cannot be summoned right now, or null, on top of the hour and the place.
        /// </summary>
        public Func<string> Refusal;

        /// <summary>
        /// Summons it in single player. Returns false when nothing came.
        /// </summary>
        public Func<bool> Summon;

        /// <summary>
        /// Asks a server for it, or null when that cannot be done. It may have to be asked for more than once.
        /// </summary>
        public Action Ask;
        public int Tries = 1;

        /// <summary>
        /// Plays what the player hears when they summon it, or null when that is nothing.
        /// </summary>
        public Action Cry;

        /// <summary>
        /// The name, when it is not the one the game gives its type.
        /// </summary>
        public Func<string> GetName;

        /// <summary>
        /// How many of the 200 places for creatures it may take up.
        /// </summary>
        public int Slots = 10;

        public string Name
        {
            get { return GetName != null ? GetName() : Lang.GetNPCNameValue(Type); }
        }

        public bool IsBeaten
        {
            get { return Beaten != null && Beaten(); }
        }

        /// <summary>
        /// Whether it kills in one hit by day, rather than leave.
        /// </summary>
        public bool KillsByDay
        {
            get { return Type == NPCID.SkeletronHead || Type == NPCID.SkeletronPrime || Type == NPCID.HallowBoss; }
        }

        public bool IsHere
        {
            get { return Parts.Any(Terraria.NPC.AnyNPCs); }
        }
    }
}
