using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Microsoft.Xna.Framework;
using PluginLoader;
using Terraria;
using Terraria.Graphics.Capture;
using Terraria.UI;
using TranscendPlugins.Shared.Building;
using TranscendPlugins.Shared.UI;

namespace TranscendPlugins
{
#if LIGHT
    [PluginDescription("Marks an area of the world with the mouse, by hand or in a ready shape, and then builds it with " +
                       "the block, platform or wall in your hand, wherever there is room. Switched on from the menu. " +
                       "Drag to mark, click the marked area to go ahead and right click to clear it. On a server " +
                       "other than your own it builds slowly, since one started with secure=1 boots a client that " +
                       "builds fast.")]
#else
    [PluginDescription("Marks an area of the world with the mouse, by hand or in a ready shape, and then builds it with " +
                       "the block, platform or wall in your hand, or breaks what is in it and puts the items in your " +
                       "inventory. Switched on from the menu. Drag to mark, click the marked area to go ahead and " +
                       "right click to clear it. On a server other than your own it builds slowly, since one started " +
                       "with secure=1 boots a client that builds fast. FastOnline turns that off.")]
#endif
    public class EasyBuild : PluginBase, IPluginPreUpdate, IPluginUpdate, IPluginPlayerPreUpdate, IPluginPlayerUpdate,
        IPluginPlaySound, IPluginDrawUI, IAreaTool
    {
        private const int LongestGap = 50;
        private const int ThickestLine = 20;

        [SettingDescription("The shape that is marked.")]
        private static readonly Setting<AreaShape> Shape = AreaShape.Rectangle;

        [SettingDescription("Whether the shape is full, rather than only its outline.")]
        private static readonly Setting<bool> Full = true;

        [SettingRange(1, ThickestLine)]
        [SettingDescription("How many blocks thick outlines, lines, steps, floors and freehand strokes are.")]
        private static readonly Setting<int> Thickness = 1;

        [SettingRange(1, LongestGap)]
        [SettingDescription("How many free blocks there are from one floor to the next.")]
        private static readonly Setting<int> GapHeight = 5;

        [SettingRange(1, LongestGap)]
        [SettingDescription("About how many free blocks there are from one wall to the next.")]
        private static readonly Setting<int> GapWidth = 10;

#if !LIGHT
        [SettingDescription("Whether building swaps the blocks or walls that are already there.")]
        private static readonly Setting<bool> Replace = false;

#endif
        [SettingDescription("Whether the corners that stick out of slanted and round shapes are cut.")]
        private static readonly Setting<bool> SmoothCorners = false;

        [SettingDescription("Whether the opposite of the shape is marked: what is inside it, between floors, inside " +
                            "rooms, the other squares.")]
        private static readonly Setting<bool> Inverted = false;

#if !LIGHT
        [SettingDescription("Whether only what is made of the same as the block where the drag began is broken.")]
        private static readonly Setting<bool> SameMaterial = false;

        [SettingDescription("Whether swapping only changes the protected base's blocks or walls, for what is held.")]
        private static readonly Setting<bool> OnlyBase = false;

#endif

#if !LIGHT
        [SettingDescription("What is broken: blocks, walls or both.")]
        private static readonly Setting<BreakTarget> Target = BreakTarget.Blocks;

        [SettingDescription("Whether furniture and other objects are broken along with the blocks. Wires never are.")]
        private static readonly Setting<bool> Objects = true;

        [SettingDescription("Whether the Dungeon, the Temple, hives, signs, tombstones, sensors and blocks that hold " +
                            "back lava are broken too.")]
        private static readonly Setting<bool> Special = false;

        [SettingDescription("Whether only what is the same as the item in your hand is broken.")]
        private static readonly Setting<bool> OnlyHeld = false;

        [SettingDescription("Whether what is broken or swapped goes into your inventory. Off, it is thrown away.")]
        private static readonly Setting<bool> KeepItems = true;

#endif
        [SettingDescription("Whether it goes ahead as soon as the mouse button is let go.")]
        private static readonly Setting<bool> OnRelease = false;

#if !LIGHT
        [SettingDescription("Builds fast on this server. One started with secure=1 boots you for it. It goes back off " +
                            "in the next world.")]
        private static readonly Setting<bool> FastOnline = false;

#endif
        [SettingDescription("Goes ahead with the marked area.")]
        private readonly HotkeySetting GoAhead = new Hotkey();

        [SettingDescription("Takes back what was last built.")]
        private readonly HotkeySetting TakeBack = new Hotkey();

#if !LIGHT
        private const string NothingHeld = "Segure o bloco ou a parede que quer quebrar.";

        private static readonly string[] works = { "Construir", "Quebrar" };
        private static readonly string[] targets = { "Blocos", "Paredes", "Os dois" };
        private static readonly Color breakColor = new Color(255, 104, 84);

#endif
        private static readonly string[] fillings = { "Cheio", "Só a borda" };
        private static readonly string[] stairFillings = { "Cheia", "Só os degraus" };

        /// <summary>
        /// The name of each shape, in the order they are numbered. Their icons go by the names in the code.
        /// </summary>
        private static readonly string[] shapeNames =
        {
            "Livre", "Balde", "Retângulo", "Quadrado", "Círculo", "Oval", "Arco", "Triângulo", "Losango", "Linha",
            "Escada", "Andares", "Quartos", "Xadrez"
        };

        private static readonly Color blockColor = new Color(96, 232, 128);
        private static readonly Color wallColor = new Color(190, 140, 255);
        private static readonly Color keptColor = new Color(255, 206, 84);

        private readonly AreaKit kit = new AreaKit();

        /// <summary>
        /// Draws what is marked in the world, under the interface.
        /// </summary>
        private readonly GameInterfaceLayer layer;

        /// <summary>
        /// What was clicked while drawing, to be done in the next update.
        /// </summary>
        private readonly Queue<Action> clicked = new Queue<Action>();

        private AreaWork work;

        /// <summary>
        /// What is being built or broken, or null when nothing is.
        /// </summary>
        private AreaJob job;

        /// <summary>
        /// When that last began or ended. The button for it turns into another one, which the second click of a
        /// double click must not press.
        /// </summary>
        private uint changedAt;

        private bool IsSettled
        {
            get { return Main.GameUpdateCount - changedAt > 30; }
        }

        /// <summary>
        /// How long falling does not hurt after blocks have been taken away, in updates, and until when that is.
        /// </summary>
        private const int SoftTime = 600;
        private uint softUntil;

        /// <summary>
        /// What was last built, for as long as it can still be taken back.
        /// </summary>
        private BuildJob built;

        /// <summary>
        /// The world that everything here is about. The game makes a new one of these every time one is entered.
        /// </summary>
        private WorldSections world;

        private bool reported;

        public EasyBuild()
        {
            layer = new LegacyGameInterfaceLayer("Zenite: Area", DrawLayer, InterfaceScaleType.Game);

            GoAhead.Value.Action = () => Try(Begin);
            TakeBack.Value.Action = () => Try(Undo);

            EnabledChanged += () => { if (!Enabled) Reset(); };
        }

        /// <summary>
        /// Whether the Legit's rules hold: in the Legit, and in the Full's Legit mode, the tool only builds.
        /// </summary>
        private static bool Legit
        {
            get { return TranscendPlugins.Shared.Edition.Legit; }
        }

        public AreaWork Work
        {
            get { return Enabled ? work : AreaWork.None; }
            set
            {
#if !LIGHT
                if (value == AreaWork.Break && Legit) value = AreaWork.None;
#endif
                if (value == work) return;

                work = value;
                message = null;

                if (value != AreaWork.None) return;

                Stop();
                Clear();
            }
        }

        /// <summary>
        /// Whether the tool is in the player's hands, with nothing over the world that the mouse is for.
        /// </summary>
        private bool IsReady
        {
            get
            {
                return Work != AreaWork.None && !Main.gameMenu && !Main.gamePaused && !Main.hideUI &&
                       !Main.mapFullscreen && !Main.playerInventory && !Main.ingameOptionsWindow && !Main.inFancyUI &&
                       !Main.editSign && !Main.editChest && !Main.drawingPlayerChat && !Panel.IsShown &&
                       !CaptureManager.Instance.Active &&
                       !Player.dead && !Player.ghost && Player.spectating < 0 && Player.talkNPC < 0 && Player.sign < 0;
            }
        }

        /// <summary>
        /// Runs part of the tool, putting it away if something goes wrong. The plugin loader would otherwise switch
        /// it off until the game was restarted, and the game would stop drawing the rest of its interface.
        /// </summary>
        private void Try(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                Reset();

                if (reported) return;
                reported = true;

                File.AppendAllText("ZeniteMenu.log", DateTime.Now.ToString("s") + " " + ex + Environment.NewLine);
                Main.NewText("A ferramenta de área teve um erro e foi fechada. Detalhes em ZeniteMenu.log, na pasta do jogo.",
                    230, 130, 130);
            }
        }

