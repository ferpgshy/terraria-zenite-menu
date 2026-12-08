using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using Terraria.UI;
using TranscendPlugins.Shared.UI.Game;

namespace TranscendPlugins
{
    [PluginDescription("The Terraria Zênite game screens: the HUD with the character's card, the hotbar at the bottom and " +
                       "the minimap with the biome; the inventory with equipment, crafting and chest side by side; the " +
                       "full map with players, residents and markers; and the settings in categories.")]
    public class GameScreens : PluginBase, IPluginPreUpdate
    {
        private static readonly FieldInfo drawMethod = typeof(LegacyGameInterfaceLayer)
            .GetField("_drawMethod", BindingFlags.Instance | BindingFlags.NonPublic);

        private static readonly EventInfo tick = typeof(Main).GetEvent("OnTickForThirdPartySoftwareOnly");

        private readonly List<GameInterfaceLayer> ours = new List<GameInterfaceLayer>();
        private static bool reported;
        private static bool GameTooltipBroken
        {
            get { return GameTooltip.Broken; }
            set { GameTooltip.Broken = value; }
        }

        /// <summary>
        /// On from the start; switched off, every screen is the game's own again.
        /// </summary>
        public GameScreens() : base(true, Keys.None)
        {
            if (tick != null) tick.AddEventHandler(null, new Action(() => Guarded("tick", () =>
            {
                GameScreensSettings.PluginOn = Enabled;
                GameInventory.Update();
                GameHud.Update();
                GameOptions.Update();
                GameOptions.UpdateAtTitle();
                GameMap.Update();
                GameFancy.Update();
                GameLoading.Update();
            }, null)));

            // The game has a field and an event of this name; the event is the one to join.
            var mapDrawn = typeof(Main).GetEvent("OnPostFullscreenMapDraw");
            if (mapDrawn != null)
                mapDrawn.AddEventHandler(null, new Action<Vector2, float>((topLeft, scale) =>
                {
                    if (!GameScreensSettings.Map) return;
                    Guarded("mapa", () => GameMap.Draw(topLeft, scale), () => GameMap.Broken = true);
                }));
        }

        public void OnPreUpdate()
        {
            if (Main.dedServ) return;

            GameScreensSettings.PluginOn = Enabled;
            Guarded("camadas", Install, null);
        }

