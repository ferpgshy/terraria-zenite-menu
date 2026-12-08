using System;
using System.Linq;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using Terraria.UI;
using TranscendPlugins.Shared.Content;

namespace TranscendPlugins
{
    [PluginDescription("Thirty new creatures of the Zênite, each in its own biome, with its own way to fight and a relic of its " +
                       "own to drop. They are born around each player in that player's own game, so they work alone and online, " +
                       "and what they drop goes to the server like any other item.")]
    public class ZeniteCreatures : PluginBase, IPluginPreUpdate, IPluginUpdate, IPluginChatCommand
    {
        [SettingRange(0, 300)]
        [SettingDescription("How often creatures are born and how many at once, in percent of the normal.")]
        private static readonly Setting<int> SpawnRate = 100;

        private readonly GameInterfaceLayer layer;

        /// <summary>
        /// On from the start, as new content of the game.
        /// </summary>
        public ZeniteCreatures() : base(true, Keys.None)
        {
            layer = new LegacyGameInterfaceLayer("Zenite: Criaturas", DrawLayer, InterfaceScaleType.Game);
        }

        /// <summary>
        /// The creatures' layer goes first, under every name, bar and window of the game.
        /// </summary>
        public void OnPreUpdate()
        {
            Creatures.Rate = Math.Max(0, Math.Min(300, SpawnRate.Value));
            var layers = Main.instance._gameInterfaceLayers;
            if (layers == null || layers.Contains(layer)) return;
            layers.Insert(0, layer);
        }

        public void OnUpdate()
        {
            try
            {
                Creatures.Update(Enabled);
            }
            catch (Exception ex)
            {
                Fx.Report("criaturas", ex);
            }
        }

        private bool DrawLayer()
        {
            try
            {
                if (Main.gameMenu) return true;
                foreach (var creature in Creatures.All)
                    if (!creature.Dead) creature.Paint();
                foreach (var creature in Creatures.All)
                    if (!creature.Dead) creature.PaintBar();
                Shared.Content.Shots.Draw();
                Fx.Draw();
            }
            catch (Exception ex)
            {
                // A drawing layer that throws would close the game.
                Fx.Report("desenho das criaturas", ex);
            }

            return true;
        }

        public bool OnChatCommand(string command, string[] args)
        {
            if (command != "criaturas" && command != "criatura") return false;

            Main.NewText("Criaturas Zênite: " + Creatures.All.Count(c => !c.Dead) + " por perto. " +
                         (Enabled ? "Nascem nos biomas certos; veja o Guia, livro Zênite." : "Desligadas no menu."), 255, 206, 72);
            return true;
        }
    }
}