        private void Reset()
        {
            work = AreaWork.None;
            job = null;
            built = null;
            message = null;
            softUntil = 0;

            Clear();
            clicked.Clear();
        }

        #region Hooks

        public void OnPreUpdate()
        {
            Try(() =>
            {
                if (!ReferenceEquals(world, Main.sectionManager))
                {
                    world = Main.sectionManager;
                    Reset();
#if !LIGHT

                    // It was only ever about the server that has just been left.
                    FastOnline.Value = false;
#endif
                }

                if (!IsReady || !FocusHelper.AllowInputProcessing) ForgetMouse();

                AddLayer();
                ReadHeld();

                while (clicked.Count > 0) clicked.Dequeue()();

                if (messageTicks > 0 && --messageTicks == 0) message = null;
            });
        }

        /// <summary>
        /// Adds the drawing layer just above the game's own ruler. The game sets its layers up once, when it first
        /// draws a world.
        /// </summary>
        private void AddLayer()
        {
            var layers = Main.instance._gameInterfaceLayers;
            if (layers == null || layers.Contains(layer)) return;

            var ruler = layers.FindIndex(found => found.Name == "Vanilla: Ruler");
            if (ruler >= 0) layers.Insert(ruler + 1, layer);
        }

        /// <summary>
        /// Keeps the left button from using the item in the player's hand. The right button is left alone until there
        /// is something for it to clear, so that doors and chests still open.
        /// </summary>
        public void OnPlayerPreUpdate(Player player)
        {
            if (player.whoAmI == Main.myPlayer && IsReady) player.delayUseItem = true;
        }

        /// <summary>
        /// Picks up what a server has dropped, which can go on for a while after everything else is done.
        /// </summary>
        public void OnPlayerUpdate(Player player)
        {
            if (Main.netMode != 1 || player.whoAmI != Main.myPlayer) return;

            Try(() =>
            {
                kit.Limit.Update(player);
                kit.Quietly(() => kit.Drops.Collect(player));
            });
        }

        public void OnUpdate()
        {
            Try(() =>
            {
                if (Work != AreaWork.None)
                {
                    available = held == null ? 0 : Materials.Count(Player, held.Material);
                    if (work == AreaWork.Build && Shape == AreaShape.Stairs && !dragging &&
                        HoldsPlatform != madeForPlatforms) Remake();

                    Preview();
                }

                // The floor can be gone all at once, which it never is by hand, so falling in is not to hurt. A small
                // area is done in a few updates, so this goes on for a while after that.
                if (job != null && job.RemovesBlocks) softUntil = Main.GameUpdateCount + SoftTime;
                if (Main.GameUpdateCount < softUntil) Player.fallStart = (int) (Player.position.Y / 16f);
#if !LIGHT

                kit.Limit.Unlimited = FastOnline && !Legit;

                // Read for each block, so a job already going follows the switch.
                kit.Drops.Keep = KeepItems;
#endif

                if (job == null) return;

                job.Step(Player);

                if (job.IsOver) Finish();
            });
        }

        public bool OnPlaySound(int type, int x, int y, int style)
        {
            return kit.StopsSound();
        }

        private bool DrawLayer()
        {
            Try(() =>
            {
                hovered = Main.MouseWorld.ToTileCoordinates();

                // Only its outline, for an area that is no longer the one that is marked.
                if (job != null && !ReferenceEquals(job.Area, marked))
                    AreaOverlay.Draw(job.Area, keptColor, keptColor, (x, y) => Outlook.Nothing);

                if (!IsReady) return;

                var color = WorkColor;

                if (marked != null && preview != null) AreaOverlay.Draw(marked, color, keptColor, preview.Look);

                if (OnRelease || !IsOnMarked(hovered))
                    AreaOverlay.Draw(Pointer(), color, color, (x, y) => Outlook.Changes);
            });

            return true;
        }

