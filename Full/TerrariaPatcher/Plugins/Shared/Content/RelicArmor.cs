using System;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;

namespace TranscendPlugins.Shared.Content
{
    /// <summary>
    /// The relic armour drawn by the game itself, like any armour of the game: three armour numbers no item of the
    /// game uses get pictures made by <see cref="ArmorArt"/> from the character's own body, in the game's format. So
    /// the pieces follow every frame of the body, sit under the vanity slots and show in every screen that draws a
    /// player, online too, since each player's game makes the same pictures.
    /// </summary>
    public static class RelicArmor
    {
        /// <summary>
        /// Armour numbers the game keeps but no item of 1.4.6 uses (checked by giving every item its defaults), and the
        /// hair code treats as a closed helmet. The body is one of the old run 107 to 164, with no coat, cape or
        /// shoulder setting of the game: 251, unused by items, is a coat the game draws long legs and hidden shoulders
        /// for.
        /// </summary>
        public const int Head = 253;
        public const int Body = 160;
        public const int Legs = 250;

        // Elmo de Brasa, Couraça de Escória, Grevas Meteóricas: outline, dark, mid, light, accent, bright, visor.
        private static readonly uint[] HeadColors = { 0x1a0804, 0x7a1808, 0xc04818, 0xf08040, 0xffb040, 0xfff0a0, 0x200604 };
        private static readonly uint[] BodyColors = { 0x141010, 0x403838, 0x625858, 0x8a7e78, 0xff8a20, 0xffd060, 0x0a0a0a };
        private static readonly uint[] LegsColors = { 0x1a0c08, 0x5a3420, 0x8a5a34, 0xb8804c, 0xff9040, 0xffd080, 0x0a0a0a };

        private static int free;
        private static bool failed;
        private static Asset<Texture2D> head;
        private static Asset<Texture2D> body;
        private static Asset<Texture2D> legs;

        /// <summary>
        /// The game draws the relic armour itself. False only if a later version of the game gives these numbers to
        /// an item of its own, or the pictures could not be made: then the Zênite draws the pieces over the player.
        /// </summary>
        public static bool Native
        {
            get
            {
                if (failed) return false;
                if (free == 0) Check();
                return free >= 0;
            }
        }

        private static void Check()
        {
            if (Head >= ArmorIDs.Head.Count || Body >= ArmorIDs.Body.Count || Legs >= ArmorIDs.Legs.Count)
            {
                free = -1;
                return;
            }

            // The game's samples of every item, made when it starts; until then, taken as free.
            var samples = ContentSamples.ItemsByType;
            if (samples == null || samples.Count < ItemID.Count / 2) return;
            free = 1;
            foreach (var item in samples.Values)
                if (item != null && (item.headSlot == Head || item.bodySlot == Body || item.legSlot == Legs))
                    free = -1;
        }

        /// <summary>
        /// Every frame: the pictures in the game's lists, made the first time. The game may make its lists again
        /// (a texture pack), so they are put back whenever they are not ours.
        /// </summary>
        public static void Ensure()
        {
            if (Main.dedServ || !Native || Main.instance == null || Main.instance.GraphicsDevice == null) return;
            try
            {
                if (head == null) Make();
                if (TextureAssets.ArmorHead[Head] != head) TextureAssets.ArmorHead[Head] = head;
                if (TextureAssets.ArmorBodyComposite[Body] != body) TextureAssets.ArmorBodyComposite[Body] = body;
                if (TextureAssets.ArmorLeg[Legs] != legs) TextureAssets.ArmorLeg[Legs] = legs;
                ArmorIDs.Body.Sets.UsesNewFramingCode[Body] = true;
                ArmorIDs.Body.Sets.HidesShouldersAsCoat[Body] = false;
            }
            catch (Exception ex)
            {
                failed = true;
                Fx.Report("armadura das relíquias", ex);
            }
        }

        private static void Make()
        {
            // The body of the first male and first female character: the head, the composite body and the legs.
            var headTones = ArmorArt.Head(Mask(20, 560, "0_0"), Mask(20, 560, "0_1", "0_2"), 20, 560);
            var bodyTones = ArmorArt.Body(Tones(180, 112, "0_3", "0_4", "0_5", "0_6", "0_7", "0_8", "0_9", "0_13",
                "4_3", "4_4", "4_5", "4_6", "4_7", "4_8", "4_9", "4_13"), Shoulders(), 180, 112);
            var legsTones = ArmorArt.Legs(Tones(20, 560, "0_10", "0_11", "0_12"), 20, 560);

            head = Wrap("Zenite/Elmo", Paint(headTones, 20, 560, HeadColors));
            body = Wrap("Zenite/Couraca", Paint(bodyTones, 180, 112, BodyColors));
            legs = Wrap("Zenite/Grevas", Paint(legsTones, 20, 560, LegsColors));
        }

