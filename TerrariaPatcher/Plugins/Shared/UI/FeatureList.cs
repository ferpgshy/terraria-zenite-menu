using System;
using System.Collections.Generic;
using System.Linq;
using PluginLoader;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// Everything the menu offers, arranged by what it is for rather than by the plugin that does it.
    /// </summary>
    /// <remarks>
    /// Plugins are only ever reached through the loader, by name. The shared sources are also compiled beside a
    /// single plugin when the plugins cannot be compiled together, where the other plugins' classes do not exist.
    /// </remarks>
    public static class FeatureList
    {
        public static readonly List<Tab> Tabs = new List<Tab>();

        private static readonly Dictionary<string, Feature> byId = new Dictionary<string, Feature>();

        private static bool built;

        #region Lookup

        public static IEnumerable<Feature> All
        {
            get { return Tabs.SelectMany(tab => tab.Features); }
        }

        public static Feature Find(string id)
        {
            Feature feature;
            return byId.TryGetValue(id, out feature) ? feature : null;
        }

        public static int CountActive()
        {
            return All.Count(feature => feature.On);
        }

        public static int CountActive(Tab tab)
        {
            return tab.Features.Count(feature => feature.On);
        }

        #endregion

        #region Building blocks

        private static Setting Setting(string plugin, string name)
        {
            var owner = Loader.GetPlugin(plugin);
            return owner == null ? null : owner.GetSetting(name);
        }

        /// <summary>
        /// A feature that is a whole plugin. The key that switches the plugin becomes the feature's key, and
        /// announces itself under the name the menu uses.
        /// </summary>
        private static Feature Whole(string id, string plugin, string name, string about, params Option[] options)
        {
            var owner = Loader.GetPlugin(plugin);
            if (owner == null) return null;

            var feature = new Feature
            {
                Id = id, Plugin = owner, Name = name, About = about,
                Get = () => owner.Enabled, Set = on => owner.Enabled = on
            };

            if (owner.ToggleKeySetting != null)
            {
                feature.KeySetting = owner.ToggleKeySetting;
                owner.ToggleKeySetting.Value.Action = feature.ToggleWithKey;
            }

            feature.Options.AddRange(options.Where(option => option != null));

            byId[id] = feature;
            return feature;
        }

        private static RangeOption Range(string plugin, string setting, string name, double minimum, double maximum,
            double step = 1)
        {
            var own = Setting(plugin, setting);

            return own == null ? null : new RangeOption
            {
                Settings = new[] { own }, Name = name, Minimum = minimum, Maximum = maximum, Step = step
            };
        }

        private static SwitchOption Switch(string plugin, string setting, string name)
        {
            var own = Setting(plugin, setting);
            return own == null ? null : new SwitchOption { Settings = new[] { own }, Name = name };
        }

        private static ActionOption Choose(string plugin, string setting, string name)
        {
            var own = Setting(plugin, setting);

            return own == null || !IdPicker.CanEdit(own)
                ? null
                : new ActionOption { Name = name, Opens = Page.Picker, List = own };
        }

        private static ButtonGroup Buttons(params ActionOption[] buttons)
        {
            var group = new ButtonGroup();
            group.Buttons.AddRange(buttons);

            return group;
        }

        #endregion

        #region The list

        /// <summary>
        /// Puts the list together. Called from an update, by when every plugin has been loaded.
        /// </summary>
        public static void Build()
        {
            if (built) return;
            built = true;

            Tabs.Add(new Tab(Panel.FirstTab, "Construir", "pick",
                new Section("Mineração",
                    Whole("veio", "VeinMiner", "Minerar o veio inteiro",
                        "Quebre um bloco e o resto do veio vai junto.",
                        Range("VeinMiner", "MaxBlocks", "Máximo de blocos", 10, 1000, 10),
                        Switch("VeinMiner", "RangeLimit", "Só até o meu alcance"),
                        Switch("VeinMiner", "RequireMana", "Gastar mana"),
                        Choose("VeinMiner", "Tiles", "Escolher blocos"))),
                new Section("Alcance",
                    Whole("alcance", "BuildReach", "Alcance para construir", "Minere e construa de mais longe.",
                        Range("BuildReach", "ExtraBlocks", "Blocos a mais", 1, 300)))));

            Tabs.Add(new Tab("ajustes", "Ajustes", "sliders",
                new Section("Cor do menu",
                    new ChoiceOption
                    {
                        Labels = Theme.All.Select(theme => theme.Name).ToArray(),
                        Get = () => Array.IndexOf(Theme.All, Theme.Now), Set = index => Theme.Use(Theme.All[index])
                    }),
                new Section("Tecla do menu", Buttons(
                    new ActionOption { Name = "Trocar a tecla", Opens = Page.Keys, Tip = "A tecla que abre e fecha o menu." }))));
        }

        #endregion
    }
}