        public void OnDrawUI()
        {
            Try(() =>
            {
                if (!IsReady)
                {
                    ForgetMouse();
                    return;
                }

                Gui.BeginFrame("construir");
                DrawBar();
                DrawSize();
                Gui.EndFrame();

                // Without the focus the game takes every button for released, which is not letting go of one.
                if (FocusHelper.AllowInputProcessing) ReadMouse();
                else ForgetMouse();
            });
        }

        #endregion

        #region The item

        /// <summary>
        /// What the player's item builds with, or null and the reason why it is of no use.
        /// </summary>
        private Piece held;
        private string heldRefusal;
        private int heldType = -1;

        private int available;

        private void ReadHeld()
        {
            var item = Player.HeldItem;
            if (item.type == heldType) return;

            heldType = item.type;
            held = Piece.Read(item, out heldRefusal);
        }

        private bool HoldsPlatform
        {
            get { return work == AreaWork.Build && held != null && held.IsPlatform; }
        }

        private Color WorkColor
        {
            get
            {
#if !LIGHT
                if (work == AreaWork.Break) return breakColor;

#endif
                return held != null && held.IsWall ? wallColor : blockColor;
            }
        }

        #endregion

        #region Marking

        /// <summary>
        /// The block under the mouse when the world was last drawn.
        /// </summary>
        private Point hovered;

        /// <summary>
        /// What is marked, or null when nothing is.
        /// </summary>
        private Area marked;

        /// <summary>
        /// What was last built or broken, or is being.
        /// </summary>
        private Area worked;

        /// <summary>
        /// The corners it was dragged between, for a shape that is made from them.
        /// </summary>
        private Point from;
        private Point to;

        private bool dragging;

        /// <summary>
        /// Whether the mouse has been on more than one block since the button went down. Until it has, the player may
        /// only be clicking.
        /// </summary>
        private bool moved;

        /// <summary>
        /// Whether the button went down on something that was already marked.
        /// </summary>
        private bool beganInside;

        private Point began;
        private Point last;

        private Point pressedAt;
        private readonly Stopwatch sincePress = new Stopwatch();

        private bool leftWasDown;
        private bool rightWasDown;

        /// <summary>
        /// Whether the right button is still down after clearing what was marked.
        /// </summary>
        private bool clearing;

        /// <summary>
        /// Whether what is marked was made for platforms, which are only any good for stairs as steps.
        /// </summary>
        private bool madeForPlatforms;

        /// <summary>
        /// Platforms only make stairs as a single row of steps.
        /// </summary>
        private bool IsPlatformStairs
        {
            get { return Shape == AreaShape.Stairs && HoldsPlatform; }
        }

        private AreaStyle Style
        {
            get
            {
                return new AreaStyle
                {
                    Full = Full && !IsPlatformStairs,
                    Thickness = IsPlatformStairs ? 1 : Math.Max(1, Thickness.Value),
                    GapHeight = Math.Max(1, GapHeight.Value),
                    GapWidth = Math.Max(1, GapWidth.Value),
                    Inverted = Inverted && !IsPlatformStairs
                };
            }
        }

        /// <summary>
        /// Whether a shape is made from the corners it is dragged between.
        /// </summary>
        private static bool HasCorners(AreaShape shape)
        {
            return shape != AreaShape.Free && shape != AreaShape.Bucket;
        }

        /// <summary>
        /// Follows the mouse. Called once everything else that could be under it has been drawn.
        /// </summary>
        private void ReadMouse()
        {
            var left = Main.mouseLeft;
            var right = Main.mouseRight;

            // The buttons are read even when the mouse is on another window, or on this one's title.
            var free = !Player.mouseInterface && Main.mouseX >= 0 && Main.mouseX < Main.screenWidth &&
                       Main.mouseY >= 0 && Main.mouseY < Main.screenHeight;

            if (dragging && right && !rightWasDown)
            {
                Clear();
                clearing = true;
            }
            else if (dragging)
            {
                if (left) Drag(hovered);
                else Drop();
            }
            else if (free && left && !leftWasDown)
            {
                dragging = true;
                moved = false;
                beganInside = !OnRelease && IsOnMarked(hovered);
                began = last = hovered;
                pressedAt = new Point(Main.mouseX, Main.mouseY);
                sincePress.Restart();

                if (Shape == AreaShape.Free && !beganInside) Paint(hovered, hovered);
            }
            else if (free && right && !rightWasDown && marked != null)
            {
                Clear();
                clearing = true;
            }

            clearing = clearing && right;
            leftWasDown = left;
            rightWasDown = right;

            // Keeps the right button from also opening whatever is behind what it clears.
            if (dragging || clearing || marked != null) Player.mouseInterface = true;

            // The hotbar, which has been drawn by now, picks whatever the mouse passes over with the button held.
            if (dragging) Player.changeItem = -1;
        }

        /// <summary>
        /// Whether a block is part of what is marked, or of the hollow inside of a shape that was dragged.
        /// </summary>
        private bool IsOnMarked(Point block)
        {
            return marked != null && (HasCorners(Shape)
                ? marked.IsInBox(block.X, block.Y)
                : marked.Contains(block.X, block.Y));
        }

        /// <summary>
        /// Whatever is down now was not pressed for the tool. Nothing here is drawn while the map, the camera or the
        /// options are open, so this cannot be left to the drawing.
        /// </summary>
        private void ForgetMouse()
        {
            dragging = false;
            clearing = false;
            leftWasDown = true;
            rightWasDown = true;
        }

        /// <summary>
        /// A click is short and hardly moves the mouse on the screen, even if the world moves under it.
        /// </summary>
        private bool IsOnlyClick
        {
            get
            {
                return !moved && sincePress.ElapsedMilliseconds < 400 &&
                       Math.Abs(Main.mouseX - pressedAt.X) < 10 && Math.Abs(Main.mouseY - pressedAt.Y) < 10;
            }
        }

