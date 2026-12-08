using System;
using Microsoft.Xna.Framework;

namespace TranscendPlugins.Shared.Building
{
    /// <summary>
    /// The ways there are to mark an area. The first two are not drawn from one corner to the other: one is painted
    /// by hand, and the other spreads from the block that was clicked.
    /// </summary>
    public enum AreaShape
    {
        Free,
        Bucket,
        Rectangle,
        Square,
        Circle,
        Oval,
        Arch,
        Triangle,
        Diamond,
        Line,
        Stairs,
        Floors,
        Rooms,
        Checkers
    }

    /// <summary>
    /// What else there is to say about a shape.
    /// </summary>
    public struct AreaStyle
    {
        /// <summary>
        /// Whether it is full, rather than only its outline.
        /// </summary>
        public bool Full;

        /// <summary>
        /// How many blocks thick outlines, lines, steps and floors are.
        /// </summary>
        public int Thickness;

        /// <summary>
        /// How many free blocks there are from one floor to the next, and from one wall to the next.
        /// </summary>
        public int GapHeight;
        public int GapWidth;

        /// <summary>
        /// Whether what is marked is the opposite of the shape: what is inside its outline, the space between floors
        /// and inside rooms, the other squares, the space over the stairs.
        /// </summary>
        public bool Inverted;
    }

    /// <summary>
    /// Works out which blocks a shape is made of. Nothing here looks at the world.
    /// </summary>
    public static class AreaShapes
    {
        /// <summary>
        /// Which edge of the box a shape goes on past, so that there is no outline along it.
        /// </summary>
        private enum Open
        {
            None,
            Top,
            Bottom
        }

        /// <summary>
        /// Whether a shape can be either full or just an outline.
        /// </summary>
        public static bool HasOutline(AreaShape shape)
        {
            return shape >= AreaShape.Rectangle && shape <= AreaShape.Diamond || shape == AreaShape.Stairs;
        }

        /// <summary>
        /// Whether the thickness makes any difference to a shape.
        /// </summary>
        public static bool HasThickness(AreaShape shape, bool full, bool inverted = false)
        {
            // Inverted, a shape with an outline keeps an outline that thick around what is inside.
            if (inverted && HasInside(shape)) return true;

            return HasOutline(shape) ? !full
                : shape == AreaShape.Free || shape == AreaShape.Line || shape == AreaShape.Floors;
        }

        /// <summary>
        /// Whether a shape can be turned inside out: everything drawn from one corner to the other but a line.
        /// </summary>
        public static bool CanInvert(AreaShape shape, bool full)
        {
            return shape != AreaShape.Free && shape != AreaShape.Bucket && shape != AreaShape.Line;
        }

        /// <summary>
        /// Whether inverting a shape marks what is inside its outline, rather than the rest of its box.
        /// </summary>
        private static bool HasInside(AreaShape shape)
        {
            return HasOutline(shape) && shape != AreaShape.Stairs;
        }

        /// <summary>
        /// Whether a shape has slanted or round edges, which look better with their corners cut.
        /// </summary>
        public static bool HasSlants(AreaShape shape)
        {
            return shape >= AreaShape.Circle && shape <= AreaShape.Stairs;
        }

        /// <summary>
        /// Whether it depends on how the mouse was dragged which way up a shape is.
        /// </summary>
        public static bool CanBeFlipped(AreaShape shape)
        {
            return shape == AreaShape.Arch || shape == AreaShape.Triangle;
        }

