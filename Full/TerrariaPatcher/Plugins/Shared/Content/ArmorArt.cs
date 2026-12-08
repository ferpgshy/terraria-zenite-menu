using System;

namespace TranscendPlugins.Shared.Content
{
    /// <summary>
    /// Draws the relic armour in the game's own armour format, from the shape of the character's body: the helmet
    /// sits on the head of every frame, the chest piece covers the body and arms of the game's composite sheet, the
    /// greaves cover the legs of every walking frame. So the armour moves and lines up exactly like the game's own.
    /// Works on a grid of art pixels (each drawn 2x2 by the game); a cell is 20 by 28 of them, the game's 40 by 56.
    /// </summary>
    public static class ArmorArt
    {
        public const byte Empty = 255;
        public const byte Outline = 0;
        public const byte Dark = 1;
        public const byte Mid = 2;
        public const byte Light = 3;
        public const byte Accent = 4;
        public const byte Bright = 5;
        public const byte Visor = 6;

        public const int CellWidth = 20;
        public const int CellHeight = 28;

        /// <summary>
        /// The art pixels of a picture of the game (each 2x2) that hold anything.
        /// </summary>
        public static bool[] Mask(Func<int, int, bool> opaque, int width, int height)
        {
            var mask = new bool[width * height];
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                    mask[y * width + x] = opaque(x * 2, y * 2) || opaque(x * 2 + 1, y * 2) || opaque(x * 2, y * 2 + 1) ||
                                          opaque(x * 2 + 1, y * 2 + 1);
            return mask;
        }

        /// <summary>
        /// The tones of a picture of the game drawn in shades of grey, as the character's body is: its dark lines
        /// become the outline, its shading the armour's. <paramref name="luminance"/> is below 0 where empty.
        /// </summary>
        public static byte[] Tones(Func<int, int, float> luminance, int width, int height)
        {
            var tones = new byte[width * height];
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    var light = -1f;
                    for (var d = 0; d < 4 && light < 0f; d++) light = luminance(x * 2 + d % 2, y * 2 + d / 2);
                    tones[y * width + x] = light < 0f ? Empty : light < 0.3f ? Outline : light < 0.55f ? Dark : light < 0.8f ? Mid : Light;
                }

            return tones;
        }

        /// <summary>
        /// Lays one picture's tones over another's.
        /// </summary>
        public static void Over(byte[] under, byte[] over)
        {
            for (var i = 0; i < under.Length && i < over.Length; i++)
                if (over[i] != Empty) under[i] = over[i];
        }

        public static void Add(bool[] into, bool[] more)
        {
            for (var i = 0; i < into.Length && i < more.Length; i++) into[i] |= more[i];
        }

        /// <summary>
        /// Outline, then light from above and behind, shadow below and in front, inside each cell.
        /// </summary>
        private static byte[] Shade(bool[] mask, int width, int height)
        {
            var tones = new byte[width * height];
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    var i = y * width + x;
                    if (!mask[i])
                    {
                        tones[i] = Empty;
                        continue;
                    }

                    if (!Inside(mask, width, height, x - 1, y) || !Inside(mask, width, height, x + 1, y) ||
                        !Inside(mask, width, height, x, y - 1) || !Inside(mask, width, height, x, y + 1))
                    {
                        tones[i] = Outline;
                        continue;
                    }

                    var lit = !Inner(mask, width, height, x, y - 1) || !Inner(mask, width, height, x - 1, y);
                    var dim = !Inner(mask, width, height, x, y + 1) || !Inner(mask, width, height, x + 1, y);
                    tones[i] = lit && !dim ? Light : dim && !lit ? Dark : Mid;
                }