        private void Drag(Point block)
        {
            if (block == last || IsOnlyClick) return;

            moved = true;

            if (Shape == AreaShape.Free) Paint(last, block);
            else if (HasCorners(Shape)) Mark(began, block);

            last = block;
        }

        private void Drop()
        {
            dragging = false;

            if (!moved && beganInside)
            {
                if (IsSettled) clicked.Enqueue(Begin);
                return;
            }

            if (Shape == AreaShape.Bucket)
            {
                if (!Spread(began)) return;
            }
            else if (HasCorners(Shape) && !moved) Mark(began, began);

            if (OnRelease && marked != null) clicked.Enqueue(Begin);
        }

        private void Mark(Point first, Point second)
        {
            from = first;
            to = second;
            madeForPlatforms = HoldsPlatform;
            marked = AreaShapes.Make(Shape, from, to, Style);
#if !LIGHT
            if (UsesSameMaterial) marked = OnlyLike(marked, from);
            if (SwapsBase) marked = OnlyBaseIn(marked);
#endif

            Preview();
        }

#if !LIGHT
        /// <summary>
        /// Whether only what is like the first block is worked on: when swapping, or breaking.
        /// </summary>
        private bool UsesSameMaterial
        {
            get { return SameMaterial && work == AreaWork.Break; }
        }

        /// <summary>
        /// Whether building swaps only the protected base: its blocks for the block held, or its walls for the wall.
        /// </summary>
        private bool SwapsBase
        {
            get { return OnlyBase && Replace && !Legit && work == AreaWork.Build; }
        }

        /// <summary>
        /// The protected blocks of an area that have what the held item would swap: a wall, or a solid block or a
        /// platform. Furniture and empty spots are left as they are.
        /// </summary>
        private Area OnlyBaseIn(Area area)
        {
            var walls = held != null && held.IsWall;
            var kept = new Area(area.Left, area.Top, area.Width, area.Height);

            foreach (var block in area.All())
            {
                if (!AreaBlocks.IsKnown(block.X, block.Y) || !Shared.Storage.Guard.IsInside(block.X, block.Y)) continue;

                var tile = Main.tile[block.X, block.Y];
                if (tile == null) continue;

                var has = walls
                    ? tile.wall > 0
                    : tile.active() && (Main.tileSolid[tile.type] && !Main.tileSolidTop[tile.type] || Terraria.ID.TileID.Sets.Platforms[tile.type]);
                if (has) kept.Add(block.X, block.Y);
            }

            return kept;
        }

        /// <summary>
        /// Whether a block is made of what is worked on: the wall when walls are, the block otherwise, or nothing.
        /// </summary>
        private int MaterialAt(int x, int y)
        {
            if (!WorldGen.InWorld(x, y)) return int.MinValue;

            var tile = Main.tile[x, y];
            if (tile == null) return int.MinValue;

            var walls = work == AreaWork.Build ? held != null && held.IsWall : WantedTarget == BreakTarget.Walls;
            if (walls) return tile.wall;

            return tile.active() ? tile.type : -1;
        }

        /// <summary>
        /// Keeps only the blocks made of the same as the one where the drag began: swapping or breaking one material
        /// and leaving everything else as it is.
        /// </summary>
        private Area OnlyLike(Area area, Point first)
        {
            var wanted = MaterialAt(first.X, first.Y);
            var kept = new Area(area.Left, area.Top, area.Width, area.Height);

            foreach (var block in area.All())
                if (AreaBlocks.IsKnown(block.X, block.Y) && MaterialAt(block.X, block.Y) == wanted) kept.Add(block.X, block.Y);

            return kept;
        }

#endif
        private void Paint(Point first, Point second)
        {
            // Painting more would change the area that is being worked on, so it begins another one.
            if (marked == null || ReferenceEquals(marked, worked)) marked = Area.Around(first);

            AreaShapes.Walk(first, second, block => AreaShapes.Stamp(marked, block, Style.Thickness));

            if (!marked.IsInBox(second.X, second.Y))
                Say("Aqui já é longe demais de onde você começou a pintar. Faça essa parte primeiro.", true);

            Preview();
        }

        private bool Spread(Point start)
        {
            string problem;
#if LIGHT
            var spread = AreaBucket.Spread(start, out problem);
#else
            var spread = AreaBucket.Spread(start, work, WantedTarget, out problem);
#endif

            if (problem != null) Say(problem, true);
            if (spread == null) return false;

            marked = spread;
            Preview();

            return true;
        }

        private void Clear()
        {
            marked = worked = null;
            preview = null;
            dragging = false;
        }

        /// <summary>
        /// Makes what is marked again after something about the shape has changed. What was painted by hand, or
        /// spread from a click, has no corners to make it from.
        /// </summary>
        private void Remake()
        {
            if (marked != null && HasCorners(Shape)) Mark(from, to);
        }

        private void Use(AreaShape shape)
        {
            if (shape == Shape) return;

            var keep = HasCorners(Shape) && HasCorners(shape);

            Shape.Value = shape;

            if (keep) Remake();
            else Clear();
        }

        /// <summary>
        /// What the next click would mark.
        /// </summary>
        private Area Pointer()
        {
            var size = Shape == AreaShape.Free ? Style.Thickness : 1;
            var pointer = new Area(hovered.X - size, hovered.Y - size, size * 2 + 1, size * 2 + 1);

            AreaShapes.Stamp(pointer, hovered, size);
            return pointer;
        }

        #endregion

        #region The preview

        /// <summary>
        /// How long to look at what is marked in one update, in milliseconds.
        /// </summary>
        private const double LookTime = 1;

        /// <summary>
        /// Everything that what would happen to a block depends on, besides the world.
        /// </summary>
        private struct Question
        {
            public AreaWork Work;
            public Piece Piece;
#if LIGHT

            public bool IsSameAs(Question other)
            {
                return Work == other.Work && ReferenceEquals(Piece, other.Piece);
            }
#else
            public bool Replace;
            public BreakTarget Target;
            public bool Objects;
            public bool Special;
            public bool OnlyHeld;

            public bool IsSameAs(Question other)
            {
                return Work == other.Work && ReferenceEquals(Piece, other.Piece) && Replace == other.Replace &&
                       Target == other.Target && Objects == other.Objects && Special == other.Special &&
                       OnlyHeld == other.OnlyHeld;
            }
#endif
        }

