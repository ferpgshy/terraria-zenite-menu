using Terraria;
using Terraria.ID;

namespace TranscendPlugins.Shared.Building
{
    public enum PieceKind
    {
        Block,
        Falling,
        Platform,
        Wall
    }

    /// <summary>
    /// What an item builds with, for one that fills a single place with a single item.
    /// </summary>
    public sealed class Piece
    {
        public PieceKind Kind { get; private set; }

        /// <summary>
        /// The tile to place, or -1 for a wall.
        /// </summary>
        public int Tile { get; private set; }

        /// <summary>
        /// The wall to place, or 0 for a tile.
        /// </summary>
        public int Wall { get; private set; }

        /// <summary>
        /// Only platforms and planter boxes have one. It is 0 for everything else there is here.
        /// </summary>
        public int Style { get; private set; }

        /// <summary>
        /// The item that is used up, which for a wand is not the one in the player's hand.
        /// </summary>
        public int Material { get; private set; }

        /// <summary>
        /// The item in the player's hand, which the game compares with what a block drops before swapping it.
        /// </summary>
        public int Held { get; private set; }

        public bool IsWall
        {
            get { return Kind == PieceKind.Wall; }
        }

        public bool IsPlatform
        {
            get { return Kind == PieceKind.Platform; }
        }

        private Piece()
        {
            Tile = -1;
        }

        /// <summary>
        /// Reads what an item builds with. Gives back null, with the reason, when it is of no use for this.
        /// </summary>
        public static Piece Read(Item item, out string refusal)
        {
            refusal = null;

            if (item == null || item.IsAir || item.createTile < 0 && item.createWall <= 0)
            {
                refusal = "Segure um bloco, uma plataforma ou uma parede.";
                return null;
            }

            if (item.createWall > 0)
                return new Piece { Kind = PieceKind.Wall, Wall = item.createWall, Material = item.type, Held = item.type };

            var tile = item.createTile;

            // Grass seeds and moss change a block that is already there.
            if (tile >= TileID.Count || Main.tileMoss[tile] || TileID.Sets.DoesntPlaceWithTileReplacement[tile])
            {
                refusal = "Sementes e musgos só mudam um bloco que já existe.";
                return null;
            }

            var platform = TileID.Sets.Platforms[tile];

            // Whatever keeps its frame has a shape of its own: furniture, torches, traps, bars, doors, tracks. Coins
            // are money, cracked bricks break each other, and the rubblemakers and their like place random things.
            if (Main.tileFrameImportant[tile] && !platform && tile != TileID.PlanterBox || item.IsACoin ||
                TileID.Sets.CrackedBricks[tile] || item.GetFlexibleTileWand() != null)
            {
                refusal = "Esse item não dá para usar aqui. Segure um bloco, uma plataforma ou uma parede.";
                return null;
            }

            return new Piece
            {
                Kind = platform ? PieceKind.Platform : TileID.Sets.Falling[tile] ? PieceKind.Falling : PieceKind.Block,
                Tile = tile,
                Style = item.placeStyle,
                Material = item.tileWand > 0 ? item.tileWand : item.type,
                Held = item.type
            };
        }

        /// <summary>
        /// Whether this is what there already is somewhere.
        /// </summary>
        public bool Matches(Tile tile)
        {
            if (IsWall) return tile.wall == Wall;
            if (!tile.active() || tile.type != Tile) return false;

            return Tile != TileID.Platforms && Tile != TileID.PlanterBox || tile.frameY == Style * 18;
        }
    }
}
