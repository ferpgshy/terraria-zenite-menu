using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.Events;
using Terraria.ID;

namespace TranscendPlugins.Shared.Building
{
    /// <summary>
    /// How building something in one place turned out.
    /// </summary>
    public enum Outcome
    {
        /// <summary>
        /// Done, with the item used up and the server told.
        /// </summary>
        Done,

        /// <summary>
        /// It cannot be done there.
        /// </summary>
        Skipped,

        /// <summary>
        /// It cannot be done yet, because of a creature in the way or a part of the world that has not arrived.
        /// </summary>
        Later,

        /// <summary>
        /// The player has none left.
        /// </summary>
        OutOfItems,

        /// <summary>
        /// There is nowhere to put what would come out.
        /// </summary>
        NoRoom
    }

    /// <summary>
    /// Places, swaps and cuts blocks and walls anywhere, in the same way the game does by hand. The rule that things
    /// need something next to them is only in the player's own code, so it does not apply here.
    /// </summary>
    public static class Placing
    {
        // Which corner is cut off a block. A platform with one of the first two is a step.
        public const int Whole = 0;
        public const int CutTopRight = 1;
        public const int CutTopLeft = 2;
        public const int CutBottomRight = 3;
        public const int CutBottomLeft = 4;

        // What message 17 does.
        private const int ActionKillTile = 0;
        private const int ActionPlaceTile = 1;
        private const int ActionPlaceWall = 3;
        private const int ActionPlaceActuator = 8;
        private const int ActionSlope = 14;
        private const int ActionSwapTile = 21;
        private const int ActionSwapWall = 22;

        /// <summary>
        /// Whether the player's items may not be touched now: the server is putting some away in a chest, or there is
        /// crafting it has not confirmed yet.
        /// </summary>
        public static bool IsBusy(Player player)
        {
            return BusyWith(player) != null;
        }

        /// <summary>
        /// Why the player cannot build or break right now, in a few words, or null when they can.
        /// </summary>
        public static string BusyWith(Player player)
        {
            if (player.dead || player.ghost) return "você renascer";
            if (player.CCed) return "você poder se mexer";
            if (player.noBuilding) return "o jogo deixar construir aqui";
            if (player.HasLockedInventory()) return "os itens acabarem de ir para os baús";

            return null;
        }

        #region What can be done

        /// <summary>
        /// What would happen to a block. Creatures that are in the way for now do not count.
        /// </summary>
        public static Outlook Look(Player player, Piece piece, int x, int y, bool swap)
        {
            // A part of the world that has not arrived yet is asked for when it is needed.
            if (!WorldGen.InWorld(x, y, AreaBlocks.Edge)) return Outlook.Nothing;
            if (!AreaBlocks.IsKnown(x, y)) return Outlook.Unknown;

            var tile = Main.tile[x, y];
            if (piece.Matches(tile)) return Outlook.Nothing;

            return CanPlace(player, piece, x, y) || swap && CanSwap(player, piece, x, y)
                ? Outlook.Changes
                : Outlook.Kept;
        }

        /// <summary>
        /// Whether something fits somewhere without swapping anything. The block has to be known.
        /// </summary>
        public static bool CanPlace(Player player, Piece piece, int x, int y)
        {
            var tile = Main.tile[x, y];

            if (IsProtected(tile, x, y)) return false;
            if (piece.IsWall) return tile.wall == WallID.None;

            // The game never puts anything solid in lava, and some of the rest would burn. Nothing is put in it here.
            if (tile.liquid > 0 && tile.lava()) return false;

            // These two do not go in any liquid, and water breaks them.
            if (tile.liquid > 0 && (piece.Tile == TileID.Cobweb || piece.Tile == TileID.CobwebReplica)) return false;

            return !tile.active() || CanClear(player, tile);
        }

        /// <summary>
        /// What the game itself breaks to place something, such as plants, other than what should not be lost or set
        /// off by building over it. WorldGen.TryKillingReplaceableTile alone would also set off some boulders.
        /// </summary>
        private static bool CanClear(Player player, Tile tile)
        {
            switch (tile.type)
            {
                case TileID.Larva:
                case TileID.LifeFruit:
                case TileID.BeeHive:
                case TileID.Pigronata:
                case TileID.AntlionLarva:
                case TileID.TNTBarrel:
                    return false;
            }

            if (Support.IsDangerousPot(tile.type)) return false;

            return player.PlaceThing_IsReplaceableBlock(tile);
        }