        private AreaPreview preview;
        private Question asked;

        private Question Asking
        {
            get
            {
#if LIGHT
                return new Question { Work = work, Piece = held };
#else
                return new Question
                {
                    Work = work, Piece = work == AreaWork.Build || OnlyHeld ? held : null, Replace = Replace && !Legit,
                    Target = Target, Objects = Objects, Special = Special, OnlyHeld = OnlyHeld
                };
#endif
            }
        }

        /// <summary>
        /// Goes on finding out what would happen to what is marked.
        /// </summary>
        private void Preview()
        {
            if (marked == null)
            {
                preview = null;
                return;
            }

            var question = Asking;
            var same = question.IsSameAs(asked);

            if (preview == null || !same || !ReferenceEquals(preview.Area, marked))
                preview = new AreaPreview(marked, same ? preview : null);

            asked = question;
            preview.Update(Looker(), LookTime);
        }

        /// <summary>
        /// Makes what tells what would happen to a block if the player went ahead now.
        /// </summary>
        private Func<int, int, Outlook> Looker()
        {
#if LIGHT
            const bool replace = false;
#else
            if (work == AreaWork.Break) return BreakLooker();

            var replace = Replace.Value && !Legit;
#endif
            if (held == null) return (x, y) => Outlook.Changes;

            var player = Player;
            var piece = held;

            return (x, y) => Placing.Look(player, piece, x, y, replace);
        }

#if !LIGHT
        private Func<int, int, Outlook> BreakLooker()
        {
            if (OnlyHeld && held == null) return (x, y) => Outlook.Nothing;

            var choice = Choice;
            var area = marked;

            return (x, y) =>
            {
                var outlook = BreakRules.Look(x, y, choice);

                // What a marked tree keeps goes right after the tree.
                return outlook == Outlook.Kept && area != null && area.Contains(x, y - 1) &&
                       BreakRules.IsUnderTree(x, y) && BreakRules.Look(x, y - 1, choice) == Outlook.Changes
                    ? Outlook.Changes
                    : outlook;
            };
        }

        /// <summary>
        /// Blocks or walls, which the item already says when only what is the same as it is wanted.
        /// </summary>
        private BreakTarget WantedTarget
        {
            get
            {
                return !OnlyHeld || held == null ? Target.Value : held.IsWall ? BreakTarget.Walls : BreakTarget.Blocks;
            }
        }

        private BreakChoice Choice
        {
            get
            {
                return new BreakChoice
                {
                    Target = WantedTarget, Objects = Objects, Special = Special, Only = OnlyHeld ? held : null
                };
            }
        }
#endif

        #endregion

        #region Building and breaking

        private void Begin()
        {
            if (!IsReady) return;

            if (marked == null || marked.Count == 0)
            {
                Say("Marque uma área primeiro.", true);
                return;
            }

            if (job != null)
            {
                Say("Espere terminar ou aperte Parar.", true);
                return;
            }

#if LIGHT
            if (held == null)
            {
                Say(heldRefusal, true);
                return;
            }

            job = new BuildJob(marked, kit, preview != null && preview.IsComplete ? preview.Changes : 0, held, false,
                Corners);
#else
            if (held == null && (work == AreaWork.Build || OnlyHeld))
            {
                Say(work == AreaWork.Build ? heldRefusal : NothingHeld, true);
                return;
            }

            // Breaking both counts more than one thing for some places, so how much there is to do is not known.
            var isKnown = preview != null && preview.IsComplete &&
                          (work == AreaWork.Build || WantedTarget != BreakTarget.Both);
            var total = isKnown ? preview.Changes : 0;

            if (work == AreaWork.Build && SwapsBase && Shared.Storage.Guard.Count == 0)
            {
                Say("Marque a base primeiro, em Construir > Proteção da base.", true);
                return;
            }

            if (work == AreaWork.Build) job = new BuildJob(marked, kit, total, held, Replace, Corners, SwapsBase);
            else job = new BreakJob(marked, kit, total, Choice);
#endif

            worked = marked;
            changedAt = Main.GameUpdateCount;
            message = null;
        }

        private CornerCut Corners
        {
            get
            {
                if (Shape == AreaShape.Stairs && held.IsPlatform)
                    return (to.X > from.X) == (to.Y < from.Y) ? CornerCut.StepsToRight : CornerCut.StepsToLeft;

                return SmoothCorners && AreaShapes.HasSlants(Shape) ? CornerCut.Edges : CornerCut.None;
            }
        }

        private void Undo()
        {
            if (job != null || built == null || !IsReady) return;

            job = new UndoJob(built, kit);
            changedAt = Main.GameUpdateCount;
            message = null;
        }

        private void Stop()
        {
            if (job == null) return;

            job.Stop();
            Finish();
        }

        private void Finish()
        {
            var ending = job.Ending;

            if (ending != null)
            {
                Say(ending, job.HadTrouble);
                if (!IsReady) Panel.Tell(ending, job.HadTrouble);
            }

            // One that changed nothing leaves what there was to take back. What has been taken back is no longer in
            // the list, so whatever was left when it stopped can still be. Swaps are never there.
            var build = job as BuildJob;

            if (build != null && build.Done > 0) built = build;
            if (built != null && built.Built.Count == 0) built = null;

            // What was painted by hand stays only if it was not all done, to go on with it.
            if (Shape == AreaShape.Free && ReferenceEquals(job.Area, marked) && !job.HadTrouble && !job.WasStopped) Clear();

            job = null;
            changedAt = Main.GameUpdateCount;
        }

        #endregion

        #region The bar

        private const int BarWidth = 860;
        private const int BarBottom = 24;
        private const int BarBottomWithBoss = 92;
        private const int BarInset = 16;
        private const int RowGap = 10;
        private const int Cell = 30;
        private const int CellGap = 3;
        private const int OptionHeight = 38;
        private const int ButtonHeight = 32;

        private string message;
        private bool messageIsProblem;
        private int messageTicks;

        private void Say(string text, bool problem = false)
        {
            message = text;
            messageIsProblem = problem;
            messageTicks = 300;
        }

        /// <summary>
        /// Puts things side by side, going on to another row when there is no room left in one.
        /// </summary>
        private sealed class Flow
        {
            private const int Gap = 16;

