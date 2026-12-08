using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// Drawing and mouse handling for a window drawn straight onto Terraria's own sprite batch, in the immediate
    /// mode style the game itself uses: each control is drawn and asked whether it was clicked in the same call,
    /// so there is no widget tree to keep in step with what is behind it.
    /// </summary>
    /// <remarks>
    /// Only ever called from <c>IPluginDrawUI.OnDrawUI</c>, where a batch is already open and Terraria has put
    /// <see cref="Main.mouseX"/> and <see cref="Main.screenWidth"/> into interface coordinates, so screen
    /// positions and mouse positions can be compared directly whatever the player's UI scale is.
    /// </remarks>
    public static class Gui
    {
        public static Color PanelBack { get { return Theme.Now.Back; } }
        public static Color PanelInner { get { return Theme.Now.Control; } }
        public static Color RowHover { get { return Theme.Now.Raised; } }
        public static Color RowSelected { get { return Theme.Now.Accent; } }
        public static Color Divider { get { return Theme.Now.Line; } }

        public static Color TextNormal { get { return Theme.Now.Text; } }
        public static Color TextDim { get { return Theme.Now.Dim; } }
        public static Color TextHot { get { return Theme.Now.Text; } }
        public static Color TextGood { get { return Theme.Now.Soft; } }
        public static Color TextOnSelected { get { return Theme.Now.OnAccent; } }

        public static readonly Color TextWarn = new Color(255, 200, 97);
        public static readonly Color WarnText = new Color(42, 26, 0);

        public static float TextHeight
        {
            get { return Lettering.Body.Height; }
        }

        /// <summary>
        /// The height a row of the window is given: a line of text with room to breathe above and below it. Every
        /// list and control is sized from this, so that no box can end up shorter than the text inside it.
        /// </summary>
        public static int RowHeight
        {
            get { return Lettering.Body.Height + 12; }
        }

        #region Frame

        /// <summary>
        /// The rectangle under the mouse, kept from one frame to the next so that the hover sound plays once when
        /// the mouse arrives at a control rather than on every frame it rests there.
        /// </summary>
        private static Rectangle hotNow;

        /// <summary>
        /// The control under the mouse last time, for each part of the screen that draws controls: the menu, the
        /// quests, the Pilha Rápida and the building bar each draw their own in every frame, and one keeping the
        /// other's would play the sound again on every frame.
        /// </summary>
        private static readonly Dictionary<string, Rectangle> hotLast = new Dictionary<string, Rectangle>();
        private static string owner = "";

        private static string tooltip;

        public static void BeginFrame(string part = "menu")
        {
            owner = part;
            hotNow = Rectangle.Empty;
            tooltip = null;
            draggedThisFrame = false;
        }

        public static void EndFrame()
        {
            Rectangle last;
            hotLast.TryGetValue(owner, out last);

            if (hotNow != last && hotNow != Rectangle.Empty)
                PlayHover();

            hotLast[owner] = hotNow;

            // Nothing would let go of a slider that is no longer being drawn, in the part that has it.
            if (!draggedThisFrame && draggingOwner == owner) dragging = null;

            if (!string.IsNullOrEmpty(tooltip)) DrawTooltip();
        }

        #endregion

        #region Clipping

        private static readonly RasterizerState Clipped = new RasterizerState
        {
            CullMode = CullMode.None,
            ScissorTestEnable = true
        };

        /// <summary>
        /// The only part of the screen being drawn to, which is also the only part that can be clicked.
        /// </summary>
        private static Rectangle? clip;

        private static Rectangle scissorBefore;

        /// <summary>
        /// Draws only inside an area until <see cref="EndClip"/>, for a page longer than the room it has.
        /// </summary>
        public static void BeginClip(Rectangle area)
        {
            var batch = Main.spriteBatch;
            var device = batch.GraphicsDevice;
            var zoom = Main.UIScale;

            batch.End();

            scissorBefore = device.ScissorRectangle;

            // Measured in the screen's own pixels, unlike everything else here.
            var left = (int) Math.Floor(area.X * zoom);
            var top = (int) Math.Floor(area.Y * zoom);

            device.ScissorRectangle = Rectangle.Intersect(device.Viewport.Bounds, new Rectangle(left, top,
                (int) Math.Ceiling(area.Right * zoom) - left, (int) Math.Ceiling(area.Bottom * zoom) - top));

            batch.Begin(SpriteSortMode.Deferred, null, null, null, Clipped, null, Main.UIScaleMatrix);

            clip = area;
        }

        /// <summary>
        /// Goes back to drawing anywhere, with the batch begun the way Terraria begins it for its interface.
        /// </summary>
        public static void EndClip()
        {
            var batch = Main.spriteBatch;

            batch.End();
            batch.GraphicsDevice.ScissorRectangle = scissorBefore;
            batch.Begin(SpriteSortMode.Deferred, null, null, null, null, null, Main.UIScaleMatrix);

            clip = null;
        }

        #endregion

        #region Mouse

        public static bool Contains(Rectangle area)
        {
            if (clip.HasValue && !clip.Value.Contains(Main.mouseX, Main.mouseY)) return false;

            return area.Contains(Main.mouseX, Main.mouseY);
        }

        /// <summary>
        /// Whether the mouse is over the area, marking it as interface so that the click does not also reach the
        /// world behind the window.
        /// </summary>
        public static bool Hover(Rectangle area)
        {
            // A control does not light up because the mouse passes over it while dragging another.
            if (dragging != null || !Contains(area)) return false;

            hotNow = area;
            Main.LocalPlayer.mouseInterface = true;
            return true;
        }

        /// <summary>
        /// Whether the area was left clicked, taking the click so that nothing else acts on it too.
        /// </summary>
        public static bool Click(Rectangle area)
        {
            if (!Hover(area)) return false;
            if (!Main.mouseLeft || !Main.mouseLeftRelease) return false;

            Main.mouseLeftRelease = false;
            PlayClick();
            return true;
        }

        public static void PlayHover()
        {
            SoundEngine.PlaySound(12, -1, -1, 1);
        }

        public static void PlayClick()
        {
            SoundEngine.PlaySound(12, -1, -1, 1);
        }

        #endregion

        #region Motion

        private static readonly Dictionary<string, float> motions = new Dictionary<string, float>();

        /// <summary>
        /// How far something has moved from 0 to 1. The first time it is asked about it is already there, so that
        /// nothing moves just because it came into view.
        /// </summary>
        public static float Moved(string id, bool on)
        {
            float at;
            return motions.TryGetValue(id, out at) ? at : (on ? 1f : 0f);
        }

        /// <summary>
        /// Moves something one frame closer to where it is going.
        /// </summary>
        public static float Move(string id, bool on)
        {
            var target = on ? 1f : 0f;
            var at = Moved(id, on);

            at += (target - at) * 0.28f;
            if (Math.Abs(target - at) < 0.02f) at = target;

            motions[id] = at;
            return at;
        }

        #endregion

        #region Marks

        public const string Ellipsis = "…";
        public const string ArrowLeft = "‹";
        public const string ArrowRight = "›";
        public const string ArrowInto = "›";
        public const string Crumb = "›";
        public const string Resort = "^";

        #endregion

        #region Text

        public static Vector2 Measure(string text)
        {
            return new Vector2(Lettering.Body.Measure(text), TextHeight);
        }

        public static void Text(string text, Vector2 position, Color color, Lettering font = null)
        {
            (font ?? Lettering.Body).Draw(text, position.X, position.Y, color);
        }

        public static void TextLeftCentered(string text, Rectangle area, Color color, Lettering font = null)
        {
            font = font ?? Lettering.Body;
            font.Draw(text, area.X, area.Y + (area.Height - font.Height) / 2f, color);
        }

        public static void TextRight(string text, float right, float y, Color color, Lettering font = null)
        {
            font = font ?? Lettering.Body;
            font.Draw(text, right - font.Measure(text), y, color);
        }

        public static void TextCentered(string text, Rectangle area, Color color, Lettering font = null)
        {
            font = font ?? Lettering.Body;
            font.Draw(text, area.X + (area.Width - font.Measure(text)) / 2f,
                area.Y + (area.Height - font.Height) / 2f, color);
        }

        /// <summary>
        /// The text cut down to fit a width, with an ellipsis where it was cut.
        /// </summary>
        public static string Fit(string text, float width, Lettering font = null)
        {
            font = font ?? Lettering.Body;

            if (string.IsNullOrEmpty(text) || font.Measure(text) <= width) return text;

            for (var length = text.Length - 1; length > 0; length--)
            {
                var shortened = text.Substring(0, length).TrimEnd() + Ellipsis;
                if (font.Measure(shortened) <= width) return shortened;
            }

            return Ellipsis;
        }

        /// <summary>
        /// Text already broken into lines, since the same few are asked for on every frame.
        /// </summary>
        private static readonly Dictionary<string, List<string>> wrapped = new Dictionary<string, List<string>>();
        private static float wrappedAt;

        /// <summary>
        /// Breaks text into lines that fit a width.
        /// </summary>
        public static List<string> Wrap(string text, float width, Lettering font = null)
        {
            font = font ?? Lettering.Body;

            // The characters change width slightly with the scale they were made for.
            if (wrappedAt != Main.UIScale || wrapped.Count > 1000)
            {
                wrapped.Clear();
                wrappedAt = Main.UIScale;
            }

            var key = font.Height + "|" + (int) width + "|" + text;

            List<string> lines;
            if (wrapped.TryGetValue(key, out lines)) return lines;

            lines = new List<string>();
            var line = "";

            foreach (var word in text.Split(' '))
            {
                var candidate = line.Length == 0 ? word : line + " " + word;

                if (font.Measure(candidate) <= width) line = candidate;
                else
                {
                    if (line.Length > 0) lines.Add(line);
                    line = word;
                }
            }

            if (line.Length > 0) lines.Add(line);

            wrapped[key] = lines;
            return lines;
        }

        #endregion

        #region Shapes

        public static void Fill(Rectangle area, Color color)
        {
            Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, area, new Rectangle(0, 0, 1, 1), color);
        }

        /// <summary>
        /// A block with its corners cut into steps. Either side can be left square, for one block set into another.
        /// </summary>
        public static void Notched(Rectangle area, Color color, bool left = true, bool right = true)
        {
            const int step = 4;

            if (Zenite)
            {
                Game.Paint.Box(area, new Color(28, 20, 52), new Color(60, 46, 100), 14);
                return;
            }

            for (var row = 0; row < 2; row++)
            {
                var cut = (2 - row) * step;
                var x = area.X + (left ? cut : 0);
                var width = area.Width - (left ? cut : 0) - (right ? cut : 0);

                Fill(new Rectangle(x, area.Y + row * step, width, step), color);
                Fill(new Rectangle(x, area.Bottom - (row + 1) * step, width, step), color);
            }

            Fill(new Rectangle(area.X, area.Y + step * 2, area.Width, area.Height - step * 4), color);
        }

        public static void HorizontalLine(int x, int y, int width, Color color)
        {
            Fill(new Rectangle(x, y, width, 1), color);
        }

        public static void Border(Rectangle area, Color color, int thickness = 1)
        {
            Fill(new Rectangle(area.X, area.Y, area.Width, thickness), color);
            Fill(new Rectangle(area.X, area.Bottom - thickness, area.Width, thickness), color);
            Fill(new Rectangle(area.X, area.Y + thickness, thickness, area.Height - thickness * 2), color);
            Fill(new Rectangle(area.Right - thickness, area.Y + thickness, thickness, area.Height - thickness * 2), color);
        }

        /// <summary>
        /// A box that is filled in when it is ticked, for choosing from a list.
        /// </summary>
        public static void Tick(Rectangle area, bool on)
        {
            if (Zenite)
            {
                Game.Paint.Box(area, on ? Game.Paint.Purple : Game.Paint.Field, on ? Game.Paint.Gold : new Color(80, 62, 136), 6);
                return;
            }

            Fill(area, PanelInner);
            Border(area, on ? RowSelected : Divider, 2);

            if (on) Fill(new Rectangle(area.X + 4, area.Y + 4, area.Width - 8, area.Height - 8), RowSelected);
        }

        #endregion

        #region Controls

        /// <summary>
        /// A labelled box that reports whether it was clicked. A disabled button is drawn dimmed and cannot be.
        /// </summary>
        /// <summary>
        /// Inside a world with the Zênite's game screens on, the menu's controls take their look: rounded, purple and
        /// gold.
        /// </summary>
        public static bool Zenite
        {
            get { return Lettering.GameFont; }
        }

        public static bool Button(Rectangle area, string label, bool enabled = true)
        {
            var hovered = enabled && Hover(area);
            var look = Theme.Now;

            if (Zenite)
            {
                var radius = Math.Min(10, area.Height / 2);
                Game.Paint.Box(area, hovered ? Game.Paint.Raised : enabled ? Game.Paint.Back2 : new Color(28, 20, 52),
                    hovered ? Game.Paint.Gold : enabled ? new Color(80, 62, 136) : new Color(50, 38, 88), radius);
                TextCentered(Fit(label, area.Width - 14), area, enabled ? TextNormal : TextDim);
                return enabled && Click(area);
            }

            // Gold over the night sky in the Full, and plain wood in the Light.
            Fill(area, hovered ? RowHover : (enabled ? look.Button : PanelInner));
            Border(area, hovered ? TextGood : (enabled ? look.ButtonRim : Divider), enabled ? 2 : 1);
            TextCentered(Fit(label, area.Width - 10), area, enabled ? TextNormal : Faded(TextDim));


            return enabled && Click(area);
        }

        /// <summary>
        /// A colour for something that cannot be used right now.
        /// </summary>
        public static Color Faded(Color color)
        {
            return Color.Lerp(PanelInner, color, 0.5f);
        }

        public const int SwitchWidth = 50;
        public const int SwitchHeight = 26;

        /// <summary>
        /// A switch that slides. Returns whether it was clicked.
        /// </summary>
        public static bool Switch(Rectangle area, string id, bool on, bool enabled = true)
        {
            const int edge = 5;

            var at = Move("switch." + id, on);
            var hovered = enabled && Hover(area);
            var knob = area.Height - edge * 2;

            var track = Color.Lerp(RowHover, RowSelected, at);
            var rim = hovered ? TextGood : Color.Lerp(Divider, RowSelected, at);
            var handle = Color.Lerp(TextDim, TextOnSelected, at);

            if (!enabled)
            {
                track = Faded(track);
                rim = Faded(rim);
                handle = Faded(handle);
            }

            if (Zenite)
            {
                var back = Color.Lerp(new Color(40, 30, 66), Game.Paint.Purple, at);
                var line = hovered || at > 0.5f ? Game.Paint.Gold : new Color(80, 64, 130);
                if (!enabled)
                {
                    back = Faded(back);
                    line = Faded(line);
                }

                Game.Paint.Box(area, back, line, area.Height / 2);
                var size = area.Height - 8;
                var dot = new Rectangle(area.X + 4 + (int) Math.Round((area.Width - 8 - size) * at), area.Y + 4, size, size);
                Main.spriteBatch.Draw(Game.Paint.Dot, dot, enabled ? Color.Lerp(new Color(150, 140, 190), new Color(255, 240, 200), at) : Faded(TextDim));
                return enabled && Click(area);
            }

            Fill(area, track);
            Border(area, rim, 2);
            Fill(new Rectangle(area.X + edge + (int) Math.Round((area.Width - edge * 2 - knob) * at), area.Y + edge, knob, knob),
                handle);

            return enabled && Click(area);
        }

        public const int SliderHeight = 18;

        private static string dragging;
        private static string draggingOwner;
        private static double dragged;
        private static bool draggedThisFrame;

        /// <summary>
        /// A bar for picking a number. While it is being dragged only the number shown changes; it is worth saving
        /// once the mouse lets go, which is when this returns true.
        /// </summary>
        public static bool Slider(Rectangle area, string id, double value, double minimum, double maximum, double step,
            bool enabled, out double shown)
        {
            const int thumbWidth = 12;

            var mine = dragging == id;
            var hovered = enabled && (mine || Hover(area));

            if (enabled && !mine && Click(area))
            {
                dragging = id;
                draggingOwner = owner;
                mine = true;
            }

            if (mine) draggedThisFrame = true;

            var travel = Math.Max(1, area.Width - thumbWidth);

            if (mine && Main.mouseLeft)
            {
                Main.LocalPlayer.mouseInterface = true;

                var part = Math.Max(0.0, Math.Min(1.0, (Main.mouseX - area.X - thumbWidth / 2.0) / travel));
                var steps = Math.Round((maximum - minimum) * part / step);

                dragged = Math.Max(minimum, Math.Min(maximum, minimum + steps * step));
            }

            shown = mine ? dragged : value;

            // A number typed or set elsewhere can be off either end of the bar.
            var position = Math.Max(0.0, Math.Min(1.0, (shown - minimum) / (maximum - minimum)));
            var thumb = new Rectangle(area.X + (int) Math.Round(travel * position), area.Y, thumbWidth, area.Height);
            var bar = new Rectangle(area.X, area.Y + (area.Height - 6) / 2, area.Width, 6);

            if (Zenite)
            {
                var groove = new Rectangle(area.X, area.Y + (area.Height - 10) / 2, area.Width, 10);
                Game.Paint.Box(groove, new Color(16, 10, 30), new Color(60, 46, 100), 5);
                var fill = thumb.Center.X - groove.X;
                if (fill > 4)
                    Game.Paint.FadeBox(new Rectangle(groove.X + 2, groove.Y + 2, fill - 2, groove.Height - 4), new Color(150, 90, 230),
                        enabled ? Game.Paint.Gold : Faded(Game.Paint.Gold), true, 3);
                var knob = new Rectangle(thumb.Center.X - area.Height / 2 - 2, area.Y - 2, area.Height + 4, area.Height + 4);
                Main.spriteBatch.Draw(Game.Paint.Dot, knob, new Color(120, 80, 40));
                Main.spriteBatch.Draw(Game.Paint.Dot, new Rectangle(knob.X + 2, knob.Y + 2, knob.Width - 4, knob.Height - 4),
                    enabled ? (hovered ? Color.White : new Color(255, 240, 200)) : Faded(TextDim));
            }
            else
            {
                Fill(bar, RowHover);
                Fill(new Rectangle(bar.X, bar.Y, thumb.X - bar.X, bar.Height), enabled ? RowSelected : Faded(RowSelected));
                Fill(thumb, enabled ? (hovered ? TextGood : TextNormal) : Faded(TextDim));
            }

            if (!mine || Main.mouseLeft) return false;

            dragging = null;
            return dragged != value;
        }

        /// <summary>
        /// Lets go of a slider without saving it, for a window closed in the middle of a drag.
        /// </summary>
        public static void LetGo()
        {
            dragging = null;
        }

        private const int ChipPadding = 20;
        private const int ChipGap = 4;

        public static int ChipHeight
        {
            get { return Lettering.Body.Height + 10; }
        }

        private static int ChipWidth(string label)
        {
            return (int) Measure(label).X + ChipPadding;
        }

        /// <summary>
        /// How wide a row of chips is when none of them has to wrap.
        /// </summary>
        public static int ChipsWidth(string[] labels)
        {
            var width = 0;

            foreach (var label in labels)
                width += ChipWidth(label) + ChipGap;

            return width - ChipGap;
        }

        /// <summary>
        /// How tall a set of chips turns out at a width.
        /// </summary>
        public static int ChipsHeight(int width, string[] labels)
        {
            var x = 0;
            var height = ChipHeight;

            foreach (var label in labels)
            {
                var chip = ChipWidth(label);

                if (x > 0 && x + chip > width)
                {
                    x = 0;
                    height += ChipHeight + ChipGap;
                }

                x += chip + ChipGap;
            }

            return height;
        }

        /// <summary>
        /// A set of choices with one of them picked, wrapped onto as many rows as they need. Returns the one that
        /// was clicked, or -1.
        /// </summary>
        public static int Chips(Rectangle area, string[] labels, int selected, out int height)
        {
            var clicked = -1;
            var x = area.X;
            var y = area.Y;

            for (var i = 0; i < labels.Length; i++)
            {
                var width = ChipWidth(labels[i]);

                if (x > area.X && x + width > area.Right)
                {
                    x = area.X;
                    y += ChipHeight + ChipGap;
                }

                var chip = new Rectangle(x, y, width, ChipHeight);
                var on = i == selected;
                var hovered = Hover(chip);

                if (Zenite)
                {
                    Game.Paint.Box(chip, on ? new Color(70, 46, 120) : hovered ? Game.Paint.Raised : Game.Paint.Back2,
                        on ? Game.Paint.Gold : hovered ? Game.Paint.Edge : Game.Paint.EdgeSoft, chip.Height / 2);
                    TextCentered(labels[i], chip, on || hovered ? Color.White : Game.Paint.Soft);
                }
                else
                {
                    Fill(chip, on ? RowSelected : (hovered ? RowHover : PanelInner));
                    Border(chip, on || hovered ? RowSelected : Divider);
                    TextCentered(labels[i], chip, on ? TextOnSelected : TextNormal);
                }

                if (Click(chip)) clicked = i;

                x += width + ChipGap;
            }

            height = y + ChipHeight - area.Y;
            return clicked;
        }

        /// <summary>
        /// The arrow that puts a setting back to the value the plugin declared. Drawn faded and inert while the
        /// setting is already at it, so that the row still lines up with the others.
        /// </summary>
        public static bool ResetButton(Rectangle area, bool available, string tip)
        {
            var hovered = available && Hover(area);

            PixelIcons.Draw("undo", area, 2, available ? (hovered ? RowSelected : TextNormal) : RowHover);

            if (hovered) Tooltip(tip);

            return available && Click(area);
        }

        #endregion

        #region Tooltip

        private const int TooltipWidth = 420;

        /// <summary>
        /// Shows text beside the mouse, drawn at the end of the frame so that it lands on top of everything else.
        /// </summary>
        public static void Tooltip(string text)
        {
            if (!string.IsNullOrEmpty(text)) tooltip = text;
        }

        private static void DrawTooltip()
        {
            const int padding = 10;

            var lines = new List<string>();
            foreach (var line in tooltip.Split('\n'))
                lines.AddRange(Wrap(line, TooltipWidth));

            var widest = 0f;
            foreach (var line in lines)
                widest = Math.Max(widest, Measure(line).X);

            var lineHeight = Lettering.Body.Height;
            var width = (int) Math.Ceiling(widest) + padding * 2;
            var height = lines.Count * lineHeight + padding * 2;

            var x = Math.Max(0, Math.Min(Main.mouseX + 18, Main.screenWidth - width));
            var y = Main.mouseY + 22;
            if (y + height > Main.screenHeight) y = Math.Max(0, Main.mouseY - height - 8);

            var box = new Rectangle(x, y, width, height);

            Fill(box, PanelBack);
            Border(box, RowSelected);

            for (var i = 0; i < lines.Count; i++)
                Text(lines[i], new Vector2(x + padding, y + padding + i * lineHeight), TextNormal);
        }

        #endregion
    }
}
