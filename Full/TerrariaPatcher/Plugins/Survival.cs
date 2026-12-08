using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PluginLoader;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.UI.ResourceSets;
using Terraria.ID;
using TranscendPlugins.Shared;
using TranscendPlugins.Shared.UI;

namespace TranscendPlugins
{
    [PluginDescription("Helps you stay alive without making you invincible. Each part has a switch of its own: FreeMana " +
                       "makes magic cost nothing, LessDamage adds defense and cuts the damage you take, Regeneration " +
                       "heals you every second, MoreLife and MoreMana raise your maximum life and mana without " +
                       "touching the saved character, NoKnockback keeps hits from pushing you, SafeSurroundings " +
                       "protects you from lava, drowning, traps and dangerous blocks, PotionsWithoutWait removes the " +
                       "wait between healing potions, LongerInvincibility protects you for longer after a hit and " +
                       "FastRespawn brings you back right after you die. A hotkey fills your life and mana and takes " +
                       "off harmful effects, even while the rest is off. Works on a server. None of it does anything " +
                       "while you have PvP on.")]
    public class Survival : PluginBase, IPluginPlayerPreUpdate, IPluginPlayerUpdateArmorSets, IPluginPlayerHurt
    {
        [SettingDescription("Whether magic weapons and items cost no mana.")]
        private static readonly Setting<bool> FreeMana = false;

        [SettingDescription("Whether you take less damage.")]
        private static readonly Setting<bool> LessDamage = false;

        [SettingRange(0, MostDefense)]
        [SettingDescription("Defense added to what you are wearing.")]
        private static readonly Setting<int> Defense = 50;

        [SettingRange(0, MostDamageCut)]
        [SettingDescription("How much of the damage is taken off, as a percentage, on top of everything else you have.")]
        private static readonly Setting<int> DamageCut = 0;

        [SettingDescription("Whether you are healed every second, even while poisoned or on fire.")]
        private static readonly Setting<bool> Regeneration = false;

        [SettingRange(1, MostLifePerSecond)]
        [SettingDescription("How much life you are healed every second.")]
        private static readonly Setting<int> LifePerSecond = 10;

        [SettingDescription("Whether your maximum life is higher.")]
        private static readonly Setting<bool> MoreLife = false;

        [SettingRange(100, MostExtraLife)]
        [SettingDescription("How much is added to your maximum life.")]
        private static readonly Setting<int> ExtraLife = 100;

        [SettingDescription("Whether your maximum mana is higher, up to the 400 the game allows.")]
        private static readonly Setting<bool> MoreMana = false;

        [SettingRange(20, MostExtraMana)]
        [SettingDescription("How much is added to your maximum mana.")]
        private static readonly Setting<int> ExtraMana = 200;

        [SettingDescription("Whether hits no longer push you.")]
        private static readonly Setting<bool> NoKnockback = false;

        [SettingDescription("Whether lava, drowning, cold water, traps, spikes, thorns, hot blocks and being buried in " +
                            "sand do nothing to you.")]
        private static readonly Setting<bool> SafeSurroundings = false;

        [SettingDescription("Whether healing potions can be used one after another.")]
        private static readonly Setting<bool> PotionsWithoutWait = false;

        [SettingDescription("Whether you are invincible for longer after a hit.")]
        private static readonly Setting<bool> LongerInvincibility = false;

        [SettingRange(1, MostInvincibleSeconds)]
        [SettingDescription("How many seconds you are invincible for after a hit. The game gives you less than one.")]
        private static readonly Setting<int> InvincibleSeconds = 2;

        [SettingDescription("Whether you come back half a second after you die. Hardcore characters are left alone.")]
        private static readonly Setting<bool> FastRespawn = false;

        [SettingDescription("Fills your life and mana and takes off harmful effects.")]
        private static readonly HotkeySetting HealNow = new Hotkey { Action = Heal };

        private const int MostDefense = 500;
        private const int MostDamageCut = 90;
        private const int MostLifePerSecond = 200;
        private const int MostInvincibleSeconds = 10;

        /// <summary>
        /// A server is told your life as a 16 bit number and takes you for dead when it comes out negative, so the
        /// total has to stay well under 32767.
        /// </summary>
        private const int MostExtraLife = 5000;

        /// <summary>
        /// The game brings the total down to this later in the update, whatever it was raised by.
        /// </summary>
        private const int MostExtraMana = 400;

        /// <summary>
        /// How many updates to stay dead for. Minions take a few to leave once their owner is dead, and the game
        /// summons them again when the owner comes back, so coming back right away could leave the player with both.
        /// </summary>
        private const int RespawnDelay = 30;

        /// <summary>
        /// The timers of the hits taken since the last update. The game keeps one for most hits and a few others for
        /// hits that the first one does not protect from.
        /// </summary>
        private readonly HashSet<int> hits = new HashSet<int>();

        public Survival() : base(enabledByDefault: false)
        { }

        /// <summary>
        /// Healing is done once rather than left on, so its key works either way.
        /// </summary>
        public override bool RespondsWhileDisabled
        {
            get { return true; }
        }

