using System;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using Terraria.ID;

namespace TranscendPlugins
{
    [PluginDescription("Makes enemies weaker or tougher by changing how much life they have, with one number for " +
                       "common enemies and another for bosses. The ones that are already there change too and keep " +
                       "the share of their life that they had, and switching it off puts everything back. Single " +
                       "player only, since a server decides how much life every creature has.")]
    public class EnemyMaxLife : PluginBase, IPluginUpdate, IPluginNPCLoot
    {
        [SettingRange(Lowest, Highest)]
        [SettingDescription("The life of common enemies, as a percentage of what they normally have.")]
        private static readonly Setting<int> CommonLife = 50;

        [SettingRange(Lowest, Highest)]
        [SettingDescription("The life of bosses and their parts, as a percentage of what they normally have.")]
        private static readonly Setting<int> BossLife = 50;

        private const int Lowest = 10;
        private const int Highest = 1000;

        /// <summary>
        /// The least life an enemy can have, which is the game's own limit. It takes anything with less for a
        /// harmless animal.
        /// </summary>
        private const int LeastLife = 6;

        /// <summary>
        /// A creature and how much life it has when it is unhurt, normally and since it was changed.
        /// </summary>
        private struct Change
        {
            public Terraria.NPC Npc;
            public int Id;
            public int Normal;
            public int Now;

            public Change(Terraria.NPC npc)
            {
                Npc = npc;
                Id = npc.netID;
                Normal = npc.defLifeMax;
                Now = npc.defLifeMax;
            }

            /// <summary>
            /// Whether this is still about a creature, rather than about one that was there before it or that turned
            /// into it. The game starts over with the normal life in both cases.
            /// </summary>
            public bool IsAbout(Terraria.NPC npc)
            {
                return ReferenceEquals(Npc, npc) && Id == npc.netID && Now == npc.defLifeMax;
            }
        }

        private readonly Change[] changes = new Change[Main.maxNPCs];

        public EnemyMaxLife() : base(enabledByDefault: false, toggleKey: Keys.None)
        {
            EnabledChanged += OnEnabledChanged;
        }

        private void OnEnabledChanged()
        {
            if (Enabled) return;

            for (var i = 0; i < changes.Length; i++)
            {
                var npc = changes[i].Npc;
                if (npc != null && npc.active && changes[i].IsAbout(npc)) SetLife(ref changes[i], changes[i].Normal);

                changes[i] = default(Change);
            }
        }

        public void OnUpdate()
        {
            if (Main.gameMenu || Main.netMode == 1) return;

            for (var i = 0; i < changes.Length; i++)
            {
                var npc = Main.npc[i];
                if (npc == null || !npc.active || npc.life <= 0) continue;

                if (!changes[i].IsAbout(npc)) changes[i] = new Change(npc);

                SetLife(ref changes[i], IsEnemy(npc) ? Scale(npc, changes[i].Normal) : changes[i].Normal);
            }
        }

        /// <summary>
        /// Comes before what a creature leaves behind. A Dungeon Spirit only comes out of one with more than 100 life,
        /// so that has to go by what it normally has.
        /// </summary>
        public bool OnNPCLoot(Terraria.NPC npc)
        {
            var index = npc.whoAmI;

            if (index >= 0 && index < changes.Length && changes[index].IsAbout(npc))
                npc.lifeMax = Multiply(npc.lifeMax, changes[index].Normal / (double) changes[index].Now);

            return false;
        }

        private static int Scale(Terraria.NPC npc, int life)
        {
            int percent = npc.TreatedAsABossForRainbowBoulders ? BossLife : CommonLife;

            return Math.Max((int) (life * (long) Math.Max(Lowest, Math.Min(percent, Highest)) / 100), LeastLife);
        }

        private static bool IsEnemy(Terraria.NPC npc)
        {
            return npc.defLifeMax > 5 && npc.lifeMax > 5 && !npc.friendly && !npc.isLikeATownNPC && !npc.immortal &&
                   !NPCID.Sets.CountsAsCritter[npc.type] && !NPCID.Sets.BoundTownNPCs[npc.type];
        }

        /// <summary>
        /// Changes the life of a creature in all the places the game keeps it. Some slimes have two or three times
        /// as much for what they carry, which the game gives them when it finds the first two numbers to be equal.
        /// </summary>
        private static void SetLife(ref Change change, int life)
        {
            if (life == change.Now) return;

            var npc = change.Npc;
            var ratio = life / (double) change.Now;

            npc.defLifeMax = life;
            npc.lifeMax = Multiply(npc.lifeMax, ratio);
            npc.life = Math.Min(Multiply(npc.life, ratio), npc.lifeMax);

            // How much life these two had when they last let out some slimes.
            if (npc.type == NPCID.KingSlime) npc.ai[3] *= (float) ratio;
            if (npc.type == NPCID.QueenSlimeBoss) npc.localAI[0] *= (float) ratio;

            change.Now = life;

            if (Main.netMode == 2) npc.netUpdate = true;
        }

        private static int Multiply(int value, double ratio)
        {
            return Math.Max((int) Math.Round(value * ratio), 1);
        }
    }
}
