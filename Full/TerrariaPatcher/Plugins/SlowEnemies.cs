using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using TranscendPlugins.Shared;
using Terraria.ID;

namespace TranscendPlugins
{
    [PluginDescription("Slows enemies down, bosses and worms included, until they all but stop at 0. They move and " +
                       "attack in only some of the game's updates and wait in the others. Damage over time still " +
                       "works on them as usual, and whatever they have already shot keeps its speed. Single player " +
                       "only, since a server moves every creature.")]
    public class SlowEnemies : PluginBase, IPluginPlayerUpdate, IPluginUpdate
    {
        [SettingRange(0, 90)]
        [SettingDescription("How fast enemies are, as a percentage of their normal speed. 0 all but stops them.")]
        private static readonly Setting<int> Speed = 50;

        /// <summary>
        /// The slowest that enemies get, which is one update a second. If they never had one, what is left of a boss
        /// would not find out that the rest of it is dead.
        /// </summary>
        private const float SlowestSpeed = 1 / 60f;

        /// <summary>
        /// A behaviour the game does not have, so that a creature with it does nothing. The game looks this up in a
        /// list that is as long as its list of creatures, so it has to be lower than that.
        /// </summary>
        private const int Waiting = 600;

        /// <summary>
        /// A creature that waits for the length of one update, with what to give it back.
        /// </summary>
        private struct Held
        {
            public Terraria.NPC Npc;
            public int AiStyle;
            public bool NoGravity;
            public bool JustHit;
            public bool CollideX;
            public bool CollideY;
            public Vector2 Velocity;
            public Vector2 OldVelocity;
            public Rectangle Frame;
            public double FrameCounter;
            public float Rotation;
            public int SpriteDirection;
        }

        private readonly List<Held> held = new List<Held>();

        /// <summary>
        /// How much of an update the enemies have saved up since their last one.
        /// </summary>
        private float saved;

        public SlowEnemies() : base(enabledByDefault: false, toggleKey: Keys.None)
        {
            EnabledChanged += ReleaseAll;
        }

        /// <summary>
        /// Runs between the player's update and those of the creatures. They get everything back before that same
        /// update of the game is over, so nothing is drawn or saved while they wait.
        /// </summary>
        public void OnPlayerUpdate(Player player)
        {
            if (!ServerLink.IsTurnOf(player)) return;

            ReleaseAll();

            if (Main.netMode == 1 || Waiting >= NPCID.Sets.NoMultiplayerSmoothingByAI.Length) return;

            saved += Math.Max(Math.Min(Speed.Value, 100) / 100f, SlowestSpeed);

            // They all move in the same updates, because the parts of a worm or a boss look at how the others behave
            // to know that they are still there.
            if (saved >= 1f)
            {
                saved -= 1f;
                return;
            }

            if (IsWormEnding()) return;

            for (var i = 0; i < Main.maxNPCs; i++)
            {
                var npc = Main.npc[i];
                if (npc != null && npc.active && IsSlowed(npc)) Hold(npc);
            }
        }

        public void OnUpdate()
        {
            ReleaseAll();
        }

        /// <summary>
        /// Whether the rest of a worm has something to find out in this update.
        /// </summary>
        private static bool IsWormEnding()
        {
            for (var i = 0; i < Main.maxNPCs; i++)
            {
                var npc = Main.npc[i];
                if (npc == null || !npc.active) continue;

                // Its head has just died, and from the next update on another creature can take the head's place.
                if (npc.realLife >= 0 && npc.realLife < Main.maxNPCs && !Main.npc[npc.realLife].active) return true;

                // It is about to leave, and takes the rest along only if it is not waiting.
                if (npc.type == NPCID.EaterofWorldsHead && npc.timeLeft <= 1) return true;
            }

            return false;
        }

        private void Hold(Terraria.NPC npc)
        {
            held.Add(new Held
            {
                Npc = npc, AiStyle = npc.aiStyle, NoGravity = npc.noGravity, JustHit = npc.justHit,
                CollideX = npc.collideX, CollideY = npc.collideY, Velocity = npc.velocity,
                OldVelocity = npc.oldVelocity, Frame = npc.frame, FrameCounter = npc.frameCounter,
                Rotation = npc.rotation, SpriteDirection = npc.spriteDirection
            });

            npc.aiStyle = Waiting;
            npc.noGravity = true;
            npc.velocity = Vector2.Zero;
        }

        private void ReleaseAll()
        {
            foreach (var creature in held) Release(creature);

            held.Clear();
        }

        private static void Release(Held creature)
        {
            var npc = creature.Npc;

            // It has turned into another creature meanwhile, and that one came with all of this.
            if (npc.aiStyle != Waiting) return;

            npc.aiStyle = creature.AiStyle;
            npc.noGravity = creature.NoGravity;
            npc.justHit |= creature.JustHit;
            npc.collideX = creature.CollideX;
            npc.collideY = creature.CollideY;
            npc.oldVelocity = creature.OldVelocity;
            npc.frame = creature.Frame;
            npc.frameCounter = creature.FrameCounter;
            npc.rotation = creature.Rotation;
            npc.spriteDirection = creature.SpriteDirection;

            // Slopes can give it the tiniest push. More than that means that a hit has knocked it back.
            if (npc.velocity.LengthSquared() < 0.01f) npc.velocity = creature.Velocity;
        }

        private static bool IsSlowed(Terraria.NPC npc)
        {
            if (npc.lifeMax <= 5 || npc.friendly || npc.isLikeATownNPC || npc.immortal ||
                NPCID.Sets.CountsAsCritter[npc.type] || NPCID.Sets.BoundTownNPCs[npc.type])
                return false;

            switch (npc.type)
            {
                // Before adding another of these, the game looks at how creatures behave to find the ones around.
                case NPCID.SpikeBall:
                case NPCID.BlazingWheel:
                    return false;

                // This one throws out pieces of its shell for as long as its first picture lasts after it opens. It and
                // the ones below already take long enough to die or to leave.
                case NPCID.MoonLordCore:
                    return npc.ai[0] < 1f || npc.ai[0] < 2f && npc.frameCounter >= 6;
                case NPCID.LunarTowerSolar:
                case NPCID.LunarTowerVortex:
                case NPCID.LunarTowerNebula:
                case NPCID.LunarTowerStardust:
                    return npc.ai[2] != 1f;

                default:
                    return true;
            }
        }
    }
}