        private static void Heal()
        {
            var player = Player;

            if (player.dead || player.ghost || player.hostile)
            {
                Panel.Tell(player.hostile ? "Desligue o PVP primeiro." : "Espere voltar à vida.", true);
                return;
            }

            var life = player.statLifeMax2 - player.statLife;
            var mana = player.statManaMax2 - player.statMana;

            // The game sends all of this to a server by itself.
            if (life > 0)
            {
                player.statLife += life;
                player.HealEffect(life);
            }

            if (mana > 0)
            {
                player.statMana += mana;
                player.ManaEffect(mana);
            }

            // Taking one off moves the ones after it.
            for (var slot = player.buffType.Length - 1; slot >= 0; slot--)
                if (HarmfulBuffs.All.Contains(player.buffType[slot])) player.DelBuff(slot);

            Panel.Tell("Vida e mana cheias, sem efeitos ruins.");
        }

        private static bool Helps(Player player)
        {
            return player.whoAmI == Main.myPlayer && !player.hostile;
        }

        private static int Within(Setting<int> setting, int least, int most)
        {
            return Math.Max(least, Math.Min(setting.Value, most));
        }

        /// <summary>
        /// Runs even while the player is dead, unlike the other updates.
        /// </summary>
        public void OnPlayerPreUpdate(Player player)
        {
            if (player.whoAmI != Main.myPlayer) return;

            if (LongerInvincibility && Helps(player)) Prolong(player);
            hits.Clear();

            if (FastRespawn && Helps(player) && CanRespawn(player))
            {
                // What the game's own prompt for skipping the wait does, so a server takes it as usual.
                player.respawnTimer = Math.Min(player.respawnTimer, 1);
            }
        }

        private static bool CanRespawn(Player player)
        {
            return player.dead && player.deadTime >= RespawnDelay && !player.pvpDeath &&
                   player.difficulty != PlayerDifficultyID.Hardcore;
        }

        /// <summary>
        /// The last hook before the game uses any of this, so nothing the player is wearing can replace it. All of it
        /// is taken away by Player.ResetEffects at the start of the next update or used up by the game itself, so
        /// there is nothing to put back when a part is switched off.
        /// </summary>
        public void OnPlayerUpdateArmorSets(Player player)
        {
            if (!Helps(player)) return;

            if (FreeMana) player.manaCost = 0f;

            if (NoKnockback) player.noKnockback = true;

            if (MoreLife) player.statLifeMax2 += Within(ExtraLife, 0, MostExtraLife);

            HeartBar.Fix = MoreLife && Enabled;
            if (MoreLife) HeartBar.Install();

            if (MoreMana) player.statManaMax2 += Within(ExtraMana, 0, MostExtraMana);

            if (LessDamage)
            {
                player.statDefense += Within(Defense, 0, MostDefense);

                // Taken off the part of the damage that everything else lets through, since adding the two could
                // reach 100%.
                player.endurance = 1f - (1f - player.endurance) * (1f - Within(DamageCut, 0, MostDamageCut) / 100f);
            }

            // A point of life is 120 of these and this runs 60 times a second. It goes to the count and not to
            // lifeRegen because poison, fire and the like put a positive lifeRegen back to zero.
            if (Regeneration) player.lifeRegenCount += Within(LifePerSecond, 0, MostLifePerSecond) * 2;

            if (PotionsWithoutWait)
            {
                // The wait is kept apart from Potion Sickness, so being immune to the buff does not shorten it, but
                // having the buff makes the wait as long as the buff in every update.
                player.potionDelay = 0;
                player.buffImmune[BuffID.PotionSickness] = true;
            }

            if (SafeSurroundings) Protect(player);
        }

        /// <summary>
        /// Takes care of what harms the player without hitting them. <see cref="OnPlayerHurt"/> does the rest.
        /// </summary>
        private static void Protect(Player player)
        {
            player.lavaImmune = true;
            player.fireWalk = true;
            player.buffImmune[BuffID.Suffocation] = true;

            player.breath = player.breathMax;
            player.breathCD = 0;

            // Keeps cold water from chilling. The game takes one off at the start of every update and only looks at
            // it near the end.
            player.environmentBuffImmunityTimer = Math.Max(player.environmentBuffImmunityTimer, 2);
        }

        public bool OnPlayerHurt(Player player, PlayerDeathReason damageSource, int damage, int hitDirection, bool pvp,
            bool quiet, bool crit, int cooldownCounter, bool dodgeable, out double result)
        {
            result = 0.0;

            if (!Helps(player)) return false;

            if (SafeSurroundings && IsSurroundings(damageSource, cooldownCounter)) return true;

            if (LongerInvincibility && CanLand(player, cooldownCounter)) hits.Add(cooldownCounter);

            return false;
        }

        private static bool IsSurroundings(PlayerDeathReason source, int timer)
        {
            if (timer == ImmunityCooldownID.TileContactDamage || timer == ImmunityCooldownID.Lava) return true;

            Entity cause;
            if (source == null || !source.TryGetCausingEntity(out cause)) return false;

            var projectile = cause as Projectile;
            return projectile != null && projectile.trap;
        }

