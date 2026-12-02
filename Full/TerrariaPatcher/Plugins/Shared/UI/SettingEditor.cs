using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using PluginLoader;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// Draws one setting as a row of label, a control to match its type, and an arrow that puts it back to the
    /// value its plugin declared.
    /// </summary>
    public class SettingEditor
    {
        /// <summary>
        /// What the window should do next as a result of the row being clicked, for the things a row cannot do on
        /// its own because they replace what the window is showing.
        /// </summary>
        public enum Request
        {
            None,
            OpenPicker
        }

        /// <summary>
        /// The text boxes, kept between frames because a box being edited holds text that is not in the setting yet.
        /// </summary>
        private readonly Dictionary<Setting, TextBox> boxes = new Dictionary<Setting, TextBox>();

        /// <summary>
        /// The hotkey setting listening for a key, if any. Cleared once a key arrives, by the window's update.
        /// </summary>
        public Setting Capturing;

        public void Forget()
        {
            boxes.Clear();
            Capturing = null;
        }

        public Request Draw(Setting setting, Rectangle row)
        {
            const int resetWidth = 26;
            const int gap = 10;

            var labelWidth = (int) (row.Width * 0.42f);
            var label = new Rectangle(row.X, row.Y, labelWidth, row.Height);
            var control = new Rectangle(row.X + labelWidth + gap, row.Y,
                row.Width - labelWidth - gap - resetWidth - gap, row.Height);
            var reset = new Rectangle(row.Right - resetWidth, row.Y, resetWidth, row.Height);

            if (Gui.Hover(row)) Gui.Tooltip(PtBr.Tip(setting));

            Gui.TextLeftCentered(Gui.Fit(PtBr.Label(setting), label.Width), label, Gui.TextNormal);

            var request = DrawControl(setting, control);

            if (Gui.ResetButton(reset, !setting.IsDefault, "Voltar para: " + DescribeDefault(setting)))
            {
                Reset(setting);
                return Request.None;
            }

            return request;
        }

        private Request DrawControl(Setting setting, Rectangle area)
        {
            var type = setting.ValueType;

            if (type == typeof(bool))
            {
                DrawBool(setting, area);
                return Request.None;
            }

            if (type == typeof(Hotkey))
            {
                DrawHotkey(setting, area);
                return Request.None;
            }

            if (type == typeof(Keys))
            {
                DrawKey(setting, area, 0);
                return Request.None;
            }

            if (type.IsEnum)
            {
                DrawEnum(setting, area);
                return Request.None;
            }

            if (IdPicker.CanEdit(setting)) return DrawIdChoice(setting, area);

            DrawText(setting, area);
            return Request.None;
        }

        #region Controls

        private void DrawBool(Setting setting, Rectangle area)
        {
            var on = setting.Serialize() == "true";
            var box = new Rectangle(area.X, area.Y + (area.Height - Gui.SwitchHeight) / 2, Gui.SwitchWidth, Gui.SwitchHeight);

            if (Gui.Switch(box, "setting." + setting.FullName, on))
                Set(setting, on ? "false" : "true");
        }

        private static string OnOff(bool on)
        {
            return on ? "Ligado" : "Desligado";
        }

        /// <summary>
        /// The mark put beside a binding that another hotkey also acts on.
        /// </summary>
        private const string ConflictMark = "[!]";

        private void DrawHotkey(Setting setting, Rectangle area)
        {
            var listening = ReferenceEquals(Capturing, setting);
            var hotkey = ((Setting<Hotkey>) setting).Value;
            var conflicted = !listening && (Loader.HasConflicts(hotkey) || Loader.HasGameConflicts(hotkey));
            var markWidth = conflicted ? (int) Gui.Measure(ConflictMark).X + 10 : 0;

            var box = DrawKey(setting, area, markWidth);

            if (conflicted)
            {
                var mark = new Rectangle(box.Right, box.Y, markWidth, box.Height);

                Gui.TextCentered(ConflictMark, mark, Gui.TextWarn);

                // Drawn after the row's own tooltip, so hovering the mark says what the clash is rather than what
                // the setting does.
                if (Gui.Hover(mark)) Gui.Tooltip(DescribeConflicts(hotkey));
            }
        }

        /// <summary>
        /// A key, or a key with its modifiers, changed by clicking it and pressing another. Returns the box it was
        /// drawn in.
        /// </summary>
        private Rectangle DrawKey(Setting setting, Rectangle area, int reserved)
        {
            var listening = ReferenceEquals(Capturing, setting);
            var text = listening ? "aperte uma tecla (Esc limpa)" : KeyNames.Describe(setting.Serialize());

            var box = new Rectangle(area.X, area.Y + 2, Math.Min(area.Width - reserved, 250), area.Height - 4);
            var hovered = Gui.Hover(box);

            Gui.Fill(box, listening ? Gui.RowSelected : Gui.PanelInner);
            Gui.Border(box, listening || hovered ? Gui.RowSelected : Gui.Divider);
            Gui.TextCentered(Gui.Fit(text, box.Width - 8), box, listening ? Gui.TextOnSelected : Gui.TextNormal);

            if (Gui.Click(box))
            {
                TextBox.Unfocus();
                Capturing = listening ? null : setting;
            }

            return box;
        }

        /// <summary>
        /// What else the key is bound to, whether any of it is switched off and so not acting for now, and which
        /// of it is one of Terraria's own controls.
        /// </summary>
        public static string DescribeConflicts(Hotkey hotkey)
        {
            var text = KeyNames.Describe(hotkey.ToBinding()) + " também é usada em:";

            foreach (var other in Loader.GetConflicts(hotkey))
            {
                text += "\n- " + PtBr.Describe(other);

                if (other.Owner != null && !other.Owner.Enabled) text += " (desligado)";
            }

            var controls = Loader.GetGameConflicts(hotkey);

            foreach (var control in controls)
                text += "\n- Terraria: " + PtBr.Control(control);

            // Terraria reads its own controls from the key alone, so one of them clashes with a hotkey that asks
            // for a modifier as well, which is worth saying rather than leaving to look like a mistake.
            if (controls.Count > 0 && (hotkey.Control || hotkey.Shift || hotkey.Alt))
                text += "\nOs controles do Terraria ignoram Ctrl, Shift e Alt, então os dois vão funcionar juntos.";

            return text;
        }

        private void DrawEnum(Setting setting, Rectangle area)
        {
            var names = Enum.GetNames(setting.ValueType);
            if (names.Length == 0) return;

            var current = Array.IndexOf(names, setting.Serialize());
            if (current < 0) current = 0;

            var labels = new string[names.Length];
            for (var i = 0; i < names.Length; i++)
                labels[i] = PtBr.Option(names[i]);

            // Every choice on show is clearer than one at a time, where there is room for them all.
            if (Gui.ChipsWidth(labels) <= area.Width)
            {
                int height;
                var clicked = Gui.Chips(
                    new Rectangle(area.X, area.Y + (area.Height - Gui.ChipHeight) / 2, area.Width, Gui.ChipHeight),
                    labels, current, out height);

                if (clicked >= 0 && clicked != current) Set(setting, names[clicked]);
                return;
            }

            var arrow = 22;
            var left = new Rectangle(area.X, area.Y, arrow, area.Height);
            var right = new Rectangle(area.X + Math.Min(area.Width, 210) - arrow, area.Y, arrow, area.Height);
            var middle = new Rectangle(left.Right, area.Y, right.X - left.Right, area.Height);

            Gui.TextCentered(Gui.ArrowLeft, left, Gui.Hover(left) ? Gui.TextHot : Gui.TextNormal);
            Gui.TextCentered(Gui.ArrowRight, right, Gui.Hover(right) ? Gui.TextHot : Gui.TextNormal);
            Gui.TextCentered(Gui.Fit(labels[current], middle.Width), middle, Gui.TextNormal);

            if (Gui.Click(left)) Set(setting, names[(current - 1 + names.Length) % names.Length]);
            else if (Gui.Click(right) || Gui.Click(middle)) Set(setting, names[(current + 1) % names.Length]);
        }

        /// <summary>
        /// A setting whose values come from a content id class, shown as what it holds now and opening the list to
        /// pick from when clicked.
        /// </summary>
        private Request DrawIdChoice(Setting setting, Rectangle area)
        {
            var box = new Rectangle(area.X, area.Y + 2, Math.Min(area.Width, 210), area.Height - 4);
            var label = IdPicker.IsSingle(setting) ? Chosen(setting) : Counted(setting);

            if (Gui.Button(box, Gui.Fit(label, box.Width - 24) + "  " + Gui.ArrowInto)) return Request.OpenPicker;

            return Request.None;
        }

        /// <summary>
        /// The one value a setting holds, under the name the game itself uses for it.
        /// </summary>
        private static string Chosen(Setting setting)
        {
            var text = setting.Serialize().Trim();
            if (text.Length == 0) return "nada escolhido";

            var domain = IdDomain.For(setting.IdClass);
            var entry = domain == null ? null : domain.Find(text);

            return entry == null ? text : entry.Display;
        }

        private static string Counted(Setting setting)
        {
            var count = Count(setting.Serialize());
            return count == 1 ? "1 escolhido" : count + " escolhidos";
        }

        /// <summary>
        /// A number that can be typed, or moved up and down with the buttons at its sides.
        /// </summary>
        private void DrawNumber(Setting setting, Rectangle area)
        {
            const int gap = 4;

            var size = area.Height - 4;
            var less = new Rectangle(area.X, area.Y + 2, size, size);
            var field = new Rectangle(less.Right + gap, less.Y, Math.Min(area.Width - (size + gap) * 2, 140), size);
            var more = new Rectangle(field.Right + gap, less.Y, size, size);

            if (Gui.Button(less, "-")) Nudge(setting, -1);
            Box(setting).Draw(field);
            if (Gui.Button(more, "+")) Nudge(setting, 1);
        }

        /// <summary>
        /// Moves a number one step, with bigger steps for bigger numbers. A number is never taken below zero this
        /// way, since none of the plugins has a use for it; one can still be typed.
        /// </summary>
        private void Nudge(Setting setting, int direction)
        {
            // Takes whatever was still being typed first, so that the step is counted from it.
            TextBox.Unfocus();

            double number;
            if (!double.TryParse(setting.Serialize(), NumberStyles.Float, CultureInfo.InvariantCulture, out number)) return;

            var size = Math.Abs(number);
            var step = !IsWholeNumber(setting.ValueType) ? 0.05 : (size >= 1000 ? 100 : (size >= 100 ? 10 : 1));
            var moved = Math.Round(number + direction * step, 4);

            if (number >= 0 && moved < 0) moved = 0;

            Commit(setting, moved.ToString("R", CultureInfo.InvariantCulture));
        }

        private void DrawText(Setting setting, Rectangle area)
        {
            if (SettingConverter.IsNumeric(setting.ValueType))
            {
                DrawNumber(setting, area);
                return;
            }

            var box = Box(setting);
            var isColor = setting.ValueType == typeof(Color);
            var swatch = isColor ? 22 : 0;

            var field = new Rectangle(area.X, area.Y + 2, area.Width - swatch - (isColor ? 6 : 0), area.Height - 4);
            box.Draw(field);

            if (isColor)
            {
                var preview = new Rectangle(field.Right + 6, field.Y, swatch, field.Height);
                Color color;
                if (TryReadColor(setting, out color))
                {
                    Gui.Fill(preview, color);
                    Gui.Border(preview, Gui.Divider);
                }
            }
        }

        #endregion

        #region Values

        /// <summary>
        /// The box for a setting, made on the first frame the setting is shown and filled from its current value.
        /// </summary>
        private TextBox Box(Setting setting)
        {
            TextBox box;
            if (boxes.TryGetValue(setting, out box))
            {
                // Left alone while it is being typed into, so that what the player is halfway through writing is
                // not overwritten by the value that is still saved.
                if (!box.Focused) box.Text = setting.Serialize();
                return box;
            }

            var owned = setting;
            box = new TextBox { Text = setting.Serialize() };
            box.Committed = text => Commit(owned, text);
            box.Cancelled = () => { box.Text = owned.Serialize(); };

            boxes[setting] = box;
            return box;
        }

        private void Commit(Setting setting, string text)
        {
            if (text == setting.Serialize()) return;

            if (SettingConverter.IsNumeric(setting.ValueType))
            {
                double number;
                if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out number))
                {
                    Revert(setting);
                    return;
                }

                if (setting.Minimum.HasValue && number < setting.Minimum.Value) number = setting.Minimum.Value;
                if (setting.Maximum.HasValue && number > setting.Maximum.Value) number = setting.Maximum.Value;

                if (IsWholeNumber(setting.ValueType)) number = Math.Round(number);

                text = number.ToString("R", CultureInfo.InvariantCulture);
            }

            Set(setting, text);
            Revert(setting);
        }

        private void Set(Setting setting, string text)
        {
            try
            {
                setting.SetFrom(text);
            }
            catch (Exception ex)
            {
                Terraria.Main.NewText("Não deu para mudar \"" + PtBr.Label(setting) + "\": " + ex.Message, 230, 130, 130);
            }
        }

        private void Reset(Setting setting)
        {
            setting.Reset();
            Revert(setting);
        }

        /// <summary>
        /// Puts a box back in step with the value that is actually saved, after the setting has changed under it.
        /// </summary>
        private void Revert(Setting setting)
        {
            TextBox box;
            if (boxes.TryGetValue(setting, out box)) box.Text = setting.Serialize();
        }

        private static bool TryReadColor(Setting setting, out Color color)
        {
            color = Color.White;

            try
            {
                color = (Color) SettingConverter.Deserialize(setting.Serialize(), typeof(Color));
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static bool IsWholeNumber(Type type)
        {
            return type != typeof(float) && type != typeof(double) && type != typeof(decimal);
        }

        /// <summary>
        /// The values of a collection setting, in comma separated form.
        /// </summary>
        public static IEnumerable<string> Split(string text)
        {
            if (string.IsNullOrEmpty(text)) yield break;

            foreach (var part in text.Split(','))
            {
                var trimmed = part.Trim();
                if (trimmed.Length > 0) yield return trimmed;
            }
        }

        /// <summary>
        /// How many values a collection setting holds.
        /// </summary>
        public static int Count(string text)
        {
            var count = 0;
            foreach (var value in Split(text)) count++;
            return count;
        }

        /// <summary>
        /// The value a setting goes back to, worded the way its control shows it.
        /// </summary>
        private static string DescribeDefault(Setting setting)
        {
            var type = setting.ValueType;

            if (type == typeof(bool)) return OnOff(setting.Default == "true");
            if (type == typeof(Hotkey) || type == typeof(Keys)) return KeyNames.Describe(setting.Default);
            if (type.IsEnum) return PtBr.Option(setting.Default);

            if (IdPicker.CanEdit(setting))
            {
                if (!IdPicker.IsSingle(setting)) return "a lista padrão";

                var entry = IdDomain.For(setting.IdClass).Find(setting.Default);
                if (entry != null) return entry.Display;
            }

            return Describe(setting.Default);
        }

        private static string Describe(string value)
        {
            if (string.IsNullOrEmpty(value)) return "nada";

            return Gui.Measure(value).X > 300 ? value.Substring(0, 40) + Gui.Ellipsis : value;
        }

        #endregion
    }
}
