using System;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using TranscendPlugins.Shared.World;

namespace TranscendPlugins
{
    [PluginDescription("More in the game's own world creation screen: short names, a seed row (random, typed, or the " +
                       "famous and secret seeds, all of them), Tiny, Huge and Mega sizes, Calm and Legendary " +
                       "difficulties, and mixed, no and everywhere evils. What needs the Zênite says so.")]
    public class WorldCreator : PluginBase, IPluginPreUpdate, IPluginInitialize, IPluginUpdate
    {
        /// <summary>
        /// Raised early in every update, after the game has cleared the difficulty override it sets in Journey mode.
        /// </summary>
        private static readonly EventInfo tick = typeof(Main).GetEvent("OnTickForThirdPartySoftwareOnly");

        private readonly Action useMode, inMenu;
        private static bool reported;
        private static Guid told;

        /// <summary>
        /// On from the start; switched off, the screen is the game's own, and Zênite difficulties are not used.
        /// </summary>
        public WorldCreator() : base(true, Keys.None)
        {
            useMode = UseMode;
            inMenu = InMenu;
            if (tick != null)
            {
                tick.AddEventHandler(null, useMode);
                tick.AddEventHandler(null, inMenu);
            }
        }

        /// <summary>
        /// The host's server makes room for the biggest world before it loads the one it serves: the game's own room
        /// is a Large world's. Worlds past Large need the Zênite in everyone in the lobby.
        /// </summary>
        public void OnInitialize()
        {
            if (Main.dedServ) Guarded(() => BigWorlds.Ensure(BigWorlds.Largest, BigWorlds.Tallest));
        }

        private static int servedWidth, servedHeight;

        /// <summary>
        /// Inside the server, once the world is loaded, the tables kept for each player's view of the world are made as
        /// big as it is.
        /// </summary>
        public void OnUpdate()
        {
            if (!Main.dedServ || Main.maxTilesX == servedWidth && Main.maxTilesY == servedHeight) return;

            servedWidth = Main.maxTilesX;
            servedHeight = Main.maxTilesY;
            Guarded(() => BigWorlds.Ensure(Main.maxTilesX, Main.maxTilesY));
        }

        private static bool mapChecked;

        /// <summary>
        /// Once a session, at the title: the map switched back on. When the game fails to make a picture of the map it
        /// switches the map off and saves that in its config.json (MapEnabled), so it stayed off for good, the game
        /// without the mod too. 2.9.13's wider pictures did that on weaker graphics cards. If the card really cannot, the
        /// game switches it off again by itself.
        /// </summary>
        private static void MapBackOn()
        {
            if (mapChecked) return;
            mapChecked = true;
            if (Main.mapEnabled) return;

            Log("mapa estava desligado nas configurações; religado. " + MapReport());
            Main.mapEnabled = true;
            Main.SaveSettings();
        }

        private static bool mapWasOn, mapTold;

        /// <summary>
        /// The game switches the map off without a word when it cannot make a picture: of the map, or of the screen
        /// (then it also sets the lighting to White). When that happens, why is written down and said once.
        /// </summary>
        private static void WatchMap()
        {
            var on = Main.mapEnabled;
            if (mapWasOn && !on)
            {
                Log("o jogo desligou o mapa. " + MapReport());
                if (!Main.gameMenu && !mapTold)
                {
                    mapTold = true;
                    Main.NewText("Zênite: o jogo desligou o mapa porque não conseguiu criar as imagens dele. O motivo ficou no ZeniteMenu.log, na pasta do jogo.", 255, 170, 90);
                }
            }

            mapWasOn = on;
        }

        /// <summary>
        /// What matters for the map's pictures: the graphics profile, the screen, the lighting, the memory, and whether a
        /// picture of the map's size and one of the screen's can be made now.
        /// </summary>
        private static string MapReport()
        {
            var text = new System.Text.StringBuilder();
            try
            {
                var device = Main.instance.GraphicsDevice;
                var back = device.PresentationParameters;
                var process = System.Diagnostics.Process.GetCurrentProcess();
                text.Append("perfil " + device.GraphicsProfile + ", tela " + back.BackBufferWidth + "x" + back.BackBufferHeight +
                            ", iluminação " + Lighting.Mode + ", memória " + process.PrivateMemorySize64 / 1000000 + " MB, imagem do mapa " +
                            BigWorlds.PictureWidth);
                text.Append(", teste do mapa: " + TryPicture(device, BigWorlds.PictureWidth, 1800));
                text.Append(", teste da tela: " + TryPicture(device, back.BackBufferWidth, back.BackBufferHeight));
            }
            catch (Exception ex)
            {
                text.Append(" (" + ex.GetType().Name + ")");
            }

            return text.ToString();
        }

