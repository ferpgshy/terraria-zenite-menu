using System;
using Microsoft.Xna.Framework;
using Terraria;

namespace TranscendPlugins.Shared.Content
{
    public enum RelicType
    {
        Sword,
        Thrown,
        Bow,
        Staff,
        Book,
        Pickaxe,
        Gadget,
        Accessory,
        Head,
        Body,
        Legs
    }

    public enum DamageKind
    {
        None,
        Melee,
        Ranged,
        Magic,
        Summon
    }

    /// <summary>
    /// One of the Zênite's relics. In the save it is one of the game's own items (its "carrier", always one that takes
    /// a prefix) with a prefix number the game never gives: the game keeps that number in saves, chests and online, and
    /// an unknown prefix changes nothing, so without the mod it is just the plain carrier. With the mod, every carrier
    /// with that number gets the relic's name, look, numbers and powers.
    /// </summary>
    public sealed class Relic
    {
        public int Id;
        public string Name;
        public string Sprite;
        public string[] Tip = new string[0];
        public RelicType Type;
        public DamageKind Class;
        public int Damage, UseTime = 20, Crit, Mana, Rare = 1, Value = 10000, Defense, Pick, Axe, Hammer, TileBoost;
        public float Knockback, Scale = 1f;
        public bool AutoReuse;
        public Terraria.Audio.LegacySoundStyle UseSound;

        /// <summary>
        /// Uses it, in the local player's game, aiming at a point of the world.
        /// </summary>
        public Action<Player, Item, Vector2> Use;

        /// <summary>
        /// While worn, for the local player.
        /// </summary>
        public Action<Player> Equip;

        /// <summary>
        /// While held, for the local player, every update.
        /// </summary>
        public Action<Player> Held;

        /// <summary>
        /// After its swing hits something, at that point.
        /// </summary>
        public Action<Player, Vector2> SwingHit;

        /// <summary>
        /// The creature that drops it, for the guide.
        /// </summary>
        public string From;

        public byte Prefix
        {
            get { return (byte) (Relics.First + Id); }
        }

        /// <summary>
        /// The game's item that carries it.
        /// </summary>
        public int Carrier
        {
            get { return Relics.CarrierFor(Type); }
        }

        public bool IsArmor
        {
            get { return Type == RelicType.Head || Type == RelicType.Body || Type == RelicType.Legs; }
        }

        public bool IsWorn
        {
            get { return IsArmor || Type == RelicType.Accessory; }
        }
    }
}
