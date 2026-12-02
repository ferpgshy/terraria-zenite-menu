using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using PluginLoader;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;

namespace TranscendPlugins
{
    [PluginDescription("Makes your hits on enemies harder. MultiplyDamage makes every hit do DamageTimes times its " +
                       "damage, whatever lands it: weapons of any class, minions, sentries, explosives, accessories, " +
                       "dashes and mounts. AlwaysCritical makes every hit critical, those of minions and sentries " +
                       "included. IgnoreDefense makes the defense of enemies count for nothing. MultiplyDamage " +
                       "leaves players, town residents and critters alone, and all three stop while your PvP is " +
                       "on. Works on a server, where the added damage goes out as more hits of up to 32767 each, " +
                       "the most one can carry, though a server with an anti-cheat of its own may refuse them. In " +
                       "single player whatever else hits an enemy, such as a trap, is multiplied as well.")]
    public class DamageBoost : PluginBase, IPluginPlayerPreUpdate, IPluginPlayerUpdateArmorSets, IPluginPlayerUpdate,
                               IPluginProjectileSetDefaults, IPluginUpdateTime
    {
        [SettingDescription("Whether every hit on an enemy does a number of times its damage.")]
        private static readonly Setting<bool> MultiplyDamage = false;

        [SettingRange(MinimumTimes, MaximumTimes)]
        [SettingDescription("How many times the damage.")]
        private static readonly Setting<int> DamageTimes = 5;

        [SettingDescription("Whether every hit is critical, those of minions and sentries included.")]
        private static readonly Setting<bool> AlwaysCritical = false;

        [SettingDescription("Whether the defense of enemies counts for nothing.")]
        private static readonly Setting<bool> IgnoreDefense = false;

        private const int MinimumTimes = 2;
        private const int MaximumTimes = 100;

        /// <summary>
        /// The most damage one hit can have on a server. The game sends it as a 16 bit number, so a single point more
        /// would come out negative on the other side and do next to nothing.
        /// </summary>
        private const int HardestHit = short.MaxValue;

        /// <summary>
        /// The most hits one enemy is given in an update, so that the server is never flooded with them.
        /// </summary>
        private const int MostHits = 10;

        /// <summary>
        /// Added to the chance of a critical hit, which is rolled out of a hundred, to make it certain.
        /// </summary>
        private const int CertainCritical = 100;

        /// <summary>
        /// More defense than any enemy has. The Dungeon Guardian and the bosses daylight angers have the most, 9999.
        /// </summary>
        private const int AnyDefense = 10000;

        /// <summary>
        /// The way bombs behave. They have no damage until they go off.
        /// </summary>
        private const int BombStyle = 16;

        /// <summary>
        /// The least life steal can be left with. It is as far below zero as the most it can have is above it.
        /// </summary>
        private const float LeastLifeSteal = -80;

        /// <summary>
        /// Weapons made for hitting town residents, whose hits stay as they are.
        /// </summary>
        private static readonly HashSet<int> Pranks = new HashSet<int>
        {
            ItemID.Flymeal, ItemID.RottenEgg, ItemID.TaxCollectorsStickOfDoom
        };

        /// <summary>
        /// An enemy that takes more damage for the length of one update, with what to give it back.
        /// </summary>
        private struct Weakened
        {
            public Terraria.NPC Enemy;
            public int Type;
            public float Before;
            public float After;
        }

        /// <summary>
        /// A projectile that counts as ranged until the end of the update. The key tells it from whatever may be in
        /// its place by then, since the game uses the same objects over and over.
        /// </summary>
        private struct Classed
        {
            public Projectile Projectile;
            public ProjectileKey Key;
        }

        private readonly List<Weakened> weakened = new List<Weakened>();
        private readonly List<Classed> classed = new List<Classed>();

        /// <summary>
        /// How much of the damage done to each creature the server had yet to confirm when the update began.
        /// </summary>
        private readonly int[] unconfirmed = new int[Main.maxNPCs];

        private bool countingHits;
        private bool givingClass;

        public DamageBoost() : base(enabledByDefault: false)
        {
            EnabledChanged += OnEnabledChanged;
        }

        private static int Times
        {
            get { return Math.Max(MinimumTimes, Math.Min(DamageTimes.Value, MaximumTimes)); }
        }

        private void OnEnabledChanged()
        {
            if (!Enabled) PutBack();
        }

        /// <summary>
        /// Players are updated first, then creatures and then projectiles, and everything the player hits with does it
        /// in that time. This comes before all of it and <see cref="OnUpdateTime"/> after. The damage of weapons and
        /// projectiles is left alone, as enemies are not all it can hurt: grenades, shots some enemies send back, and
        /// shots still in the air when PvP is turned on would hurt players that much more.
        /// </summary>
        public void OnPlayerPreUpdate(Player player)
        {
            if (player.whoAmI != Main.myPlayer) return;

            PutBack();

            if (!MultiplyDamage || player.hostile) return;

            if (Main.netMode == 0) WeakenEnemies();
            else CountHits();
        }

        /// <summary>
        /// Player.ResetEffects puts all of these back every update, before this runs.
        /// </summary>
        public void OnPlayerUpdateArmorSets(Player player)
        {
            if (player.whoAmI != Main.myPlayer || player.hostile || Pranks.Contains(player.HeldItem.type)) return;

            if (AlwaysCritical)
            {
                player.meleeCrit += CertainCritical;
                player.rangedCrit += CertainCritical;
                player.magicCrit += CertainCritical;
            }

            if (IgnoreDefense) player.armorPenetration += AnyDefense;
        }

        /// <summary>
        /// Only melee, ranged and magic projectiles can be critical, which leaves out minions, sentries, whips, bombs
        /// and what accessories shoot. Those count as ranged while projectiles are updated, which changes little else:
        /// frost armor and the Snapping Stone work with them too.
        /// </summary>
        public void OnPlayerUpdate(Player player)
        {
            if (player.whoAmI != Main.myPlayer || !AlwaysCritical || player.hostile) return;

            givingClass = true;

            foreach (var projectile in Main.projectile)
            {
                if (projectile.active && projectile.owner == player.whoAmI &&
                    (projectile.damage > 0 || projectile.aiStyle == BombStyle))
                    GiveClass(projectile);
            }
        }

        /// <summary>
        /// Takes care of the ones that appear while projectiles are updated, such as the shots of a minion. It is too
        /// soon to tell whose they are, which makes no difference to those that are not the player's.
        /// </summary>
        public void OnProjectileSetDefaults(Projectile projectile)
        {
            if (givingClass) GiveClass(projectile);
        }

        /// <summary>
        /// Comes after the last hit of the update. What the server has to say about them is only read at the start of
        /// the next one.
        /// </summary>
        public void OnUpdateTime()
        {
            var counted = countingHits;

            // What life steal takes off its limit grows with the damage, and a lot of it would take minutes to recover.
            if (weakened.Count > 0)
                Main.LocalPlayer.lifeSteal = Math.Max(Main.LocalPlayer.lifeSteal, LeastLifeSteal);

            PutBack();

            if (counted && !Main.gameMenu) RepeatHits(Main.LocalPlayer);
        }

        private void PutBack()
        {
            foreach (var change in weakened)
            {
                // Whatever no longer has the value it was given has been changed since, and that is the one to keep.
                if (change.Enemy.type == change.Type && change.Enemy.takenDamageMultiplier == change.After)
                    change.Enemy.takenDamageMultiplier = change.Before;
            }

            foreach (var change in classed)
            {
                if (change.Projectile.key.Equals(change.Key)) change.Projectile.ranged = false;
            }

            weakened.Clear();
            classed.Clear();

            countingHits = false;
            givingClass = false;
        }

        private static bool IsEnemy(Terraria.NPC npc)
        {
            return npc.active && !npc.friendly && !npc.isLikeATownNPC && !NPCID.Sets.CountsAsCritter[npc.type];
        }

        /// <summary>
        /// Uses the number the game keeps for the few enemies that take more damage by nature.
        /// </summary>
        private void WeakenEnemies()
        {
            for (var i = 0; i < Main.maxNPCs; i++)
            {
                var enemy = Main.npc[i];
                if (!IsEnemy(enemy)) continue;

                var before = enemy.takenDamageMultiplier;
                enemy.takenDamageMultiplier = Math.Max(before, 1) * Times;

                weakened.Add(new Weakened
                {
                    Enemy = enemy, Type = enemy.type, Before = before, After = enemy.takenDamageMultiplier
                });
            }
        }

        /// <summary>
        /// A server works out the damage of each hit by itself, so there the extra has to be more hits. The game keeps
        /// track of the damage the player has done and the server has yet to confirm, and what that grows by from here
        /// to the end of the update is all the player has done in it.
        /// </summary>
        private void CountHits()
        {
            for (var i = 0; i < unconfirmed.Length; i++)
                unconfirmed[i] = Unconfirmed(Main.npc[i]);

            countingHits = true;
        }

        private static int Unconfirmed(Terraria.NPC npc)
        {
            int damage;
            bool phaseChange;
            Terraria.NPC.GetPendingDamage(npc, out damage, out phaseChange);

            return damage;
        }

        private void RepeatHits(Player player)
        {
            for (var i = 0; i < unconfirmed.Length; i++)
            {
                var enemy = Main.npc[i];
                if (!IsEnemy(enemy)) continue;

                var done = Unconfirmed(enemy) - unconfirmed[i];

                // It takes no more than what is left of its life.
                if (done > 0) Hit(player, FindPart(player, enemy), Math.Min(done * (Times - 1.0), enemy.life));
            }
        }

        /// <summary>
        /// Creatures made of parts keep all their life in one of them, which may be far away or not be one that can be
        /// hit. This finds the part that was, or the nearest to the player when there is no telling.
        /// </summary>
        private static Terraria.NPC FindPart(Player player, Terraria.NPC enemy)
        {
            Terraria.NPC found = null;
            var nearest = float.MaxValue;

            for (var i = 0; i < Main.maxNPCs; i++)
            {
                var part = Main.npc[i];
                if (i != enemy.whoAmI && part.realLife != enemy.whoAmI) continue;
                if (!part.active || part.dontTakeDamage || part.immortal) continue;

                var distance = part.justHit ? 0 : Vector2.DistanceSquared(part.Center, player.Center);
                if (distance >= nearest) continue;

                found = part;
                nearest = distance;
            }

            return found;
        }

        private static void Hit(Player player, Terraria.NPC enemy, double damage)
        {
            if (enemy == null) return;

            // An eye of the Moon Lord still loses life after it closes, and if it loses all of it again, the whole boss
            // goes away and nothing is dropped. The server may have closed it already because of somebody else's
            // hits. What each player has on its way there is kept low enough for all of it together to never be more
            // than half of an eye's life.
            if (enemy.type == NPCID.MoonLordHead || enemy.type == NPCID.MoonLordHand)
            {
                var players = Terraria.NPC.GetActivePlayerCount();
                damage = Math.Min(damage, players > 1 ? enemy.lifeMax / 2 / players - Unconfirmed(enemy) : enemy.life);
            }

            // Every hit loses half of the enemy's defense, and what is left is what some take more of.
            var blocked = (Math.Max(enemy.defense, 0) + 1) / 2;
            var weakness = Math.Max(enemy.takenDamageMultiplier, 1);
            var direction = enemy.Center.X < player.Center.X ? -1 : 1;

            for (var hits = 0; hits < MostHits && damage >= 1; hits++)
            {
                // The last hit may have killed it or, for some bosses, started their end.
                if (!enemy.active || enemy.life <= 0 || enemy.dontTakeDamage) return;

                var strength = (int) Math.Min(Math.Ceiling(damage / weakness) + blocked, HardestHit);
                if (strength <= blocked) return;

                var done = enemy.StrikeNPC(strength, 0, direction, false, false, player.whoAmI);
                if (player.accDreamCatcher) player.addDPS(done);

                damage -= (strength - blocked) * (double) weakness;
            }
        }

        private void GiveClass(Projectile projectile)
        {
            if (projectile.hostile || projectile.melee || projectile.ranged || projectile.magic) return;

            projectile.ranged = true;
            classed.Add(new Classed { Projectile = projectile, Key = projectile.key });
        }
    }
}
