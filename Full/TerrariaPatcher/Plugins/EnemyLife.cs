using System;
using System.Collections.Generic;
using PluginLoader;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using TranscendPlugins.Shared.UI;

namespace TranscendPlugins
{
    [PluginDescription("Kills enemies for you. OneHit kills any creature that you, your minions or your sentries " +
                       "hit. DeathAura kills the enemies that come close. Two hotkeys kill the enemies around you, " +
                       "or leave them with one point of life. SpareBosses keeps all of this away from bosses. It is " +
                       "all done with hits of your own, so the loot, the banners and the progress are yours, in " +
                       "multiplayer too. Residents and people waiting to be rescued are never hurt, the aura and " +
                       "the hotkeys leave harmless animals alone, and none of it works while PvP is on.")]
    public class EnemyLife : PluginBase, IPluginPlayerPreUpdate, IPluginPlayerKillMe, IPluginUpdate
    {
        [SettingDescription("Whether any creature that you, your minions or your sentries hit dies.")]
        private static readonly Setting<bool> OneHit = false;

        [SettingDescription("Whether the enemies that come close to you die.")]
        private static readonly Setting<bool> DeathAura = false;

        [SettingRange(Closest, Furthest)]
        [SettingDescription("How far the aura reaches, in blocks.")]
        private static readonly Setting<int> AuraRadius = 25;

        [SettingRange(Closest, Furthest)]
        [SettingDescription("How far the two hotkeys reach, in blocks.")]
        private static readonly Setting<int> KeyRadius = 60;

        [SettingDescription("Whether bosses are left out of everything above.")]
        private static readonly Setting<bool> SpareBosses = false;

        [SettingDescription("Kills the enemies around you.")]
        private static readonly HotkeySetting KillKey = new Hotkey { Action = KillAround };

        [SettingDescription("Leaves the enemies around you with one point of life.")]
        private static readonly HotkeySetting WeakenKey = new Hotkey { Action = WeakenAround };

        private const int Closest = 5;
        private const int Furthest = 150;

        /// <summary>
        /// The most damage to send a server in one hit. It is written as a signed 16 bit number, so any more would
        /// wrap around and do next to nothing.
        /// </summary>
        private const int MostDamage = short.MaxValue;

        /// <summary>
        /// The most hits to make in one go. A server passes each of them on to every other player.
        /// </summary>
        private const int MostHits = 100;

        /// <summary>
        /// How many updates there are from one go of the aura to the next.
        /// </summary>
        private const int AuraDelay = 6;

        /// <summary>
        /// What a creature was like before the player could hit it in this update.
        /// </summary>
        private struct Earlier
        {
            public Terraria.NPC Npc;
            public int Life;
            public int LifeMax;
            public bool Marked;
        }

        private readonly Earlier[] earlier = new Earlier[Main.maxNPCs];
        private readonly List<Terraria.NPC> struck = new List<Terraria.NPC>();

        private bool watching;
        private int auraTimer;

        /// <summary>
        /// The two hotkeys need none of the switches.
        /// </summary>
        public override bool RespondsWhileDisabled
        {
            get { return true; }
        }

        public EnemyLife() : base(enabledByDefault: false)
        {
            EnabledChanged += StopWatching;
        }

        #region Telling what was hit

        /// <summary>
        /// The game marks a creature for good once this player hits it with anything, and nobody else's hits do that.
        /// The marks are taken off for the length of an update, so that the ones found at its end are all new.
        /// </summary>
        public void OnPlayerPreUpdate(Player player)
        {
            if (player.whoAmI != Main.myPlayer) return;

            StopWatching();

            if (!OneHit || !CanFight(player)) return;

            for (var i = 0; i < earlier.Length; i++)
            {
                var npc = Main.npc[i];
                if (npc == null) continue;

                earlier[i] = new Earlier
                {
                    Npc = npc, Life = npc.life, LifeMax = npc.lifeMax, Marked = npc.interactedWithPlayerLocally
                };
                npc.interactedWithPlayerLocally = false;
            }

            watching = true;
        }

        /// <summary>
        /// The only thing the game uses the marks for is to make a player who dies wait longer to come back, if a boss
        /// they have hit is still around.
        /// </summary>
        public bool OnPlayerKillMe(Player player, PlayerDeathReason damageSource, double dmg, int hitDirection,
            bool pvp)
        {
            if (player.whoAmI == Main.myPlayer) StopWatching();

            return false;
        }

        private void StopWatching()
        {
            if (!watching) return;
            watching = false;

            foreach (var before in earlier)
                if (before.Marked) before.Npc.interactedWithPlayerLocally = true;
        }

        private void FindStruck()
        {
            struck.Clear();

            if (!watching) return;

            for (var i = 0; i < earlier.Length; i++)
            {
                var npc = Main.npc[i];
                if (npc != null && npc.active && npc.interactedWithPlayerLocally && WasHit(npc, earlier[i]))
                    struck.Add(npc);
            }

            StopWatching();
        }