        /// <summary>
        /// Nothing in front of an unbreakable wall could ever be mined again. The game does not let anyone in the
        /// arena of the Old One's Army build, so nothing is built inside it either.
        /// </summary>
        private static bool IsProtected(Tile tile, int x, int y)
        {
            return tile.wall == WallID.UnbreakableBlockWall ||
                   DD2Event.Ongoing && DD2Event.ShouldBlockBuilding(new Vector2(x * 16 + 8, y * 16 + 8));
        }

        /// <summary>
        /// Whether what is already somewhere can be swapped. The block has to be known.
        /// </summary>
        public static bool CanSwap(Player player, Piece piece, int x, int y)
        {
            var tile = Main.tile[x, y];
            if (IsProtected(tile, x, y) || piece.Matches(tile)) return false;

            return piece.IsWall ? CanSwapWall(tile, x, y) : CanSwapBlock(player, piece, tile, x, y);
        }

        /// <summary>
        /// The game only swaps a wall that is next to a gap or to one that somebody could have built, and none of the
        /// Dungeon's or the Temple's before their boss has been beaten.
        /// </summary>
        private static bool CanSwapWall(Tile tile, int x, int y)
        {
            if (tile.wall == WallID.None) return false;
            if (Main.wallDungeon[tile.wall] && !Terraria.NPC.downedBoss3) return false;

            return tile.wall != WallID.LihzahrdBrickUnsafe || Terraria.NPC.downedGolemBoss;
        }

        /// <summary>
        /// What the game asks for when blocks are swapped by hand, for any place. The order matters: asking what a
        /// hive drops can let out bees.
        /// </summary>
        private static bool CanSwapBlock(Player player, Piece piece, Tile tile, int x, int y)
        {
            if (!tile.active()) return false;

            int from = tile.type;
            var to = piece.Tile;

            if (ItemID.Sets.SortingPriorityRopes[piece.Material] != -1 || Main.tileCut[from] ||
                TileID.Sets.DoesntGetReplacedWithTileReplacement[from]) return false;

            // A grate with liquid in it.
            if ((from == TileID.Grate || from == TileID.GrateClosed) && tile.liquid > 0) return false;

            // Both can leave something worse behind: lava, and the fossils around it broken without their items.
            if (from == TileID.CrispyHoneyBlock && Main.getGoodWorld || from == TileID.DesertFossil) return false;

            // The game breaks what stands on a block that is swapped or hangs from it.
            if (IsSetOff(Main.tile[x, y - 1]) || IsSetOff(Main.tile[x, y + 1])) return false;

            // Liquids go through these.
            if ((piece.IsPlatform || to == TileID.Grate) && AreaBlocks.IsFull(x, y) && Support.HoldsLiquid(x, y))
                return false;

            // Signs only hang from, or hold on to the side of, what is solid all over. One that falls loses its text.
            if (Support.HoldsSign(x, y) && (!Main.tileSolid[to] || Main.tileSolidTop[to] || Main.tileNoAttach[to]))
                return false;

            // Furniture that swaps for furniture of the same kind is not for building.
            if (TileID.Sets.BasicChest[from] || TileID.Sets.BasicDresser[from] || TileID.Sets.Campfires[from] ||
                TileID.Sets.Torches[from]) return false;

            if (from == to && !(piece.IsPlatform && tile.frameY != piece.Style * 18)) return false;

            if (Main.tileRope[from])
            {
                if (!piece.IsPlatform && to != TileID.PlanterBox) return false;
            }
            else if (Main.tileFrameImportant[to] && !piece.IsPlatform) return false;

            if (!WorldGen.WouldTileReplacementWork(to, x, y) || !WorldGen.IsTileReplaceable(x, y)) return false;

            // Sand with more sand on top takes a pickaxe with 110% power, unless sand goes in its place.
            if (TileID.Sets.Falling[from] && !TileID.Sets.Falling[to])
            {
                var pickaxe = player.GetBestPickaxe();
                if ((pickaxe == null || pickaxe.pick < 110) && AreaBlocks.IsFalling(x, y - 1)) return false;
            }

            if (!TileID.Sets.IgnoresTileReplacementDropCheckWhenBeingPlaced[to] &&
                DropOf(tile, x, y) == piece.Held) return false;

            return player.HasEnoughPickPowerToHurtTile(x, y);
        }

        /// <summary>
        /// What brings Plantera or hurts whoever is near when it breaks.
        /// </summary>
        private static bool IsSetOff(Tile tile)
        {
            return tile != null && tile.active() && (tile.type == TileID.PlanteraBulb ||
                   tile.type == TileID.RollingCactus || tile.type == TileID.AntlionLarva || tile.type == TileID.BeeHive);
        }

