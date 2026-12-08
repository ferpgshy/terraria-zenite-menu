using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// Things clicked in the menu and not done yet. Clicks are read while drawing, and the game's state should only
    /// be changed while updating.
    /// </summary>
    public static class Pending
    {
        private static readonly Queue<Action> actions = new Queue<Action>();

        public static void Add(Action action)
        {
            if (action != null) actions.Enqueue(action);
        }

        /// <summary>
        /// Does what was clicked since the last tick. Called once a tick, whether or not the menu is open.
        /// </summary>
        public static void Run()
        {
            while (actions.Count > 0)
            {
                var action = actions.Dequeue();

                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    Main.NewText("A ação não funcionou: " + ex.Message, 230, 130, 130);
                }
            }
        }
    }

    /// <summary>
    /// What to warn the player about before they use something.
    /// </summary>
    public enum Note
    {
        None,

        /// <summary>
        /// Does nothing at all in multiplayer.
        /// </summary>
        Solo,

        /// <summary>
        /// Only does part of its work in multiplayer.
        /// </summary>
        Partial,

        /// <summary>
        /// Can cause trouble, which the description explains.
        /// </summary>
        Careful
    }

    /// <summary>
    /// A key the menu itself keeps, for switching something that has no key in its plugin.
    /// </summary>
    public sealed class MenuKey
    {
        /// <summary>
        /// What the names of these keys start with, where a plugin's would have the name of the plugin.
        /// </summary>
        public const string Section = "Menu";

        private const string StoreSection = "Teclas";

        private readonly string id;

        public readonly Hotkey Hotkey;

        public MenuKey(string id, Action action)
        {
            this.id = id;

            Hotkey = new Hotkey { Name = Section + "." + id, Action = action };
            Read(MenuStore.Read(StoreSection, id, "None"));

            Loader.RegisterHotkey(Hotkey);
        }

        public void Set(string binding)
        {
            Read(binding);
            MenuStore.Write(StoreSection, id, Hotkey.ToBinding());
        }

        /// <summary>
        /// Changes the key in place, since the loader holds on to the object it was given.
        /// </summary>
        private void Read(string binding)
        {
            var parsed = Loader.ParseHotkey(binding) ?? new Hotkey();

            Hotkey.Key = parsed.Key;
            Hotkey.Control = parsed.Control;
            Hotkey.Shift = parsed.Shift;
            Hotkey.Alt = parsed.Alt;
        }
    }

    /// <summary>
    /// One thing the player can switch on and off. It may be a whole plugin, one of a plugin's settings, or
    /// something going on in the world.
    /// </summary>
    public sealed class Feature
    {
        public string Id;
        public string Name;
        public string About;
        public Note Note;
        public PluginBase Plugin;

        /// <summary>
        /// Reads what the game or the plugin says rather than what was last clicked, so that the switch is never
        /// wrong about what is really happening.
        /// </summary>
        public Func<bool> Get;
        public Action<bool> Set;

        /// <summary>
        /// What is done every time it is used, for something that is done rather than switched on. It is never on,
        /// and has a button where the switch would be.
        /// </summary>
        public Action Once;

        /// <summary>
        /// What the button of something that is done says.
        /// </summary>
        public string UseLabel = "Usar";

        /// <summary>
        /// Whether the menu has to get out of the way once this is on for it to be of any use.
        /// </summary>
        public bool ClosesMenu;

        /// <summary>
        /// Whether it is only ever used from the menu.
        /// </summary>
        public bool NoKey;

        /// <summary>
        /// The reason it cannot be used right now, or null when it can.
        /// </summary>
        public Func<string> Blocker;

        /// <summary>
        /// Something about the menu, or going on in the world, where it can also start by itself. Left out of the
        /// list of what is on, and not touched by switching everything off.
        /// </summary>
        public bool Quiet;

        /// <summary>
        /// Something to never lose sight of, which is among the first in the list of what is on.
        /// </summary>
        public bool Urgent;

        /// <summary>
        /// Something the Legit does not have: left out of the Full's Legit mode, where its key does nothing.
        /// </summary>
        public bool FullOnly;

        /// <summary>
        /// The plugin's own key, if it has one for this. Everything else is given one by the menu.
        /// </summary>
        public Setting KeySetting;
        public MenuKey OwnKey;

        public readonly List<Option> Options = new List<Option>();

        public string Blocked
        {
            get
            {
                if (FullOnly && Edition.Legit) return "Só no Absoluto. Saia do modo Essencial no menu.";
                if (Note == Note.Solo && Main.netMode != 0 && !ServerLink.Active) return Option.SoloOnly;

                return Blocker == null ? null : Blocker();
            }
        }

        public bool On
        {
            get { return Get() && !(Note == Note.Solo && Main.netMode != 0 && !ServerLink.Active); }
        }

        /// <summary>
        /// The key as it is written down, whichever kind it is.
        /// </summary>
        public string Binding
        {
            get
            {
                if (KeySetting != null) return KeySetting.Serialize();

                return OwnKey == null ? "None" : OwnKey.Hotkey.ToBinding();
            }
        }

        /// <summary>
        /// The key as the loader knows it, or null for a plain key that is only ever held down.
        /// </summary>
        public Hotkey Hotkey
        {
            get
            {
                if (OwnKey != null) return OwnKey.Hotkey;

                var setting = KeySetting as Setting<Hotkey>;
                return setting == null ? null : setting.Value;
            }
        }

        public bool HasKey
        {
            get { return KeySetting != null || OwnKey != null; }
        }

        public void Bind(string binding)
        {
            if (KeySetting != null) KeySetting.SetFrom(binding);
            else if (OwnKey != null) OwnKey.Set(binding);
        }

        public bool KeyIsPlain
        {
            get { return KeySetting != null && KeySetting.ValueType == typeof(Keys); }
        }

        /// <summary>
        /// Switches it over, or does it, with its key. What was switched is said in chat, since the menu is not there
        /// to show it.
        /// </summary>
        public void ToggleWithKey()
        {
            var blocked = Blocked;

            if (blocked != null)
            {
                Main.NewText(Name + ": " + blocked, 230, 190, 110);
                return;
            }

            if (Once != null)
            {
                Once();
                return;
            }

            var on = !On;

            Set(on);
            Main.NewText(Name + ": " + (on ? "ligado" : "desligado"), 170, 170, 170);
        }
    }

    /// <summary>
    /// Something that can be adjusted or used, under a feature or on its own.
    /// </summary>
    public abstract class Option
    {
        /// <summary>
        /// Hosting a game starts a server of its own, which is as much of one as anybody else's.
        /// </summary>
        public const string SoloOnly = "Só funciona no singleplayer, ou sendo o host no Criar e Jogar com o servidor com patch.";

        public string Name;
        public bool Solo;

        /// <summary>
        /// Whether it is there right now, for something that only makes sense at times, or null for always.
        /// </summary>
        public Func<bool> Shown;

        public bool IsShown
        {
            get { return Shown == null || Shown(); }
        }

        /// <summary>
        /// The reason it cannot be used right now, or null when it can.
        /// </summary>
        public Func<string> Blocker;

        public string Blocked
        {
            get
            {
                if (Solo && Main.netMode != 0 && !ServerLink.Active) return SoloOnly;

                return Blocker == null ? null : Blocker();
            }
        }
    }

    /// <summary>
    /// A number, which may be kept in more than one setting when the menu treats them as one.
    /// </summary>
    public sealed class RangeOption : Option
    {
        public Setting[] Settings;
        public double Minimum;
        public double Maximum;
        public double Step = 1;
        public string Unit = "";

        /// <summary>
        /// What a saved value is multiplied by to be shown, for one saved as a fraction but shown as a percentage.
        /// </summary>
        public double Scale = 1;

        public double Value
        {
            get
            {
                double saved;
                double.TryParse(Settings[0].Serialize(), NumberStyles.Float, CultureInfo.InvariantCulture, out saved);

                return Math.Round(saved * Scale, 2);
            }
        }

        public void Apply(double shown)
        {
            var value = shown / Scale;

            foreach (var setting in Settings)
            {
                var type = setting.ValueType;
                var whole = type != typeof(float) && type != typeof(double);

                setting.SetFrom(Math.Round(value, whole ? 0 : 4).ToString(CultureInfo.InvariantCulture));
            }
        }

        public string Show(double value)
        {
            return Math.Round(value, Step < 1 ? 1 : 0).ToString(CultureInfo.CurrentCulture) + Unit;
        }
    }

    public sealed class SwitchOption : Option
    {
        public Setting[] Settings;

        public bool On
        {
            get { return Settings[0].Serialize() == "true"; }
        }

        public void Turn(bool on)
        {
            foreach (var setting in Settings)
                setting.SetFrom(on ? "true" : "false");
        }
    }

    public sealed class ChoiceOption : Option
    {
        public string[] Labels;
        public Func<int> Get;
        public Action<int> Set;
    }

    /// <summary>
    /// A page that takes the place of the tab it was opened from.
    /// </summary>
    public enum Page
    {
        None,
        Picker,
        Prefixes,
        Keys,
        Advanced
    }

    public sealed class ActionOption : Option
    {
        public string Tip;
        public Action Run;

        /// <summary>
        /// The words on the button worked out when it is drawn, for one that says how things stand, or null for Name.
        /// </summary>
        public Func<string> Label;

        /// <summary>
        /// What to say at the bottom of the menu once it is done, for something that says nothing itself.
        /// </summary>
        public string Done;

        /// <summary>
        /// Asks for a second click, for something that cannot be undone.
        /// </summary>
        public bool Confirm;

        /// <summary>
        /// Whether the menu has to get out of the way for this to be seen, or to work at all.
        /// </summary>
        public bool ClosesMenu;

        /// <summary>
        /// The page it opens instead of doing anything, with the list or the plugin the page is about.
        /// </summary>
        public Page Opens;
        public Setting List;
        public PluginBase Plugin;
    }

    /// <summary>
    /// Buttons side by side.
    /// </summary>
    public sealed class ButtonGroup
    {
        public readonly List<ActionOption> Buttons = new List<ActionOption>();
    }

    /// <summary>
    /// Lines that say how something stands, read again every time they are drawn. A line can start with a coloured
    /// dot, as a player's team colour.
    /// </summary>
    public sealed class Notice
    {
        public Func<List<NoticeLine>> Lines;
    }

    public sealed class NoticeLine
    {
        public string Text;
        public Color? Dot;
        public bool Dim;
    }

    /// <summary>
    /// Features shown as small blocks with nothing but a name and a switch.
    /// </summary>
    public sealed class TileGroup
    {
        public readonly List<Feature> Features = new List<Feature>();
    }

    /// <summary>
    /// Something that is done, shown with a picture, how it stands now and something else to do first.
    /// </summary>
    public sealed class Card
    {
        public Feature Feature;
        public ActionOption Other;

        /// <summary>
        /// Draws the picture, as large as it can be inside an area.
        /// </summary>
        public Action<Rectangle> Picture;

        /// <summary>
        /// How it stands now, in a word or two, or null when there is nothing to say.
        /// </summary>
        public Func<string> State;
    }

    /// <summary>
    /// A block of a tab. It holds features, cards, options, button and tile groups, and catalogues, in the order they
    /// are shown.
    /// </summary>
    public sealed class Section
    {
        public string Name;
        public bool Solo;

        /// <summary>
        /// For a section that is only solo some of the time, such as a catalogue with a tab that works online: whether
        /// it is right now. Null means always, when <see cref="Solo"/>.
        /// </summary>
        public Func<bool> SoloNow;

        public bool ShowsSolo
        {
            get { return Solo && (SoloNow == null || SoloNow()); }
        }

        /// <summary>
        /// Takes up both columns.
        /// </summary>
        public bool Wide;

        public readonly List<object> Items = new List<object>();

        public Section(string name, params object[] items)
        {
            Name = name;

            // Whatever belongs to a plugin that is not installed was never made.
            foreach (var item in items)
                if (item != null) Items.Add(item);
        }
    }

    /// <summary>
    /// What a tab shows in place of sections, for something that needs the whole page, such as a list beside the
    /// details of what is picked in it.
    /// </summary>
    public interface ITabBody
    {
        /// <summary>
        /// Draws it, and reads the mouse over it. The wheel notches are this frame's, for whatever scrolls under the
        /// mouse.
        /// </summary>
        void Draw(Rectangle area, int wheelNotches);

        /// <summary>
        /// Goes back one step inside it. Returns false when there was nothing to go back from.
        /// </summary>
        bool Back();
    }

    public sealed class Tab
    {
        public string Id;
        public string Name;
        public string Icon;

        public readonly List<Section> Sections = new List<Section>();

        /// <summary>
        /// What the tab shows instead of sections, or null for a tab of sections.
        /// </summary>
        public ITabBody Body;

        public Tab(string id, string name, string icon, params Section[] sections)
        {
            Id = id;
            Name = name;
            Icon = icon;

            foreach (var section in sections)
                if (section.Items.Count > 0) Sections.Add(section);
        }

        public Tab(string id, string name, string icon, ITabBody body)
        {
            Id = id;
            Name = name;
            Icon = icon;
            Body = body;
        }

        public IEnumerable<Feature> Features
        {
            get
            {
                foreach (var section in Sections)
                {
                    foreach (var item in section.Items)
                    {
                        var feature = item as Feature;
                        if (feature != null) yield return feature;

                        var card = item as Card;
                        if (card != null) yield return card.Feature;

                        var tiles = item as TileGroup;
                        if (tiles == null) continue;

                        foreach (var tile in tiles.Features) yield return tile;
                    }
                }
            }
        }
    }
}