        /// <summary>
        /// Puts the Zênite's drawing in place of the game's own, keeping each layer's name so the other plugins still
        /// find them. Each falls back on the game's drawing when it is off or has failed.
        /// </summary>
        private void Install()
        {
            var layers = Main.instance._gameInterfaceLayers;
            if (layers == null || drawMethod == null) return;

            Replace(layers, "Vanilla: Resource Bars", () => GameScreensSettings.Hud, GameHud.DrawResources, () => GameHud.Broken = true, true);
            Replace(layers, "Vanilla: Hotbar", () => GameScreensSettings.Hud, GameHud.DrawHotbar, () => GameHud.Broken = true, true);
            Replace(layers, "Vanilla: Inventory", () => GameScreensSettings.Inventory && GameInventory.Wanted(),
                GameInventory.Draw, () => GameInventory.Broken = true, true);

            // The game's minimap goes while the Zênite's inventory is open: its panels cover it but for a strip at the edge.
            Replace(layers, "Vanilla: Map / Minimap", () => Main.playerInventory && GameInventory.Showing, () => { }, () => { }, true);

            // The game's building and information switches, moved to their places in the Zênite's inventory.
            Moved(layers, "Vanilla: Builder Accessories Bar", GameInventory.BuilderOffset);
            Moved(layers, "Vanilla: Info Accessories Bar", GameInventory.InfoOffset);
            Moved(layers, "Vanilla: Player Chat", GameInventory.ChatOffset);

            // The item's card under the mouse, in the Zênite's look; anything else the game writes there is its own.
            var text = layers.FindIndex(layer => layer.Name == "Vanilla: Mouse Text");
            if (text >= 0 && !ours.Contains(layers[text]))
            {
                var old = layers[text] as LegacyGameInterfaceLayer;
                var original = old == null ? null : drawMethod.GetValue(old) as GameInterfaceDrawMethod;
                if (original != null)
                {
                    var replacement = new LegacyGameInterfaceLayer("Vanilla: Mouse Text", () =>
                    {
                        if (!GameTooltip.Wanted() || GameTooltipBroken) return original();
                        if (!Guarded("dica", GameTooltip.Draw, () => GameTooltipBroken = true)) return original();

                        Main.LocalPlayer.cursorItemIconEnabled = false;
                        Main.hoverItemName = "";
                        var result = original();
                        Main.mouseText = true;
                        return result;
                    }, old.ScaleType);
                    ours.Add(replacement);
                    layers[text] = replacement;
                }
            }

            Replace(layers, "Vanilla: NPC / Sign Dialog", () => GameScreensSettings.Hud && !GameChat.Broken && GameChat.Wanted(),
                GameChat.Draw, () => GameChat.Broken = true, true);

            Replace(layers, "Vanilla: Death Text", () => GameScreensSettings.Hud && Main.LocalPlayer.dead && Main.LocalPlayer.spectating < 0,
                GameHud.DeathCard, () => GameHud.Broken = true, true);
            Replace(layers, "Vanilla: Settings Button", () => GameScreensSettings.Hud, GameHud.SettingsButton, () => GameHud.Broken = true, true);

            // The game's settings window stops every layer after it, and so does the Zênite's.
            Replace(layers, "Vanilla: Ingame Options", () => GameScreensSettings.Options && GameOptions.Wanted(),
                GameOptions.Draw, () => GameOptions.Broken = true, false);
        }

        private void Moved(List<GameInterfaceLayer> layers, string name, Func<Point> offset)
        {
            var index = layers.FindIndex(layer => layer.Name == name);
            if (index < 0 || ours.Contains(layers[index])) return;

            var old = layers[index] as LegacyGameInterfaceLayer;
            var original = old == null ? null : drawMethod.GetValue(old) as GameInterfaceDrawMethod;
            if (original == null) return;

            var replacement = new LegacyGameInterfaceLayer(name, () =>
            {
                if (!GameInventory.Showing || !Main.playerInventory) return original();

                var result = true;
                if (Guarded(name, () => GameInventory.Moved(offset(), () => result = original()), () => GameInventory.Broken = true)) return result;
                return true;
            }, old.ScaleType);

            ours.Add(replacement);
            layers[index] = replacement;
        }

        private void Replace(List<GameInterfaceLayer> layers, string name, Func<bool> use, Action draw, Action broke, bool goOn)
        {
            var index = layers.FindIndex(layer => layer.Name == name);
            if (index < 0 || ours.Contains(layers[index])) return;

            var old = layers[index] as LegacyGameInterfaceLayer;
            if (old == null) return;

            var original = drawMethod.GetValue(old) as GameInterfaceDrawMethod;
            if (original == null) return;

            var replacement = new LegacyGameInterfaceLayer(name, () =>
            {
                if (!use()) return original();

                var fine = Guarded(name, draw, broke);
                return fine ? goOn : original();
            }, old.ScaleType);

            ours.Add(replacement);
            layers[index] = replacement;
        }

        /// <summary>
        /// Nothing thrown here may reach the game's drawing, or the game closes. A screen that fails goes back to the
        /// game's own for the rest of the session.
        /// </summary>
        private static bool Guarded(string part, Action action, Action broke)
        {
            try
            {
                action();
                return true;
            }
            catch (Exception ex)
            {
                if (broke != null) broke();
                if (reported) return false;

                reported = true;
                try { File.AppendAllText("ZeniteMenu.log", DateTime.Now.ToString("s") + " GameScreens " + part + ": " + ex + Environment.NewLine); }
                catch { }

                return false;
            }
        }
    }
}