            private readonly int left;
            private readonly int right;
            private int x;
            private int y;
            private int rowHeight;

            public Flow(int left, int right, int y)
            {
                this.left = left;
                this.right = right;
                this.y = y;

                x = left;
            }

            public int Bottom
            {
                get { return y + rowHeight; }
            }

            public Rectangle Next(int width, int height)
            {
                if (x > left && x + width > right)
                {
                    x = left;
                    y = Bottom + RowGap;
                    rowHeight = 0;
                }

                var place = new Rectangle(x, y, width, height);

                x += width + Gap;
                rowHeight = Math.Max(rowHeight, height);

                return place;
            }
        }

        /// <summary>
        /// Whether the game may be showing the life of a boss, near the bottom of the screen.
        /// </summary>
        private static bool HasBoss()
        {
            if (Main.HealthBarDrawSettings == 0) return false;

            for (var i = 0; i < Main.maxNPCs; i++)
                if (Main.npc[i].active && Main.npc[i].GetBossHeadTextureIndex() >= 0) return true;

            return false;
        }

        private void DrawBar()
        {
            var width = Math.Min(BarWidth, Main.screenWidth - 40);
            var height = PlaceBar(new Rectangle(0, 0, width, 0), false);
            var bottom = HasBoss() ? BarBottomWithBoss : BarBottom;
            var bar = new Rectangle((Main.screenWidth - width) / 2, Main.screenHeight - bottom - height, width, height);

            // With the Zênite's HUD, above its hotbar and the held item's name over it, not on them: the bar's sides and
            // the ammo and coins beside it showed around this one.
            var hotbar = Shared.UI.Game.GameHud.HotbarArea;
            if (Shared.UI.Game.GameHud.On && hotbar.Width > 0 && !Main.playerInventory && bar.Bottom > hotbar.Y - 52)
                bar.Y = Math.Max(10, hotbar.Y - 52 - height);

            if (Gui.Zenite)
            {
                // The look of the Zênite's game screens: a dark rounded panel with a gold line along the top.
                Shared.UI.Game.Paint.Shine(bar, new Color(110, 70, 200) * 0.3f, 14);
                // Solid, so the hotbar and the held item's name under it do not show through.
                Shared.UI.Game.Paint.Panel(bar, 1f);
            }
            else Gui.Notched(bar, Theme.Now.Back);

            if (Gui.Contains(bar))
            {
                Player.mouseInterface = true;

                // The game has already picked the name of whatever is under the mouse out in the world, and draws it
                // after this.
                Main.HoverItem = new Item();
                Main.hoverItemName = "";
                Main.instance.MouseText(null, 0, 0);
            }

            PlaceBar(bar, true);
        }

        /// <summary>
        /// Works out how tall the bar is at a width, and draws it if asked to.
        /// </summary>
        private int PlaceBar(Rectangle area, bool draw)
        {
            var left = area.X + BarInset;
            var right = area.Right - BarInset;

            var y = PlaceShapes(left, right, area.Y + BarInset, draw) + RowGap;
            y = PlaceOptions(left, right, y, draw) + RowGap;
            y = PlaceStatus(left, right, y, draw);

            return y + BarInset - area.Y;
        }

        private int PlaceShapes(int left, int right, int y, bool draw)
        {
            const int gap = 14;

            var close = new Rectangle(right - Cell, y, Cell, Cell);
#if LIGHT
            var x = left;
#else
            var tabs = new Rectangle(left, y, Legit ? 0 : Gui.ChipsWidth(works), Cell);
            var x = Legit ? left : tabs.Right + gap;
#endif

            if (draw)
            {
#if !LIGHT
                if (!Legit)
                {
                    int height;
                    var picked = Gui.Chips(new Rectangle(tabs.X, tabs.Y + (Cell - Gui.ChipHeight) / 2, tabs.Width + 1,
                        Gui.ChipHeight), works, work == AreaWork.Build ? 0 : 1, out height);

                    if (picked >= 0) clicked.Enqueue(() => Work = picked == 0 ? AreaWork.Build : AreaWork.Break);
                }

#endif
                var pointed = Gui.Hover(close);
                PixelIcons.Draw("cross", close, 2, pointed ? Theme.Now.Accent : Theme.Now.Dim);

                if (pointed) Gui.Tooltip("Fechar a ferramenta");
                if (Gui.Click(close)) clicked.Enqueue(() => Work = AreaWork.None);
            }

            // They go on rows of their own when there is no room for all of them beside the rest.
            var count = shapeNames.Length;
            var columns = (close.X - gap - x + CellGap) / (Cell + CellGap);

            if (columns < count)
            {
                x = left;
                y += Cell + CellGap;
                columns = Math.Max(1, (right - left + CellGap) / (Cell + CellGap));
            }

            if (draw)
            {
                for (var i = 0; i < count; i++)
                    DrawShape((AreaShape) i, new Rectangle(x + i % columns * (Cell + CellGap),
                        y + i / columns * (Cell + CellGap), Cell, Cell));
            }

            return y + (count + columns - 1) / columns * (Cell + CellGap) - CellGap;
        }

        private void DrawShape(AreaShape shape, Rectangle area)
        {
            var on = Shape == shape;
            var pointed = Gui.Hover(area);

            if (Gui.Zenite)
            {
                Shared.UI.Game.Paint.Box(area, on ? new Color(70, 46, 120) : pointed ? Shared.UI.Game.Paint.Raised : new Color(30, 22, 56),
                    on ? Shared.UI.Game.Paint.Gold : pointed ? Shared.UI.Game.Paint.Edge : new Color(70, 54, 118), 10);
                PixelIcons.Draw(shape.ToString().ToLowerInvariant(), area, 2, on ? Shared.UI.Game.Paint.Gold : Shared.UI.Game.Paint.Soft);
            }
            else
            {
                Gui.Fill(area, on ? Theme.Now.Accent : (pointed ? Theme.Now.Raised : Theme.Now.Control));
                Gui.Border(area, on || pointed ? Theme.Now.Accent : Theme.Now.Line);
                PixelIcons.Draw(shape.ToString().ToLowerInvariant(), area, 2, on ? Theme.Now.OnAccent : Theme.Now.Text);
            }

            if (pointed) Gui.Tooltip(shapeNames[(int) shape] + "\n" + Hint(shape));
            if (Gui.Click(area)) clicked.Enqueue(() => Use(shape));
        }

