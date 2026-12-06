using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;

namespace TranscendPlugins.Shared.Building
{
    public enum BreakTarget
    {
        Blocks,
        Walls,
        Both
    }

    /// <summary>
    /// What the player wants broken.
    /// </summary>
    public sealed class BreakChoice
    {
        public BreakTarget Target;

        /// <summary>
        /// Furniture, wiring and whatever else is placed as an object.
        /// </summary>
        public bool Objects;

        /// <summary>
        /// The bricks and walls of the Dungeon and of the Temple, hives, blocks that hold back lava or Shimmer, and
        /// what would set something off or be lost.
        /// </summary>
        public bool Special;

        /// <summary>
        /// The only thing to break, or null for everything.
        /// </summary>
        public Piece Only;

        private Func<ushort, bool> mayGo;

        public bool Blocks
        {
            get { return Only == null ? Target != BreakTarget.Walls : !Only.IsWall; }
        }

        public bool Walls
        {
            get { return Only == null ? Target != BreakTarget.Blocks : Only.IsWall; }
        }

        /// <summary>
        /// Whether something may go, whether or not it is in the area. Made only once, since every block asks.
        /// </summary>
        public Func<ushort, bool> MayGo
        {
            get { return mayGo ?? (mayGo = type => BreakRules.IsWanted(type, this)); }
        }
    }

    /// <summary>
    /// Decides what may be broken. None of this changes anything.
    /// </summary>
    public static class BreakRules
    {
        /// <summary>
        /// Only the power of the pickaxe keeps the bricks safe in the game, so nothing would here. The cracked ones
        /// take each other along, drop nothing and fall on whoever is below. Hives let bees and honey out.
        /// </summary>
        private static readonly HashSet<ushort> special = new HashSet<ushort>
        {
            TileID.BlueDungeonBrick, TileID.GreenDungeonBrick, TileID.PinkDungeonBrick, TileID.LihzahrdBrick,
            TileID.WoodenSpikes, TileID.CrackedBlueDungeonBrick, TileID.CrackedGreenDungeonBrick,
            TileID.CrackedPinkDungeonBrick, TileID.Hive
        };

        public static Outlook Look(int x, int y, BreakChoice choice)
        {
            if (!AreaBlocks.IsKnown(x, y)) return Outlook.Nothing;

            if (CanBreakBlock(x, y, choice) || CanBreakWall(x, y, choice)) return Outlook.Changes;

            var tile = Main.tile[x, y];

            return choice.Blocks && tile.active() && IsChosen(tile, choice) ||
                   choice.Walls && tile.wall != WallID.None && IsChosen(tile, choice)
                ? Outlook.Kept
                : Outlook.Nothing;
        }

        private static bool IsChosen(Tile tile, BreakChoice choice)
        {
            return choice.Only == null || choice.Only.Matches(tile);
        }

        /// <summary>
        /// Whether a block may be broken. While breaking goes on, the lava that Hellstone leaves where it was is not
        /// to keep the rest of the vein, so then what Hellstone holds back is not looked at. Whatever already held
        /// some back before is kept by the job itself.
        /// </summary>
        public static bool CanBreakBlock(int x, int y, BreakChoice choice, bool isGoingOn = false)
        {
            if (!choice.Blocks || !AreaBlocks.IsKnown(x, y) || Storage.Guard.Stops(x, y)) return false;

            var tile = Main.tile[x, y];
            if (!tile.active() || !IsChosen(tile, choice) || !IsWanted(tile.type, choice)) return false;

            // What the game refuses: under trees, altars, chests and the like, locked doors, and everything in front
            // of an unbreakable wall. Breaking only goes by the second of these, which knows nothing of that wall,
            // and the first one knows nothing of mannequins and hat racks.
            if (!WorldGen.CanKillTile(x, y) || WorldGen.CheckTileBreakability(x, y) != 0) return false;

            // Man Eaters and the like hold on to these.
            if (FixExploitManEaters.SpotProtected(x, y)) return false;

            if (!choice.Special && !(isGoingOn && tile.type == TileID.Hellstone) && Support.HoldsLiquid(x, y))
                return false;

            if (!choice.Objects && IsGrownHerb(x, y)) return false;
            if (Support.IsObject(tile.type)) return Support.CanBreakObject(x, y, choice.MayGo, !choice.Special);
            if (HoldsSomething(x, y, choice)) return false;

            // Sand comes down together with whatever is on it, and lets in whatever it was holding back.
            for (var above = y - 1; above > AreaBlocks.Edge && AreaBlocks.IsFalling(x, above); above--)
                if (HoldsSomething(x, above, choice) || !choice.Special && Support.HoldsLiquid(x, above)) return false;

            return true;
        }

