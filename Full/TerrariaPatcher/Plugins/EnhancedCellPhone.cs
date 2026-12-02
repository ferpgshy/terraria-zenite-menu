using System;
using PluginLoader;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.ID;
using TranscendPlugins.Shared;

namespace BlahPlugins
{
    [PluginDescription("Adds destinations to the Cell Phone beyond home: either ocean, the Underworld, or a random " +
                       "spot. Hold the phone and right-click to cycle through them. The game picks the Underworld " +
                       "and random places, as the Demon Conch and the Teleportation Potion do. At an ocean on a " +
                       "server you arrive in the air and fall, because the ground there is not sent until you are " +
                       "already there.")]
    public class EnhancedCellPhone : PluginBase, IPluginPlayerPreUpdate, IPluginDrawInterface
    {
        enum Modes
        {
            Home = 0,
            LeftOcean = 1,
            RightOcean = 2,
            Hell = 3,
            Random = 4
        }

        private static readonly Setting<Modes> Mode = Modes.Home;

        public EnhancedCellPhone() : base(false, Keys.None)
        { }

        public void OnPlayerPreUpdate(Player player)
        {
            if (player.whoAmI != Main.myPlayer) return;

            if (player.inventory[player.selectedItem].type == ItemID.CellPhone)
            {
                if (Main.mouseItem.type == ItemID.CellPhone) return; // don't allow it to be on your cursor

                // The click is for the interface, or for the tool that marks areas.
                if (player.mouseInterface || player.delayUseItem) return;

                if (Main.mouseLeft && Main.mouseLeftRelease)
                {
                    if (Mode.Value == Modes.Home) return;

                    player.mouseInterface = true;
                    Main.mouseLeftRelease = false;

                    // The click is used up either way, or the game would take the player home with the phone. For a
                    // random place and for the Underworld the game picks the place, so the Wall's rule can only ask
                    // whether it has seen the player.
                    var place = Destination(Mode.Value);

                    // In single player the player goes straight to the ground below or above the place, which can be
                    // above the Underworld, so the Wall's rule is checked where they end up.
                    if (place.HasValue && Main.netMode == 0) place = Settled(place.Value);

                    if (place.HasValue ? WallOfFlesh.IsCaughtAt(player, place.Value) : WallOfFlesh.HasSeen(player))
                    {
                        Main.NewText(WallOfFlesh.Refusal, 230, 190, 110);
                        return;
                    }

                    if (place.HasValue)
                    {
                        player.Teleport(place.Value, 3);

                        // Teleport does this too, but it hides its own errors, and a fall counted from where the
                        // player was could kill.
                        player.fallStart = (int)(player.position.Y / 16f);
                    }
                    else if (Mode.Value == Modes.Random || Mode.Value == Modes.Hell)
                    {
                        // The Demon Conch's own search keeps out of lava, other liquids and anything that hurts. A
                        // server runs the same search for message 73 with 2, as it does for the item.
                        var conch = Mode.Value == Modes.Hell;

                        if (Main.netMode == 0)
                        {
                            if (conch) player.DemonConch();
                            else player.TeleportationPotion();
                        }
                        else if (Main.netMode == 1 && player.whoAmI == Main.myPlayer)
                        {
                            NetMessage.SendData(73, -1, -1, null, conch ? 2 : 0);
                        }
                    }
                    for (int num91 = 0; num91 < 70; num91++)
                    {
                        Dust.NewDust(player.position, player.width, player.height, 15, 0f, 0f, 150, default(Color), 1.5f);
                    }
                }
            }
        }

        /// <summary>
        /// Where the phone takes the player's top left corner, or null when the game picks the place: a random one, or
        /// one in the Underworld.
        /// </summary>
        private static Vector2? Destination(Modes mode)
        {
            switch (mode)
            {
                case Modes.LeftOcean:
                    return new Vector2(200 * 16, (float)(Main.worldSurface / 2f) * 16f);
                case Modes.RightOcean:
                    return new Vector2((Main.maxTilesX - 200) * 16, (float)(Main.worldSurface / 2f) * 16f);
                default:
                    return null;
            }
        }

        /// <summary>
        /// Where someone put at a place ends up on the ground, in single player. Not on a client: it holds no tiles for
        /// a part of the world it has not been near, so there is no ground to find until the server sends the area,
        /// and the player falls onto it then.
        /// </summary>
        private static Vector2 Settled(Vector2 position)
        {
            if (!GroundBelow(position, 3))
            {
                while (!GroundBelow(position, 4) && position.Y / 16f < Main.maxTilesY - 10)
                    position.Y += 16f;
            }
            else
            {
                while (GroundBelow(position, 4) && position.Y > 0f)
                    position.Y -= 16f;
            }

            return position;
        }

        private static bool GroundBelow(Vector2 position, int tilesBelow)
        {
            var x = (int)(position.X / 16f);
            var y = (int)(position.Y / 16f) + tilesBelow;

            if (!WorldGen.InWorld(x, y, 1)) return false;

            var tile = Main.tile[x, y];
            return tile != null && tile.active();
        }

        public void OnDrawInterface()
        {
            var player = Main.player[Main.myPlayer];
            if (player.inventory[player.selectedItem].type == ItemID.CellPhone)
            {
                if (Main.mouseItem.type == ItemID.CellPhone) return; // don't allow it to be on your cursor

                if (Main.mouseRight && Main.mouseRightRelease)
                {
                    player.mouseInterface = true;
                    Main.mouseRightRelease = false;

                    Mode.Value = Mode.Value == Modes.Random ? Modes.Home : Mode.Value + 1;
                    Main.NewText("Destino do Telefone Celular: " + TranscendPlugins.Shared.UI.PtBr.Option(Mode.Value.ToString()), 255, 235, 150);
                }
            }
        }
    }
}