#if !LIGHT
using System;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using Terraria;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// The full version only opens with a password. Only hashes of it are kept here, so the code can be read without
    /// giving it away. Once it is typed right, the computer keeps a token made from it, which only the password can
    /// make; changing the password in a new version asks for it again.
    /// </summary>
    /// <remarks>
    /// This only keeps the menu closed. The code is open, so it is a lock on the door, not a safe.
    /// </remarks>
    public static class FullLock
    {
        /// <summary>
        /// Where to send someone without the password: the light version, which needs none.
        /// </summary>
        public const string LightDownload =
            "https://github.com/ferpgshy/terraria-zenite-menu/releases/latest/download/terraria-zenite-menu-light.zip";

        private const string PasswordSalt = "zenite-full-senha:";
        private const string TokenSalt = "zenite-full-lembrar:";

        /// <summary>
        /// SHA-256 of the salt and the password, in lower case and without spaces around it.
        /// </summary>
        private const string PasswordHash = "312e2ad1e81c873c10c9d09eae3d6492869680e6de276476fea72d939bee4dc6";

        /// <summary>
        /// SHA-256 of the token the computer keeps.
        /// </summary>
        private const string TokenHash = "a05b2bd8b56aa482e078335d4194590216c3a5245e67a388ec78c9f22b3f48f4";

        private static bool? unlocked;

        public static bool IsLocked
        {
            get
            {
                if (unlocked == null) unlocked = Hash(MenuStore.Read("Menu", "Liberado", "")) == TokenHash;
                return !unlocked.Value;
            }
        }

        /// <summary>
        /// Opens the full version if the password is right, and remembers it on this computer.
        /// </summary>
        public static bool TryUnlock(string typed)
        {
            var password = (typed ?? "").Trim().ToLowerInvariant();
            if (password.Length == 0 || Hash(PasswordSalt + password) != PasswordHash) return false;

            MenuStore.Write("Menu", "Liberado", Hash(TokenSalt + password));
            unlocked = true;
            return true;
        }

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

        /// <summary>
        /// Opens the download of the light version in the browser.
        /// </summary>
        public static bool OpenLightDownload()
        {
            try
            {
                Process.Start(new ProcessStartInfo(LightDownload) { UseShellExecute = true });
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Puts the light version's link on the clipboard, with the game's own clipboard.
        /// </summary>
        public static bool CopyLightDownload()
        {
            try
            {
                ReLogic.OS.Platform.Get<ReLogic.OS.IClipboard>().Value = LightDownload;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
#endif
