using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.Graphics.Capture;
using Terraria.ID;
using Terraria.Map;
using Terraria.UI;
using TranscendPlugins.Shared.Finding;
using TranscendPlugins.Shared.UI;

namespace TranscendPlugins
{
    [PluginDescription("Shows on the map where the chosen ores, gems and treasures are, each with its item's icon. " +
                       "On a server it can only look in the parts of the world the server has already sent you.")]
    public class MapFinder : PluginBase, IPluginUpdate, IPresetList, IMapSpots, IDisposable
    {
        [SettingIds(typeof(MapTargetID))]
        [SettingDescription("What to look for.")]
        private static readonly Setting<int[]> Targets = MainOres();

        [SettingRange(50, 500)]
        [SettingDescription("The most icons on a map at once. With more than that, each icon stands for a larger area.")]
        private static readonly Setting<int> MaxIcons = 250;

        /// <summary>
        /// How long each update searches for, in milliseconds. The last vein of each one can take it a little past
        /// that, which is why it is well under a millisecond.
        /// </summary>
        private const double FirstTime = 0.5, AfterThat = 0.25;

        /// <summary>
        /// The size of an icon in pixels with its outline, before the map's own scale.
        /// </summary>
        private const float IconSize = 28f;

        /// <summary>
        /// How often, in updates, and how far, in tiles, to check what may have just been mined.
        /// </summary>
        private const int CheckEvery = 6, CheckDistance = 100;

        private const int MostLines = 6;

        private static readonly string[] Names =
        {
            "Minérios", "Modo Difícil", "Gemas", "Vida e mana", "Tesouros", "Baús", "Tudo", "Nada"
        };

        private static readonly int[][] Presets =
        {
            MainOres(), MapTargets.InGroup(MapTargets.Hardmode), MapTargets.InGroup(MapTargets.Gems),
            MapTargets.InGroup(MapTargets.Life), MainTreasure(), MapTargets.InGroup(MapTargets.Chests), Everything(),
            new int[0]
        };

        private readonly VeinSearch search = new VeinSearch();
        private readonly VeinGroups groups = new VeinGroups();
        private readonly List<Vein> members = new List<Vein>();

        private int[] worth = new int[0];
        private Layer layer;
        private bool stale = true, failed;
        private int ticks;

        /// <summary>
        /// The place under the mouse on the fullscreen map, where there is one.
        /// </summary>
        private Rectangle? spot;

        private Vein nearest;
        private bool hasNearest;
        private int nearestVersion = -1;
        private Point nearestFrom;

        public MapFinder() : base(false, Keys.None)
        {
            Targets.Changed += () => stale = true;

            EnabledChanged += () =>
            {
                stale = true;
                spot = null;

                // Lets go of the memory. Nothing else will be called while it is off.
                if (!Enabled) search.Choose(null, null);
            };
        }

        #region The list

        private static int[] Without(int[] ids, params int[] unwanted)
        {
            return Array.FindAll(ids, id => Array.IndexOf(unwanted, id) < 0);
        }

        private static int[] MainOres()
        {
            return Without(MapTargets.InGroup(MapTargets.Ores), MapTargetID.Silt, MapTargetID.Slush,
                MapTargetID.Obsidian);
        }

        private static int[] MainTreasure()
        {
            return Without(MapTargets.InGroup(MapTargets.Treasure), MapTargetID.Pots, MapTargetID.FakeSword,
                MapTargetID.OtherStatues);
        }

        /// <summary>
        /// All but what is everywhere or worth nothing. Those can still be chosen one by one.
        /// </summary>
        private static int[] Everything()
        {
            var all = MapTargets.All.ConvertAll(target => target.Id).ToArray();

            return Without(all, MapTargetID.Pots, MapTargetID.FakeSword, MapTargetID.Herbs, MapTargetID.Silt,
                MapTargetID.Slush, MapTargetID.Obsidian, MapTargetID.LifeCrystalBoulder);
        }

        public bool Takes(int id)
        {
            return MapTargets.Find(id) != null;
        }

        public string[] PresetNames
        {
            get { return Names; }
        }

        public int Preset
        {
            get { return Array.FindIndex(Presets, preset => new HashSet<int>(preset).SetEquals(Targets.Value)); }
            set { if (value >= 0 && value < Presets.Length) Targets.Value = (int[]) Presets[value].Clone(); }
        }

        #endregion

        #region Searching

        public void OnUpdate()
        {
            if (failed || Main.gameMenu || !Player.active) return;

            AddLayer();

            if (stale) Choose();
            if (!Main.mapFullscreen) spot = null;

            var from = Player.Center.ToTileCoordinates();

            search.Step(search.Complete ? AfterThat : FirstTime, from.X);

            if (++ticks < CheckEvery) return;

            ticks = 0;
            search.CheckAround(from.X, from.Y, CheckDistance);
        }

