using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;

namespace TranscendPlugins.Shared.Content
{
    using NPC = Terraria.NPC;

    /// <summary>
    /// How the Zênite's shots and creatures hurt and are hurt, always through the game's own ways, so that online the
    /// server and every other player see the same.
    /// </summary>
    public static class Combat
    {
        /// <summary>
        /// Whether an enemy of the game can be hit by the local player's Zênite shots: no residents, critters or
        /// anything that cannot be damaged.
        /// </summary>
        public static bool CanHit(NPC npc)
        {
            if (npc == null || !npc.active || npc.life <= 0 || npc.friendly || npc.dontTakeDamage || npc.townNPC) return false;
            if (npc.lifeMax <= 5 && npc.damage == 0) return false;
            return !npc.immortal || npc.type == NPCID.TargetDummy;
        }

        /// <summary>
        /// Hits an enemy of the game as the local player, as the game's own thorns do: the server is told, and the
        /// enemy's defence applies.
        /// </summary>
        public static void HitNpc(NPC npc, int damage, float knockback, int direction, bool crit, int itemType)
        {
            if (!CanHit(npc) || damage <= 0) return;

            // An eye of the Moon Lord that loses all its life after it has closed takes the whole boss away, with no
            // loot, so the Zênite's shots never give the last hit there.
            if ((npc.type == NPCID.MoonLordHead || npc.type == NPCID.MoonLordHand) && npc.life <= damage * 3) return;

            var player = Main.LocalPlayer;
            player.ApplyDamageToNPC(npc, damage, knockback, direction, crit, PlayerNPCHitSource.FromItem(itemType));
        }

        /// <summary>
        /// Hurts the local player, with the game's own dodges, defence and invincibility after a hit.
        /// </summary>
        public static bool HurtPlayer(Player player, int damage, int direction, string by)
        {
            if (player == null || player.whoAmI != Main.myPlayer || player.dead || player.immune || damage <= 0) return false;
            if (player.creativeGodMode) return false;

            var reason = PlayerDeathReason.ByCustomReason(player.name + " " + by);
            player.Hurt(reason, damage, direction, false, false, false, -1, true);
            return true;
        }

        /// <summary>
        /// The local player's chance of a critical hit with a weapon.
        /// </summary>
        public static bool RollCrit(Player player, Item item)
        {
            return item != null && Main.rand.Next(100) < player.GetWeaponCrit(item);
        }

        /// <summary>
        /// The nearest enemy of the game a shot can see, or null.
        /// </summary>
        public static NPC NearestNpc(Vector2 from, float range, bool needSight = true)
        {
            NPC found = null;
            var best = range * range;
            for (var i = 0; i < Main.maxNPCs; i++)
            {
                var npc = Main.npc[i];
                if (!CanHit(npc) || npc.lifeMax <= 5) continue;

                var d = Vector2.DistanceSquared(npc.Center, from);
                if (d >= best) continue;
                if (needSight && !Collision.CanHitLine(from, 1, 1, npc.position, npc.width, npc.height)) continue;

                best = d;
                found = npc;
            }

            return found;
        }

        /// <summary>
        /// Where the nearest target is, the game's enemies and the Zênite's creatures alike, or null.
        /// </summary>
        public static Vector2? NearestTarget(Vector2 from, float range, bool needSight = true)
        {
            var npc = NearestNpc(from, range, needSight);
            var creature = Creatures.Nearest(from, range, needSight);
            if (npc == null && creature == null) return null;
            if (npc == null) return creature.Center;
            if (creature == null) return npc.Center;
            return Vector2.DistanceSquared(npc.Center, from) < Vector2.DistanceSquared(creature.Center, from) ? npc.Center : creature.Center;
        }

        public static Vector2 Toward(Vector2 from, Vector2 to, float speed)
        {
            var delta = to - from;
            var length = delta.Length();
            return length < 0.01f ? new Vector2(0f, -speed) : delta / length * speed;
        }

        /// <summary>
        /// Turns a velocity a little toward a point, keeping its speed.
        /// </summary>
        public static Vector2 Steer(Vector2 velocity, Vector2 from, Vector2 to, float share)
        {
            var speed = velocity.Length();
            var wanted = Toward(from, to, Math.Max(speed, 0.1f));
            var turned = Vector2.Lerp(velocity, wanted, share);
            var length = turned.Length();
            return length < 0.01f ? wanted : turned / length * speed;
        }
    }
}