        private static int DropOf(Tile tile, int x, int y)
        {
            int drop, stack, other, otherStack;
            bool noPrefix;

            WorldGen.KillTile_GetItemDrops(x, y, tile, out drop, out stack, out other, out otherStack, out noPrefix);

            return drop;
        }

        #endregion

        #region Doing it

        /// <summary>
        /// Places something where there is room for it. Gives back whether something had to be broken first, which a
        /// server counts.
        /// </summary>
        /// <summary>
        /// While a job swaps the base's own blocks for others, which the protection is there to allow on purpose.
        /// </summary>
        public static bool GuardFree;

        public static Outcome Place(Player player, Piece piece, int x, int y, bool free, out bool cleared,
            out bool actuated)
        {
            cleared = false;
            actuated = false;

            if (!WorldGen.InWorld(x, y, AreaBlocks.Edge)) return Outcome.Skipped;
            if (!AreaBlocks.IsKnown(x, y)) return Outcome.Later;

            // A protected part of the base stays as it is, empty spots too, until building mode is on.
            if (!GuardFree && Storage.Guard.Stops(x, y)) return Outcome.Skipped;

            var tile = Main.tile[x, y];
            if (piece.Matches(tile) || !CanPlace(player, piece, x, y)) return Outcome.Skipped;

            var solid = !piece.IsWall && Main.tileSolid[piece.Tile];

            // PlaceTile only does this for what is solid. It comes first so that nothing is broken for nothing when a
            // creature is in the way.
            if (solid && !Collision.EmptyTile(x, y, true)) return Outcome.Later;

            // It would fall at once, and only the server makes it fall in multiplayer.
            if (piece.Kind == PieceKind.Falling && WorldGen.BlockBelowMakesSandFall(x, y)) return Outcome.Later;

            var material = Materials.Find(player, piece.Material);
            if (material == null) return Outcome.OutOfItems;

            if (piece.IsWall)
            {
                WorldGen.PlaceWall(x, y, piece.Wall, true);
                if (!piece.Matches(tile)) return Outcome.Skipped;

                Send(ActionPlaceWall, x, y, piece.Wall);
            }
            else
            {
                if (tile.active())
                {
                    // This tells the server too. PlaceTile would put a rope or a beam over whatever is there.
                    WorldGen.TryKillingReplaceableTile(x, y, piece.Tile);
                    cleared = true;

                    if (tile.active()) return Outcome.Skipped;

                    // Something may have come out of what was broken, such as a worm.
                    if (solid && !Collision.EmptyTile(x, y, true)) return Outcome.Later;
                }

                // It also says yes when nothing has changed, so what is there is looked at as well.
                if (!WorldGen.PlaceTile(x, y, piece.Tile, true, false, player.whoAmI, piece.Style) ||
                    !piece.Matches(tile)) return Outcome.Skipped;

                Send(ActionPlaceTile, x, y, piece.Tile, piece.Style);

                if (solid && !piece.IsPlatform)
                {
                    Flatten(x, y + 1, true);
                    Flatten(x, y - 1, false);
                }

                if (solid) BuryGrass(piece.Tile, x, y);
            }

            actuated = Finish(player, piece, x, y, free);
            if (!free) Materials.Use(material);

            return Outcome.Done;
        }

        /// <summary>
        /// Swaps what is already somewhere, which drops.
        /// </summary>
        public static Outcome Swap(Player player, Piece piece, int x, int y, bool free)
        {
            if (!WorldGen.InWorld(x, y, AreaBlocks.Edge)) return Outcome.Skipped;
            if (!AreaBlocks.IsKnown(x, y)) return Outcome.Later;
            if (!CanSwap(player, piece, x, y)) return Outcome.Skipped;

            if (!piece.IsWall)
            {
                // Nobody is to be left inside a block that was a platform.
                if (!AreaBlocks.IsFull(x, y) && !piece.IsPlatform && piece.Tile != TileID.PlanterBox &&
                    !Collision.EmptyTile(x, y, true)) return Outcome.Later;

                // In single player it would fall before the swap is over.
                if (piece.Kind == PieceKind.Falling && WorldGen.BlockBelowMakesSandFall(x, y)) return Outcome.Later;
            }

            // Swapping takes away what was there, which a protected part of the base keeps, unless the base itself is
            // what is being swapped.
            if (!GuardFree && Storage.Guard.Stops(x, y)) return Outcome.Skipped;

            var material = Materials.Find(player, piece.Material);
            if (material == null) return Outcome.OutOfItems;

            // Unlike PlaceTile, these say exactly whether it was done.

            if (piece.IsWall)
            {
                if (!WorldGen.ReplaceWall(x, y, (ushort) piece.Wall)) return Outcome.Skipped;

                Send(ActionSwapWall, x, y, piece.Wall);
            }
            else
            {
                if (!WorldGen.ReplaceTile(x, y, piece.Tile, piece.Style)) return Outcome.Skipped;

                Send(ActionSwapTile, x, y, piece.Tile, piece.Style);
            }

            Finish(player, piece, x, y, free);
            if (!free) Materials.Use(material);

            return Outcome.Done;
        }

