using System;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using TranscendPlugins.Shared.World;

namespace TranscendPlugins
{
    [PluginDescription("More in the game's own world creation screen: short names, a seed row (random, typed, or the " +
                       "famous and secret seeds, all of them), Tiny, Huge and Mega sizes, Calm and Legendary " +
                       "difficulties, and mixed, no and everywhere evils. What needs the Zênite says so.")]
    public class WorldCreator : PluginBase, IPluginPreUpdate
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

        public void OnPreUpdate()
        {
            if (Main.dedServ) return;
            Guarded(Tell);
            Guarded(BigWorlds.KeepMap);
            Guarded(WorldForge.OnWorldOpen);
        }

        /// <summary>
        /// The loader's update stops at the title screen, so the world screen hangs on the game's own tick, which
        /// comes in every frame there too.
        /// </summary>
        private void InMenu()
        {
            if (!Enabled || Main.dedServ || !Main.gameMenu || Main.showSplash) return;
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