        private void Choose()
        {
            stale = false;

            var wanted = new HashSet<int>();
            foreach (var id in Targets.Value)
                if (MapTargets.Find(id) != null) wanted.Add(id);

            if (wanted.Count == 0)
            {
                search.Choose(null, null);
                return;
            }

            var largest = 0;
            foreach (var target in MapTargets.All) largest = Math.Max(largest, target.Id);

            var marked = new bool[largest + 1];
            foreach (var id in wanted) marked[id] = true;

            worth = new int[largest + 1];
            foreach (var target in MapTargets.All) worth[target.Id] = target.Worth;

            search.Choose(MapTargets.RulesFor(wanted), marked);
        }

        #endregion

        #region The layer

        private static readonly FieldInfo Layers =
            typeof(MapIconOverlay).GetField("_layers", BindingFlags.Instance | BindingFlags.NonPublic);

        private static List<IMapLayer> GameLayers
        {
            get { return Layers == null ? null : Layers.GetValue(Main.MapIcons) as List<IMapLayer>; }
        }

        /// <summary>
        /// Adds the layer once. The game never makes Main.MapIcons again. It must not be added while it is drawing.
        /// </summary>
        private void AddLayer()
        {
            if (layer != null || Main.MapIcons == null) return;

            layer = new Layer { Owner = this };

            // First, so that pylons, spawn points and pings stay on top, and so do their labels.
            var layers = GameLayers;

            if (layers != null) layers.Insert(0, layer);
            else Main.MapIcons.AddLayer(layer);
        }

        /// <summary>
        /// The loader calls this before it puts a new copy in place of this one.
        /// </summary>
        public void Dispose()
        {
            if (layer == null) return;

            // Enough by itself if it cannot be taken out: without an owner it does nothing.
            layer.Owner = null;

            var layers = GameLayers;
            if (layers != null) layers.Remove(layer);

            layer = null;
            search.Choose(null, null);
        }

        private class Layer : IMapLayer
        {
            public MapFinder Owner;

            public void Draw(ref MapOverlayDrawContext context, ref string text)
            {
                var owner = Owner;
                if (owner == null) return;

                // Nothing catches what a layer throws on the fullscreen map, which would close the game.
                try
                {
                    var label = owner.DrawOnMap(ref context);
                    if (!string.IsNullOrEmpty(label)) text = label;
                }
                catch (Exception ex)
                {
                    Owner = null;
                    owner.failed = true;
                    owner.spot = null;
                    owner.search.Choose(null, null);

                    Main.NewText("\"Localizar no mapa\" deu erro e parou até reiniciar o jogo: " + ex.Message, 230, 130, 130);
                }
            }
        }

        #endregion

        #region Drawing

        /// <summary>
        /// How tiles become pixels on the map being drawn. The context keeps that to itself, so it is measured from
        /// where it would draw two points very far apart.
        /// </summary>
        private struct View
        {
            private const float Far = 100000f;

            public float Scale, DrawScale, X, Y;
            public Rectangle Area;
            public bool IsFullscreen, IsMinimap;

            public View(ref MapOverlayDrawContext context)
            {
                var pixel = TextureAssets.MagicPixel.Value;
                var frame = new SpriteFrame(1, 1);

                var zero = context.GetUnclampedDrawRegion(pixel, Vector2.Zero, frame, 1000f, Alignment.TopLeft);
                var far = context.GetUnclampedDrawRegion(pixel, new Vector2(Far, 0f), frame, 1000f, Alignment.TopLeft);

                X = zero.X;
                Y = zero.Y;
                Scale = (far.X - zero.X) / Far;
                DrawScale = zero.Width / (1000f * pixel.Width);

                IsFullscreen = Main.mapFullscreen;
                IsMinimap = !IsFullscreen && Main.mapStyle == 1;

                Area = IsMinimap
                    ? new Rectangle(Main.miniMapX, Main.miniMapY, Main.miniMapWidth, Main.miniMapHeight)
                    : new Rectangle(0, 0, Main.screenWidth, Main.screenHeight);
            }

            /// <summary>
            /// Where the mouse is in the coordinates of the icons. With the map over the screen the game has the mouse
            /// in the zoomed world but draws the map without zoom, so the context's own answer is wrong there.
            /// </summary>
            public Vector2 Mouse
            {
                get
                {
                    if (IsFullscreen || IsMinimap) return Main.MouseScreen;

                    var centre = new Vector2(Main.screenWidth, Main.screenHeight) / 2f;
                    return centre + (Main.MouseScreen - centre) * Main.GameViewMatrix.RenderZoom.X;
                }
            }
        }

