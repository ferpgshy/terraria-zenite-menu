using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PluginLoader;

namespace TranscendPlugins.Shared
{
    /// <summary>
    /// The Full's Legit mode at work. While it is on, every plugin the Legit edition does not have is switched off and
    /// taken out of the loader's lists, so that no hook, chat command or key of it does anything, not even one the
    /// plugin answers while off. Leaving it puts them back, and switches on again those that were on.
    /// </summary>
    /// <remarks>
    /// Only the Full has this file. Two things of the Full stay as they are in the Legit mode, since they are in the
    /// game's program itself, made by the installer: the two last accessory slots, and skipping the wait to respawn.
    /// </remarks>
    public static class LegitMode
    {
        private static readonly List<IPlugin> pulled = new List<IPlugin>();
        private static readonly List<Hotkey> pulledKeys = new List<Hotkey>();

        private static bool applied;

        /// <summary>
        /// Brings the plugins in line with the mode, once every plugin has been loaded. Called from each update.
        /// </summary>
        public static void Update()
        {
            if (Edition.Legit && !applied) Enter();
            else if (!Edition.Legit && applied) Leave();
        }

        private static void Enter()
        {
            applied = true;

            var kept = new List<string>(Split(Edition.Kept));

            foreach (var plugin in Loader.GetPlugins().ToList())
            {
                var name = plugin.GetType().Name;
                if (Edition.IsLegitPlugin(name) || !plugin.Enabled) continue;

                if (!kept.Contains(name)) kept.Add(name);
                plugin.Enabled = false;
            }

            Edition.Kept = string.Join(",", kept.ToArray());

            // The Legit's tool only builds.
            var tool = Loader.GetPlugin("EasyBuild") as UI.IAreaTool;
            if (tool != null && tool.Work == UI.AreaWork.Break) tool.Work = UI.AreaWork.None;

            var loaded = Field("loadedPlugins") as IList;
            if (loaded != null)
            {
                foreach (var plugin in loaded.Cast<IPlugin>().ToList())
                {
                    if (Edition.IsLegitPlugin(plugin.GetType().Name)) continue;

                    pulled.Add(plugin);
                    loaded.Remove(plugin);
                }
            }

            var fullOnlyKeys = FullOnlyKeys();
            foreach (var hotkey in Loader.GetHotkeys().ToList())
            {
                var owner = hotkey.Owner;
                if ((owner == null || !pulled.Contains(owner)) && !fullOnlyKeys.Contains(hotkey)) continue;

                pulledKeys.Add(hotkey);
                Loader.UnregisterHotkey(hotkey);
            }

            Forget();
        }

        private static void Leave()
        {
            applied = false;

            var loaded = Field("loadedPlugins") as IList;
            if (loaded != null)
                foreach (var plugin in pulled)
                    if (!loaded.Contains(plugin)) loaded.Add(plugin);

            pulled.Clear();
            Forget();

            foreach (var hotkey in pulledKeys) Loader.RegisterHotkey(hotkey);
            pulledKeys.Clear();

            SwitchKeptOn();
            Edition.Kept = "";
        }

        /// <summary>
        /// Switches on again the plugins the mode switched off.
        /// </summary>
        public static void SwitchKeptOn()
        {
            foreach (var name in Split(Edition.Kept))
            {
                var plugin = Loader.GetPlugin(name);
                if (plugin != null && !plugin.Enabled) plugin.Enabled = true;
            }
        }

        /// <summary>
        /// The keys of the Legit's plugins that only the Full has, such as the Quick Stack to chests.
        /// </summary>
        private static HashSet<Hotkey> FullOnlyKeys()
        {
            var keys = new HashSet<Hotkey>();

            foreach (var pair in Edition.FullOnlySettings)
            {
                var plugin = Loader.GetPlugin(pair.Key);
                if (plugin == null) continue;

                foreach (var name in pair.Value)
                {
                    var setting = plugin.GetSetting(name) as Setting<Hotkey>;
                    if (setting != null && setting.Value != null) keys.Add(setting.Value);
                }
            }

            return keys;
        }

        /// <summary>
        /// The loader keeps what it found in its lists, which have just changed.
        /// </summary>
        private static void Forget()
        {
            foreach (var name in new[] { "dispatchCache", "pluginCache" })
            {
                var cache = Field(name) as IDictionary;
                if (cache != null) cache.Clear();
            }
        }

        private static object Field(string name)
        {
            var field = typeof(Loader).GetField(name, BindingFlags.NonPublic | BindingFlags.Static);
            return field == null ? null : field.GetValue(null);
        }

        private static IEnumerable<string> Split(string list)
        {
            return (list ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(each => each.Trim())
                .Where(each => each.Length > 0);
        }
    }
}
