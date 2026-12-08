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
        }

        public static readonly Size[] All =
        {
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
                        "Só no solo, e só abre com o Zênite instalado."
            },
            new Size
            {
                Name = "Mega", Width = 10000, Height = 3600,
                About = "Mega (experimental): quase o dobro do Grande. Requisitos: 16 GB de RAM recomendados, 2 a 3 min para " +
                        "criar; num PC fraco o jogo pode fechar sem memória. Só no solo, e só abre com o Zênite."
            }
        };

        public const int Largest = 10000, Tallest = 3600;

        /// <summary>
        /// The size a world of these blocks is, the nearest one.
        /// </summary>
        public static int IndexOf(int width, int height)
        {
            for (var i = 0; i < All.Length; i++)
                if (All[i].Width == width && All[i].Height == height) return i;

            return width <= 2800 ? 0 : width <= 4200 ? 1 : width <= 6400 ? 2 : width <= 8400 ? 3 : width <= 9600 ? 4 : 5;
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
            width = Math.Min(width, Largest);
            height = Math.Min(height, Tallest);

            GrowTables(width, height);

            if (Main.tile != null && Main.tile.GetLength(0) > width && Main.tile.GetLength(1) > height) return;

            var x = Math.Max(width, Main.tile == null ? 0 : Main.tile.GetLength(0) - 1) + 1;
            var y = Math.Max(height, Main.tile == null ? 0 : Main.tile.GetLength(1) - 1) + 1;

            // The old room first, or there may not be enough left for both.
            Main.tile = null;
            if (!Main.dedServ) Main.Map = null;
            GC.Collect();
            GC.WaitForPendingFinalizers();

            Main.tile = new Tile[x, y];
            if (!Main.dedServ) Main.Map = new WorldMap(x, y);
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

            var x = Math.Max(Math.Max(5, width / 2000 + 1), (width - 400 + 1999) / 2000 + 1);
            var y = Math.Max(Math.Max(2, height / 1800 + 1), (height - 600 + 1799) / 1800 + 1);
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
            var lastX = Math.Min(Main.maxTilesX / 2000, targets.GetLength(0) - 1);
            var lastY = Math.Min(Main.maxTilesY / 1800, targets.GetLength(1) - 1);
            var redraw = false;

            for (var i = 0; i <= lastX; i++)
                for (var j = 0; j <= lastY; j++)
                {
                    var picture = targets[i, j];
                    var whole = picture != null && !picture.IsDisposed && picture.Width >= 2000 && picture.Height >= 1800;
                    if (whole && !paint) continue;

                    if (!whole)
                    {
                        if (picture != null && !picture.IsDisposed) picture.Dispose();
                        picture = new RenderTarget2D(device, 2000, 1800, false, device.PresentationParameters.BackBufferFormat,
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

        #endregion
    }
}