        /// <summary>
        /// Whether the timer lets a hit through. The game asks for spikes and the like to hit in every frame they are
        /// touched, and ignores all of those but the first.
        /// </summary>
        private static bool CanLand(Player player, int timer)
        {
            if (timer == ImmunityCooldownID.General) return !player.immune;

            // This one does not protect from anything.
            if (timer == ImmunityCooldownID.PaladinsShield) return false;

            return timer >= 0 && timer < player.hurtCooldowns.Length && player.hurtCooldowns[timer] <= 0;
        }

        /// <summary>
        /// Lengthens the timers that the last hits started. One that did nothing, such as a hit another plugin
        /// stopped, has not started any.
        /// </summary>
        private void Prolong(Player player)
        {
            var frames = Within(InvincibleSeconds, 1, MostInvincibleSeconds) * 60;

            foreach (var timer in hits)
            {
                if (timer == ImmunityCooldownID.General)
                {
                    if (player.immune) player.immuneTime = Math.Max(player.immuneTime, frames);
                }
                else if (player.hurtCooldowns[timer] > 0)
                {
                    player.hurtCooldowns[timer] = Math.Max(player.hurtCooldowns[timer], frames);
                }
            }
        }
    }

    /// <summary>
    /// The game's own hearts, drawn right with a lot of extra life. The game works out how much each heart is worth
    /// as if the extra were small, and starts the second row at the eleventh heart even when the first has fewer, so
    /// with thousands of extra life the second row never fills. Around its fancy heart set, this lets the game get
    /// everything ready, then shares the life evenly over at most twenty hearts, as many as the game would show, and
    /// lets it draw. Switched off, it only passes everything on.
    /// </summary>
    public sealed class HeartBar : IPlayerResourcesDisplaySet
    {
        /// <summary>
        /// Whether the hearts are worked out again, while the extra life is on.
        /// </summary>
        public static bool Fix;

        private const BindingFlags Inside = BindingFlags.Instance | BindingFlags.NonPublic;

        private static readonly Type Fancy =
            typeof(Main).Assembly.GetType("Terraria.GameContent.UI.ResourceSets.FancyClassicPlayerResourcesDisplaySet");

        private static readonly FieldInfo Sets = typeof(PlayerResourceSetsManager).GetField("_sets", Inside);
        private static readonly FieldInfo Active = typeof(PlayerResourceSetsManager).GetField("_activeSet", Inside);

        private static readonly MethodInfo Prepare = Find("PrepareFields");
        private static readonly MethodInfo DrawLife = Find("DrawLifeBar");
        private static readonly MethodInfo DrawMana = Find("DrawManaBar");

        private static PlayerResourceSetsManager installedIn;

        private readonly IPlayerResourcesDisplaySet inner;

        private HeartBar(IPlayerResourcesDisplaySet inner)
        {
            this.inner = inner;
        }

        public string NameKey
        {
            get { return inner.NameKey; }
        }

        public string ConfigKey
        {
            get { return inner.ConfigKey; }
        }

        public void TryToHover()
        {
            inner.TryToHover();
        }

        public void Draw()
        {
            var player = Main.LocalPlayer;
            if (!Fix || Prepare == null || DrawLife == null || DrawMana == null || player.statLifeMax2 <= player.statLifeMax)
            {
                inner.Draw();
                return;
            }

            Prepare.Invoke(inner, new object[] { player });

            var life = player.statLifeMax2;
            var hearts = Math.Max(1, Math.Min(20, (int) Math.Ceiling(life / 20f)));
            var perHeart = life / (float) hearts;

            Put("_lifePerHeart", perHeart);
            Put("_heartCountRow1", Math.Min(10, hearts));
            Put("_heartCountRow2", Math.Max(0, hearts - 10));
            Put("_lastHeartFillingIndex", (int) (player.statLife / perHeart));
            Put("_lastHeartPanelIndex", hearts - 1);

            DrawLife.Invoke(inner, new object[] { Main.spriteBatch });
            DrawMana.Invoke(inner, new object[] { Main.spriteBatch });
        }

        private void Put(string name, object value)
        {
            var field = Fancy.GetField(name, Inside);
            if (field != null) field.SetValue(inner, value);
        }

        private static MethodInfo Find(string name)
        {
            return Fancy == null ? null : Fancy.GetMethod(name, Inside);
        }

        /// <summary>
        /// Wraps the game's fancy heart sets, once, keeping the one in use in use. The others are left alone.
        /// </summary>
        public static void Install()
        {
            var manager = Main.ResourceSetsManager;
            if (manager == null || manager == installedIn || Fancy == null || Sets == null || Active == null) return;

            var sets = Sets.GetValue(manager) as Dictionary<string, IPlayerResourcesDisplaySet>;
            if (sets == null || sets.Count == 0) return;

            installedIn = manager;
            var active = Active.GetValue(manager);

            foreach (var key in sets.Keys.ToList())
            {
                var set = sets[key];
                if (set == null || set.GetType() != Fancy) continue;

                var wrapped = new HeartBar(set);
                sets[key] = wrapped;
                if (ReferenceEquals(active, set)) Active.SetValue(manager, wrapped);
            }
        }
    }
}