        /// <summary>
        /// Where a drag really ends, for the shapes that cannot have just any size, and for one that is too large.
        /// </summary>
        public static Point End(AreaShape shape, Point from, Point to, AreaStyle style)
        {
            if (shape == AreaShape.Rooms || shape == AreaShape.Floors) return Snapped(shape, from, to, style);

            const int longest = Area.LongestSide - 1;

            var x = Math.Max(-longest, Math.Min(longest, to.X - from.X));
            var y = Math.Max(-longest, Math.Min(longest, to.Y - from.Y));

            // One that has to be as wide as it is tall grows to the longer side before its size is checked.
            if (shape == AreaShape.Square || shape == AreaShape.Circle)
            {
                var side = Math.Min(Math.Max(Math.Abs(x), Math.Abs(y)), (int) Math.Sqrt(Area.MostBlocks) - 1);

                return new Point(from.X + (x < 0 ? -side : side), from.Y + (y < 0 ? -side : side));
            }

            if (shape == AreaShape.Stairs)
            {
                // Every step goes up by one block and along by one, which is the only way platforms make stairs.
                var steps = Math.Min(Math.Min(Math.Abs(x), Math.Abs(y)), (int) Math.Sqrt(Area.MostBlocks) - 1);

                return new Point(from.X + (x < 0 ? -steps : steps), from.Y + (y < 0 ? -steps : steps));
            }

            // Both sides are made shorter by as much, so that the shape stays the same.
            var size = (Math.Abs(x) + 1.0) * (Math.Abs(y) + 1.0);

            if (size > Area.MostBlocks)
            {
                var scale = Math.Sqrt(Area.MostBlocks / size);

                x = Math.Sign(x) * Math.Max(0, (int) ((Math.Abs(x) + 1) * scale) - 1);
                y = Math.Sign(y) * Math.Max(0, (int) ((Math.Abs(y) + 1) * scale) - 1);
            }

            return new Point(from.X + x, from.Y + y);
        }

        /// <summary>
        /// Rooms and floors grow a whole room or floor at a time, so that every one of them is exactly the free size
        /// asked for: the box ends where the next wall or floor would be.
        /// </summary>
        private static Point Snapped(AreaShape shape, Point from, Point to, AreaStyle style)
        {
            var thickness = shape == AreaShape.Rooms ? 1 : Math.Max(1, style.Thickness);
            var across = Math.Max(1, style.GapWidth) + 1;
            var down = Math.Max(1, style.GapHeight) + thickness;

            var x = to.X - from.X;
            var y = to.Y - from.Y;

            // How many rooms across and floors or rooms down, the nearest to where the mouse is, at least one.
            var columns = shape == AreaShape.Rooms ? Math.Max(1, (int) Math.Round(Math.Abs(x) / (double) across)) : 0;
            var rows = Math.Max(1, (int) Math.Round((Math.Abs(y) - (thickness - 1)) / (double) down));

            Func<int> width = () => shape == AreaShape.Rooms ? columns * across + 1 : Math.Min(Math.Abs(x) + 1, Area.LongestSide);
            Func<int> height = () => rows * down + thickness;

            // Held to the largest area there can be, a room or floor at a time.
            while ((width() > Area.LongestSide || (double) width() * height() > Area.MostBlocks) && columns > 1) columns--;
            while ((height() > Area.LongestSide || (double) width() * height() > Area.MostBlocks) && rows > 1) rows--;

            return new Point(from.X + (x < 0 ? -1 : 1) * (width() - 1), from.Y + (y < 0 ? -1 : 1) * (height() - 1));
        }

        /// <summary>
        /// Makes a shape that goes from the block where a drag began to the one where it ended, or its opposite.
        /// </summary>
        public static Area Make(AreaShape shape, Point from, Point to, AreaStyle style)
        {
            if (!style.Inverted || !CanInvert(shape, style.Full)) return Shape(shape, from, to, style);

            style.Inverted = false;

            // A shape with an outline: what is inside the outline, which stays as thick as asked.
            if (HasInside(shape))
            {
                var whole = style;
                whole.Full = true;
                var filled = Shape(shape, from, to, whole);

                var wall = style;
                wall.Full = false;
                var outline = Shape(shape, from, to, wall);

                return Without(filled, outline, true);
            }

            // The rest: everything in the box that the shape leaves out.
            var drawn = Shape(shape, from, to, style);
            return Without(drawn, drawn, false);
        }

        /// <summary>
        /// The blocks of a box (or only those in a shape) that another shape does not have.
        /// </summary>
        private static Area Without(Area within, Area taken, bool onlyInShape)
        {
            var left = new Area(within.Left, within.Top, within.Width, within.Height);

            for (var y = within.Top; y < within.Top + within.Height; y++)
                for (var x = within.Left; x < within.Left + within.Width; x++)
                    if ((!onlyInShape || within.Contains(x, y)) && !taken.Contains(x, y)) left.Add(x, y);

            return left;
        }

