using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using Terraria.GameInput;
using Terraria.Graphics.Capture;
using Terraria.ID;
using TranscendPlugins.Shared;
using TranscendPlugins.Shared.Finding;
using TranscendPlugins.Shared.Places;

namespace TranscendPlugins
{
    [PluginDescription("Teleports you to your cursor with a hotkey, or to anywhere you right click on the fullscreen map. " +
                       "Right clicking one of MapFinder's icons takes you to a safe place beside it instead. " +
                       "/teleport also finds the nearest Plantera Bulb or Strange Plant on the explored map.")]
    public class Teleport : PluginBase, IPluginInitialize, IPluginUpdate, IPluginChatCommand
    {
	    /// <inheritdoc />
	    public override bool RequiresRestart
	    {
		    get { return false; }
	    }

	    private const int NoSearch = 0, PlanteraSearch = 1, StrangePlantSearch = 2;
        private const int CellsPerFrame = 200000;

        /// <summary>
        /// How much of the world around a place has to be known to find somewhere safe beside it, in blocks, and how
        /// many updates to wait for a server to send it.
        /// </summary>
        private const int Around = 60, AnswerTime = 300;

        /// <summary>
        /// Whether the key and the map teleport to the exact spot. The commands and MapFinder's icons always work.
        /// </summary>
        private static readonly Setting<bool> CursorAndMap = false;

        private static readonly HotkeySetting TeleportKey = new Hotkey { Key = Keys.F, Action = TeleportToCursor };

        private int planteraBulbTileLookup, plant1Lookup, plant2Lookup, plant3Lookup, plant4Lookup;
        private int searchMode, searchX;

        /// <summary>
        /// Whether the map was already open, whether the right button was already down, and whether holding it now goes
        /// to the exact spot under the mouse. Only a press that starts on an open map does, since right clicking a pylon
        /// is what opens it, and not one that was for an icon.
        /// </summary>
        private bool wasOpen, wasDown, goesToSpot;

        /// <summary>
        /// What to go beside as soon as the server has sent the world around it, the world it is in, and how many
        /// updates are left to wait.
        /// </summary>
        private Rectangle? target;
        private WorldSections targetWorld;
        private int updatesLeft;

        private static void TeleportToCursor()
        {
            if (!CursorAndMap) return;

            TeleportTo(new Vector2(Main.mouseX + Main.screenPosition.X, Main.mouseY + Main.screenPosition.Y));
        }

        /// <summary>
        /// Moves the player through <see cref="Terraria.Player.Teleport"/> and tells the server about it with message
        /// 65, which the server applies and relays to the other clients. Returns false, and says why, when the Wall of
        /// Flesh would pull the player back from there, which kills from far away.
        /// </summary>
        private static bool TeleportTo(Vector2 position)
        {
            if (Travel.IsCaughtAt(Player, position))
            {
                Main.NewText(WallOfFlesh.Refusal, 230, 190, 110);
                return false;
            }

            Player.Teleport(position, 1, 0);
            Player.velocity = Vector2.Zero;
            NetMessage.SendData(65, -1, -1, null, 0, Player.whoAmI, position.X, position.Y, 1, 0, 0);
            return true;
        }

        public void OnInitialize()
        {
            // A server has no map. Teleporting is only ever done by the game the player plays.
            if (Main.dedServ) return;

            planteraBulbTileLookup = Terraria.Map.MapHelper.TileToLookup(TileID.PlanteraBulb, 0);
            plant1Lookup = Terraria.Map.MapHelper.TileToLookup(TileID.DyePlants, 8);
            plant2Lookup = Terraria.Map.MapHelper.TileToLookup(TileID.DyePlants, 9);
            plant3Lookup = Terraria.Map.MapHelper.TileToLookup(TileID.DyePlants, 10);
            plant4Lookup = Terraria.Map.MapHelper.TileToLookup(TileID.DyePlants, 11);
        }

