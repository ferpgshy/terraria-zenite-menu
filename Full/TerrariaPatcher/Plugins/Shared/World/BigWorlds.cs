using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.Map;

namespace TranscendPlugins.Shared.World
{
    /// <summary>
    /// The world sizes there are, and room for the ones past Large. The game makes room for a Large world once, when
    /// it starts: the blocks, the map, the pictures the map is drawn on (pieces of 2000 by 1800 blocks, the last ones
    /// smaller, reaching 8400 by 2400) and the tables of the world's sections. A bigger world needs all of them made
    /// bigger before it is made or opened.
    /// </summary>
    public static class BigWorlds
    {
        public sealed class Size
        {
            public string Name;
            public int Width, Height;

            /// <summary>
            /// What it takes, said in the description.
            /// </summary>
            public string About;

            /// <summary>
            /// What it needs from the PC, said before it is made, or null for the game's own sizes.
            /// </summary>
            public string Needs;
        }

        /// <remarks>
        /// The smallest and the largest were found by making worlds outside the game (2026-12-08): below 2200 by 600 the
        /// game fails with some seeds: narrower, its draw for the dungeon's place has no room (the beach ends near block 380, plus
        /// 50, and the dungeon must be within the first fifth of the world); shorter, one of its steps never ends. 2200 by 600 made
        /// 30 worlds of 30 seeds; 2000 by 500 failed 6 of 12. At 14000 by 4200 the
        /// world is made but the game cannot save it: saving needs one more large block of memory, and a 32-bit program has
        /// only 4 GB, 1.9 GB of them the game's own, however much the PC has.
        /// </remarks>
        public static readonly Size[] All =
        {
            new Size
            {
                Name = "Minúsculo", Width = 2200, Height = 600,
                About = "Minúsculo: o menor mundo que o jogo consegue fazer, para uma partida curtinha. Abre em qualquer lugar, até sem o mod."
            },
            new Size
            {
                Name = "Miúdo", Width = 2800, Height = 800,
                About = "Miúdo: menor que o Pequeno, para partidas rápidas. Abre em qualquer lugar, até sem o mod."
            },
            new Size
            {
                Name = "Pequeno", Width = 4200, Height = 1200,
                About = "Pequeno: o menor tamanho do jogo."
            },
            new Size
            {
                Name = "Médio", Width = 6400, Height = 1800,
                About = "Médio: o tamanho padrão do jogo."
            },
            new Size
            {
                Name = "Grande", Width = 8400, Height = 2400,
                About = "Grande: o maior tamanho do jogo."
            },
            new Size
            {
                Name = "Imenso", Width = 9600, Height = 2700,
                About = "Imenso (experimental): 30% maior que o Grande. Requisitos: 8 GB de RAM, cerca de 1 min para criar. " +
                        "Online, todos do lobby precisam do Zênite.",
                Needs = "8 GB de RAM"
            },
            new Size
            {
                Name = "Mega", Width = 10000, Height = 3600,
                About = "Mega (experimental): quase o dobro do Grande. Requisitos: 16 GB de RAM recomendados, 2 a 3 min para " +
                        "criar; num PC fraco o jogo pode fechar sem memória. Online, todos do lobby precisam do Zênite.",
                Needs = "16 GB de RAM recomendados"
            },
            new Size
            {
                Name = "Colossal", Width = 12000, Height = 4200,
                About = "Colossal (extremo): o maior que o jogo aguenta, 2,5 vezes o Grande. Uns 3 min para criar; o jogo usa quase toda a memória que um programa de 32 bits pode ter. " +
                        "Online, todos do lobby precisam do Zênite.",
                Needs = "16 GB de RAM e nada mais pesado aberto"
            }        };

        public const int Largest = 12000, Tallest = 4200;

        /// <summary>
        /// Where the game's own sizes are in the list.
        /// </summary>
        public const int Small = 2, Medium = 3, Large = 4;