        /// <summary>
        /// Where the game's armour has its shoulder plates (the first cell of the second and fourth rows of the Copper
        /// set's sheet), as a shape to draw ours in.
        /// </summary>
        private static bool[] Shoulders()
        {
            var picture = Load("Armor/Armor_1", "Images/Armor/Armor_1");
            if (picture == null) return null;
            var mask = ArmorArt.Mask((x, y) => picture.At(x, y).A > 0, 180, 112);
            for (var y = 0; y < 112; y++)
                for (var x = 0; x < 180; x++)
                    if (x >= ArmorArt.CellWidth || y / ArmorArt.CellHeight != 1 && y / ArmorArt.CellHeight != 3) mask[y * 180 + x] = false;
            return mask;
        }

        /// <summary>
        /// A picture of the character's body from the game's files, or null if this version lacks it.
        /// </summary>
        private static Picture Load(string part, string path = null)
        {
            try
            {
                var texture = Main.Assets.Request<Texture2D>(path ?? "Images/Player_" + part, AssetRequestMode.ImmediateLoad).Value;
                if (texture == null) return null;
                var pixels = new Color[texture.Width * texture.Height];
                texture.GetData(pixels);
                return new Picture { Pixels = pixels, Width = texture.Width, Height = texture.Height };
            }
            catch (Exception)
            {
                return null;
            }
        }

        private sealed class Picture
        {
            public Color[] Pixels;
            public int Width;
            public int Height;

            public Color At(int x, int y)
            {
                return x < Width && y < Height ? Pixels[y * Width + x] : Color.Transparent;
            }
        }

        private static bool[] Mask(int width, int height, params string[] parts)
        {
            var mask = new bool[width * height];
            foreach (var part in parts)
            {
                var picture = Load(part);
                if (picture == null) continue;
                ArmorArt.Add(mask, ArmorArt.Mask((x, y) => picture.At(x, y).A > 0, width, height));
            }

            return mask;
        }

        private static byte[] Tones(int width, int height, params string[] parts)
        {
            byte[] tones = null;
            foreach (var part in parts)
            {
                var picture = Load(part);
                if (picture == null) continue;
                var more = ArmorArt.Tones((x, y) =>
                {
                    var c = picture.At(x, y);
                    if (c.A == 0) return -1f;
                    // The lightness of the grey, its colour taken back from the alpha the game multiplies in.
                    var max = Math.Max(c.R, Math.Max(c.G, c.B));
                    var min = Math.Min(c.R, Math.Min(c.G, c.B));
                    return (max + min) / 2f / c.A;
                }, width, height);
                if (tones == null) tones = more;
                else ArmorArt.Over(tones, more);
            }

            if (tones != null) return tones;
            tones = new byte[width * height];
            for (var i = 0; i < tones.Length; i++) tones[i] = ArmorArt.Empty;
            return tones;
        }

        private static Texture2D Paint(byte[] tones, int width, int height, uint[] colors)
        {
            var pixels = new Color[width * 2 * height * 2];
            for (var y = 0; y < height; y++)
                for (var x = 0; x < width; x++)
                {
                    var tone = tones[y * width + x];
                    if (tone == ArmorArt.Empty || tone >= colors.Length) continue;
                    var rgb = colors[tone];
                    var color = new Color((int) (rgb >> 16) & 255, (int) (rgb >> 8) & 255, (int) rgb & 255, 255);
                    for (var d = 0; d < 4; d++) pixels[(y * 2 + d / 2) * width * 2 + x * 2 + d % 2] = color;
                }

            var texture = new Texture2D(Main.instance.GraphicsDevice, width * 2, height * 2);
            texture.SetData(pixels);
            return texture;
        }

        /// <summary>
        /// A picture made here, as one of the game's loaded pictures.
        /// </summary>
        private static Asset<Texture2D> Wrap(string name, Texture2D texture)
        {
            const BindingFlags inside = BindingFlags.NonPublic | BindingFlags.Instance;
            var type = typeof(Asset<Texture2D>);
            var asset = (Asset<Texture2D>) type.GetConstructor(inside, null, new[] { typeof(string) }, null).Invoke(new object[] { name });
            type.GetProperty("Value").GetSetMethod(true).Invoke(asset, new object[] { texture });
            type.GetProperty("State").GetSetMethod(true).Invoke(asset, new object[] { AssetState.Loaded });
            return asset;
        }
    }
}
