using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.Events;
using Terraria.ID;

namespace TranscendPlugins.Shared.Building
{
    /// <summary>
    /// What is never to go, and what would go along with a block: what stands on it, what hangs from it and what it
    /// holds back. Building over things and taking back what was built need this too. None of this changes anything.
    /// </summary>
    public static class Support
    {
        /// <summary>
        /// What is always left alone.
        /// </summary>
        private static readonly HashSet<ushort> never = new HashSet<ushort>
        {
            // Start a fight or change the world.
            TileID.DemonAltar, TileID.ShadowOrbs, TileID.Larva, TileID.LihzahrdAltar, TileID.PlanteraBulb,

            // Turn into something that hurts.
            TileID.Boulder, TileID.RollingCactus, TileID.BouncyBoulder, TileID.LifeCrystalBoulder,
            TileID.RainbowBoulder, TileID.Poulder, TileID.LavaBoulder, TileID.SpiderBoulder, TileID.Ghoulder,
            TileID.BoulderThatSpawnsPet, TileID.TNTBarrel, TileID.BeeHive, TileID.AntlionLarva,

            // Hold items.
            TileID.Containers, TileID.Containers2, TileID.FakeContainers, TileID.FakeContainers2, TileID.Dressers,
            TileID.DisplayDoll, TileID.HatRack, TileID.Mannequin, TileID.Womannequin, TileID.WeaponsRack,
            TileID.WeaponsRack2, TileID.ItemFrame, TileID.FoodPlatter, TileID.DeadCellsDisplayJar,
            TileID.KiteAnchor, TileID.CritterAnchor,

            // Cannot be made again, or are not really blocks.
            TileID.FallenLog, TileID.MysticSnakeRope
        };

        /// <summary>
        /// What grows or lies around by itself, and goes along with the ground. So do torches, or every block with
        /// one on it would be left.
        /// </summary>
        private static readonly HashSet<ushort> natural = new HashSet<ushort>
        {
            TileID.Plants, TileID.Plants2, TileID.CorruptPlants, TileID.CrimsonPlants, TileID.HallowedPlants,
            TileID.HallowedPlants2, TileID.JunglePlants, TileID.JunglePlants2, TileID.MushroomPlants,
            TileID.AshPlants, TileID.OasisPlants, TileID.SeaOats, TileID.Seaweed, TileID.Cattail, TileID.LilyPad,
            TileID.DyePlants, TileID.Sunflower, TileID.ImmatureHerbs, TileID.MatureHerbs, TileID.BloomingHerbs,
            TileID.LongMoss, TileID.PlantDetritus, TileID.SmallPiles, TileID.LargePiles, TileID.LargePiles2,
            TileID.Stalactite, TileID.Coral, TileID.BeachPiles, TileID.ExposedGems, TileID.Crystals, TileID.Pots,
            TileID.Heart, TileID.ManaCrystal, TileID.LifeFruit, TileID.Torches, TileID.WaterDrip,
            TileID.LavaDrip, TileID.HoneyDrip, TileID.SandDrip, TileID.ShimmerDrip
        };

        /// <summary>
        /// What sets off whatever is wired to it, or loses what is written on it, when it goes. A tombstone can also
        /// bring a ghost.
        /// </summary>
        private static readonly HashSet<ushort> touchy = new HashSet<ushort>
        {
            TileID.LogicSensor, TileID.LogicGateLamp, TileID.WeightedPressurePlate, TileID.Signs,
            TileID.AnnouncementBox, TileID.TatteredWoodSign, TileID.Tombstones
        };

        /// <summary>
        /// The most pieces of objects that are followed through, side by side and on top of each other. More than
        /// this are left alone.
        /// </summary>
        private const int MostPieces = 1000;

        private static readonly Stack<Point> pending = new Stack<Point>();
        private static readonly HashSet<int> visited = new HashSet<int>();

        /// <summary>
        /// Everything that may go when what was built is taken back. Nothing chooses to lose a sign's text there.
        /// </summary>
        private static readonly Func<ushort, bool> anything = type => !IsAlwaysKept(type) && !IsTouchy(type);

        /// <summary>
        /// Whether something is left alone, whatever the player chooses. The crystal of the Old One's Army only while
        /// it is being defended.
        /// </summary>
        public static bool IsAlwaysKept(ushort type)
        {
            return never.Contains(type) || type == TileID.ElderCrystalStand && DD2Event.Ongoing;
        }

        public static bool IsTouchy(ushort type)
        {
            return touchy.Contains(type);
        }

        public static bool IsTree(ushort type)
        {
            return TileID.Sets.IsATreeTrunk[type] || type == TileID.PalmTree || type == TileID.Cactus ||
                   type == TileID.Bamboo;
        }

        public static bool IsObject(ushort type)
        {
            return Main.tileFrameImportant[type] && !TileID.Sets.Platforms[type] && !IsNatural(type) && !IsTree(type);
        }

        private static bool IsNatural(ushort type)
        {
            return natural.Contains(type) && !IsDangerousPot(type);
        }

        /// <summary>
        /// In some worlds pots have lit bombs or slimes in them.
        /// </summary>
        public static bool IsDangerousPot(ushort type)
        {
            return type == TileID.Pots && (Main.getGoodWorld || Main.remixWorld);
        }

