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

#if !LIGHT
        /// <summary>
        /// Settings of those plugins that only the Full has, by plugin. gerar-versoes.js checks this list too.
        /// </summary>
        public static readonly Dictionary<string, string[]> FullOnlySettings = new Dictionary<string, string[]>
        {
            { "ChestStacker", new[] { "AutoDeposit" } },
            { "EasyBuild", new[] { "Replace", "SameMaterial", "OnlyBase", "Target", "Objects", "Special", "OnlyHeld", "KeepItems", "FastOnline" } },
            { "Flashlight", new[] { "OnPlayer", "PlayerStrength", "PlayerSize" } },
            { "HelpfulHotkeys", new[] { "StackToNearbyChests" } },
            { "UseTime", new[] { "MaxPickSpeed", "FasterItems", "ItemSpeed" } },
            { "VeinMiner", new[] { "RangeLimit", "RequireMana" } }
        };

        public static bool IsFullOnlySetting(string plugin, string setting)
        {
            string[] names;
            return FullOnlySettings.TryGetValue(plugin, out names) && Array.IndexOf(names, setting) >= 0;
        }
#endif

#if LIGHT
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
#else
        private const string StoreSection = "ModoLegit";

        private static bool? legit;

        /// <summary>
        /// Whether the Legit's rules hold: in the Full, while its Legit mode is on. Remembered between games.
        /// </summary>
        public static bool Legit
        {
            get
            {
                if (legit == null) legit = MenuStore.Read(StoreSection, "Ligado", "0") == "1";
                return legit.Value;
            }
        }

        public static bool CanSwitch
        {
            get { return true; }
        }

        /// <summary>
        /// Called after the mode changes, to put the menu together for it.
        /// </summary>
        public static event Action Changed;

        /// <summary>
        /// The Full's own choices while the Legit mode is on: what was switched on and is not in the Legit, to switch
        /// back on when the Full returns.
        /// </summary>
        public static string Kept
        {
            get { return MenuStore.Read(StoreSection, "Guardado", ""); }
            set { MenuStore.Write(StoreSection, "Guardado", value ?? ""); }
        }

        public static void SetLegit(bool on)
        {
            if (Legit == on) return;

            legit = on;
            MenuStore.Write(StoreSection, "Ligado", on ? "1" : "0");

            var changed = Changed;
            if (changed != null) changed();
        }
#endif

        /// <summary>
        /// The name the player reads: the edition, or Legit while the Full's Legit mode is on.
        /// </summary>
        public static string Name
        {
            get { return Legit ? LegitName : FullName; }
        }
    }
}
