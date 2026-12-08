using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using TranscendPlugins.Shared.Storage;

namespace TranscendPlugins
{
#if LIGHT
    [PluginDescription("Keeps chests for kinds of item and puts the inventory away in them with one button, into " +
                       "the chests nearby, as far as the game's own button for nearby chests reaches. Set up from the " +
                       "open inventory.")]

    public class ChestStacker : PluginBase, IPluginChatCommand, IPluginPreUpdate, IPluginPlayerPreUpdate, IPluginPlaySound
#else
    [PluginDescription("Keeps chests for kinds of item and puts the inventory away in them with one button, or on " +
                       "its own as items are picked up, from anywhere in the world. Set up from the open inventory.")]
    public class ChestStacker : PluginBase, IPluginChatCommand, IPluginPreUpdate, IPluginPlayerPreUpdate, IPluginPlaySound,
        IPluginPlayerGetItem
#endif
    {
#if !LIGHT
        [SettingDescription("Whether items picked up go straight into the chests of their kind.")]
        private static readonly Setting<bool> AutoDeposit = false;

        /// <summary>
        /// Online, what was picked up is put away once nothing more has come in for this long, in updates.
        /// </summary>
        private const int QuietBeforeDeposit = 45;

        private static readonly Dictionary<int, HashSet<int>> picked = new Dictionary<int, HashSet<int>>();
        private static readonly Dictionary<int, int> putAway = new Dictionary<int, int>();
        private static uint lastPicked;
        private static uint lastToldFull;
#endif

        private static uint lastPrune;

        public ChestStacker() : base(true, Keys.None)
        {
        }

        public bool OnChatCommand(string command, string[] args)
        {
            if (command != "pilharapida" && command != "pilha") return false;

            if (args.Length > 0 && args[0] == "depositar")
            {
#if LIGHT
                Depositor.DepositAll(Main.LocalPlayer, true);
#else
                // The Full's Legit mode reaches only the chests nearby, as the Legit does.
                Depositor.DepositAll(Main.LocalPlayer, TranscendPlugins.Shared.Edition.Legit);
#endif
                return true;
            }

            // The menu keeps the window, so it is the one that opens it.
            var menu = Loader.GetPlugin("SettingsMenu") as IPluginChatCommand;
            if (menu != null) menu.OnChatCommand("menu", new[] { "pilha" });
            return true;
        }

        /// <summary>
        /// Online, a chest asked for is filled here, between the game reading it and the game closing it for being
        /// out of reach.
        /// </summary>
        public void OnPlayerPreUpdate(Player player)
        {
            if (player.whoAmI == Main.myPlayer && !Main.gameMenu) Depositor.OnLocalPlayerPreUpdate(player);
        }

        /// <summary>
        /// Chests opened only to be filled make no sound, as the game's own button for nearby chests makes none.
        /// </summary>
        public bool OnPlaySound(int type, int x, int y, int style)
        {
            return Depositor.IsOpening && (type == 10 || type == 11 || type == 12);
        }

        public void OnPreUpdate()
        {

            if (Main.gameMenu || Main.dedServ) return;

            Depositor.Update();

            // A chest that was broken stops being kept for its kind.
            if (Main.GameUpdateCount - lastPrune > 120)
            {
                lastPrune = Main.GameUpdateCount;
                ChestLinks.Prune();
            }

#if !LIGHT
            if (picked.Count > 0 && Main.GameUpdateCount - lastPicked > QuietBeforeDeposit && !Depositor.IsBusy)
                Depositor.DepositPicked(Main.LocalPlayer, picked);

            if (putAway.Count > 0 && Main.GameUpdateCount - lastPicked > 60) TellPutAway();
#endif
        }

#if !LIGHT
        /// <summary>
        /// Takes what is picked up from the ground, as the automatic trash does. In single player it goes straight
        /// into a chest of its kind, wherever the chest is. Online it goes into the inventory first and is put away
        /// a moment later, once the chests have been asked for, so nothing is lost on the way.
        /// </summary>
        public bool OnPlayerGetItem(Player player, Item newItem, GetItemSettings settings, out Item resultItem)
        {
            resultItem = null;

            if (!AutoDeposit || TranscendPlugins.Shared.Edition.Legit || player.whoAmI != Main.myPlayer || newItem == null || newItem.IsAir || newItem.IsACoin) return false;
            if (!IsOnTheGround(newItem)) return false;

            var kind = StorageCategories.Of(newItem.type);
            if (kind == StorageCategories.None) return false;

            var chests = ChestLinks.ChestsFor(kind);
            if (chests.Count == 0) return false;

            lastPicked = Main.GameUpdateCount;

            if (Main.netMode == 1)
            {
                HashSet<int> types;
                if (!picked.TryGetValue(kind, out types)) picked[kind] = types = new HashSet<int>();
                types.Add(newItem.type);
                return false;
            }

            var left = newItem.Clone();
            var moved = 0;

            foreach (var chest in chests)
            {
                var index = Chest.FindChest(chest.X, chest.Y);
                if (index < 0) continue;

                var went = Depositor.Put(Main.chest[index], left, null);
                if (went > 0)
                {
                    moved += went;
                    Terraria.UI.ItemSorting.SortInventory(Main.chest[index], false, false);
                }

                if (left.stack <= 0) break;
            }

            if (moved > 0)
            {
                int total;
                putAway.TryGetValue(kind, out total);
                putAway[kind] = total + moved;
            }

            if (left.stack <= 0)
            {
                // Nothing is left to put on the ground, so the game takes it out of the world.
                resultItem = new Item();
                return true;
            }

            if (Main.GameUpdateCount - lastToldFull > 600)
            {
                lastToldFull = Main.GameUpdateCount;
                var category = StorageCategories.Get(kind);
                Depositor.Tell("Os baús de " + category.Name + " estão cheios. O resto foi para o inventário.",
                    new Microsoft.Xna.Framework.Color(255, 170, 90));
            }

            // What did not fit goes into the inventory, as it would without this.
            if (moved == 0) return false;

            resultItem = left;
            return true;
        }

        private static void TellPutAway()
        {
            foreach (var pair in putAway)
            {
                var category = StorageCategories.Get(pair.Key);
                Depositor.Tell(pair.Value + (pair.Value == 1 ? " item depositado em " : " itens depositados em ") + category.Name +
                               ".", category.Color);
            }

            putAway.Clear();
        }

        /// <summary>
        /// Whether the item is one lying in the world. Picking one up hands the game's own copy over, which nothing
        /// else does.
        /// </summary>
        private static bool IsOnTheGround(Item item)
        {
            for (var i = 0; i < Main.item.Length; i++)
            {
                var found = Main.item[i];
                if (found != null && ReferenceEquals(found.inner, item)) return true;
            }

            return false;
        }
#endif
    }
}