        /// <summary>
        /// Whether something that is never to go, or that would set something off or lose its text, would come down
        /// if a block went, such as a boulder or a sign on it, or on a table on it. Of what hangs from a block or holds
        /// on to its side, only bee hives and signs are looked at.
        /// </summary>
        public static bool HoldsWhatMustStay(int x, int y)
        {
            var below = Main.tile[x, y + 1];

            return MustStay(x, y - 1, anything, false) || HoldsSign(x, y) ||
                   below != null && below.active() && below.type == TileID.BeeHive;
        }

        // How a sign holds on is in its frame (WorldGen.CheckSign): it stands, hangs, holds on to the block on its left
        // or on its right, or to the wall behind it.
        private const int SignHangs = 1, SignOnLeft = 2, SignOnRight = 3;

        /// <summary>
        /// Whether a sign with text hangs from a block or holds on to its side. If the block goes, or turns into one
        /// that nothing can hang from, the sign breaks and its text is lost, unless something else happens to hold it.
        /// </summary>
        public static bool HoldsSign(int x, int y)
        {
            return IsSignOn(x, y + 1, SignHangs) || IsSignOn(x + 1, y, SignOnLeft) || IsSignOn(x - 1, y, SignOnRight);
        }

        /// <summary>
        /// Whether a piece of a sign with text holds on in the given way to the block beside it: the top row of one
        /// that hangs, or the column on the side it holds on to.
        /// </summary>
        private static bool IsSignOn(int x, int y, int how)
        {
            var tile = Main.tile[x, y];
            if (tile == null || !tile.active() || tile.frameX / 36 != how) return false;

            var type = tile.type;
            if (type != TileID.Signs && type != TileID.AnnouncementBox && type != TileID.TatteredWoodSign) return false;

            return how == SignHangs ? tile.frameY / 18 % 2 == 0 : tile.frameX / 18 % 2 == (how == SignOnLeft ? 0 : 1);
        }

        /// <summary>
        /// Whether something is to stay. What stays because of what is on it, such as a table with a boulder, needs
        /// its floor as well. With keepsLiquidIn, whatever holds back lava or Shimmer stays too.
        /// </summary>
        public static bool MustStay(int x, int y, Func<ushort, bool> mayGo, bool keepsLiquidIn)
        {
            if (IsLeftAlone(x, y, mayGo)) return true;

            var tile = Main.tile[x, y];
            return tile.active() && IsObject(tile.type) && !CanBreakObject(x, y, mayGo, keepsLiquidIn);
        }

        /// <summary>
        /// The game itself keeps the block under a tree or a cactus, but not the one under bamboo.
        /// </summary>
        private static bool IsLeftAlone(int x, int y, Func<ushort, bool> mayGo)
        {
            var tile = Main.tile[x, y];
            if (tile == null) return true;

            return tile.active() && (IsObject(tile.type) || tile.type == TileID.Bamboo) && !mayGo(tile.type);
        }

        /// <summary>
        /// An object goes all at once, so everything around all of it counts, such as a plate on a table. What stands
        /// on it or hangs from it goes along with it, so what is around that counts too. Objects of the same kind
        /// that touch are gone through as one.
        /// </summary>
        public static bool CanBreakObject(int x, int y, Func<ushort, bool> mayGo, bool keepsLiquidIn)
        {
            pending.Clear();
            visited.Clear();
            pending.Push(new Point(x, y));
            visited.Add(y * Main.maxTilesX + x);

            while (pending.Count > 0)
            {
                var piece = pending.Pop();
                if (visited.Count > MostPieces || !AreaBlocks.IsKnown(piece.X, piece.Y)) return false;
                if (keepsLiquidIn && HoldsLiquid(piece.X, piece.Y)) return false;

                var type = Main.tile[piece.X, piece.Y].type;

                for (var side = 0; side < 4; side++)
                {
                    var nextX = piece.X + (side == 0 ? -1 : side == 1 ? 1 : 0);
                    var nextY = piece.Y + (side == 2 ? -1 : side == 3 ? 1 : 0);
                    var next = Main.tile[nextX, nextY];

                    var isAbove = side == 2;
                    var isSame = next != null && next.active() && next.type == type;

                    // Things can stand on anything, but they only hang from what is solid or hold on to its sides.
                    if (!isSame && !isAbove && !Main.tileSolid[type]) continue;

                    if (isSame || side > 1 && next != null && next.active() && IsObject(next.type) &&
                        mayGo(next.type))
                    {
                        if (visited.Add(nextY * Main.maxTilesX + nextX)) pending.Push(new Point(nextX, nextY));
                    }
                    else if (IsLeftAlone(nextX, nextY, mayGo))
                        return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Whether a block keeps lava or Shimmer in place. One that fell into them, such as sand, has them inside.
        /// </summary>
        public static bool HoldsLiquid(int x, int y)
        {
            return AreaBlocks.IsFull(x, y) && IsDangerousLiquid(x, y) || IsDangerousLiquid(x, y - 1) ||
                   IsDangerousLiquid(x - 1, y) || IsDangerousLiquid(x + 1, y);
        }

        private static bool IsDangerousLiquid(int x, int y)
        {
            var tile = Main.tile[x, y];
            return tile != null && tile.liquid > 0 && (tile.lava() || tile.shimmer());
        }
    }
}