        public void OnUpdate()
        {
            StepSearch();
            StepTrip();

            // The camera uses the right button on the map for a corner of its picture.
            var isOpen = Main.mapFullscreen && !CaptureManager.Instance.Active;
            var isPressed = isOpen && wasOpen && Main.mouseRight && !wasDown;

            wasOpen = isOpen;
            wasDown = Main.mouseRight;

            if (!isOpen || !Main.mouseRight || Main.keyState.IsKeyDown(Keys.LeftControl)) goesToSpot = false;
            else if (isPressed) goesToSpot = !GoToIcon() && CursorAndMap && CanLeave();

            if (goesToSpot)
            {
                int num = Main.maxTilesX * 16;
                int num2 = Main.maxTilesY * 16;
                Vector2 vector = new Vector2((float)PlayerInput.MouseX, (float)PlayerInput.MouseY);
                vector.X -= (float)(PlayerInput.RealScreenWidth / 2);
                vector.Y -= (float)(PlayerInput.RealScreenHeight / 2);
                Vector2 mapFullscreenPos = Main.mapFullscreenPos;
                Vector2 vector2 = mapFullscreenPos;
                vector /= 16f;
                vector *= 16f / Main.mapFullscreenScale;
                vector2 += vector;
                vector2 *= 16f;
                Player player = Main.player[Main.myPlayer];
                vector2.Y -= (float)player.height;
                if (vector2.X < 0f)
                {
                    vector2.X = 0f;
                }
                else if (vector2.X + (float)player.width > (float)num)
                {
                    vector2.X = (float)(num - player.width);
                }
                if (vector2.Y < 0f)
                {
                    vector2.Y = 0f;
                }
                else if (vector2.Y + (float)player.height > (float)num2)
                {
                    vector2.Y = (float)(num2 - player.height);
                }

                // Once refused, holding the button on does not say so again in every update.
                goesToSpot = TeleportTo(vector2);
            }
        }

        /// <summary>
        /// Goes beside what is marked under the mouse. Returns whether there was anything there.
        /// </summary>
        private static bool GoToIcon()
        {
            var marks = Loader.GetPlugin("MapFinder") as IMapSpots;

            Rectangle blocks;
            if (marks == null || !marks.TryGetSpot(out blocks)) return false;

            // That closed the map with the button still down, and the game does not keep up with it on this map. It
            // would take it for a new click, which cancels whatever bonus has its icon under the mouse.
            if (GoBeside(blocks)) Main.mouseRightRelease = false;

            return true;
        }

        /// <summary>
        /// Whether going far away would not kill the player. Says why when it would.
        /// </summary>
        private static bool CanLeave()
        {
            var danger = Travel.Danger(Player);
            if (danger != null) Main.NewText(danger, 230, 190, 110);

            return danger == null;
        }

        /// <summary>
        /// Goes beside something, as near to it as there is a safe place, or says why not.
        /// </summary>
        private static bool GoBeside(Rectangle blocks)
        {
            var position = Vector2.Zero;
            var problem = Travel.Danger(Player);

            if (problem == null && !Landing.TryFind(blocks, Player, out position))
                problem = "Não achei um lugar seguro perto dali.";

            if (problem == null) problem = Travel.DangerAt((int) position.Y / 16);
            if (problem == null && !Travel.Arrive(Player, position)) problem = "Não deu para ir até lá.";

            if (problem != null) Main.NewText(problem, 230, 190, 110);
            return problem == null;
        }

        /// <summary>
        /// Goes beside something that may be in a part of the world the server has not sent. The game does not hold the
        /// player in place there, so they would fall into the ground before it came. It is asked for first.
        /// </summary>
        private void TeleportBeside(Rectangle blocks)
        {
            foreach (var section in Missing(blocks.Center))
                NetMessage.SendData(MessageID.RequestSection, -1, -1, null, section.X, section.Y);

            target = blocks;
            targetWorld = Main.sectionManager;
            updatesLeft = AnswerTime;

            StepTrip();
        }

        private void StepTrip()
        {
            if (!target.HasValue) return;

            var blocks = target.Value;
            var isHere = ReferenceEquals(targetWorld, Main.sectionManager);

            if (isHere && updatesLeft-- > 0 && Missing(blocks.Center).Count > 0) return;

            target = null;
            if (!isHere) return;

            if (Footing.IsKnown(blocks.Center.X, blocks.Center.Y)) GoBeside(blocks);
            else Main.NewText("O servidor não enviou essa parte do mundo.", 230, 190, 110);
        }