        private int PlaceOptions(int left, int right, int y, bool draw)
        {
            var flow = new Flow(left, right, y);
            var shape = Shape.Value;

            if (AreaShapes.HasOutline(shape) && !IsPlatformStairs)
                PlaceChoice(flow, shape == AreaShape.Stairs ? stairFillings : fillings, Full ? 0 : 1, picked =>
                {
                    Full.Value = picked == 0;
                    Remake();
                }, draw);

            if (AreaShapes.HasThickness(shape, Full, Inverted) && !IsPlatformStairs)
                PlaceNumber(flow, shape == AreaShape.Free ? "Tamanho do pincel" : "Grossura", Thickness, ThickestLine, draw);

            if (shape == AreaShape.Floors || shape == AreaShape.Rooms)
                PlaceNumber(flow, "Altura livre", GapHeight, LongestGap, draw);

            if (shape == AreaShape.Rooms) PlaceNumber(flow, "Largura livre", GapWidth, LongestGap, draw);

            if (AreaShapes.CanInvert(shape, Full) && !IsPlatformStairs)
                PlaceFlag(flow, "Invertido",
                    "Marca o contrário da forma: o miolo dentro da borda, o vão entre os andares, o dentro dos quartos, " +
                    "as outras casas do xadrez e o espaço acima da escada.", Inverted, draw);

#if LIGHT
            if (AreaShapes.HasSlants(shape))
                PlaceFlag(flow, "Cantos lisos", "Corta os cantos dos blocos. Escadas viram rampas.", SmoothCorners,
                    draw);
#else
            if (work == AreaWork.Build)
            {
                if (!Legit)
                    PlaceFlag(flow, "Trocar o que já existe",
                        "Troca os blocos ou as paredes que já estão na área. Os antigos vão para o inventário.", Replace, draw);

                if (AreaShapes.HasSlants(shape))
                    PlaceFlag(flow, "Cantos lisos", "Corta os cantos dos blocos. Escadas viram rampas.", SmoothCorners,
                        draw);

                if (Replace && !Legit)
                {
                    PlaceFlag(flow, "Só a base protegida",
                        "Troca só os blocos ou as paredes da base protegida pelo que você segura, mesmo sem o Modo obra. " +
                        "O resto da área fica como está.", OnlyBase, draw);

                    PlaceFlag(flow, "Guardar o que sai",
                        "Desligado, o que é trocado some em vez de ir para o inventário.", KeepItems, draw);
                }

                if (Main.netMode == 1 && !ServerLimit.IsOwnServer && !Legit)
                    PlaceFlag(flow, "Rápido neste servidor",
                        "Desligado, constrói devagar. Servidores com secure=1 expulsam quem constrói rápido. " +
                        "Desliga sozinho quando você sai.", FastOnline, draw);
            }
            else
            {
                PlaceChoice(flow, targets, (int) WantedTarget, picked => Target.Value = (BreakTarget) picked, draw);

                PlaceFlag(flow, "Móveis e objetos",
                    "Quebra também móveis e outros objetos. Fios, baús e o que guarda itens sempre ficam.", Objects, draw);

                PlaceFlag(flow, "Blocos protegidos",
                    "Quebra também o Calabouço, o Templo, colmeias, placas, lápides, sensores e o que segura lava." +
                    (Main.netMode == 1 ? " E os fósseis, mas alguns se perdem." : ""), Special, draw);

                PlaceFlag(flow, "Só igual ao da mão", "Quebra só o que for igual ao item que você está segurando.",
                    OnlyHeld, draw);

                PlaceFlag(flow, "Só um material",
                    "Quebra só o que for do mesmo material do bloco onde você começou a arrastar.", SameMaterial, draw);

                PlaceFlag(flow, "Guardar o que sai",
                    "Desligado, o que é quebrado some em vez de ir para o inventário.", KeepItems, draw);
            }
#endif

            PlaceFlag(flow, "Fazer ao soltar", "Já faz assim que você soltar o botão, sem esperar você confirmar.",
                OnRelease, draw);

            return Math.Max(flow.Bottom, y + OptionHeight * 2 + RowGap);
        }

        private void PlaceChoice(Flow flow, string[] labels, int selected, Action<int> pick, bool draw)
        {
            var place = flow.Next(Gui.ChipsWidth(labels), OptionHeight);
            if (!draw) return;

            int height;
            var picked = Gui.Chips(new Rectangle(place.X, place.Y + (place.Height - Gui.ChipHeight) / 2, place.Width + 1,
                Gui.ChipHeight), labels, selected, out height);

            if (picked >= 0 && picked != selected) clicked.Enqueue(() => pick(picked));
        }

        private void PlaceNumber(Flow flow, string name, Setting<int> setting, int most, bool draw)
        {
            var place = flow.Next(150, OptionHeight);
            if (!draw) return;

            var slider = new Rectangle(place.X, place.Bottom - Gui.SliderHeight, place.Width, Gui.SliderHeight);

            double shown;

            if (Gui.Slider(slider, "area." + setting.Name, setting.Value, 1, most, 1, true, out shown))
            {
                var value = (int) shown;

                clicked.Enqueue(() =>
                {
                    setting.Value = value;
                    Remake();
                });
            }

            Lettering.Small.Draw(name, place.X, place.Y, Theme.Now.Dim);
            Gui.TextRight(((int) shown).ToString(), place.Right, place.Y, Theme.Now.Soft, Lettering.Small);
        }

        private void PlaceFlag(Flow flow, string name, string tip, Setting<bool> setting, bool draw)
        {
            const int switchWidth = 40, switchHeight = 22, gap = 8;

            var place = flow.Next(switchWidth + gap + (int) Math.Ceiling(Lettering.Small.Measure(name)), OptionHeight);
            if (!draw) return;

            var toggle = new Rectangle(place.X, place.Y + (place.Height - switchHeight) / 2, switchWidth, switchHeight);

            Gui.TextLeftCentered(name, new Rectangle(toggle.Right + gap, place.Y, place.Width, place.Height), Theme.Now.Dim,
                Lettering.Small);

            var flipped = Gui.Switch(toggle, "area." + setting.Name, setting) || Gui.Click(place);

            if (Gui.Hover(place)) Gui.Tooltip(tip);
            // Some of them change which blocks are marked, such as Invertido, so the marked area is made again.
            if (flipped)
                clicked.Enqueue(() =>
                {
                    setting.Value = !setting.Value;
                    Remake();
                });
        }

