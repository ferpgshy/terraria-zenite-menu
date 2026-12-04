using PluginLoader;
using Terraria;
using Terraria.ID;

namespace TranscendPlugins
{
    [PluginDescription("Keeps the residents from losing any life, along with their pets, whoever is waiting to be " +
                       "rescued, the Skeleton Merchant and the Eternia Crystal. Wearing a voodoo doll still lets you " +
                       "kill its resident. Single player only, since a server owns every one of them.")]
    public class Townsfolk : PluginBase, IPluginUpdate
    {
        /// <summary>
        /// The one in each place that was made immortal here, since there are others that the game makes immortal.
        /// </summary>
        private readonly Terraria.NPC[] kept = new Terraria.NPC[Main.maxNPCs];

        public Townsfolk() : base(enabledByDefault: false)
        {
            EnabledChanged += () => { if (!Enabled) KeepEveryone(false); };
        }

        public void OnUpdate()
        {
            if (!Main.gameMenu && Main.netMode != 1) KeepEveryone(true);
        }

        private void KeepEveryone(bool immortal)
        {
            for (var i = 0; i < kept.Length; i++)
            {
                var npc = Main.npc[i];

                if (immortal && npc != null && npc.active && IsFriend(npc) && !IsMeantToDie(npc))
                {
                    // Drowning takes life straight away, even from whoever is immortal.
                    npc.breathCounter = 0;

                    if (npc.immortal) continue;

                    npc.immortal = true;
                    kept[i] = npc;
                }
                else if (kept[i] != null)
                {
                    kept[i].immortal = false;
                    kept[i] = null;
                }
            }
        }

        /// <summary>
        /// Whether a creature is a resident or is treated like one. Some harmless animals are friendly for a while
        /// after they are let go.
        /// </summary>
        private static bool IsFriend(Terraria.NPC npc)
        {
            return npc.isLikeATownNPC ||
                   npc.friendly && npc.catchItem <= 0 && !NPCID.Sets.CountsAsCritter[npc.type];
        }

        /// <summary>
        /// Whether the player wears the voodoo doll that lets them kill a resident, or the game itself hits one in
        /// every update until they are gone, as it does to Santa Claus after Christmas and to whoever falls out of the
        /// world.
        /// </summary>
        private static bool IsMeantToDie(Terraria.NPC npc)
        {
            return npc.type == NPCID.Guide && Player.killGuide ||
                   npc.type == NPCID.Clothier && Player.killClothier ||
                   npc.type == NPCID.SantaClaus && !Main.xMas ||
                   npc.position.Y > Main.bottomWorld - 640f;
        }
    }
}
