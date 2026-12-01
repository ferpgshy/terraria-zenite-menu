using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using Terraria.GameInput;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// The menu: tabs down the left, and everything in the one picked on the right, each with its own switch.
    /// </summary>
    /// <remarks>
    /// The work is split by which of Terraria's own passes it belongs in. Typing and key presses are read in
    /// <see cref="Update"/>, from a plugin update hook, because the keys typed since the last tick can only be
    /// taken once. Everything to do with the mouse is done in <see cref="Draw"/>, from the draw hook, because that
    /// is the only point at which the mouse position and the window are measured the same way.
    /// </remarks>
    public partial class Panel
    {
        public const string FirstTab = "construir";

        public bool IsOpen { get; private set; }

        /// <summary>
        /// The binding that opens the menu, watched directly while it is open because plugin hotkeys are
        /// deliberately not delivered while it has the keyboard.
        /// </summary>
        public Hotkey ToggleKey;

        private string tab = FirstTab;

        private Page page;

        /// <summary>
        /// Where leaving the list of things to choose from goes back to.
        /// </summary>
        private Page pickerReturn;

        private readonly SettingEditor editor = new SettingEditor();
        private readonly IdPicker picker = new IdPicker();

        /// <summary>
        /// The feature waiting for a key to be pressed.
        /// </summary>
        private Feature capturing;

        /// <summary>
        /// The button that was clicked once and needs a second click, and how many ticks it has left to get it.
        /// </summary>
        private ActionOption armed;
        private int armedTicks;

        /// <summary>
        /// Plugins whose settings have been changed since the game started, some of which need a restart to notice.
        /// </summary>
        private readonly HashSet<PluginBase> changed = new HashSet<PluginBase>();
        private bool watching;

        private static string message;
        private static int messageTicks;

        /// <summary>
        /// The wheel movement for this tick, taken before the game can spend it on the hotbar.
        /// </summary>
        private int wheelNotches;

        private Keys[] heldLastTick = new Keys[0];

        /// <summary>
        /// Shows a short message at the bottom of the menu.
        /// </summary>
        public static void Say(string text)
        {
            message = text;
            messageTicks = 150;
        }

        #region Opening and closing

        public void Toggle()
        {
            if (IsOpen) Close();
            else Show();
        }

        public void Show()
        {
            if (IsOpen) return;

            Watch();

            IsOpen = true;

            // The menu wants the whole keyboard, so nothing else may be reading it at the same time.
            Main.playerInventory = false;
            Main.ClosePlayerChat();
            Main.chatText = "";

            messageTicks = 0;
            heldLastTick = Main.keyState.GetPressedKeys();
        }

        public void Close()
        {
            if (!IsOpen) return;

            IsOpen = false;

            Leave();
            TextBox.Unfocus();
            Gui.LetGo();

            capturing = null;
            armed = null;

            Main.blockInput = false;

            // Stops the key that closed the menu from also doing whatever the game has it bound to.
            if (ToggleKey != null && ToggleKey.Key != Keys.None)
                Main.blockKey = ToggleKey.Key.ToString();
        }

        /// <summary>
        /// Listens for changes to every plugin's settings, whichever way they are made.
        /// </summary>
        private void Watch()
        {
            if (watching) return;
            watching = true;

            foreach (var plugin in Loader.GetPlugins())
            {
                var owner = plugin;

                foreach (var setting in plugin.Settings)
                    setting.Changed += () => changed.Add(owner);
            }
        }

        private bool NeedsRestart(PluginBase plugin)
        {
            return plugin != null && plugin.RequiresRestart && changed.Contains(plugin);
        }

        #endregion

        #region Moving around

        private void GoTo(string id)
        {
            Leave();
            TextBox.Unfocus();

            tab = id;
            scroll = scrollTarget = 0;
        }

        private void Open(ActionOption option)
        {
            TextBox.Unfocus();

            page = option.Opens;
            pickerReturn = Page.None;

            editor.Forget();
            rowScroll.Reset();

            if (page == Page.Picker) picker.Open(option.List);
            else if (page == Page.Keys) ListKeys();
        }

        /// <summary>
        /// Goes back to the tab from whatever page was opened on it.
        /// </summary>
        private void Leave()
        {
            if (page == Page.Picker) picker.Close();

            page = Page.None;
            editor.Forget();
        }

        private void LeavePicker()
        {
            picker.Close();

            page = pickerReturn;
            pickerReturn = Page.None;
        }

        /// <summary>
        /// Goes back one step, closing the menu when there is nothing left to go back from.
        /// </summary>
        private void Back()
        {
            if (page == Page.Picker) LeavePicker();
            else if (page != Page.None) Leave();
            else Close();
        }

        private void MoveTab(int by)
        {
            var ids = FeatureList.Tabs.Select(found => found.Id).ToList();
            GoTo(ids[(ids.IndexOf(tab) + by + ids.Count) % ids.Count]);
        }

        private Tab Current()
        {
            return FeatureList.Tabs.First(found => found.Id == tab);
        }

        #endregion

        #region Using things

        private void Turn(Feature feature)
        {
            if (feature.Blocked != null) return;

            var on = !feature.On;

            Pending.Add(() =>
            {
                feature.Set(on);

                if (NeedsRestart(feature.Plugin)) Say("Reinicie o jogo para aplicar tudo.");
            });
        }

        private void Use(ActionOption option)
        {
            if (option.Blocked != null) return;

            if (option.Opens != Page.None)
            {
                Open(option);
                return;
            }

            if (option.Confirm && armed != option)
            {
                armed = option;
                armedTicks = 150;
                return;
            }

            armed = null;
            TextBox.Unfocus();

            Pending.Add(option.Run);

            if (option.Done != null) Say(option.Done);
            if (option.ClosesMenu) Close();
        }

        #endregion

        #region Update

        /// <summary>
        /// Takes the wheel before the game spends it on the hotbar. Called from a hook that runs early in the tick.
        /// </summary>
        public void TakeScrollWheel()
        {
            if (!IsOpen)
            {
                wheelNotches = 0;
                return;
            }

            wheelNotches = PlayerInput.ScrollWheelDelta / 120;

            PlayerInput.ScrollWheelDelta = 0;
            PlayerInput.ScrollWheelDeltaForUI = 0;
        }

        /// <summary>
        /// Reads the keyboard for this tick. Called once a tick.
        /// </summary>
        public void Update()
        {
            if (messageTicks > 0) messageTicks--;
            if (armedTicks > 0 && --armedTicks == 0) armed = null;

            if (!IsOpen) return;

            // Terraria draws its interface layers for the in game interface only, so the menu cannot be seen over
            // either of these. Closing it hands the keyboard back rather than leaving it held by a window that is
            // no longer on screen.
            if (Main.gameMenu || Main.mapFullscreen)
            {
                Close();
                return;
            }

            // Keeps the game's own keys, including the plugin loader's hotkeys, off the keyboard while the menu has
            // it. WritingText empties the key list PlayerInput builds its triggers from; blockInput stops the
            // inventory and creative menu keys, which are read apart from those triggers.
            Main.blockInput = true;
            PlayerInput.WritingText = true;

            var held = Main.keyState.GetPressedKeys();

            if (capturing != null || editor.Capturing != null) Capture(held);
            else if (TogglePressed(held)) Close();
            else if (!TextBox.AnyFocused)
            {
                if (JustPressed(held, Keys.Escape)) Back();
                else if (page == Page.None)
                {
                    if (JustPressed(held, Keys.Down)) MoveTab(1);
                    else if (JustPressed(held, Keys.Up)) MoveTab(-1);
                }
            }

            heldLastTick = held;

            if (!IsOpen) return;

            TextBox.UpdateFocused();

            if (page == Page.Picker) picker.Update();
        }

        /// <summary>
        /// Binds whatever is waiting for a key to the next one pressed. Escape leaves it without one.
        /// </summary>
        private void Capture(Keys[] held)
        {
            foreach (var key in held)
            {
                if (IsModifier(key) || !JustPressed(held, key)) continue;

                var feature = capturing;
                var setting = editor.Capturing;

                capturing = null;
                editor.Capturing = null;

                // Something that only takes a key on its own has no room for the modifiers.
                var plain = feature != null ? feature.KeyIsPlain : setting.ValueType == typeof(Keys);

                var binding = key == Keys.Escape ? "None" : (plain ? "" : Modifiers(held)) + key;

                try
                {
                    if (feature != null) feature.Bind(binding);
                    else setting.SetFrom(binding);
                }
                catch (Exception)
                {
                    Say("Essa tecla não pode ser usada aqui.");
                }

                // Stops the key it was just bound to from firing on the very press that bound it.
                Main.blockKey = key.ToString();
                return;
            }
        }

        private static string Modifiers(Keys[] held)
        {
            return (Held(held, Keys.LeftControl, Keys.RightControl) ? "Control," : "") +
                   (Held(held, Keys.LeftShift, Keys.RightShift) ? "Shift," : "") +
                   (Held(held, Keys.LeftAlt, Keys.RightAlt) ? "Alt," : "");
        }

        private bool TogglePressed(Keys[] held)
        {
            if (ToggleKey == null || ToggleKey.Key == Keys.None) return false;

            // While something is being typed, only a key that types nothing can mean anything else.
            if (TextBox.AnyFocused && !TypesNothing(ToggleKey.Key)) return false;
            if (!JustPressed(held, ToggleKey.Key)) return false;

            if (ToggleKey.IgnoreModifierKeys) return true;

            return Held(held, Keys.LeftControl, Keys.RightControl) == ToggleKey.Control &&
                   Held(held, Keys.LeftShift, Keys.RightShift) == ToggleKey.Shift &&
                   Held(held, Keys.LeftAlt, Keys.RightAlt) == ToggleKey.Alt;
        }

        private static bool TypesNothing(Keys key)
        {
            return key == Keys.Insert || (key >= Keys.F1 && key <= Keys.F24);
        }

        private bool JustPressed(Keys[] held, Keys key)
        {
            return Contains(held, key) && !Contains(heldLastTick, key);
        }

        private static bool Held(Keys[] held, Keys left, Keys right)
        {
            return Contains(held, left) || Contains(held, right);
        }

        private static bool Contains(Keys[] keys, Keys key)
        {
            return Array.IndexOf(keys, key) >= 0;
        }

        private static bool IsModifier(Keys key)
        {
            return key == Keys.LeftControl || key == Keys.RightControl ||
                   key == Keys.LeftShift || key == Keys.RightShift ||
                   key == Keys.LeftAlt || key == Keys.RightAlt;
        }

        #endregion
    }
}