        private static string TryPicture(GraphicsDevice device, int width, int height)
        {
            try
            {
                using (new RenderTarget2D(device, width, height, false, device.PresentationParameters.BackBufferFormat, DepthFormat.None, 0,
                    RenderTargetUsage.PreserveContents))
                    return "ok";
            }
            catch (Exception ex)
            {
                return ex.GetType().Name + ": " + ex.Message.Replace("\r", " ").Replace("\n", " ");
            }
        }

        private static void Log(string line)
        {
            try { File.AppendAllText("ZeniteMenu.log", DateTime.Now.ToString("s") + " " + line + Environment.NewLine); }
            catch { }
        }

        private static bool sized;

        /// <summary>
        /// Joining a server, the host's own included: room for that world's size, once it is known. It comes with the
        /// world's information (the game's message 7, which moves the connection to its third step), and the blocks only
        /// after the game asks for them, so there is time. Room for the biggest world was made before, on every join:
        /// some 400 MB more in a 32-bit game, and the map's pictures then failed and the game switched its map off.
        /// </summary>
        private static void RoomToJoin()
        {
            if (Main.netMode != 1)
            {
                sized = false;
                return;
            }

            if (sized || Netplay.Connection == null || Netplay.Connection.State < 3) return;
            sized = true;
            BigWorlds.Ensure(Main.maxTilesX, Main.maxTilesY, true);
        }

        public void OnPreUpdate()
        {
            if (Main.dedServ) return;
            Guarded(BigWorlds.LockMap);
            Guarded(Tell);
            Guarded(WatchMap);
            Guarded(BigWorlds.KeepMap);
            Guarded(WorldForge.OnWorldOpen);
        }

        /// <summary>
        /// The loader's update stops at the title screen, so the world screen hangs on the game's own tick, which
        /// comes in every frame there too.
        /// </summary>
        private void InMenu()
        {
            if (!Main.dedServ && !Main.gameMenu) Guarded(BigWorlds.LockMap);
            if (Main.dedServ || !Main.gameMenu || Main.showSplash) return;
            Guarded(BigWorlds.PrepareMap);
            Guarded(MapBackOn);
            Guarded(WatchMap);
            Guarded(RoomToJoin);
            Guarded(BigWorlds.NameSizes);
            if (!Enabled) return;
            Guarded(WorldScreen.Update);
        }

        /// <summary>
        /// Nothing thrown here may reach the game's update, or the game closes.
        /// </summary>
        private static void Guarded(Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                if (reported) return;

                reported = true;
                try { File.AppendAllText("ZeniteMenu.log", DateTime.Now.ToString("s") + " " + ex + Environment.NewLine); }
                catch { }
            }
        }

        /// <summary>
        /// A world made in a Zênite difficulty plays at its strength, alone or as the host with the plugins. On someone
        /// else's server the strength is the server's.
        /// </summary>
        private void UseMode()
        {
            if (!Enabled || Main.netMode == 1 || Main.gameMenu) return;

            Guarded(() =>
            {
                var strength = WorldModes.Strength();
                if (strength.HasValue) Main._gameModeDifficultyOverride = strength.Value;
            });
        }

        /// <summary>
        /// Says once, on entering, which Zênite difficulty the world is in.
        /// </summary>
        private static void Tell()
        {
            var data = Main.ActiveWorldFileData;
            if (data == null || data.UniqueId == told || Main.LocalPlayer == null || Main.LocalPlayer.whoAmI != Main.myPlayer) return;

            told = data.UniqueId;
            var name = WorldModes.NameOfThisWorld();
            if (name == null) return;

            Main.NewText("Zênite: este mundo está no modo " + name + "." +
                         (Main.netMode == 1 ? " Num servidor, a força dos inimigos é a dele." : ""), 255, 200, 80);
        }
    }
}
