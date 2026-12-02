using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework.Input;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// Turns a binding as Plugins.ini writes it, such as "Control,OemPlus", into what is printed on the keyboard.
    /// </summary>
    public static class KeyNames
    {
        public const string Unbound = "sem tecla";

        private const uint VirtualKeyToCharacter = 2;

        /// <summary>
        /// Asks Windows which character a key types. Punctuation sits on different keys from one keyboard layout
        /// to the next, so the name XNA gives those keys says nothing about what is printed on them.
        /// </summary>
        [DllImport("user32.dll")]
        private static extern uint MapVirtualKey(uint code, uint mapType);

        private static readonly Dictionary<string, string> names = new Dictionary<string, string>
        {
            { "Control", "Ctrl" }, { "LeftControl", "Ctrl esquerdo" }, { "RightControl", "Ctrl direito" },
            { "LeftShift", "Shift esquerdo" }, { "RightShift", "Shift direito" },
            { "LeftAlt", "Alt esquerdo" }, { "RightAlt", "Alt direito" },
            { "Space", "Espaço" }, { "Back", "Backspace" }, { "Escape", "Esc" },
            { "Up", "Seta para cima" }, { "Down", "Seta para baixo" },
            { "Left", "Seta para a esquerda" }, { "Right", "Seta para a direita" },
            { "Add", "Num +" }, { "Subtract", "Num -" }, { "Multiply", "Num *" },
            { "Divide", "Num /" }, { "Decimal", "Num ," },
            { "PageUp", "Page Up" }, { "PageDown", "Page Down" }, { "CapsLock", "Caps Lock" }
        };

        public static string Describe(string binding)
        {
            if (string.IsNullOrEmpty(binding) || binding == "None") return Unbound;

            var text = "";

            foreach (var part in binding.Split(','))
            {
                var key = part.Trim();
                if (key.Length == 0) continue;

                text += (text.Length > 0 ? " + " : "") + One(key);
            }

            return text;
        }

        private static string One(string key)
        {
            string name;
            if (names.TryGetValue(key, out name)) return name;

            if (key.StartsWith("NumPad")) return "Num " + key.Substring(6);
            if (key.Length == 2 && key[0] == 'D' && char.IsDigit(key[1])) return key.Substring(1);
            if (key.StartsWith("Oem")) return Punctuation(key);

            return key;
        }

        private static string Punctuation(string key)
        {
            Keys parsed;
            if (!Enum.TryParse(key, out parsed)) return key;

            // The top bit only says that the key is an accent waiting for a letter.
            var character = (char) (MapVirtualKey((uint) parsed, VirtualKeyToCharacter) & 0xFFFF);

            return character <= ' ' ? key : char.ToUpper(character).ToString();
        }
    }
}