        private string DrawOnMap(ref MapOverlayDrawContext context)
        {
            if (Main.mapFullscreen) spot = null;

            if (!Enabled || Main.gameMenu || stale || search.Found == null) return null;

            var view = new View(ref context);
            if (view.Scale <= 0f || view.DrawScale <= 0f) return null;

            // Smaller when the fullscreen map is so far out that the whole world is a few centimetres wide, which the
            // other two maps already see to. The minimap draws everything at about half its size, too small for ores.
            var factor = view.IsMinimap ? 1.4f : view.IsFullscreen ? MathHelper.Clamp(0.5f + view.Scale * 0.25f, 0.5f, 1f) : 1f;

            groups.Build(search, (view.Area.Left - view.X) / view.Scale, (view.Area.Top - view.Y) / view.Scale,
                (view.Area.Right - view.X) / view.Scale, (view.Area.Bottom - view.Y) / view.Scale,
                IconSize * factor * view.DrawScale / view.Scale, MaxIcons, worth);

            var mouse = view.Mouse;
            var pointed = -1;

            for (var i = 0; i < groups.All.Count; i++)
            {
                var vein = groups.All[i].Vein;

                SpriteFrame frame;
                var texture = Icon(ItemOf(vein), out frame);
                var scale = ScaleOf(frame.GetSourceRectangle(texture)) * factor;
                var place = VeinGroups.MiddleOf(vein);

                var region = context.GetUnclampedDrawRegion(texture, place, frame, scale, Alignment.Center);
                var over = region.Contains((int) mouse.X, (int) mouse.Y) && view.Area.Contains((int) mouse.X, (int) mouse.Y);

                if (over)
                {
                    pointed = i;
                    scale *= 1.25f;
                }

                // The same scale twice: the context would compare with the wrong mouse on one of the maps.
                context.Draw(texture, place, Color.White, frame, scale, scale, Alignment.Center);
            }

            if (pointed >= 0) return Describe(groups.All[pointed], view.IsFullscreen);

            return view.IsFullscreen && groups.All.Count == 0 ? DrawPointer(ref context, factor) : null;
        }

        /// <summary>
        /// Large pictures are made smaller to fit, and small ones stay as they are.
        /// </summary>
        private static float ScaleOf(Rectangle picture)
        {
            return Math.Min(1f, IconSize / Math.Max(1, Math.Max(picture.Width, picture.Height)));
        }

        private static int ItemOf(Vein vein)
        {
            return vein.Item > 0 ? vein.Item : MapTargets.Find(vein.Target).Item;
        }

        /// <summary>
        /// The item with the outline the game gives Treasure Bags on the map, which shows up on any background. It has
        /// to be asked for every time, since the game can throw it away, and the first time it takes a frame to be
        /// ready.
        /// </summary>
        private static Texture2D Icon(int item, out SpriteFrame frame)
        {
            frame = new SpriteFrame(1, 1);

            if (item <= 0 || item >= TextureAssets.Item.Length) item = ItemID.Chest;
            Main.instance.LoadItem(item);

            // All the frames are in one picture, and the outline would go around them all.
            var animation = item < Main.itemAnimations.Length ? Main.itemAnimations[item] : null;

            if (animation != null && animation.FrameCount > 1 && animation.FrameCount < 256)
            {
                frame = new SpriteFrame(1, (byte) animation.FrameCount, 0, (byte) (animation.Frame % animation.FrameCount));
                return TextureAssets.Item[item].Value;
            }

            RenderTarget2D outlined;

            if (Main.ItemMapIconRenderer != null && Main.ItemMapIconRenderer.RequestAndTryGet(item, out outlined) &&
                outlined != null && !outlined.IsDisposed) return outlined;

            return TextureAssets.Item[item].Value;
        }

        /// <summary>
        /// Points to the nearest one, when there is nothing on this part of the fullscreen map.
        /// </summary>
        private string DrawPointer(ref MapOverlayDrawContext context, float factor)
        {
            if (!FindNearest()) return null;

            SpriteFrame frame;
            var texture = Icon(ItemOf(nearest), out frame);
            var scale = ScaleOf(frame.GetSourceRectangle(texture)) * factor;
            var place = VeinGroups.MiddleOf(nearest);

            // Off the screen, the second scale multiplies the third one instead of taking its place.
            bool onScreen;
            var arrow = TextureAssets.Extra[ExtrasID.PylonOffscreenIndicator].Value;
            var result = context.DrawClamped(texture, arrow, place, Color.White, frame, scale, 1.25f, scale,
                Alignment.Center, 30, out onScreen);

            if (!result.IsMouseOver) return null;

            // As the game does with a pylon that is off the screen.
            Main.cancelWormHole = true;

            if (Main.mouseLeft && Main.mouseLeftRelease)
            {
                Main.mouseLeftRelease = false;
                PlayerInput.LockGamepadButtons("MouseLeft");
                Main.PanTargetMapFullscreen = true;
                Main.PanTargetMapFullscreenEnd = place;
            }

            return "Mais perto: " + MapTargets.NameOf(nearest.Target, ItemOf(nearest)) + "\n" + Distance(place) +
                   "\nClique para ver no mapa";
        }

