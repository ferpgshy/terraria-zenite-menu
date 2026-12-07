using System;
using System.IO;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using Terraria.UI;
using TranscendPlugins.Shared.Storage;
using TranscendPlugins.Shared.UI;

namespace TranscendPlugins
{
    [PluginDescription("Protects the parts of the base the player marks: no block or wall in them breaks, by pickaxe, " +
                       "axe, hammer or any of the menu's own breaking, until building mode is switched on. They show an " +
                       "outline in the team's colour.")]
    public class BaseGuard : PluginBase, IPluginPlayerUpdateBuffs, IPluginChatCommand, IPluginPreUpdate
    {
        [SettingDescription("Switches building mode, which lets the protected blocks break.")]
        private readonly HotkeySetting BuildKey = new Hotkey();

        private static uint lastTold;
        private static bool reported;

        private readonly GameInterfaceLayer layer;

        /// <summary>
        /// On from the start: with nothing marked it does nothing.
        /// </summary>
        public BaseGuard() : base(true, Keys.None)
        {
            BuildKey.Value.Action = ToggleBuilding;
            layer = new LegacyGameInterfaceLayer("Zenite: Protecao", DrawLayer, InterfaceScaleType.Game);
        }

        /// <summary>
        /// Adds the outline's layer just above the game's ruler, under the minimap, the inventory and every window.
        /// The game sets its layers up once, when it first draws a world.
        /// </summary>
        public void OnPreUpdate()
        {
            var layers = Main.instance._gameInterfaceLayers;
            if (layers == null || layers.Contains(layer)) return;

            var ruler = layers.FindIndex(found => found.Name == "Vanilla: Ruler");
            if (ruler >= 0) layers.Insert(ruler + 1, layer);
        }

        private bool DrawLayer()
        {
            if (!Enabled) return true;

            try
            {
                GuardOutline.Draw();
            }
            catch (Exception ex)
            {
                // A drawing layer that throws would close the game.
                if (!reported)
                {
                    reported = true;
                    File.AppendAllText("ZeniteMenu.log", DateTime.Now.ToString("s") + " " + ex + Environment.NewLine);
                }
            }

            return true;
        }

        private static void ToggleBuilding()
        {
            if (Main.gameMenu) return;

            Guard.BuildMode = !Guard.BuildMode;
            Main.NewText(Guard.BuildMode
                ? "Modo obra ligado: os blocos protegidos podem quebrar."
                : "Modo obra desligado: os blocos protegidos estão seguros de novo.", 255, 231, 69);
        }

        /// <summary>
        /// Stops a tool aimed at a protected block before it is used. Runs after the game has read the controls and
        /// found the block under the mouse, and before the tool is used on it.
        /// </summary>
        public void OnPlayerUpdateBuffs(Player player)
        {
            if (player.whoAmI != Main.myPlayer || Main.gameMenu || !player.controlUseItem) return;

            var item = player.HeldItem;
            if (item == null || item.IsAir) return;

            var x = Player.tileTargetX;
            var y = Player.tileTargetY;
            if (!Guard.Stops(x, y) || !WorldGen.InWorld(x, y)) return;

            // A tool breaks. A block, platform or wall aimed at one already there swaps it, the game's own block
            // swapping, which takes the old one away just the same. Placing into an empty spot is building, and is left.
            var tile = Main.tile[x, y];
            var breaks = item.pick > 0 || item.axe > 0 || item.hammer > 0;
            var swapsBlock = item.createTile >= 0 && tile != null && tile.active();
            var swapsWall = item.createWall > 0 && tile != null && tile.wall > 0;
            if (!breaks && !swapsBlock && !swapsWall) return;

            player.controlUseItem = false;

            if (Main.GameUpdateCount - lastTold < 240) return;

            lastTold = Main.GameUpdateCount;
            Main.NewText("Bloco protegido. Ligue o Modo obra para mexer na base.", 230, 190, 110);
        }

        public bool OnChatCommand(string command, string[] args)
        {
            if (command != "protecao" && command != "proteção") return false;

            if (args.Length > 0 && args[0] == "obra")
            {
                ToggleBuilding();
                return true;
            }

            // The menu keeps the window, so it is the one that opens it.
            var menu = Loader.GetPlugin("SettingsMenu") as IPluginChatCommand;
            if (menu != null) menu.OnChatCommand("menu", new[] { "protecao" });
            return true;
        }
    }
}