            return tones;
        }

        /// <summary>
        /// In the mask and in the same cell.
        /// </summary>
        private static bool Inside(bool[] mask, int width, int height, int x, int y)
        {
            if (x < 0 || y < 0 || x >= width || y >= height) return false;
            return mask[y * width + x];
        }

        private static bool Inner(bool[] mask, int width, int height, int x, int y)
        {
            return Inside(mask, width, height, x - 1, y) && Inside(mask, width, height, x + 1, y) &&
                   Inside(mask, width, height, x, y - 1) && Inside(mask, width, height, x, y + 1) && Inside(mask, width, height, x, y);
        }

        private static void Set(byte[] tones, int width, int height, int x, int y, byte tone, bool onlyInside = true)
        {
            if (x < 0 || y < 0 || x >= width || y >= height) return;
            var i = y * width + x;
            if (onlyInside && (tones[i] == Empty || tones[i] == Outline)) return;
            tones[i] = tone;
        }

        /// <summary>
        /// A helmet over the head of each frame, the shape of the game's helmets: closed over the top and the back of
        /// the head and standing off it by an art pixel, a crest of ember spikes along the top, a dark visor over the
        /// eyes with the eyes glowing through it, the face open below. Faces right, like the game's sheets.
        /// </summary>
        /// <param name="head">The head of the body sheet (20 frames stacked).</param>
        /// <param name="eyes">The eyes of the body sheet.</param>
        public static byte[] Head(bool[] head, bool[] eyes, int width, int height)
        {
            var frames = height / CellHeight;
            var cap = new bool[width * height];
            var eyeTop = new int[frames];
            var eyeBottom = new int[frames];
            for (var frame = 0; frame < frames; frame++)
            {
                int top = int.MaxValue, bottom = -1, left = int.MaxValue, right = -1, from = int.MaxValue, to = -1;
                for (var y = frame * CellHeight; y < (frame + 1) * CellHeight; y++)
                    for (var x = 0; x < width; x++)
                    {
                        if (head[y * width + x])
                        {
                            top = Math.Min(top, y);
                            bottom = Math.Max(bottom, y);
                            left = Math.Min(left, x);
                            right = Math.Max(right, x);
                        }

                        if (!eyes[y * width + x]) continue;
                        from = Math.Min(from, y);
                        to = Math.Max(to, y);
                    }

                eyeTop[frame] = -1;
                if (bottom < 0) continue;
                if (to < 0) from = to = top + (bottom - top) * 11 / 20;
                eyeTop[frame] = from;
                eyeBottom[frame] = to;
                var middle = (left + right) / 2;

                for (var y = top; y <= bottom; y++)
                    for (var x = left; x <= right; x++)
                        if (head[y * width + x] && (y <= to || x <= middle - 1 && y < bottom)) cap[y * width + x] = true;
            }

            // The shell stands off the head by an art pixel above and behind, and over the brow in front.
            var shell = (bool[]) cap.Clone();
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    if (!cap[y * width + x]) continue;
                    var frame = y / CellHeight;
                    if (y - 1 >= frame * CellHeight) shell[(y - 1) * width + x] = true;
                    if (x - 1 >= 0) shell[y * width + x - 1] = true;
                    if (eyeTop[frame] >= 0 && y < eyeTop[frame] && x + 1 < width) shell[y * width + x + 1] = true;
                }

            var tones = Shade(shell, width, height);
            for (var frame = 0; frame < frames; frame++)
            {
                if (eyeTop[frame] < 0) continue;

                // The visor: dark across the front of the eye rows, the eyes glowing, the one in front brightest.
                for (var y = eyeTop[frame]; y <= eyeBottom[frame]; y++)
                {
                    var front = -1;
                    for (var x = 0; x < width; x++)
                    {
                        var i = y * width + x;
                        if (tones[i] == Empty || tones[i] == Outline || !IsFront(shell, width, x, y)) continue;
                        tones[i] = eyes[i] ? Accent : Visor;
                        if (eyes[i]) front = x;
                    }

                    if (front >= 0) tones[y * width + front] = Bright;
                }

                int crown = -1;
                for (var y = frame * CellHeight; y < (frame + 1) * CellHeight && crown < 0; y++)
                    for (var x = 0; x < width; x++)
                        if (tones[y * width + x] != Empty) crown = y;
                if (crown < 0) continue;

                // Volume as the game's helmets have it: the dome lit above a dark seam, a shadowed brim over the visor.
                var seam = crown + (eyeTop[frame] - crown) / 2;
                for (var y = crown; y < eyeTop[frame]; y++)
                    for (var x = 0; x < width; x++)
                    {
                        var i = y * width + x;
                        if (tones[i] == Empty || tones[i] == Outline) continue;
                        if (y < seam && tones[i] == Mid) tones[i] = Light;
                        else if (y == seam && seam > crown + 1) tones[i] = Dark;
                        else if (y == eyeTop[frame] - 1 && IsFront(shell, width, x, y)) tones[i] = Dark;
                    }

                // A shine on the top of the dome, behind the crest.
                for (var x = 0; x < width; x++)
                {
                    var i = (crown + 1) * width + x;
                    if (tones[i] != Light) continue;
                    tones[i] = Bright;
                    if (x + 1 < width && tones[i + 1] == Light) tones[i + 1] = Accent;
                    break;
                }

                // The crest: three ember spikes along the top, the middle one tallest.
                int left = width, right = -1;
                for (var x = 0; x < width; x++)
                {
                    if (tones[(crown + 2) * width + x] == Empty) continue;
                    left = Math.Min(left, x);
                    right = Math.Max(right, x);
                }

                if (crown - 2 < frame * CellHeight || right < 0) continue;
                var spikes = new[] { left + 2, (left + right) / 2, right - 2 };
                for (var k = 0; k < spikes.Length; k++)
                {
                    // Each spike stands on the shell where it is, the middle one two pixels high.
                    var foot = crown;
                    while (foot < (frame + 1) * CellHeight && tones[foot * width + spikes[k]] == Empty) foot++;
                    if (foot - 1 < frame * CellHeight) continue;
                    tones[(foot - 1) * width + spikes[k]] = k == 1 ? Bright : Accent;
                    if (k == 1 && foot - 2 >= frame * CellHeight) tones[(foot - 2) * width + spikes[k]] = Accent;
                }
            }

            return tones;
        }

        /// <summary>
        /// In the front half of the shell's row.
        /// </summary>
        private static bool IsFront(bool[] shell, int width, int x, int y)
        {
            int left = width, right = -1;
            for (var i = 0; i < width; i++)
            {
                if (!shell[y * width + i]) continue;
                left = Math.Min(left, i);
                right = Math.Max(right, i);
            }

            return x > (left + right) / 2;
        }

        /// <summary>
        /// The chest piece over the game's composite body sheet (9 by 4 cells): the body's own shading in the armour's
        /// colours; on the torso a glowing core with seams of lava running from it and a belt with a buckle; and
        /// shoulder plates where the game's armour has them (<paramref name="pads"/>, in the same cells), each with a
        /// glowing rivet.
        /// </summary>
        public static byte[] Body(byte[] tones, bool[] pads, int width, int height)
        {
            if (pads != null)
            {
                var plates = Shade(pads, width, height);
                for (var i = 0; i < tones.Length; i++)
                    if (tones[i] == Empty && plates[i] != Empty) tones[i] = plates[i];
            }

            for (var row = 0; row * CellHeight < height; row++)
                for (var column = 0; column * CellWidth < width; column++)
                {
                    int count = 0, sumX = 0, sumY = 0, bottom = -1;
                    for (var y = row * CellHeight; y < (row + 1) * CellHeight; y++)
                        for (var x = column * CellWidth; x < (column + 1) * CellWidth; x++)
                        {
                            var tone = tones[y * width + x];
                            if (tone == Empty) continue;
                            bottom = Math.Max(bottom, y);
                            if (tone == Outline) continue;
                            count++;
                            sumX += x;
                            sumY += y;
                        }

                    if (count == 0) continue;
                    var cx = sumX / count;
                    var cy = sumY / count;

                    if (column == 0 && (row == 1 || row == 3))
                    {
                        // A shoulder plate: one glowing rivet.
                        Set(tones, width, height, cx, cy, Accent);
                        continue;
                    }

                    if (column > 1 || count < 24) continue;

                    // The torso (the first two cells of a row).
                    Set(tones, width, height, cx, cy, Bright);
                    Set(tones, width, height, cx, cy - 1, Accent);
                    Set(tones, width, height, cx - 1, cy, Accent);
                    Set(tones, width, height, cx + 1, cy, Accent);
                    Set(tones, width, height, cx, cy + 1, Accent);
                    Set(tones, width, height, cx - 2, cy - 2, Accent);
                    Set(tones, width, height, cx - 3, cy - 3, Accent);
                    Set(tones, width, height, cx + 2, cy - 2, Accent);
                    Set(tones, width, height, cx + 3, cy - 3, Accent);
                    Set(tones, width, height, cx - 1, cy + 3, Accent);

                    // The belt and its buckle: the lowest inside row.
                    for (var x = column * CellWidth; x < (column + 1) * CellWidth; x++) Set(tones, width, height, x, bottom - 1, Dark);
                    Set(tones, width, height, cx, bottom - 1, Accent);
                }

            return tones;
        }

        /// <summary>
        /// Greaves over the legs of each frame, shaded like the legs, the toes glowing like a meteor's trail.
        /// </summary>
        public static byte[] Legs(byte[] tones, int width, int height)
        {
            for (var frame = 0; frame * CellHeight < height; frame++)
            {
                var bottom = -1;
                for (var y = frame * CellHeight; y < (frame + 1) * CellHeight; y++)
                    for (var x = 0; x < width; x++)
                        if (tones[y * width + x] != Empty) bottom = y;

                if (bottom < 0) continue;
                for (var x = 0; x < width; x++) Set(tones, width, height, x, bottom - 1, x % 2 == 0 ? Bright : Accent);
            }

            return tones;
        }
    }
}