        /// <summary>
        /// A hit on one part of a boss marks the others as well, but only the part that was hit loses life. It goes by
        /// the share of its life that is left, because a segment of the Eater of Worlds that becomes a head or a tail
        /// keeps that, rounded down, but not always the number.
        /// </summary>
        private static bool WasHit(Terraria.NPC npc, Earlier before)
        {
            if (!IsBoss(npc)) return true;

            return !SpareBosses && (!ReferenceEquals(npc, before.Npc) ||
                                    (npc.life + 1L) * before.LifeMax <= (long) before.Life * npc.lifeMax);
        }

        #endregion

        /// <summary>
        /// Runs after everything has moved and hit what it was going to. No hit of the game's own is going on by then,
        /// and in multiplayer it refuses one made in the middle of another.
        /// </summary>
        public void OnUpdate()
        {
            FindStruck();

            var player = Player;
            if (!CanFight(player)) return;

            var hits = MostHits;

            foreach (var npc in struck)
            {
                var weakSpot = FindWeakSpot(npc);
                if (weakSpot != null) Hit(player, weakSpot, 0, ref hits);
            }

            auraTimer++;
            if (!DeathAura || auraTimer < AuraDelay) return;

            auraTimer = 0;
            HitAround(player, AuraRadius, 0, ref hits);
        }

        #region Hotkeys

        private static void KillAround()
        {
            if (!CanUseKeys()) return;

            var hits = MostHits;
            var count = 0;
            int found;

            // Some enemies leave smaller ones behind when they die.
            do
            {
                found = HitAround(Player, KeyRadius, 0, ref hits);
                count += found;
            } while (found > 0);

            Report("Inimigos mortos: ", count);
        }

        private static void WeakenAround()
        {
            if (!CanUseKeys()) return;

            var hits = MostHits;
            Report("Inimigos com 1 de vida: ", HitAround(Player, KeyRadius, 1, ref hits));
        }

        private static void Report(string text, int count)
        {
            Panel.Tell(count == 0 ? "Nenhum inimigo por perto." : text + count + ".");
        }

        /// <summary>
        /// Whether the hotkeys can be used, saying why not when they can not.
        /// </summary>
        private static bool CanUseKeys()
        {
            var reason = Main.gamePaused ? "O jogo está pausado."
                : Player.hostile ? "Desligue o PvP primeiro."
                : CanFight(Player) ? null : "Espere voltar à vida.";

            if (reason != null) Panel.Tell(reason, true);

            return reason == null;
        }

        #endregion

        #region Who can be hit

        private static bool CanFight(Player player)
        {
            return !Main.gameMenu && player.active && !player.dead && !player.ghost && !player.hostile;
        }

        /// <summary>
        /// Whether a creature can lose life right now and is neither a resident nor someone who will become one, as
        /// the Tortured Soul does. A hit does not check any of this itself.
        /// </summary>
        private static bool CanHurt(Terraria.NPC npc)
        {
            if (npc == null || !npc.active || npc.life <= 0 || npc.dontTakeDamage || npc.immortal || npc.friendly ||
                npc.isLikeATownNPC || npc.type == NPCID.DemonTaxCollector || NPCID.Sets.BoundTownNPCs[npc.type] ||
                IsShielded(npc))
                return false;

            var head = Head(npc);
            return head != null && head.active && head.life > 0;
        }