        public static bool CanBreakWall(int x, int y, BreakChoice choice)
        {
            if (!choice.Walls || !AreaBlocks.IsKnown(x, y) || Storage.Guard.Stops(x, y)) return false;


            var tile = Main.tile[x, y];
            var wall = tile.wall;

            // Breaking a wall does not check for the second of these.
            if (wall == WallID.None || wall == WallID.UnbreakableBlockWall || !IsChosen(tile, choice)) return false;

            // What these drop is another wall, one that creatures do not appear in front of. Until the boss has been
            // beaten the game does not let them break at all.
            if (Main.wallDungeon[wall] && !(choice.Special && Terraria.NPC.downedBoss3)) return false;
            if (wall == WallID.LihzahrdBrickUnsafe && !(choice.Special && Terraria.NPC.downedGolemBoss)) return false;

            // Paintings, frames and racks fall when the wall behind any part of them goes.
            return !(tile.active() && TileID.Sets.FramesOnKillWall[tile.type] && !IsWanted(tile.type, choice));
        }

        /// <summary>
        /// Whether a block stays for now because of a tree on it, which the game keeps it for.
        /// </summary>
        public static bool IsUnderTree(int x, int y)
        {
            var above = Main.tile[x, y - 1];
            return above != null && above.active() && Support.IsTree(above.type);
        }

        /// <summary>
        /// Whether something may go, whether or not it is in the area. What may not also protects what holds it up.
        /// </summary>
        public static bool IsWanted(ushort type, BreakChoice choice)
        {
            if (!choice.Blocks || Support.IsAlwaysKept(type)) return false;
            if (choice.Only != null && choice.Only.Tile != type) return false;
            if (IsSpecial(type) && !choice.Special) return false;

            return !Support.IsObject(type) || choice.Objects;
        }

        /// <summary>
        /// In For the Worthy worlds ash falls on whoever is below, and crispy honey can leave lava. In some worlds
        /// pots have lit bombs or slimes in them. A server breaks the fossils around one that breaks, without their
        /// items, which cannot be kept from happening there. Signs, sensors and the like are in Support, since taking
        /// back what was built keeps them too.
        /// </summary>
        private static bool IsSpecial(ushort type)
        {
            return special.Contains(type) || Support.IsTouchy(type) || Support.IsDangerousPot(type) ||
                   type == TileID.DesertFossil && Main.netMode == 1 ||
                   Main.getGoodWorld && (type == TileID.Ash || type == TileID.CrispyHoneyBlock);
        }

        /// <summary>
        /// Whether there is something on, under or beside a block that could need it and is to be left alone.
        /// </summary>
        private static bool HoldsSomething(int x, int y, BreakChoice choice)
        {
            return MustStay(x, y - 1, choice) || MustStay(x, y + 1, choice) ||
                   MustStay(x - 1, y, choice) || MustStay(x + 1, y, choice);
        }

        private static bool MustStay(int x, int y, BreakChoice choice)
        {
            return Support.MustStay(x, y, choice.MayGo, !choice.Special);
        }

        /// <summary>
        /// Herbs in planter boxes and pots are somebody's, and give nothing unless they are in bloom.
        /// </summary>
        private static bool IsGrownHerb(int x, int y)
        {
            if (!Main.tileAlch[Main.tile[x, y].type]) return false;

            var below = Main.tile[x, y + 1];
            return below != null && below.active() &&
                   (below.type == TileID.PlanterBox || below.type == TileID.ClayPot);
        }
    }
}