        /// <summary>
        /// The parts of the world around a place, of 200 by 150 blocks, that the server has not sent yet.
        /// </summary>
        private static List<Point> Missing(Point middle)
        {
            var missing = new List<Point>();
            if (Main.netMode != 1 || Main.sectionManager == null) return missing;

            var right = Math.Min(middle.X + Around, Main.maxTilesX - 1) / 200;
            var bottom = Math.Min(middle.Y + Around, Main.maxTilesY - 1) / 150;

            for (var x = Math.Max(middle.X - Around, 0) / 200; x <= right; x++)
                for (var y = Math.Max(middle.Y - Around, 0) / 150; y <= bottom; y++)
                    if (!Main.sectionManager.SectionLoaded(x, y)) missing.Add(new Point(x, y));

            return missing;
        }

        public bool OnChatCommand(string command, string[] args)
        {
            if (command != "teleport") return false;

            Action usage = () =>
            {
                Main.NewText("Como usar:");
                Main.NewText("  /teleport spawn (início do mundo)");
                Main.NewText("  /teleport dungeon (Calabouço)");
                Main.NewText("  /teleport plantera");
                Main.NewText("  /teleport strangeplant");
                Main.NewText("  /teleport death (onde você morreu)");
            };

            var option = args.Length > 0 ? args[0].ToLower() : "";

            if (args.Length < 1 || args.Length > 1 || option == "help")
            {
                usage();
                return true;
            }

            switch (option)
            {
                case "spawn":
                    TeleportToTile(Main.spawnTileX, Main.spawnTileY);
                    return true;
                case "dungeon":
                case "calabouço":
                    TeleportToTile(Main.dungeonX, Main.dungeonY);
                    return true;
                case "plantera":
                    BeginSearch(PlanteraSearch);
                    return true;
                case "strangeplant":
                    BeginSearch(StrangePlantSearch);
                    return true;
                case "death":
                case "morte":
                    TeleportToDeath();
                    return true;
                default:
                    usage();
                    return true;
            }
        }

        /// <summary>
        /// Goes beside the place the game marks on the map, which is where the middle of the player was. It can have
        /// been in lava.
        /// </summary>
        private void TeleportToDeath()
        {
            if (!Player.showLastDeath)
            {
                Main.NewText("Você ainda não morreu desde que entrou neste mundo.");
                return;
            }

            var place = Player.lastDeathPostion.ToTileCoordinates();
            TeleportBeside(new Rectangle(place.X, place.Y, 1, 1));
        }

        /// <summary>
        /// Stands the player on top of a tile, or as near to it as there is a safe place.
        /// </summary>
        private void TeleportToTile(int x, int y)
        {
            if (!WorldGen.InWorld(x, y, 10))
            {
                Main.NewText("Este mundo não tem esse lugar.");
                return;
            }

            TeleportBeside(new Rectangle(x, y, 1, 1));
        }

        private void BeginSearch(int mode)
        {
            searchMode = mode;
            searchX = 0;
            Main.NewText("Procurando no mapa...");
        }

        private void StepSearch()
        {
            if (searchMode == NoSearch) return;

            int width = Main.Map.MaxWidth;
            int height = Main.Map.MaxHeight;
            int columns = Math.Max(1, CellsPerFrame / Math.Max(1, height));
            int limit = Math.Min(width, searchX + columns);

            for (; searchX < limit; searchX++)
            {
                for (int j = 0; j < height; j++)
                {
                    if (!IsSearchMatch(Main.Map[searchX, j].Type)) continue;

                    searchMode = NoSearch;
                    TeleportBeside(new Rectangle(searchX, j, 1, 1));
                    return;
                }
            }

            if (searchX >= width)
            {
                Main.NewText("Nada encontrado na parte explorada do mapa.");
                searchMode = NoSearch;
            }
        }

        private bool IsSearchMatch(int type)
        {
            if (searchMode == PlanteraSearch)
                return type == planteraBulbTileLookup;

            return type == plant1Lookup ||
                   type == plant2Lookup ||
                   type == plant3Lookup ||
                   type == plant4Lookup;
        }
    }
}