        /// <summary>
        /// Whether a creature can not lose life but may not say so yet, as it only finds out in its own update. An eye
        /// of the Moon Lord that loses its life again after closing for good takes the whole boss away with it, and
        /// nothing is dropped.
        /// </summary>
        private static bool IsShielded(Terraria.NPC npc)
        {
            switch (npc.type)
            {
                case NPCID.MoonLordHead:
                case NPCID.MoonLordHand:
                    return npc.ai[0] <= -2f;
                case NPCID.LunarTowerSolar:
                    return Terraria.NPC.ShieldStrengthTowerSolar > 0;
                case NPCID.LunarTowerVortex:
                    return Terraria.NPC.ShieldStrengthTowerVortex > 0;
                case NPCID.LunarTowerNebula:
                    return Terraria.NPC.ShieldStrengthTowerNebula > 0;
                case NPCID.LunarTowerStardust:
                    return Terraria.NPC.ShieldStrengthTowerStardust > 0;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Whether a creature is one that minions go after by themselves. Besides harmless animals, that leaves out
        /// the cultists at the Dungeon, whose deaths bring the Lunatic Cultist, and the Martian Probe.
        /// </summary>
        private static bool IsEnemy(Terraria.NPC npc)
        {
            return CanHurt(npc) && npc.CanBeChasedBy() &&
                   (!NPCID.Sets.CountsAsCritter[npc.type] || npc.IsCritterThatIsHostileToPlayers()) &&
                   !(SpareBosses && IsBoss(npc));
        }

        /// <summary>
        /// Whether a creature is a boss, a smaller one such as those of events, or a part of either.
        /// </summary>
        private static bool IsBoss(Terraria.NPC npc)
        {
            return npc.TreatedAsABossForRainbowBoulders;
        }

        /// <summary>
        /// The creature whose life a hit takes away, which is the head for a part of a worm. Null for a part that has
        /// lost its head, since something else may already have taken the head's place.
        /// </summary>
        private static Terraria.NPC Head(Terraria.NPC npc)
        {
            if (npc.realLife < 0 || npc.realLife == npc.whoAmI) return npc;
            if (npc.realLife >= Main.maxNPCs) return null;

            var head = Main.npc[npc.realLife];
            if (head == null) return null;

            return head.realLife == head.whoAmI || head.type == NPCID.WallofFlesh ? head : null;
        }

        /// <summary>
        /// Where to hit a creature that was hit, or null when it can not be hurt. A worm is only known by its head,
        /// and the Solar Crawltipede can only be hurt in its tail.
        /// </summary>
        private static Terraria.NPC FindWeakSpot(Terraria.NPC head)
        {
            if (CanHurt(head)) return head;

            for (var i = 0; i < Main.maxNPCs; i++)
            {
                var npc = Main.npc[i];
                if (CanHurt(npc) && ReferenceEquals(Head(npc), head)) return npc;
            }

            return null;
        }

        #endregion

        #region Hitting

        /// <summary>
        /// Hits every enemy within this many blocks of the player, and says how many there were.
        /// </summary>
        private static int HitAround(Player player, int blocks, int keep, ref int hits)
        {
            var reach = Math.Max(Closest, Math.Min(blocks, Furthest)) * 16f;
            var count = 0;

            for (var i = 0; i < Main.maxNPCs && hits > 0; i++)
            {
                var npc = Main.npc[i];

                if (IsEnemy(npc) && Terraria.Utils.Distance(npc.Hitbox, player.Center) <= reach &&
                    Hit(player, npc, keep, ref hits))
                    count++;
            }

            return count;
        }

        /// <summary>
        /// Hits a creature until it has no more than this much life, which is none to kill it, and says whether that
        /// took any hits. They are the player's own, which is what makes the loot and the credit theirs.
        /// </summary>
        private static bool Hit(Player player, Terraria.NPC npc, int keep, ref int hits)
        {
            var direction = npc.Center.X < player.Center.X ? -1 : 1;
            var hit = false;

            // Checked again for every hit, because losing all of its life can also start the next part of a fight.
            while (hits > 0 && CanHurt(npc))
            {
                var damage = DamageFor(npc, keep);
                if (damage <= 0) break;

                hits--;

                try
                {
                    if (npc.StrikeNPC(damage, 0f, direction, false, false, player.whoAmI) <= 0) break;
                }
                catch (Exception)
                {
                    // The game also carries on when something goes wrong with one creature.
                    break;
                }

                hit = true;
            }

            return hit;
        }

        /// <summary>
        /// How hard to hit a creature for it to be left with this much life, or zero when it has no more than that.
        /// </summary>
        private static int DamageFor(Terraria.NPC npc, int keep)
        {
            var head = Head(npc);
            if (head.life <= keep) return 0;

            var wanted = head.life - keep;

            // A few creatures lose several times as much as they are hit for.
            if (keep > 0) wanted = (int) (wanted / (double) Math.Max(npc.takenDamageMultiplier, 1f));

            // Half of the defense comes off the damage, and what is left is rounded down. Some bosses have less than
            // no defense, which adds to it.
            var blocked = (int) Math.Ceiling(npc.defense * 0.5);

            // Even the smallest hit would take more than that.
            if (keep > 0 && Math.Min(wanted, wanted + blocked) < 1) return 0;

            if (Main.netMode == 0) return Math.Max(wanted + blocked, 1);

            if (npc.type == NPCID.MoonLordHead || npc.type == NPCID.MoonLordHand)
            {
                wanted = Math.Min(wanted, RoomForHits(npc));
                if (wanted < 1) return 0;
            }

            var most = MostDamage - blocked;

            // The creature may have a little more life on the server than it does here, so a kill needs some to spare.
            // Not for the Moon Lord, since an eye may have closed there meanwhile and must not lose its life again.
            var spare = keep > 0 || npc.type == NPCID.MoonLordHead || npc.type == NPCID.MoonLordHand
                ? 0
                : Math.Min(head.lifeMax / 10, 5000) + Math.Abs(npc.defense);

            // Leaves some of it for a second hit when all of that does not fit in one.
            if (wanted <= most && wanted + spare > most) return most / 2 + blocked;

            return Math.Max(Math.Min(wanted + spare, most) + blocked, 1);
        }

        /// <summary>
        /// How much more damage can be on its way to an eye of the Moon Lord. With other players around, the server
        /// may already have closed it because of their hits, and it still loses life after that. What each player has
        /// on its way there is kept low enough for all of it together to never be more than half of an eye's life. The
        /// server has confirmed the rest, and by then this game knows about every hit that came before.
        /// </summary>
        private static int RoomForHits(Terraria.NPC eye)
        {
            var players = Terraria.NPC.GetActivePlayerCount();
            if (players <= 1) return int.MaxValue;

            int unconfirmed;
            bool phaseChange;
            Terraria.NPC.GetPendingDamage(eye, out unconfirmed, out phaseChange);

            return eye.lifeMax / 2 / players - unconfirmed;
        }

        #endregion
    }
}