        /// <summary>
        /// Cuts a corner off a block, turns a platform into a step, or makes either whole again. Says whether
        /// anything changed. Placing a block makes what it touches above and below whole again, so this is only any
        /// good once everything is in place.
        /// </summary>
        public static bool Cut(int x, int y, int corner)
        {
            if (!AreaBlocks.IsKnown(x, y)) return false;

            var tile = Main.tile[x, y];
            if (!tile.active() || tile.slope() == corner && !tile.halfBrick()) return false;

            // Without dust. It fails under a chest, a tree or an altar.
            if (!WorldGen.SlopeTile(x, y, corner, true)) return false;

            Send(ActionSlope, x, y, corner);
            return true;
        }

        private static void Send(int action, int x, int y, int what = 0, int style = 0)
        {
            if (Main.netMode == 1) NetMessage.SendData(MessageID.TileManipulation, -1, -1, null, action, x, y, what, style);
        }

        /// <summary>
        /// Makes the block above or below a new one whole again where the two touch, as the game does.
        /// </summary>
        private static void Flatten(int x, int y, bool below)
        {
            var tile = Main.tile[x, y];
            if (tile == null || !tile.active() || TileID.Sets.Platforms[tile.type]) return;

            if (below ? tile.topSlope() || tile.halfBrick() : tile.bottomSlope()) Cut(x, y, Whole);
        }

        /// <summary>
        /// Turns grass that now has solid blocks all around it into what is under it, as the game does. It is sent as
        /// a hit, which a server does not count.
        /// </summary>
        private static void BuryGrass(int placed, int x, int y)
        {
            for (var left = x - 1; left <= x + 1; left++)
            {
                for (var top = y - 1; top <= y + 1; top++)
                {
                    var tile = Main.tile[left, top];
                    if (tile == null || !tile.active() || tile.type == placed) continue;

                    switch (tile.type)
                    {
                        case TileID.Grass:
                        case TileID.CorruptGrass:
                        case TileID.JungleGrass:
                        case TileID.MushroomGrass:
                        case TileID.HallowedGrass:
                        case TileID.CrimsonGrass:
                        case TileID.GolfGrass:
                        case TileID.GolfGrassHallowed:
                        case TileID.AshGrass:
                            break;
                        default:
                            continue;
                    }

                    if (!IsBuried(left, top)) continue;

                    WorldGen.KillTile(left, top, true);
                    Send(ActionKillTile, left, top, 1);
                }
            }
        }

        private static bool IsBuried(int x, int y)
        {
            for (var left = x - 1; left <= x + 1; left++)
                for (var top = y - 1; top <= y + 1; top++)
                    if (!WorldGen.SolidTile(left, top)) return false;

            return true;
        }

        /// <summary>
        /// Uses the Paint Sprayer and the Presserator as the game does. Painting tells the server by itself.
        /// </summary>
        private static bool Finish(Player player, Piece piece, int x, int y, bool free)
        {
            if (player.autoPaint && player.builderAccStatus[Player.BuilderAccToggleIDs.AutoPaint] == 0)
                Paint(player, piece.IsWall, x, y, free);

            if (piece.IsWall || !player.autoActuator ||
                player.builderAccStatus[Player.BuilderAccToggleIDs.AutoActuate] != 0) return false;

            var type = Main.tile[x, y].type;
            if (!Main.tileSolid[type] || TileID.Sets.NotReallySolid[type] || type == TileID.Bubble) return false;

            var actuator = Materials.Find(player, ItemID.Actuator);
            if (actuator == null || !WorldGen.PlaceActuator(x, y)) return false;

            Send(ActionPlaceActuator, x, y);
            if (!free) Materials.Use(actuator);

            return !free;
        }

        private static void Paint(Player player, bool wall, int x, int y, bool free)
        {
            var paint = player.FindPaintOrCoating();
            if (paint == null) return;

            var type = paint.type;
            var stack = paint.stack;
            var favorited = paint.favorited;

            player.TryPainting(x, y, wall, false);
            if (!free) return;

            if (paint.type != type)
            {
                paint.SetDefaults(type);
                paint.favorited = favorited;
            }

            paint.stack = stack;
        }

        #endregion
    }
}