        private static Area Shape(AreaShape shape, Point from, Point to, AreaStyle style)
        {
            to = End(shape, from, to, style);

            var area = new Area(Math.Min(from.X, to.X), Math.Min(from.Y, to.Y), Math.Abs(to.X - from.X) + 1,
                Math.Abs(to.Y - from.Y) + 1);

            // Dragging upwards turns a shape that has a top upside down.
            var upsideDown = to.Y < from.Y;

            switch (shape)
            {
                case AreaShape.Rectangle:
                case AreaShape.Square:
                    Fill(area, (x, y) => true);
                    break;

                case AreaShape.Circle:
                case AreaShape.Oval:
                    Fill(area, (x, y) => IsInOval(x, y, area.Width, area.Height));
                    break;

                case AreaShape.Arch:
                    // The top half of an oval twice as tall.
                    Fill(area, (x, y) => IsInOval(x, upsideDown ? y + area.Height : y, area.Width, area.Height * 2));
                    return style.Full ? area : Outline(area, style.Thickness, upsideDown ? Open.Top : Open.Bottom);

                case AreaShape.Triangle:
                    Fill(area, (x, y) =>
                    {
                        var row = upsideDown ? area.Height - 1 - y : y;
                        return FromMiddle(x, area.Width) <= (row + 1) / (double) area.Height;
                    });
                    break;

                case AreaShape.Diamond:
                    Fill(area, (x, y) => FromMiddle(x, area.Width) + FromMiddle(y, area.Height) <= 1.0001);
                    break;

                case AreaShape.Line:
                    return Line(from, to, style.Thickness);

                case AreaShape.Stairs:
                    return Stairs(from, to, style);

                case AreaShape.Floors:
                    Fill(area, (x, y) => (area.Height - 1 - y) % (style.GapHeight + style.Thickness) < style.Thickness);
                    return area;

                case AreaShape.Rooms:
                    var columns = Walls(area.Width, style.GapWidth);
                    var rows = Walls(area.Height, style.GapHeight);

                    Fill(area, (x, y) => columns[x] || rows[y]);
                    return area;

                case AreaShape.Checkers:
                    Fill(area, (x, y) => (Math.Abs(area.Left + x - from.X) + Math.Abs(area.Top + y - from.Y)) % 2 == 0);
                    return area;
            }

            return style.Full ? area : Outline(area, style.Thickness, Open.None);
        }

        /// <summary>
        /// Adds a square of blocks in the middle of which is the one given, or as near to it as an even size allows.
        /// </summary>
        public static void Stamp(Area area, Point middle, int size)
        {
            var left = middle.X - (size - 1) / 2;
            var top = middle.Y - (size - 1) / 2;

            for (var x = left; x < left + size; x++)
                for (var y = top; y < top + size; y++)
                    area.Add(x, y);
        }

        /// <summary>
        /// Goes through every block on the way from one to another, both included.
        /// </summary>
        public static void Walk(Point from, Point to, Action<Point> visit)
        {
            var across = Math.Abs(to.X - from.X);
            var down = Math.Abs(to.Y - from.Y);
            var stepX = from.X < to.X ? 1 : -1;
            var stepY = from.Y < to.Y ? 1 : -1;
            var error = across - down;

            while (true)
            {
                visit(from);
                if (from == to) return;

                var twice = error * 2;

                if (twice > -down)
                {
                    error -= down;
                    from.X += stepX;
                }

                if (twice < across)
                {
                    error += across;
                    from.Y += stepY;
                }
            }
        }

        #region Drawing them

        /// <summary>
        /// Adds the blocks that pass a test, which is given how far each one is from the left and from the top.
        /// </summary>
        private static void Fill(Area area, Func<int, int, bool> test)
        {
            for (var y = 0; y < area.Height; y++)
                for (var x = 0; x < area.Width; x++)
                    if (test(x, y)) area.Add(area.Left + x, area.Top + y);
        }

