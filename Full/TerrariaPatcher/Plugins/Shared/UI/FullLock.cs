#if !LIGHT
using System;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;
using Terraria;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// The full version opens with a key made for this computer. The screen shows a code for the computer; the author
    /// signs it with a private key only they hold, and the signature is the key. Only the public half is here, which can
    /// tell a key is good but cannot make one, so the code can be read without giving any key away, and a key works on
    /// no other computer.
    /// </summary>
    /// <remarks>
    /// The code is open and compiled on the player's computer, so this keeps the menu closed, not a safe.
    /// </remarks>
    public static class FullLock
    {
        public const string Price = "US$ 2,00";
        public const string PriceInReais = "R$ 11,38";

        public const string Discord = "https://discord.com/users/539517063673282591";

        /// <summary>
        /// Where to send someone who would rather not pay: the light version, which is free.
        /// </summary>
        public const string LightDownload =
            "https://github.com/ferpgshy/terraria-zenite-menu/releases/latest/download/terraria-zenite-menu-light.zip";

        /// <summary>
        /// The public half of the author's ECDSA P-256 key, as Windows exports it.
        /// </summary>
        private const string PublicKey =
            "RUNTMSAAAABvEpa7nuexqIia7sO5m0KyRKbAhq1wSy8p1/x3/BI8hBsYIkVLVDYsLJcoK5SSn77b0P3oocYbMU1233m41KAy";

        /// <summary>
        /// Crockford's letters: no I, L, O or U, so a key read aloud or copied by hand cannot be mistaken.
        /// </summary>
        private const string Letters = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

        /// <summary>
        /// The salted hash of what the computers unlocked with the old password kept. They stay unlocked.
        /// </summary>
        private const string TokenHash = "a05b2bd8b56aa482e078335d4194590216c3a5245e67a388ec78c9f22b3f48f4";

        private static bool? unlocked;
        private static string machine;

        public static bool IsLocked
        {
            get
            {
                if (unlocked == null)
                    unlocked = Hash(MenuStore.Read("Menu", "Liberado", "")) == TokenHash ||
                               IsGood(MenuStore.Read("Menu", "Chave", ""));
                return !unlocked.Value;
            }
        }

        #region The computer's code

        /// <summary>
        /// This computer's code, as the screen shows it: ZM and four groups of four letters.
        /// </summary>
        public static string MachineCode
        {
            get
            {
                if (machine != null) return machine;

                byte[] hash;
                using (var sha = SHA256.Create())
                    hash = sha.ComputeHash(Encoding.UTF8.GetBytes("zenite-maquina:" + MachineId().ToLowerInvariant()));

                var body = Base32(hash).Substring(0, 16);
                machine = "ZM-" + body.Substring(0, 4) + "-" + body.Substring(4, 4) + "-" + body.Substring(8, 4) + "-" +
                          body.Substring(12, 4);
                return machine;
            }
        }

        /// <summary>
        /// The id Windows gives the installation, which stays the same until Windows is installed again. Read from the
        /// 64-bit registry, since the game runs as 32 bits and would otherwise be shown a copy without it.
        /// </summary>
        private static string MachineId()
        {
            try
            {
                using (var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                using (var key = root.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography"))
                {
                    var id = key == null ? null : key.GetValue("MachineGuid") as string;
                    if (!string.IsNullOrEmpty(id)) return id;
                }
            }
            catch (Exception)
            {
                // The names below, which are not as lasting but always there.
            }

            return Environment.MachineName + "|" + Environment.UserName;
        }

        #endregion

        #region The key

        /// <summary>
        /// Opens the full version if the key was made for this computer, and remembers it here.
        /// </summary>
        public static bool TryActivate(string typed)
        {
            var key = Clean(typed);
            if (!IsGood(key)) return false;

            MenuStore.Write("Menu", "Chave", key);
            unlocked = true;
            return true;
        }

        private static bool IsGood(string typed)
        {
            var key = Clean(typed);
            if (key.StartsWith("ZF1")) key = key.Substring(3);
            if (key.Length == 0) return false;

            byte[] signature;
            if (!FromBase32(key, out signature) || signature.Length < 64) return false;
            Array.Resize(ref signature, 64);

            var code = Clean(MachineCode);
            if (code.StartsWith("ZM")) code = code.Substring(2);

            try
            {
                using (var publicKey = CngKey.Import(Convert.FromBase64String(PublicKey), CngKeyBlobFormat.EccPublicBlob))
                using (var ecdsa = new ECDsaCng(publicKey))
                {
                    ecdsa.HashAlgorithm = CngAlgorithm.Sha256;
                    return ecdsa.VerifyData(Encoding.ASCII.GetBytes("ZF1:" + code), signature);
                }
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// The key as the author's tool writes it: capitals, no dashes or spaces, and the letters that look alike
        /// read as the ones that are used.
        /// </summary>
        private static string Clean(string text)
        {
            var clean = new StringBuilder();
            foreach (var letter in (text ?? "").ToUpperInvariant())
            {
                if (letter == '-' || char.IsWhiteSpace(letter)) continue;
                clean.Append(letter == 'O' ? '0' : letter == 'I' || letter == 'L' ? '1' : letter == 'U' ? 'V' : letter);
            }

            return clean.ToString();
        }

        private static string Base32(byte[] bytes)
        {
            var text = new StringBuilder();
            int buffer = 0, bits = 0;

            foreach (var b in bytes)
            {
                buffer = (buffer << 8) | b;
                bits += 8;

                while (bits >= 5)
                {
                    bits -= 5;
                    text.Append(Letters[(buffer >> bits) & 31]);
                }

                buffer &= (1 << bits) - 1;
            }

            if (bits > 0) text.Append(Letters[(buffer << (5 - bits)) & 31]);
            return text.ToString();
        }

        private static bool FromBase32(string text, out byte[] bytes)
        {
            var result = new System.Collections.Generic.List<byte>();
            int buffer = 0, bits = 0;
            bytes = null;

            foreach (var letter in text)
            {
                var value = Letters.IndexOf(letter);
                if (value < 0) return false;

                buffer = (buffer << 5) | value;
                bits += 5;

                if (bits >= 8)
                {
                    bits -= 8;
                    result.Add((byte) ((buffer >> bits) & 255));
                }

                buffer &= (1 << bits) - 1;
            }

            bytes = result.ToArray();
            return true;
        }

        #endregion

        private static string Hash(string text)
        {
            using (var sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(text ?? ""));
                var hex = new StringBuilder(bytes.Length * 2);
                foreach (var b in bytes) hex.Append(b.ToString("x2"));
                return hex.ToString();
            }
        }

        #region Links

        public static bool Open(string address)
        {
            try
            {
                Process.Start(new ProcessStartInfo(address) { UseShellExecute = true });
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Puts text on the clipboard, with the game's own clipboard.
        /// </summary>
        public static bool Copy(string text)
        {
            try
            {
                ReLogic.OS.Platform.Get<ReLogic.OS.IClipboard>().Value = text;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        #endregion
    }
}
#endif