        private int PlaceStatus(int left, int right, int y, bool draw)
        {
            const int gap = 7;

            var go = new Rectangle(right - 120, y, 120, ButtonHeight);
            var clear = new Rectangle(go.X - gap - 84, y, 84, ButtonHeight);
            var undo = new Rectangle(clear.X - gap - 96, y, 96, ButtonHeight);

            if (!draw) return y + ButtonHeight;

            var first = go;

            if (job != null)
            {
                if (Gui.Button(go, "Parar", IsSettled)) clicked.Enqueue(Stop);
            }
            else
            {
#if LIGHT
                if (Gui.Button(go, "Construir", marked != null && IsSettled)) clicked.Enqueue(Begin);
#else
                if (Gui.Button(go, works[work == AreaWork.Build ? 0 : 1], marked != null && IsSettled))
                    clicked.Enqueue(Begin);
#endif
                if (Gui.Button(clear, "Limpar", marked != null)) clicked.Enqueue(Clear);

                first = clear;

                if (work == AreaWork.Build)
                {
                    if (Gui.Hover(undo))
#if LIGHT
                        Gui.Tooltip("Tira o que você construiu por último e devolve os itens.");
#else
                        Gui.Tooltip("Tira o que você construiu por último e devolve os itens. O que foi trocado não volta.");
#endif

                    if (Gui.Button(undo, "Desfazer", built != null)) clicked.Enqueue(Undo);

                    first = undo;
                }
            }

            Color color;
            var lines = Gui.Wrap(Status(out color), first.X - gap - left, Lettering.Small);
            var count = Math.Min(lines.Count, 2);

            for (var i = 0; i < count; i++)
                Lettering.Small.Draw(lines[i], left,
                    y + (ButtonHeight - count * Lettering.Small.Height) / 2 + i * Lettering.Small.Height, color);

            return y + ButtonHeight;
        }

        private string Status(out Color color)
        {
            color = Theme.Now.Text;

            if (message != null)
            {
                if (messageIsProblem) color = Gui.TextWarn;
                return message;
            }

            if (job != null)
            {
                if (job.Waiting == null) return job.Doing + " " + job.Progress + ".";

                color = Gui.TextWarn;
                return job.Doing + " " + job.Progress + ". Esperando: " + job.Waiting + ".";
            }

#if LIGHT
            if (held == null)
            {
                color = Gui.TextWarn;
                return heldRefusal;
            }
#else
            if (held == null && (work == AreaWork.Build || OnlyHeld))
            {
                color = Gui.TextWarn;
                return work == AreaWork.Build ? heldRefusal : NothingHeld;
            }
#endif

            if (marked == null || preview == null)
            {
                color = Theme.Now.Dim;
                return Hint(Shape);
            }

            var kept = preview.Kept == 0 ? "" : " Em amarelo, " + preview.Kept + (preview.Kept == 1 ? " fica." : " ficam.");

#if LIGHT
            if (preview.Changes == 0) return "Nada para colocar aqui." + kept + " O botão direito limpa.";

            var click = (OnRelease ? "" : " Clique na área para construir.") + " O botão direito limpa.";

#else
            // What stays when breaking is often kept by one of the options.
            if (preview.Changes == 0)
                return (work == AreaWork.Build ? "Nada para colocar aqui." : "Nada para quebrar aqui.") + kept +
                       (work == AreaWork.Break && preview.Kept > 0
                           ? " Pode faltar uma das opções."
                           : " O botão direito limpa.");

            var click = (OnRelease ? "" : " Clique na área para " + (work == AreaWork.Build ? "construir." : "quebrar.")) +
                        " O botão direito limpa.";

            if (work == AreaWork.Break)
                return "Vai quebrar em " + preview.Changes + (preview.Changes == 1 ? " lugar." : " lugares.") + kept + click;

#endif
            if (Materials.AreFree && available > 0) return "Vai colocar " + preview.Changes + " sem gastar nada." + kept + click;

            if (available < preview.Changes) color = Gui.TextWarn;

            return "Precisa de " + preview.Changes + " e você tem " + available + "." + kept + click;
        }

        /// <summary>
        /// How to mark an area with a shape.
        /// </summary>
        private string Hint(AreaShape shape)
        {
            if (shape == AreaShape.Free) return "Segure o botão esquerdo e pinte a área.";

#if LIGHT
            if (shape == AreaShape.Bucket) return "Clique em um espaço fechado para marcar tudo dentro dele.";
#else
            if (shape == AreaShape.Bucket)
                return work == AreaWork.Build
                    ? "Clique em um espaço fechado para marcar tudo dentro dele."
                    : "Clique em um bloco ou parede para marcar os iguais ligados a ele.";
#endif

            return "Segure o botão esquerdo e arraste para marcar a área." +
                   (AreaShapes.CanBeFlipped(shape) ? " Arraste para cima para virar a forma." : "") +
                   (shape == AreaShape.Stairs ? " A escada começa onde você clicar." : "");
        }

        /// <summary>
        /// Says how large a shape is while it is being dragged, beside the mouse.
        /// </summary>
        private void DrawSize()
        {
            if (!dragging || !moved || !HasCorners(Shape)) return;

            var end = AreaShapes.End(Shape, from, to, Style);
            var text = (Math.Abs(end.X - from.X) + 1) + " x " + (Math.Abs(end.Y - from.Y) + 1);

            var box = new Rectangle(Main.mouseX + 22, Main.mouseY + 18, (int) Lettering.Name.Measure(text) + 16,
                Lettering.Name.Height + 6);

            if (Gui.Zenite)
            {
                box.Inflate(6, 2);
                Shared.UI.Game.Paint.Box(box, Shared.UI.Game.Paint.Back * 0.94f, Shared.UI.Game.Paint.Gold, box.Height / 2);
            }
            else Gui.Fill(box, new Color(0, 0, 0, 190));

            Gui.TextCentered(text, box, WorkColor, Lettering.Name);
        }

        #endregion
    }
}