        /// <summary>
        /// How far the middle of a block is from the middle of the box, where the edges are at 1.
        /// </summary>
        private static double FromMiddle(int at, int size)
        {
            return Math.Abs(at * 2 + 1 - size) / (double) size;
        }

        private static bool IsInOval(int x, int y, int width, int height)
        {
            var across = FromMiddle(x, width);
            var down = FromMiddle(y, height);

            return across * across + down * down <= 1;
        }

        /// <summary>
        /// How many blocks there are from each one to the outside. It is kept from one outline to the next, since it
        /// can be large and there is a new one for every step of a drag.
        /// </summary>
        private static int[] depths = new int[0];

        /// <summary>
        /// What is left of a shape when all that is further inside than the thickness is taken away. Diagonals count
        /// as being next to each other, so the outline has no gaps at its corners, which would let liquids through
        /// and keep a room from counting as closed.
        /// </summary>
        private static Area Outline(Area full, int thickness, Open open)
        {
            var width = full.Width;
            var height = full.Height;

            // Worked out in one pass each way.
            if (depths.Length < width * height) depths = new int[width * height];
            Array.Clear(depths, 0, width * height);

            var far = width + height;

            Func<int, int, int> depth = (x, y) =>
            {
                if (y < 0) return open == Open.Top ? far : 0;
                if (y >= height) return open == Open.Bottom ? far : 0;

                return x < 0 || x >= width ? 0 : depths[y * width + x];
            };

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    if (!full.Contains(full.Left + x, full.Top + y)) continue;

                    depths[y * width + x] = 1 + Math.Min(Math.Min(depth(x - 1, y - 1), depth(x, y - 1)),
                        Math.Min(depth(x + 1, y - 1), depth(x - 1, y)));
                }
            }

            var outline = new Area(full.Left, full.Top, width, height);

            for (var y = height - 1; y >= 0; y--)
            {
                for (var x = width - 1; x >= 0; x--)
                {
                    var index = y * width + x;
                    if (depths[index] == 0) continue;

                    depths[index] = Math.Min(depths[index], 1 + Math.Min(Math.Min(depth(x + 1, y + 1), depth(x, y + 1)),
                        Math.Min(depth(x - 1, y + 1), depth(x + 1, y))));

                    if (depths[index] <= thickness) outline.Add(full.Left + x, full.Top + y);
                }
            }

            return outline;
        }

        private static Area Line(Point from, Point to, int thickness)
        {
            var area = new Area(Math.Min(from.X, to.X) - thickness, Math.Min(from.Y, to.Y) - thickness,
                Math.Abs(to.X - from.X) + 1 + thickness * 2, Math.Abs(to.Y - from.Y) + 1 + thickness * 2);

            Walk(from, to, block => Stamp(area, block, thickness));

            return area;
        }

        /// <summary>
        /// Steps from one corner to the other. Full ones have blocks all the way down to the lowest step, and the
        /// others only as many under each step as the thickness.
        /// </summary>
        private static Area Stairs(Point from, Point to, AreaStyle style)
        {
            var lowest = Math.Max(from.Y, to.Y);
            var top = Math.Min(from.Y, to.Y);
            var area = new Area(Math.Min(from.X, to.X), top, Math.Abs(to.X - from.X) + 1,
                lowest - top + 1 + (style.Full ? 0 : style.Thickness - 1));

            Walk(from, to, step =>
            {
                var end = style.Full ? lowest : step.Y + style.Thickness - 1;

                for (var y = step.Y; y <= end; y++) area.Add(step.X, y);
            });

            return area;
        }

        /// <summary>
        /// Where the walls between rooms go, along one side of the box. There is always one at each end, and the
        /// rooms between them come as near as possible to the size asked for while all being about the same.
        /// </summary>
        private static bool[] Walls(int size, int gap)
        {
            var walls = new bool[size];
            var rooms = Math.Max(1, (int) Math.Round((size - 1) / (gap + 1.0)));

            for (var wall = 0; wall <= rooms; wall++)
                walls[(int) Math.Round((size - 1) * wall / (double) rooms)] = true;

            return walls;
        }

        #endregion
    }
}
