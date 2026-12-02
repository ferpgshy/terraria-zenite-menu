using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace TranscendPlugins.Shared
{
    /// <summary>
    /// The tongue of the Wall of Flesh, as Player.WOFTongue has it. Whoever the Wall has seen is pulled back from above
    /// the Underworld and from behind it, and from more than 3000 pixels away that kills at once, at any life. Every way
    /// of going far away does that, mirrors included, so everything that takes the player anywhere asks this first.
    /// </summary>
    public static class WallOfFlesh
    {
        /// <summary>
        /// What to say instead of going.
        /// </summary>
        public const string Refusal = "A Parede de Carne puxaria você de volta, e de longe isso mata.";

        /// <summary>
        /// The Wall, or null when there is none. The game only goes by the index while that one is there.
        /// </summary>
        private static Terraria.NPC Wall
        {
            get
            {
                var index = Main.wofNPCIndex;
                if (index < 0 || index >= Main.maxNPCs) return null;

                var wall = Main.npc[index];
                return wall.active && wall.type == NPCID.WallofFlesh ? wall : null;
            }
        }

        /// <summary>
        /// Whether the Wall has seen the player, or has them by the tongue already. The buffs come one update before
        /// Player.gross and Player.tongued do.
        /// </summary>
        public static bool HasSeen(Player player)
        {
            return player.gross || player.tongued || Wall != null &&
                   (player.FindBuffIndex(BuffID.Horrified) >= 0 || player.FindBuffIndex(BuffID.TheTongue) >= 0);
        }

        /// <summary>
        /// Whether the tongue would catch the player at a place, given as their top left corner.
        /// </summary>
        public static bool IsCaughtAt(Player player, Vector2 position)
        {
            var wall = Wall;

            if (wall == null) return false;
            if (player.tongued || player.FindBuffIndex(BuffID.TheTongue) >= 0) return true;
            if (!player.gross && player.FindBuffIndex(BuffID.Horrified) < 0) return false;

            var middle = wall.position.X + wall.width / 2;
            var x = position.X + player.width / 2;

            return position.Y < Main.UnderworldLayer * 16 || (wall.direction < 0 ? x > middle + 40f : x < middle - 40f);
        }

        /// <summary>
        /// The same for someone put on top of a block, as Player.Spawn does.
        /// </summary>
        public static bool IsCaughtOn(Player player, int x, int floor)
        {
            return IsCaughtAt(player, new Vector2(x * 16 + 8 - player.width / 2, floor * 16 - player.height));
        }
    }
}