        /// <summary>
        /// The size a world of these blocks is, the nearest one.
        /// </summary>
        public static int IndexOf(int width, int height)
        {
            for (var i = 0; i < All.Length; i++)
                if (All[i].Width == width && All[i].Height == height) return i;

            // Otherwise the one nearest in area.
            var best = 0;
            var area = (double) width * height;
            for (var i = 1; i < All.Length; i++)
                if (Math.Abs((double) All[i].Width * All[i].Height - area) < Math.Abs((double) All[best].Width * All[best].Height - area)) best = i;
            return best;
        }

        private static readonly FieldInfo SizeNameField =
            typeof(Terraria.IO.WorldFileData).GetField("_worldSizeName", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly Dictionary<int, Terraria.Localization.LocalizedText> sizeNames =
            new Dictionary<int, Terraria.Localization.LocalizedText>();

        /// <summary>
        /// The game names only its own sizes, and calls every other "Mundo Desconhecido" wherever it lists worlds: the
        /// host's world list, the host's options and the Workshop. Each world of a Zênite size gets its own name there.
        /// </summary>
        public static void NameSizes()
        {
            if (SizeNameField == null) return;

            var worlds = Main.WorldList;
            if (worlds != null)
                foreach (var world in worlds)
                    NameSize(world);

            NameSize(Main.ActiveWorldFileData);
        }

        private static void NameSize(Terraria.IO.WorldFileData world)
        {
            if (world == null || world.WorldSizeX <= 0) return;

            // The game's own sizes keep the game's own names.
            if (world.WorldSizeX == 4200 || world.WorldSizeX == 6300 || world.WorldSizeX == 6400 || world.WorldSizeX == 8400) return;

            var index = IndexOf(world.WorldSizeX, world.WorldSizeY);
            Terraria.Localization.LocalizedText name;
            if (!sizeNames.TryGetValue(index, out name))
            {
                name = Activator.CreateInstance(typeof(Terraria.Localization.LocalizedText),
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public, null,
                    new object[] { "Zenite.WorldSize" + index, "Mundo " + All[index].Name }, null) as Terraria.Localization.LocalizedText;
                if (name == null) return;
                sizeNames[index] = name;
            }

            if (!ReferenceEquals(SizeNameField.GetValue(world), name)) SizeNameField.SetValue(world, name);
        }

        public static bool IsBeyondGame(int width, int height)
        {
            return width > 8400 || height > 2400;
        }

        /// <summary>
        /// Makes room for a world this big, if there is not enough. Only while no world is open, from the title
        /// screen, before the world is made or loaded.
        /// </summary>
        public static void Ensure(int width, int height)
        {
            Ensure(width, height, false);
        }

        /// <summary>
        /// The game's own room, made when it starts: a Large world.
        /// </summary>
        private const int GameWidth = 8401, GameHeight = 2401;

        /// <summary>
        /// Makes room for a world this big. With fit, also gives back room a bigger world left, down to the game's own:
        /// the blocks of a world played before stay in memory, and next to a big one there is not enough left to make
        /// another world (it stopped at its first step after a Colossal was opened).
        /// </summary>
        public static void Ensure(int width, int height, bool fit)
        {
            width = Math.Min(width, Largest);
            height = Math.Min(height, Tallest);

            GrowTables(width, height);

            var wantedX = Math.Max(width + 1, GameWidth);
            var wantedY = Math.Max(height + 1, GameHeight);
            var tooBig = fit && Main.tile != null && (Main.tile.GetLength(0) > wantedX || Main.tile.GetLength(1) > wantedY);

            if (!tooBig && Main.tile != null && Main.tile.GetLength(0) > width && Main.tile.GetLength(1) > height) return;

            var x = tooBig ? wantedX : Math.Max(width, Main.tile == null ? 0 : Main.tile.GetLength(0) - 1) + 1;
            var y = tooBig ? wantedY : Math.Max(height, Main.tile == null ? 0 : Main.tile.GetLength(1) - 1) + 1;

            // The old room first, or there may not be enough left for both.
            Main.tile = null;
            if (!Main.dedServ) Main.Map = null;
            GC.Collect();
            GC.WaitForPendingFinalizers();

            Main.tile = new Tile[x, y];
            if (!Main.dedServ) Main.Map = new WorldMap(x, y);

            // Making a world, the game first clears the last one's blocks, up to that world's size. The new room starts
            // empty, so that clearing must stop at its edge: after a Colossal, a smaller room had it go past and the
            // new world stopped at its first step.
            KeepWithin("lastMaxTilesX", x - 1);
            KeepWithin("lastMaxTilesY", y - 1);
        }

        private static void KeepWithin(string name, int most)
        {
            var field = typeof(WorldGen).GetField(name, Static);
            if (field != null && field.FieldType == typeof(int) && (int) field.GetValue(null) > most) field.SetValue(null, most);
        }

        private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        /// <summary>
        /// The tables the game made for a Large world when it started, made big enough for this one.
        /// </summary>
        private static void GrowTables(int width, int height)
        {
            var sectionsX = width / 200 + 1;
            var sectionsY = height / 150 + 1;

            GrowSections(typeof(Main).Assembly.GetType("Terraria.DataStructures.ActiveSections"), "LastActiveTime", sectionsX, sectionsY);
            GrowSections(typeof(Main).Assembly.GetType("Terraria.GameContent.LeashedEntity"), "BySection", sectionsX, sectionsY);

            if (Netplay.Clients != null)
                foreach (var client in Netplay.Clients)
                {
                    if (client == null) continue;
                    if (client.TileSections == null || client.TileSections.GetLength(0) < sectionsX ||
                        client.TileSections.GetLength(1) < sectionsY)
                        client.TileSections = new bool[sectionsX, sectionsY];
                    if (client.TileSectionsCheckTime == null || client.TileSectionsCheckTime.GetLength(0) < sectionsX ||
                        client.TileSectionsCheckTime.GetLength(1) < sectionsY)
                        client.TileSectionsCheckTime = new uint[sectionsX, sectionsY];
                }

            if (!Main.dedServ) GrowMapPictures(width, height);
        }

        private static void GrowSections(Type type, string name, int x, int y)
        {
            var field = type == null ? null : type.GetField(name, Static);
            var table = field == null ? null : field.GetValue(null) as Array;
            if (table == null || table.Rank != 2 || table.GetLength(0) >= x && table.GetLength(1) >= y) return;

            field.SetValue(null, Array.CreateInstance(table.GetType().GetElementType(), x, y));
        }

        /// <summary>
        /// The map is drawn on pictures of 2000 by 1800 blocks, the last column 400 wide and the last row 600 tall. The
        /// game has five by two; a bigger world gets more.
        /// </summary>
        private static void GrowMapPictures(int width, int height)
        {
            var type = typeof(Main).Assembly.GetType("Terraria.MapRenderer");
            if (type == null) return;

            var countX = type.GetField("numTargetsX", Static);
            var countY = type.GetField("numTargetsY", Static);
            var targets = type.GetField("mapTarget", Static);
            var made = type.GetField("initMap", Static);
            var lost = type.GetField("mapWasContentLost", Static);
            var queues = type.GetField("changeQueues", Static);
            var threshold = type.GetField("ChangeRefreshThreshold", Static);
            if (countX == null || countY == null || targets == null || made == null || lost == null || queues == null) return;

            // As the game counts them, its world's edge included (a Large world, 8400 by 2400, has 5 by 2): size / picture
            // + 1. Too few and the game closed opening the world.
            var x = Math.Max(5, width / PictureWidth + 1);
            var y = Math.Max(2, height / 1800 + 1);
            var haveX = (int) countX.GetValue(null);
            var haveY = (int) countY.GetValue(null);
            if (haveX >= x && haveY >= y) return;

            x = Math.Max(x, haveX);
            y = Math.Max(y, haveY);

            // The old pictures are drawn again on the new ones when the map is next shown.
            var old = targets.GetValue(null) as RenderTarget2D[,];
            if (old != null)
                foreach (var picture in old)
                    if (picture != null && !picture.IsDisposed) picture.Dispose();

            var size = threshold == null ? 2048 : (int) threshold.GetValue(null);
            var lists = new List<Point16>[x, y];
            for (var i = 0; i < x; i++)
                for (var j = 0; j < y; j++)
                    lists[i, j] = new List<Point16>(size);

            targets.SetValue(null, new RenderTarget2D[x, y]);
            made.SetValue(null, new bool[x, y]);
            lost.SetValue(null, new bool[x, y]);
            queues.SetValue(null, lists);
            countX.SetValue(null, x);
            countY.SetValue(null, y);
            Main.refreshMap = true;
        }

        #region The map in worlds of other sizes

        private static FieldInfo frameValue;
        private static Texture2D gameFrame, noFrame;
        private static int preparedFor;
        private static bool clearing;

        /// <summary>
        /// Keeps the map right in a world of a size the game does not have. Called in every update of a world.
        ///
        /// The full map's scroll frame, whose black inside is what shows where nothing is known yet, is fitted by the
        /// game to its own sizes only; in any other it is drawn at a fixed size wherever the zoom is. There it is left
        /// out, and the map's pictures are painted black instead, which the known places are drawn over.
        ///
        /// The game also makes its last column of pictures 400 wide and its last row 600 tall, with the counts it
        /// started with built into its code, so in a bigger world those come out small and stretched. Here every
        /// picture the world needs is made whole, before the game makes any.
        /// </summary>
        public static void KeepMap()
        {
            if (Main.dedServ || TextureAssets.Map == null) return;

            var gameSize = Main.maxTilesX == 4200 || Main.maxTilesX == 6300 || Main.maxTilesX == 6400 || Main.maxTilesX == 8400;
            ShowFrame(gameSize);

            if (gameSize)
            {
                preparedFor = 0;
                clearing = false;
                return;
            }

            if (Main.mapEnabled) KeepPictures();
        }

        private static void ShowFrame(bool show)
        {
            var showing = TextureAssets.Map.Value;
            if (show ? gameFrame == null || ReferenceEquals(showing, gameFrame) : noFrame != null && ReferenceEquals(showing, noFrame))
                return;

            if (frameValue == null)
                for (var type = TextureAssets.Map.GetType(); type != null && frameValue == null; type = type.BaseType)
                    foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
                        if (field.FieldType == typeof(Texture2D) && ReferenceEquals(field.GetValue(TextureAssets.Map), showing))
                        {
                            frameValue = field;
                            break;
                        }
            if (frameValue == null) return;

            if (show)
            {
                frameValue.SetValue(TextureAssets.Map, gameFrame);
                return;
            }

            if (gameFrame == null) gameFrame = showing;
            if (noFrame == null)
            {
                noFrame = new Texture2D(Main.instance.GraphicsDevice, 1, 1);
                noFrame.SetData(new[] { Color.Transparent });
            }

            frameValue.SetValue(TextureAssets.Map, noFrame);
        }

        private static void KeepPictures()
        {
            var type = typeof(Main).Assembly.GetType("Terraria.MapRenderer");
            var targetsField = type == null ? null : type.GetField("mapTarget", Static);
            var madeField = type == null ? null : type.GetField("initMap", Static);
            var targets = targetsField == null ? null : targetsField.GetValue(null) as RenderTarget2D[,];
            var made = madeField == null ? null : madeField.GetValue(null) as bool[,];
            if (targets == null || made == null) return;

            // The game clears its pictures when a world is opened or the screen lost them: once it has, they are
            // painted black again and the map drawn over them anew.
            var paint = false;
            if (Main.clearMap) clearing = true;
            else if (clearing)
            {
                clearing = false;
                paint = true;
            }

            var size = Main.maxTilesX * 10000 + Main.maxTilesY;
            if (preparedFor != size)
            {
                preparedFor = size;
                paint = true;
            }

            var device = Main.instance.GraphicsDevice;
            var pictureWidth = MapField("textureMaxWidth") == null ? 2000 : (int) MapField("textureMaxWidth").GetValue(null);
            var pictureHeight = MapField("textureMaxHeight") == null ? 1800 : (int) MapField("textureMaxHeight").GetValue(null);
            var lastX = Math.Min((Main.maxTilesX - 1) / pictureWidth, targets.GetLength(0) - 1);
            var lastY = Math.Min((Main.maxTilesY - 1) / pictureHeight, targets.GetLength(1) - 1);
            var redraw = false;

            for (var i = 0; i <= lastX; i++)
                for (var j = 0; j <= lastY; j++)
                {
                    var picture = targets[i, j];
                    var whole = picture != null && !picture.IsDisposed && picture.Width >= pictureWidth && picture.Height >= pictureHeight;
                    if (whole && !paint) continue;

                    if (!whole)
                    {
                        if (picture != null && !picture.IsDisposed) picture.Dispose();
                        picture = new RenderTarget2D(device, pictureWidth, pictureHeight, false, device.PresentationParameters.BackBufferFormat,
                            DepthFormat.None, 0, RenderTargetUsage.PreserveContents);
                        targets[i, j] = picture;
                        made[i, j] = true;
                    }

                    device.SetRenderTarget(picture);
                    device.Clear(Color.Black);
                    device.SetRenderTarget(null);
                    redraw = true;
                }

            if (redraw) Main.refreshMap = true;
        }

        /// <summary>
        /// How wide each picture of the map is, for every world. The game draws its map in five columns of pictures, with
        /// the five built into its code, so 2000-wide pictures left a world past 10000 blocks with its right part never
        /// drawn; five of 2400 cover the Colossal. Weaker graphics cards run the game in XNA's Reach profile, whose pictures
        /// can be at most 2048 wide: a 2400-wide one failed there and the game switched its map off, mini map and all.
        /// Those keep the game's own 2000, and a Colossal's map stops at 10000 blocks on them.
        /// </summary>
        public static int PictureWidth { get { return pictureWidth; } }

        private static int pictureWidth = 2000;

        private static bool HiDef()
        {
            try
            {
                if (GraphicsAdapter.DefaultAdapter == null || !GraphicsAdapter.DefaultAdapter.IsProfileSupported(GraphicsProfile.HiDef))
                    return false;

                // And a picture that wide really made, when the game's graphics are up already.
                // (The game moves to HiDef while it loads, so a device still in Reach says nothing yet.)
                var device = Main.instance == null ? null : Main.instance.GraphicsDevice;
                if (device == null || device.GraphicsProfile != GraphicsProfile.HiDef) return true;
                using (new RenderTarget2D(device, 2400, 1800, false, device.PresentationParameters.BackBufferFormat, DepthFormat.None, 0,
                    RenderTargetUsage.PreserveContents))
                    return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool mapPrepared;

        /// <summary>
        /// Sets the map's picture size and counts once, when the game starts, before any map is drawn. They are read-only
        /// fields of the game's, and .NET writes their values into the game's code the first time it runs the code that
        /// draws the map: changed later, as a world opened, the game kept the old ones, and a Colossal opened after any
        /// other world was cut at 10000 blocks.
        /// </summary>
        public static void PrepareMap()
        {
            if (Main.dedServ || mapPrepared) return;
            mapPrepared = true;

            var width = MapField("textureMaxWidth");
            if (width == null) return;
            pictureWidth = HiDef() ? 2400 : 2000;
            width.SetValue(null, pictureWidth);
            GrowMapPictures(Largest, Tallest);
        }
        private static FieldInfo MapField(string name)
        {
            var type = typeof(Main).Assembly.GetType("Terraria.MapRenderer");
            return type == null ? null : type.GetField(name, Static);
        }

        #endregion
    }
}
