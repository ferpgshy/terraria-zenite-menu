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
        private const string FavoritesTab = "favoritos";
        private const string SettingsTab = "ajustes";

        public bool IsOpen { get; private set; }

        /// <summary>
        /// Whether the menu is open, for whatever else is drawn over the game.
        /// </summary>
        public static bool IsShown { get; private set; }

        /// <summary>
        /// The binding that opens the menu, watched directly while it is open because plugin hotkeys are
        /// deliberately not delivered while it has the keyboard.
        /// </summary>
        public Hotkey ToggleKey;

        private string tab = "jogador";

        private Page page;
        private ActionOption opener;

        /// <summary>
        /// Where leaving the list of things to choose from goes back to.
        /// </summary>
        private Page pickerReturn;

        private readonly TextBox search = new TextBox { Placeholder = "Buscar função" };
        private readonly List<Section> results = new List<Section>();
        private string searched = "";

        private readonly SettingEditor editor = new SettingEditor();
        private readonly IdPicker picker = new IdPicker();
        private readonly Catalog prefixes = new Catalog(Catalog.Kind.Prefixes);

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

        private static bool dismissed;

        /// <summary>
        /// The tab to open the menu on in its next update, for a key or a command used with the menu closed.
        /// </summary>
        private static string requestedTab;

        /// <summary>
        /// The wheel movement for this tick, taken before the game can spend it on the hotbar.
        /// </summary>
        private int wheelNotches;

        private Keys[] heldLastTick = new Keys[0];

        /// <summary>
        /// Shows a message at the bottom of the menu, for longer the longer it is.
        /// </summary>
        public static void Say(string text)
        {
            message = text;
            messageTicks = Math.Max(150, text.Length * 5);
        }

        /// <summary>
        /// Closes the menu in its next update, for something used from it that has to be seen.
        /// </summary>
        public static void Dismiss()
        {
            dismissed = true;
        }

        /// <summary>
        /// Opens the menu on a tab in its next update, once whatever asked for it, such as the chat, is out of the way.
        /// </summary>
        public static void Request(string tabId)
        {
            requestedTab = tabId;
        }

        /// <summary>
        /// Says how something turned out, both in chat and at the bottom of the menu, since it can be used with the
        /// menu open or closed.
        /// </summary>
        public static void Tell(string text, bool refused = false)
        {
            // Inside the server, it goes to whoever asked.
            if (ServerLink.IsServer)
            {
                ServerLink.Tell(text, refused);
                return;
            }

            Say(text);

            if (refused) Main.NewText(text, 230, 190, 110);
            else Main.NewText(text, 170, 170, 170);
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

            if (!TabIds().Contains(tab)) tab = FeatureList.Tabs[0].Id;

            IsOpen = IsShown = true;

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

            IsOpen = IsShown = false;

            Leave();
            TextBox.Unfocus();
            Gui.LetGo();

            capturing = null;
            armed = null;
#if !LIGHT
            lockFocused = false;
#endif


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
            search.Text = "";
            scroll = scrollTarget = 0;
        }

        /// <summary>
        /// The Full's Legit mode on or off. Done in the next update, since the menu is going through its tabs now.
        /// </summary>
        private void SwitchEdition()
        {
#if !LIGHT
            var legit = !Edition.Legit;

            Pending.Add(() =>
            {
                Edition.SetLegit(legit);
                LegitMode.Update();

                Leave();
                if (!TabIds().Contains(tab)) tab = FeatureList.Tabs[0].Id;
                scroll = scrollTarget = 0;

                Say(legit
                    ? "Modo Essencial: só as funções do Essencial. As do Absoluto ficaram guardadas."
                    : "De volta ao Absoluto: as funções voltaram como estavam.");
            });
#endif
        }

        private void Open(ActionOption option)
        {
            TextBox.Unfocus();

            opener = option;
            page = option.Opens;
            pickerReturn = Page.None;

            editor.Forget();
            rowScroll.Reset();

            if (page == Page.Picker) picker.Open(option.List);
            else if (page == Page.Keys) ListKeys();
            else if (page == Page.Advanced) ListSettings(option.Plugin);
        }

        /// <summary>
        /// Goes back to the tab from whatever page was opened on it.
        /// </summary>
        private void Leave()
        {
            if (page == Page.Picker) picker.Close();

            page = Page.None;
            opener = null;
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
            if (ModUpdate.IsOutdated)
            {
                Close();
                return;
            }
#if !LIGHT
            if (FullLock.IsLocked)
            {
                Close();
                return;
            }
#endif
            if (page == Page.Picker) LeavePicker();
            else if (page != Page.None) Leave();
            else if (search.Text.Length > 0) search.Text = "";
            else if (Body == null || !Body.Back()) Close();
        }

        /// <summary>
        /// What the picked tab shows instead of sections, while nothing is being searched for, or null.
        /// </summary>
        private ITabBody Body
        {
            get
            {
                if (page != Page.None || search.Text.Trim().Length > 0 || tab == FavoritesTab) return null;

                var found = FeatureList.Tabs.FirstOrDefault(each => each.Id == tab);
                return found == null ? null : found.Body;
            }
        }

        private List<string> TabIds()
        {
            var ids = new List<string> { FavoritesTab };
            ids.AddRange(FeatureList.Tabs.Select(found => found.Id));

            return ids;
        }

        private void MoveTab(int by)
        {
            var ids = TabIds();
            GoTo(ids[(ids.IndexOf(tab) + by + ids.Count) % ids.Count]);
        }

        /// <summary>
        /// What the page shows: the results of the search, or the tab that is picked.
        /// </summary>
        private List<Section> Shown()
        {
            var text = PtBr.Fold(search.Text.Trim());

            if (text != searched)
            {
                searched = text;
                scroll = scrollTarget = 0;

                Search(text);
            }

            if (text.Length > 0) return results;

            if (tab == FavoritesTab) return FavoriteSections();

            return FeatureList.Tabs.First(found => found.Id == tab).Sections;
        }

        private List<Section> favoriteSections;
        private string favoritesShown;

        /// <summary>
        /// The favourites, each under the tab it comes from and in that tab's order, so that the page reads like the
        /// tabs themselves and fills both columns. Worked out again only when the favourites change.
        /// </summary>
        private List<Section> FavoriteSections()
        {
            var all = Favorites.All;
            var key = string.Join(",", all.Select(feature => feature.Id).ToArray());

            if (favoriteSections != null && key == favoritesShown) return favoriteSections;

            favoritesShown = key;
            favoriteSections = new List<Section>();

            if (all.Count == 0)
            {
                // Empty, the page says how to add some.
                favoriteSections.Add(new Section("Seus favoritos", new object[0]));
                return favoriteSections;
            }

            var placed = new HashSet<Feature>();

            foreach (var found in FeatureList.Tabs)
            {
                var here = found.Features.Where(feature => all.Contains(feature) && placed.Add(feature)).ToArray<object>();
                if (here.Length > 0) favoriteSections.Add(new Section(found.Name, here));
            }

            var rest = all.Where(feature => !placed.Contains(feature)).ToArray<object>();
            if (rest.Length > 0) favoriteSections.Add(new Section("Outros", rest));

            return favoriteSections;
        }


        /// <summary>
        /// Finds features in every tab, by name or by what they do, with or without accents.
        /// </summary>
        private void Search(string text)
        {
            results.Clear();

            if (text.Length == 0) return;

            foreach (var found in FeatureList.Tabs)
            {
                var matches = new List<object>();

                foreach (var section in found.Sections)
                {
                    // A section whose name is searched for comes whole, with everything in it.
                    if (Has(section.Name, text))
                    {
                        matches.AddRange(section.Items);
                        continue;
                    }

                    foreach (var item in section.Items)
                    {
                        var feature = item as Feature;
                        if (feature != null)
                        {
                            if (Matches(feature, text)) matches.Add(feature);
                            continue;
                        }

                        var card = item as Card;
                        if (card != null)
                        {
                            if (Matches(card.Feature, text)) matches.Add(card);
                            continue;
                        }

                        var tiles = item as TileGroup;
                        if (tiles != null)
                        {
                            matches.AddRange(tiles.Features.Where(tile => Matches(tile, text)));
                            continue;
                        }

                        var buttons = item as ButtonGroup;
                        if (buttons != null)
                        {
                            var hits = new ButtonGroup();
                            hits.Buttons.AddRange(buttons.Buttons.Where(button => Has(button.Name + " " + button.Tip, text)));
                            if (hits.Buttons.Count > 0) matches.Add(hits);
                            continue;
                        }

                        var option = item as Option;
                        if (option != null && Has(option.Name, text)) matches.Add(option);
                    }
                }

                if (matches.Count > 0) results.Add(new Section(found.Name, matches.ToArray()));
            }
        }

        private static bool Has(string words, string text)
        {
            return !string.IsNullOrEmpty(words) && PtBr.Fold(words).IndexOf(text, StringComparison.Ordinal) >= 0;
        }

        /// <summary>
        /// A feature is found by its name, what it does, or the name of any of its options, such as "Gastar mana".
        /// </summary>
        private static bool Matches(Feature feature, string text)
        {
            if (feature == null) return false;
            if (Has(feature.Name + " " + feature.About, text)) return true;

            foreach (var option in feature.Options)
                if (option != null && Has(option.Name, text)) return true;

            return false;
        }

        #endregion

        #region Using things

        private void Turn(Feature feature)
        {
            if (feature.Blocked != null) return;

            if (feature.Once != null)
            {
                Pending.Add(feature.Once);
                return;
            }

            var on = !feature.On;

            Pending.Add(() =>
            {
                feature.Set(on);

                if (NeedsRestart(feature.Plugin)) Say("Reinicie o jogo para aplicar tudo.");
            });

            if (on && feature.ClosesMenu) Close();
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

        private static void TurnAllOff()
        {
            Pending.Add(() =>
            {
                FeatureList.TurnAllOff();
                Say("Tudo desligado");
            });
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

            if (dismissed)
            {
                dismissed = false;
                Close();
            }

            if (requestedTab != null)
            {
                var wanted = requestedTab;
                requestedTab = null;

                if (!Main.gameMenu && !Main.mapFullscreen && TabIds().Contains(wanted))
                {
                    Show();
                    GoTo(wanted);
                }
            }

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
            else if (TextBox.AnyFocused && JustPressed(held, Keys.Escape))
            {
                // Esc in a box leaves the box; in an empty search, it closes the menu too, as anywhere else.
                var empty = search.Text.Length == 0 && page == Page.None;
                TextBox.Unfocus();
                if (empty) Back();
            }
            else if (!TextBox.AnyFocused)
            {
                if (JustPressed(held, Keys.Escape)) Back();
                else if (page == Page.None && search.Text.Length == 0)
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
