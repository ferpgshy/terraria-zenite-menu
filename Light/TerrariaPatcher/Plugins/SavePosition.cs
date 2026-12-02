using System;
using System.Globalization;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using PluginLoader;
using Terraria.ID;
using Terraria.IO;
using TranscendPlugins.Shared;

namespace TranscendPlugins
{
    [PluginDescription("Remembers where you were when you left a world and puts you back there instead of at your spawn point.")]
    public class SavePosition : PluginBase, IPluginPlayerLoad, IPluginPlayerSave, IPluginPlayerSpawn, IPluginPlayerUpdate
    {
        private const string Section = "SavePosition";

        /// <summary>
        /// The size of a player who is not on a mount, as everyone is when they come back.
        /// </summary>
        private const int Width = 20, Height = 42;

        private bool justLoadedIn = false;

        /// <summary>
        /// Whether the player was put back somewhere and has yet to land.
        /// </summary>
        private bool landing;

        public SavePosition() : base(false, Keys.None)
        { }

        public void OnPlayerSave(PlayerFileData playerFileData, Player player, BinaryWriter binaryWriter)
        {
            if (justLoadedIn) return;

            if (Main.worldID == 0) return;
            if (player.position.X == 0f && player.position.Y == 0f) return;

            // Someone flying through blocks can be inside them or in lava, and that may be off by the next visit. Null
            // takes out whatever was saved before, so that the player appears at their spawn point instead.
            var place = FindRoom(player);
            var value = place.HasValue
                ? place.Value.X.ToString("R", CultureInfo.InvariantCulture) + " " +
                  place.Value.Y.ToString("R", CultureInfo.InvariantCulture)
                : null;

            IniAPI.WriteIni(Section, GetKey(player.name), value);
        }

        /// <summary>
        /// The nearest place the player will fit in, which is almost always where they are. Walking over half blocks
        /// or jumping into a corner can leave them a few pixels inside a block, so this looks up to a block away.
        /// This only reads the world, since the game saves on another thread.
        /// </summary>
        private static Vector2? FindRoom(Player player)
        {
            // Mounts can make the player bigger or smaller, with their feet in the same place.
            var start = player.position + new Vector2((player.width - Width) / 2, player.height - Height);

            if (!IsInsideWorld(start) || IsInLava(start)) return null;

            for (var reach = 0; reach <= 16; reach++)
            {
                foreach (var direction in new[] { -Vector2.UnitY, Vector2.UnitY, -Vector2.UnitX, Vector2.UnitX })
                {
                    var place = start + direction * reach;
                    if (Fits(place) && !IsInLava(place)) return place;
                }
            }

            return null;
        }

        /// <summary>
        /// Whoever walks on lava reaches up to 6 pixels into it, which the game does not count either.
        /// </summary>
        private static bool IsInLava(Vector2 place)
        {
            return Collision.LavaCollision(place, Width, Height - 6);
        }

        /// <summary>
        /// Whether there are no blocks where the player's body would be. The game's own check takes slopes for full
        /// blocks, and whoever stands on a slope reaches into it, so they are left out here. Bubbles only hold back
        /// liquids.
        /// </summary>
        private static bool Fits(Vector2 place)
        {
            for (var x = (int) (place.X / 16f); x * 16 < place.X + Width; x++)
            {
                for (var y = (int) (place.Y / 16f); y * 16 < place.Y + Height; y++)
                {
                    var tile = WorldGen.InWorld(x, y) ? Main.tile[x, y] : null;

                    if (tile == null || !tile.nactive() || tile.slope() != 0 || tile.type == TileID.Bubble) continue;
                    if (!Main.tileSolid[tile.type] || Main.tileSolidTop[tile.type]) continue;

                    // The upper half of a half block is empty.
                    if (!tile.halfBrick() || y * 16 + 8 < place.Y + Height) return false;
                }
            }

            return true;
        }

        public void OnPlayerLoad(PlayerFileData playerFileData, Player player, BinaryReader binaryReader)
        {
            justLoadedIn = true;
            landing = false;
        }

        public void OnPlayerSpawn(Player player)
        {
            if (player.whoAmI != Main.myPlayer || !justLoadedIn) return;

            justLoadedIn = false;

            var value = IniAPI.ReadIni(Section, GetKey(Main.player[Main.myPlayer].name), null);
            Vector2 position;
            if (!TryParsePosition(value, out position)) return;
            if (!IsInsideWorld(position)) return;

            // Somebody may have built there since, or let lava in. A server has not sent that part of the world yet.
            if (Main.netMode == 0 && (!Fits(position) || IsInLava(position)))
            {
                Main.NewText("Agora tem um bloco ou lava onde você estava, então você apareceu no seu ponto de entrada.",
                    230, 190, 110);
                return;
            }

            // Someone else may be fighting the Wall of Flesh on a server.
            if (WallOfFlesh.IsCaughtAt(Player, position))
            {
                Main.NewText(WallOfFlesh.Refusal, 230, 190, 110);
                return;
            }

            Player.Teleport(position, 1, 0);
            Player.velocity = Vector2.Zero;
            NetMessage.SendData(65, -1, -1, null, 0, Player.whoAmI, position.X, position.Y, 1, 0, 0);

            landing = true;
        }

        /// <summary>
        /// Whoever left while flying may not be able to fly now, so their first fall does no damage. The game only
        /// looks at how long a fall was in the update after the landing, so this still counts then.
        /// </summary>
        public void OnPlayerUpdate(Player player)
        {
            if (!landing || player.whoAmI != Main.myPlayer) return;

            player.fallStart = (int) (player.position.Y / 16f);

            if (player.velocity.Y == 0f) landing = false;
        }

        private static string GetKey(string playerName)
        {
            return Main.worldID.ToString(CultureInfo.InvariantCulture) + "," + playerName;
        }

        private static bool IsInsideWorld(Vector2 position)
        {
            return position.X >= 0f && position.X <= Main.maxTilesX * 16f
                && position.Y >= 0f && position.Y <= Main.maxTilesY * 16f;
        }

        private static bool TryParsePosition(string value, out Vector2 position)
        {
            position = Vector2.Zero;
            if (string.IsNullOrEmpty(value)) return false;

            // Accepts "x y" as well as the Vector2.ToString() form "{X:x Y:y}" written by earlier versions.
            var text = value.Replace("{", " ").Replace("}", " ").Replace("X:", " ").Replace("Y:", " ").Replace(",", " ");
            var parts = text.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2) return false;

            return TryParseCoordinate(parts[0], out position.X)
                && TryParseCoordinate(parts[1], out position.Y);
        }

        private static bool TryParseCoordinate(string text, out float value)
        {
            return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }
    }
}