        private bool FindNearest()
        {
            var from = Player.Center.ToTileCoordinates();

            if (nearestVersion == search.Version && Math.Abs(from.X - nearestFrom.X) < 10 &&
                Math.Abs(from.Y - nearestFrom.Y) < 10) return hasNearest;

            nearestVersion = search.Version;
            nearestFrom = from;
            hasNearest = false;

            var closest = long.MaxValue;

            foreach (var veins in search.Found)
            {
                if (veins == null) continue;

                foreach (var vein in veins)
                {
                    long awayX = vein.X - from.X;
                    long awayY = vein.Y - from.Y;
                    var away = awayX * awayX + awayY * awayY;

                    if (away >= closest) continue;

                    closest = away;
                    nearest = vein;
                    hasNearest = true;
                }
            }

            return hasNearest;
        }

        #endregion

        #region The label

        private class Tally
        {
            public string Name;
            public int Count, Tiles, Worth;
            public bool IsObject;

            public override string ToString()
            {
                if (IsObject) return Count == 1 ? Name : Name + " (" + Count + ")";

                return Name + ": " + (Count == 1 ? "" : Count + " veios, ") + (Tiles == 1 ? "1 bloco" : Tiles + " blocos");
            }
        }

        /// <summary>
        /// What is in the spot under the mouse, which can be several things when the map is far out.
        /// </summary>
        private string Describe(VeinGroups.Group group, bool isFullscreen)
        {
            groups.Members(search, group, members);

            var tallies = new Dictionary<string, Tally>();

            foreach (var vein in members)
            {
                var name = MapTargets.NameOf(vein.Target, ItemOf(vein));

                Tally tally;
                if (!tallies.TryGetValue(name, out tally))
                {
                    tally = new Tally { Name = name, IsObject = vein.IsObject };
                    tallies.Add(name, tally);
                }

                // A gem can be both in veins and in piles. Counting blocks makes sense for both.
                tally.IsObject = tally.IsObject && vein.IsObject;
                tally.Count++;
                tally.Tiles += vein.Size;
                tally.Worth = Math.Max(tally.Worth, worth[vein.Target]);
            }

            var sorted = new List<Tally>(tallies.Values);
            sorted.Sort((left, right) => right.Worth.CompareTo(left.Worth));

            var lines = new List<string>();
            for (var i = 0; i < sorted.Count && i < MostLines; i++) lines.Add(sorted[i].ToString());
            if (sorted.Count > MostLines) lines.Add("e mais " + (sorted.Count - MostLines));

            var place = VeinGroups.MiddleOf(group.Vein);
            lines.Add(Distance(place));

            if (isFullscreen && CanGo)
            {
                spot = new Rectangle(group.Vein.X, group.Vein.Y, group.Vein.Wide, group.Vein.High);
                lines.Add("Botão direito: ir até lá");
            }

            return string.Join("\n", lines.ToArray());
        }

        /// <summary>
        /// Whether the full version's travel plugin will do something with the right button, so that the label never
        /// offers it for nothing.

        /// </summary>
        private static bool CanGo
        {
            get
            {
#if LIGHT
                // The light version only shows the way: going there is the player's walk.
                return false;
#else
                // The Full's Legit mode only shows the way too.
                if (TranscendPlugins.Shared.Edition.Legit) return false;

                // The camera has its own use for that button.
                if (CaptureManager.Instance.Active) return false;

                // Compiled apart from this one, it cannot tell what is under the mouse, and would go to the exact spot.
                var teleport = Loader.GetPlugin("Teleport");
                return teleport != null && teleport.Enabled && teleport.GetType().Assembly == typeof(MapFinder).Assembly;
#endif

            }
        }

        private static string Distance(Vector2 place)
        {
            var tiles = (int) Math.Round(Vector2.Distance(Player.Center / 16f, place));
            return tiles == 1 ? "A 1 bloco de você" : "A " + tiles + " blocos de você";
        }

        #endregion

        public bool TryGetSpot(out Rectangle tiles)
        {
            tiles = spot.GetValueOrDefault();
            return Enabled && !failed && Main.mapFullscreen && spot.HasValue;
        }
    }
}
