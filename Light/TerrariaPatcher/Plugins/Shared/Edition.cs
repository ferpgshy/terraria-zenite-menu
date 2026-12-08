using System;
using System.Collections.Generic;
using TranscendPlugins.Shared.UI;

namespace TranscendPlugins.Shared
{
    /// <summary>
    /// Which edition this is, and the Full's Legit mode. The Legit edition (once called Light) gives nothing beyond
    /// what the game itself would. The Full can switch to the same rules while the game is open, and back: the menu
    /// shows only what the Legit has, everything else stays off, and the limits are the Legit's.
    /// </summary>
    /// <remarks>
    /// The files, folders and the LIGHT symbol keep the old name, which the installer and older versions look for.
    /// Only what the player reads says Legit.
    /// </remarks>
    public static class Edition
    {
        /// <summary>
        /// The plugins the Legit edition has. publicar\gerar-versoes.js checks that its own list is this one.
        /// </summary>
        public static readonly string[] LegitPlugins =
        {
            "Allies", "AutoTrash", "BaseGuard", "BigChests", "ChestStacker", "CraftingWindow", "DryadSeeds", "EasyBuild",
            "FastSplash", "Flashlight", "HelpfulHotkeys", "MapFinder", "PickupToInventory", "PortableCraftingGuide",
            "Quests", "RecipeBook", "SafeExplosions", "SandgunTidy", "SavePosition", "SettingsMenu", "TeamMode",
            "UseTime", "VeinMiner", "WorldCreator", "TitleScreen", "GameScreens", "ZeniteCreatures", "ZeniteRelics"
        };

        public const string LegitName = "Essencial";
        public const string FullName = "Absoluto";

        /// <summary>
        /// The installed edition's name, whatever mode it is in: the one an update downloads.
        /// </summary>
        public static string Installed
        {
            get { return ModUpdate.Edition == "Light" ? LegitName : FullName; }
        }

        /// <summary>
        /// An edition's name as another player's game sends it, which says Light or Full.
        /// </summary>
        public static string Display(string sent)
        {
            if (sent == "Light") return LegitName;
            if (sent == "Full") return FullName;
            return sent ?? "";
        }

        public static bool IsLegitPlugin(string name)
        {
            return Array.IndexOf(LegitPlugins, name) >= 0;
        }

        /// <summary>
        /// Whether the Legit's rules hold: always, in the Legit edition.
        /// </summary>
        public static bool Legit
        {
            get { return true; }
        }

        /// <summary>
        /// Whether this game can switch between Full and Legit while it is open. The Legit edition goes to the Full
        /// only through the launcher.
        /// </summary>
        public static bool CanSwitch
        {
            get { return false; }
        }

        /// <summary>
        /// The name the player reads: the edition, or Legit while the Full's Legit mode is on.
        /// </summary>
        public static string Name
        {
            get { return Legit ? LegitName : FullName; }
        }
    }
}
