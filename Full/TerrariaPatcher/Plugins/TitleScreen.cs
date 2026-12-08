using System;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using TranscendPlugins.Shared.UI;

namespace TranscendPlugins
{
    [PluginDescription("The Terraria Zênite title screen: the logo with ZÊNITE under it, the game's buttons in panels, " +
                       "going straight back to the last character and world, and the edition with what is new.")]
    public class TitleScreen : PluginBase, IPluginPreUpdate
    {
        /// <summary>
        /// Raised early in every update, at the title too, where the loader's own updates do not come.
        /// </summary>
        private static readonly EventInfo tick = typeof(Main).GetEvent("OnTickForThirdPartySoftwareOnly");

        private readonly Action update;
        private readonly Action<GameTime> draw;
        private static bool reported;

        /// <summary>
        /// Set if drawing the title failed: from then on the game's own title is shown, so it never stays without
        /// its buttons.
        /// </summary>
        private static bool broken;

        /// <summary>
        /// On from the start; switched off, the title is the game's own.
        /// </summary>
        public TitleScreen() : base(true, Keys.None)
        {
            update = () =>
            {
                if (Guarded(() => TitleView.Update(Enabled && !broken))) return;

                broken = true;
                Guarded(() => TitleView.Update(false));
            };
            draw = time =>
            {
                if (broken || Guarded(TitleView.Draw)) return;

                broken = true;
                Guarded(() => TitleView.Update(false));
            };

            if (tick != null) tick.AddEventHandler(null, update);
            // The game has a field and an event of this name; the event is the one to join.
            var drawn = typeof(Main).GetEvent("OnPostDraw");
            if (drawn != null) drawn.AddEventHandler(null, draw);
        }

        /// <summary>
        /// In a world: writes down the character and world, for Continuar at the title.
        /// </summary>
        public void OnPreUpdate()
        {
            if (Main.dedServ) return;
            Guarded(TitleView.Continue.Remember);
        }

        /// <summary>
        /// Nothing thrown here may reach the game's update or drawing, or the game closes.
        /// </summary>
        private static bool Guarded(Action action)
        {
            try
            {
                action();
                return true;
            }
            catch (Exception ex)
            {
                if (reported) return false;

                reported = true;
                try { File.AppendAllText("ZeniteMenu.log", DateTime.Now.ToString("s") + " TitleScreen: " + ex + Environment.NewLine); }
                catch { }

                return false;
            }
        }
    }
}
