using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using PluginLoader;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// The names of the plugins and of their settings, in Brazilian Portuguese and using the words Terraria's own
    /// translation uses. Kept apart from the plugins so that they can be updated without losing it.
    /// </summary>
    public static class PtBr
    {
        private static readonly Dictionary<string, string> plugins =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Labels and tooltips, by "Plugin.Setting".
        /// </summary>
        private static readonly Dictionary<string, string[]> settings =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Terraria's own controls, by the name the plugin loader reports them under.
        /// </summary>
        private static readonly Dictionary<string, string> controls =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "Up", "Para Cima" }, { "Down", "Para Baixo" }, { "Left", "Esquerda" }, { "Right", "Direita" },
            { "Jump", "Pular" }, { "Throw", "Jogar Fora" }, { "Inventory", "Inventário" }, { "Grapple", "Prender" },
            { "Smart Select", "Selecionar Automaticamente" }, { "Smart Cursor", "Cursor Inteligente" },
            { "Quick Mount", "Montaria Rápida" }, { "Quick Heal", "Cura Rápida" }, { "Quick Mana", "Mana Rápida" },
            { "Quick Buff", "Bônus Rápido" }, { "Map Full", "Mapa em tela cheia" }, { "Map Style", "Estilo do mapa" },
            { "Map Zoom In", "Aproximar o mapa" }, { "Map Zoom Out", "Afastar o mapa" },
            { "Map Alpha Up", "Mapa menos transparente" }, { "Map Alpha Down", "Mapa mais transparente" },
            { "View Zoom In", "Aproximar a câmera" }, { "View Zoom Out", "Afastar a câmera" },
            { "Hotbar Plus", "Próximo espaço da barra" }, { "Hotbar Minus", "Espaço anterior da barra" },
            { "Toggle Creative Menu", "Menu do modo Jornada" }, { "Toggle Camera Mode", "Modo câmera" },
            { "Mouse Left", "Botão esquerdo do mouse" }, { "Mouse Right", "Botão direito do mouse" }
        };

        #region Lookup

        public static string Name(PluginBase plugin)
        {
            return Name(plugin.Name);
        }

        private static string Name(string plugin)
        {
            string name;
            return plugins.TryGetValue(plugin, out name) ? name : PluginBase.Prettify(plugin);
        }

        public static string Label(Setting setting)
        {
            var text = TextFor(setting.Section, setting.Name);
            return text == null ? setting.Label : text[0];
        }

        public static string Tip(Setting setting)
        {
            var text = TextFor(setting.Section, setting.Name);
            return text == null ? setting.Description : text[1];
        }

        private static string[] TextFor(string section, string name)
        {
            string[] text;
            if (settings.TryGetValue(section + "." + name, out text)) return text;

            if (name == "Enabled")
                return new[] { "Ligado", "Liga ou desliga o plugin." };

            if (name == "ToggleKey")
                return new[] { "Tecla de ligar/desligar", "Liga e desliga este plugin sem abrir o menu." };

            return null;
        }

        /// <summary>
        /// The name of one of the choices a setting offers.
        /// </summary>
        public static string Option(string name)
        {
            return PluginBase.Prettify(name);
        }

        public static string Control(string name)
        {
            string text;
            if (controls.TryGetValue(name, out text)) return text;

            return name.StartsWith("Hotbar") ? "Espaço da barra " + name.Substring(6).Trim() : name;
        }

        /// <summary>
        /// What a hotkey does: the plugin and setting it belongs to, or the chat command it runs.
        /// </summary>
        public static string Describe(Hotkey hotkey)
        {
            if (hotkey.Name != null)
            {
                var dot = hotkey.Name.IndexOf('.');
                if (dot > 0)
                {
                    var section = hotkey.Name.Substring(0, dot);
                    var name = hotkey.Name.Substring(dot + 1);

                    if (section == MenuKey.Section)
                    {
                        var feature = FeatureList.Find(name);
                        return feature == null ? name : feature.Name;
                    }

                    var text = TextFor(section, name);

                    return Name(section) + ": " + (text == null ? PluginBase.Prettify(name) : text[0]);
                }
            }

            return hotkey.Tag ?? KeyNames.Describe(hotkey.ToBinding());
        }

        /// <summary>
        /// Text with neither capitals nor accents, so that a search for "zenite" finds "Zênite".
        /// </summary>
        public static string Fold(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";

            var result = new StringBuilder(text.Length);

            foreach (var character in text.Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
                    result.Append(char.ToLowerInvariant(character));
            }

            return result.ToString();
        }

        #endregion

        #region Texts

        private static void P(string id, string name)
        {
            plugins[id] = name;
        }

        private static void S(string id, string label, string tip)
        {
            settings[id] = new[] { label, tip };
        }

        static PtBr()
        {
            P("VeinMiner", "Minerar o Veio Inteiro");
            S("VeinMiner.MaxBlocks", "Máximo de blocos", "Quantos blocos de um veio são minerados de uma vez.");
            S("VeinMiner.RangeLimit", "Só até o seu alcance", "Minera só os blocos que você conseguiria alcançar.");
            S("VeinMiner.RequireMana", "Gastar mana", "Cada bloco gasta mana. Picaretas melhores gastam menos.");
            S("VeinMiner.Tiles", "Blocos do veio", "Quais blocos são minerados juntos.");

            P("BuildReach", "Alcance para Construir");
            S("BuildReach.ExtraBlocks", "Blocos a mais", "Quantos blocos a mais você alcança.");

            P("SettingsMenu", "Este Menu");
            S("SettingsMenu.ToggleKey", "Abrir e fechar o menu", "Abre e fecha este menu.");
        }

        #endregion
    }
}
