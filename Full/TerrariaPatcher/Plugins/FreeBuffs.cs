using System;
using System.Collections.Generic;
using System.Linq;
using PluginLoader;
using Terraria;
using Terraria.ID;
using TranscendPlugins.Shared.UI;

namespace TranscendPlugins
{
    [PluginDescription("Keeps the chosen buffs on without using up any potion. Whatever you drink or eat yourself still " +
                       "lasts its whole time, and is the one that stays where the game only allows one of two. " +
                       "Right-clicking the icon of one of these buffs takes it off the list. Does nothing while you " +
                       "have PvP on. Works on a server.")]
    public class FreeBuffs : PluginBase, IPluginPlayerPreUpdate, IPluginPlayerUpdateBuffs, IPluginPlayerSpawn,
                             IPluginUpdate, IPluginDrawUI, IPresetList
    {
        #region Lists

        private static readonly int[] Combat =
        {
            BuffID.Endurance, BuffID.Lifeforce, BuffID.Ironskin, BuffID.Regeneration, BuffID.Wrath, BuffID.Rage,
            BuffID.MagicPower, BuffID.WellFed3, BuffID.Swiftness, BuffID.DryadsWard, BuffID.Honey, BuffID.CatBast,
            BuffID.HeartLamp, BuffID.Campfire, BuffID.Archery, BuffID.AmmoReservation, BuffID.AmmoBox,
            BuffID.ManaRegeneration, BuffID.Clairvoyance, BuffID.StarInBottle, BuffID.Summoning, BuffID.Bewitched,
            BuffID.WarTable, BuffID.Sharpened, BuffID.WeaponImbueIchor, BuffID.Lucky, BuffID.Thorns,
            BuffID.Heartreach
        };

        private static readonly int[] Exploration =
        {
            BuffID.Lifeforce, BuffID.Ironskin, BuffID.Regeneration, BuffID.WellFed3, BuffID.Swiftness, BuffID.Lucky,
            BuffID.Spelunker, BuffID.Dangersense, BuffID.Hunter, BuffID.BiomeSight, BuffID.Shine, BuffID.NightOwl,
            BuffID.ObsidianSkin, BuffID.Gills, BuffID.Flipper, BuffID.Warmth, BuffID.Mining, BuffID.SugarRush
        };

        private static readonly int[] Building =
        {
            BuffID.Builder, BuffID.Mining, BuffID.SugarRush, BuffID.Kite, BuffID.WellFed3, BuffID.Swiftness,
            BuffID.Shine, BuffID.NightOwl, BuffID.Calm, BuffID.PeaceCandle, BuffID.Sunflower
        };

        private static readonly int[] Angling =
        {
            BuffID.Fishing, BuffID.Crate, BuffID.Sonar, BuffID.Lucky, BuffID.Tipsy, BuffID.Calm, BuffID.PeaceCandle,
            BuffID.Sunflower
        };

        /// <summary>
        /// The best of fighting, exploring and building. The game has no room for all of it.
        /// </summary>
        private static readonly int[] Complete =
        {
            BuffID.Endurance, BuffID.Lifeforce, BuffID.Ironskin, BuffID.Regeneration, BuffID.Wrath, BuffID.Rage,
            BuffID.MagicPower, BuffID.WellFed3, BuffID.Swiftness, BuffID.DryadsWard, BuffID.Honey, BuffID.CatBast,
            BuffID.HeartLamp, BuffID.Archery, BuffID.AmmoReservation, BuffID.ManaRegeneration, BuffID.Clairvoyance,
            BuffID.Summoning, BuffID.Bewitched, BuffID.WarTable, BuffID.Sharpened, BuffID.WeaponImbueIchor,
            BuffID.Lucky, BuffID.Spelunker, BuffID.Dangersense, BuffID.Hunter, BuffID.Shine, BuffID.NightOwl,
            BuffID.ObsidianSkin, BuffID.Gills, BuffID.Flipper, BuffID.Mining, BuffID.Builder
        };

        private static readonly string[] Names =
        {
            "Combate", "Exploração", "Construção", "Pesca", "Completo", "Nenhum"
        };

        private static readonly int[][] Presets = { Combat, Exploration, Building, Angling, Complete, new int[0] };

        /// <summary>
        /// Every buff that can be kept on, the most useful first, for when there is no room for all the chosen ones.
        /// Each does all of its work just by being on, apart from those <see cref="BringNear"/> and
        /// <see cref="MakeLucky"/> see to.
        /// </summary>
        /// <remarks>
        /// Left out are debuffs, the buffs of minions, pets, mounts and armor sets, which the game puts on and takes
        /// off by itself, the ones that do nothing on their own, the weaker meals, and Cerebral Mindtrick, since the
        /// Brain of Confusion only dodges while that one is off.
        /// </remarks>
        private static readonly int[] Offered =
        {
            BuffID.Endurance, BuffID.Lifeforce, BuffID.Ironskin, BuffID.Regeneration, BuffID.Wrath, BuffID.Rage,
            BuffID.MagicPower, BuffID.WellFed3, BuffID.Swiftness, BuffID.DryadsWard, BuffID.HeartyMeal,
            BuffID.RapidHealing, BuffID.Honey, BuffID.HeartLamp, BuffID.Campfire, BuffID.CatBast,

            BuffID.Archery, BuffID.AmmoReservation, BuffID.AmmoBox, BuffID.ManaRegeneration, BuffID.Clairvoyance,
            BuffID.StarInBottle, BuffID.Summoning, BuffID.Bewitched, BuffID.WarTable, BuffID.Sharpened,

            BuffID.WeaponImbueIchor, BuffID.WeaponImbueVenom, BuffID.WeaponImbueCursedFlames,
            BuffID.WeaponImbueNanites, BuffID.WeaponImbueFire, BuffID.WeaponImbuePoison, BuffID.WeaponImbueGold,
            BuffID.WeaponImbueConfetti,

            BuffID.Lucky, BuffID.Thorns, BuffID.Heartreach, BuffID.Titan, BuffID.Inferno, BuffID.Tipsy,

            BuffID.Spelunker, BuffID.Dangersense, BuffID.Hunter, BuffID.BiomeSight, BuffID.Shine, BuffID.NightOwl,
            BuffID.ObsidianSkin, BuffID.Gills, BuffID.Flipper, BuffID.Warmth, BuffID.WaterWalking,
            BuffID.Featherfall, BuffID.Gravitation, BuffID.Panic,

            BuffID.Mining, BuffID.Builder, BuffID.SugarRush, BuffID.Kite, BuffID.TorchGodPotion,

            BuffID.Fishing, BuffID.Crate, BuffID.Sonar,

            BuffID.Calm, BuffID.PeaceCandle, BuffID.Sunflower, BuffID.Invisibility, BuffID.Battle,
            BuffID.WaterCandle
        };

        #endregion

        [SettingIds(typeof(BuffID))]
        [SettingDescription("The buffs that are kept on.")]
        private static readonly Setting<HashSet<int>> Buffs = new HashSet<int>(Combat);

        /// <summary>
        /// How many frames a buff is given, every frame. One is spent by the time the buff does its work, which
        /// leaves it on, and the game writes no time under a buff that has two or fewer. PermaBuffs gives its buffs
        /// as many, but only after they have done their work.
        /// </summary>
        private const int KeptTime = 2;

        /// <summary>
        /// How much of the room for buffs is left to everything else. With none left, the game makes room for a new
        /// buff by taking off the first one that is not a debuff, and that can be from a potion.
        /// </summary>
        private const int SpareRoom = 4;

        /// <summary>
        /// What the game counts as the most luck a potion can give.
        /// </summary>
        private const byte MostLuck = 3;

        private static readonly Action<SceneMetrics, bool> SetCampfire = FindSetter("HasCampfire");
        private static readonly Action<SceneMetrics, bool> SetHeartLantern = FindSetter("HasHeartLantern");

        /// <summary>
        /// The buffs that should be on, the most useful first, and which of them are.
        /// </summary>
        private readonly List<int> wanted = new List<int>();
        private readonly HashSet<int> kept = new HashSet<int>();

        /// <summary>
        /// The buffs taken off to make room. One that is back by the next update comes from something near the
        /// player, such as a campfire, and taking it off again would make no room.
        /// </summary>
        private readonly HashSet<int> givenUp = new HashSet<int>();

        /// <summary>
        /// The buffs that were kept on by the end of the update, out of the ones that can be right-clicked.
        /// </summary>
        private readonly HashSet<int> clickable = new HashSet<int>();

        /// <summary>
        /// What was on the list before it last changed.
        /// </summary>
        private HashSet<int> listed;

        private bool lucky;

        /// <summary>
        /// Whether the player has been told that there is no room for all the chosen buffs.
        /// </summary>
        private bool warned;

        /// <summary>
        /// Whether the list has changed, so that the most useful buffs on it have to be put on first again.
        /// </summary>
        private bool startOver;

        public FreeBuffs() : base(enabledByDefault: false)
        {
            listed = new HashSet<int>(Buffs.Value);

            EnabledChanged += OnEnabledChanged;
            Buffs.Changed += OnListChanged;
        }

        private void OnEnabledChanged()
        {
            warned = false;

            if (Enabled) return;

            foreach (var type in kept) TakeOff(Player, type);

            kept.Clear();
            clickable.Clear();

            MakeLucky(Player, false);
        }

        /// <summary>
        /// Keeps a single flask on the list, the last one to be chosen, since the game only allows one at a time.
        /// </summary>
        private void OnListChanged()
        {
            warned = false;
            startOver = true;

            var flasks = Offered.Where(type => Main.meleeBuff[type] && Buffs.Value.Contains(type)).ToList();

            if (flasks.Count > 1)
            {
                var newest = flasks.Find(type => !listed.Contains(type));
                flasks.Remove(newest == 0 ? flasks[0] : newest);

                // This brings it back here, with only one flask left.
                Buffs.Value = new HashSet<int>(Buffs.Value.Except(flasks));
                return;
            }

            listed = new HashSet<int>(Buffs.Value);
        }

        #region Menu

        public bool Takes(int id)
        {
            return Array.IndexOf(Offered, id) >= 0;
        }

        public string[] PresetNames
        {
            get { return Names; }
        }

        public int Preset
        {
            get { return Array.FindIndex(Presets, preset => Buffs.Value.SetEquals(preset)); }
            set { if (value >= 0 && value < Presets.Length) Buffs.Value = new HashSet<int>(Presets[value]); }
        }

        #endregion

        /// <summary>
        /// Puts the buffs on just before the game gets to them. It has not yet started to work out again what the
        /// player is immune to, so that is still complete from the last update.
        /// </summary>
        public void OnPlayerPreUpdate(Player player)
        {
            // The game only numbers a player that has just joined after this.
            if (player != Main.LocalPlayer) return;

            if (player.dead || player.ghost)
            {
                kept.Clear();
                return;
            }

            Choose(player);

            foreach (var type in kept)
                if (startOver || !wanted.Contains(type)) TakeOff(player, type);

            startOver = false;
            kept.Clear();

            var room = player.buffType.Length - SpareRoom - player.CountBuffs();
            var full = false;

            givenUp.RemoveWhere(type => FindOwn(player, type) < 0);

            // When other buffs have used up some of the room left to them, the least useful of these make more. This
            // comes before any of them is given its time, since TakeOff goes by how much it has left.
            for (var i = wanted.Count - 1; i >= 0 && room < 0; i--)
            {
                if (givenUp.Contains(wanted[i]) || !TakeOff(player, wanted[i])) continue;

                givenUp.Add(wanted[i]);
                room++;
            }

            foreach (var type in wanted)
            {
                var slot = Array.IndexOf(player.buffType, type);

                if (slot >= 0)
                {
                    if (givenUp.Contains(type)) continue;

                    // Adding one that is already on would build up the time of a kite, and throw away the time left
                    // on a meal.
                    if (player.buffTime[slot] <= KeptTime) player.buffTime[slot] = TimeFor(type);
                }
                else if (WouldReplace(player, type)) continue;
                else if (room <= 0)
                {
                    full = true;
                    continue;
                }
                else
                {
                    player.AddBuff(type, TimeFor(type));
                    room--;
                }

                kept.Add(type);
            }

            BringNear();

            if (!full || warned) return;

            warned = true;
            Main.NewText("Não há espaço para todos os bônus da lista ao mesmo tempo.", 230, 190, 110);
        }

        /// <summary>
        /// Works out which of the chosen buffs should be on.
        /// </summary>
        private void Choose(Player player)
        {
            wanted.Clear();

            // Some of these make the player hit harder, which is only meant for enemies.
            if (player.hostile) return;

            var flask = false;

            foreach (var type in Offered)
            {
                if (!Buffs.Value.Contains(type) || player.buffImmune[type] || !IsUsable(type)) continue;

                // A list written by hand can still have more than one flask.
                if (Main.meleeBuff[type])
                {
                    if (flask) continue;
                    flask = true;
                }

                wanted.Add(type);
            }
        }

        private static bool IsUsable(int type)
        {
            switch (type)
            {
                // In a For the Worthy world these let the player breathe in liquids and nowhere else.
                case BuffID.Gills: return !Main.getGoodWorld;
                case BuffID.Campfire: return SetCampfire != null;
                case BuffID.HeartLamp: return SetHeartLantern != null;
                default: return true;
            }
        }

        /// <summary>
        /// Whether putting on a flask or a meal would take off another one, since the game only allows one of each.
        /// </summary>
        private static bool WouldReplace(Player player, int type)
        {
            for (var i = 0; i < player.buffType.Length; i++)
            {
                var other = player.buffType[i];

                // Not even one that is about to run out is replaced, since PermaBuffs would only put it back.
                if (Main.meleeBuff[type] && Main.meleeBuff[other]) return true;

                // PermaBuffs leaves a better meal alone, and this is the best one, so a weaker one that only
                // PermaBuffs is keeping on can go.
                if (BuffID.Sets.IsWellFed[type] && BuffID.Sets.IsWellFed[other] && player.buffTime[i] > KeptTime)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Takes a buff off, unless something else keeps it on. One from a potion or a station is the player's to
        /// keep. PermaBuffs only puts its own back after buffs have done their work, so taking one of those off would
        /// leave its icon on and stop it from working. Some would otherwise stay on until the player died, since the
        /// game never counts down the time of those from stations.
        /// </summary>
        private static bool TakeOff(Player player, int type)
        {
            var slot = FindOwn(player, type);
            if (slot < 0) return false;

            player.DelBuff(slot);
            return true;
        }

        /// <summary>
        /// Finds a buff that only this plugin, or something near the player, keeps on, or gives -1. One frame of the
        /// time given here is spent by the next update, so a buff that has all of it, or more, got it from something
        /// else. That no longer holds once the buff has been given its time again.
        /// </summary>
        private static int FindOwn(Player player, int type)
        {
            var slot = Array.IndexOf(player.buffType, type);

            return slot >= 0 && player.buffTime[slot] < KeptTime ? slot : -1;
        }

        /// <summary>
        /// How much time to give a buff. The ones the game never counts down are given what the others have left
        /// after a frame is spent, which also undoes what PermaBuffs last gave them.
        /// </summary>
        private static int TimeFor(int type)
        {
            return BuffID.Sets.TimeLeftDoesNotDecrease[type] ? KeptTime - 1 : KeptTime;
        }

        /// <summary>
        /// Tells the game that what gives some of the buffs is near the player, since for these the buff is only an
        /// icon. The game looks at what really is there every few frames, and goes back to that.
        /// </summary>
        private void BringNear()
        {
            var nearby = Main.PlayerSceneMetrics;

            if (kept.Contains(BuffID.PeaceCandle)) nearby.ZonePeaceCandle = true;
            if (kept.Contains(BuffID.WaterCandle)) nearby.ZoneWaterCandle = true;
            if (kept.Contains(BuffID.Campfire)) SetCampfire(nearby, true);
            if (kept.Contains(BuffID.HeartLamp)) SetHeartLantern(nearby, true);
        }

        /// <summary>
        /// Finds what sets a property that only the game itself can set, or null if it is not there any more.
        /// </summary>
        private static Action<SceneMetrics, bool> FindSetter(string name)
        {
            var property = typeof(SceneMetrics).GetProperty(name);
            var setter = property == null ? null : property.GetSetMethod(true);

            return setter == null
                ? null
                : Delegate.CreateDelegate(typeof(Action<SceneMetrics, bool>), setter, false) as Action<SceneMetrics, bool>;
        }

        public void OnPlayerUpdateBuffs(Player player)
        {
            if (player.whoAmI == Main.myPlayer) MakeLucky(player, kept.Contains(BuffID.Lucky));
        }

        /// <summary>
        /// Gives as much luck as a luck potion can, or goes back to what the game gives. The game goes by how much
        /// time is left, so one that is always about to run out would give the least. By now it has already looked
        /// at the time, and it only works out the luck, and sends it to the server, later in the update.
        /// </summary>
        private void MakeLucky(Player player, bool on)
        {
            if (on) player.luckPotion = MostLuck;
            if (on == lucky) return;

            // The luck is only sent when this is set, and the game does not see this change.
            lucky = on;
            player.luckNeedsSync = true;
        }

        /// <summary>
        /// Forgets the icons of the last world, which would all look as if they had been clicked in this one.
        /// </summary>
        public void OnPlayerSpawn(Player player)
        {
            if (player == Main.LocalPlayer) clickable.Clear();
        }

        public void OnUpdate()
        {
            clickable.Clear();

            foreach (var type in kept)
                if (!Main.debuff[type] && Array.IndexOf(Player.buffType, type) >= 0) clickable.Add(type);
        }

        /// <summary>
        /// Takes a buff off the list once its icon has been right-clicked, as it would come straight back otherwise.
        /// The game handles that click while drawing, when nothing else takes off any of these.
        /// </summary>
        public void OnDrawUI()
        {
            var clicked = clickable.Where(type => Array.IndexOf(Player.buffType, type) < 0).ToArray();
            if (clicked.Length == 0) return;

            clickable.ExceptWith(clicked);

            // Only one can be clicked at a time, so this was something else.
            if (clicked.Length > 1) return;

            Buffs.Value = new HashSet<int>(Buffs.Value.Where(type => type != clicked[0]));
            Main.NewText(Lang.GetBuffName(clicked[0]) + " saiu da lista de bônus sem poção.", 170, 170, 170);
        }
    }
}
