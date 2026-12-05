using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.UI;

namespace TranscendPlugins.Shared.Storage
{
    /// <summary>
    /// Puts items away in the chests kept for their kind: first onto stacks of the same item, then into empty
    /// slots, one chest after another, and sorts each chest that got something with the game's own sorting.
    /// </summary>
    /// <remarks>
    /// In single player the chests are all there to be changed. Online the game only sends a chest to the one who
    /// opens it, so each chest is asked for as the game does when a chest is opened, wherever it is. It is filled the
    /// moment it arrives, at the start of the player's own update: later in that update the game closes a chest that
    /// is out of the player's reach, which every chest asked for from afar is. A chest someone else has open is tried
    /// once more at the end; one rigged to wires is left alone, as opening it would set the wires off.
    /// </remarks>
    public static class Depositor
    {
        /// <summary>
        /// The inventory slots that are emptied: past the hotbar and before the coins and ammo.
        /// </summary>
        private const int FirstSlot = 10;
        private const int LastSlot = 49;

        /// <summary>
        /// How long to wait for a chest the server was asked for, in updates. The server never answers for a chest
        /// another player has open.
        /// </summary>
        private const int WaitForChest = 45;

        private sealed class Target
        {
            public Point Chest;
            public int Kind;

            /// <summary>
            /// How many times the server has not answered for it.
            /// </summary>
            public int Tries;

            /// <summary>
            /// Only these items, for what was picked up, or every item of the kind when null.
            /// </summary>
            public HashSet<int> Only;
        }

        private sealed class Tally
        {
            public int Moved;
            public bool Full;
            public int Busy;
            public int Rigged;
        }

        private static readonly Queue<Target> queue = new Queue<Target>();
        private static readonly Dictionary<int, Tally> tallies = new Dictionary<int, Tally>();

        private static Target waitingFor;
        private static int waited;
        private static bool inventoryWasOpen;
        private static bool quiet;

        public static bool IsBusy
        {
            get { return waitingFor != null || queue.Count > 0; }
        }

        /// <summary>
        /// While a chest is on its way from the server, whose opening and closing should make no sound.
        /// </summary>
        public static bool IsOpening
        {
            get { return Main.netMode == 1 && waitingFor != null; }
        }

        #region Starting

        /// <summary>
        /// How far the game's own button for putting items in nearby chests reaches: 600 pixels, about 37 blocks,
        /// from the player's middle to the chest's, in any direction.
        /// </summary>
        private const float NearbyRange = 600f;

        /// <summary>
        /// Puts away every item of every kind that has chests. With nearbyOnly, only into chests as near as the
        /// game's own button reaches, measured from wherever the player stands.
        /// </summary>
        public static void DepositAll(Player player, bool nearbyOnly)
        {
            if (IsBusy)
            {
                Tell("Ainda depositando. Espere um pouco.", Warn);
                return;
            }

            if (Main.netMode == 1 && player.chest != -1)
            {
                Tell("Feche o baú aberto antes de depositar.", Warn);
                return;
            }

            tallies.Clear();
            quiet = false;

            var noChestNearby = new List<string>();
            var noChestAtAll = new List<string>();

            foreach (var category in StorageCategories.All)
            {
                if (!HasAny(player, category.Number, null)) continue;

                var chests = ChestLinks.ChestsFor(category.Number);
                if (chests.Count == 0)
                {
                    noChestAtAll.Add(category.Name + " (" + FirstOf(player, category.Number) + ")");
                    continue;
                }

                var near = 0;
                foreach (var chest in chests)
                {
                    if (nearbyOnly && !IsNearby(player, chest)) continue;

                    queue.Enqueue(new Target { Chest = chest, Kind = category.Number });
                    near++;
                }

                if (near == 0) noChestNearby.Add(category.Name);
            }

            if (noChestNearby.Count > 0)
                Tell("Nenhum baú perto o bastante para: " + string.Join(", ", noChestNearby) + ".", Warn);

            if (noChestAtAll.Count > 0)
                Tell("Sem baú escolhido para: " + string.Join(", ", noChestAtAll) + ". Escolha em Configurar.", Warn);

            if (queue.Count == 0)
            {
                if (noChestNearby.Count == 0 && noChestAtAll.Count == 0)
                    Tell("Nada para guardar. A barra de atalhos (1 a 0) e os itens favoritos nunca são guardados.", Warn);
                return;
            }

            Run(player);
        }

        /// <summary>
        /// Puts away items just picked up, online, where they could not go straight into a chest.
        /// </summary>
        public static void DepositPicked(Player player, Dictionary<int, HashSet<int>> picked)
        {
            if (IsBusy || picked.Count == 0) return;

            tallies.Clear();
            quiet = true;

            foreach (var pair in picked)
                foreach (var chest in ChestLinks.ChestsFor(pair.Key))
                    queue.Enqueue(new Target { Chest = chest, Kind = pair.Key, Only = pair.Value });

            picked.Clear();
            Run(player);
        }

        /// <summary>
        /// Whether a chest is as near as the game's own button reaches. Its key is the chest's top left block, and a
        /// chest is two blocks wide and two high.
        /// </summary>
        private static bool IsNearby(Player player, Point chest)
        {
            var middle = new Vector2(chest.X * 16 + 16, chest.Y * 16 + 16);
            return Vector2.Distance(middle, player.Center) < NearbyRange;
        }


        #endregion

        #region Running

        /// <summary>
        /// Goes on with the chests waiting. Called on every update, and right away when something starts.
        /// </summary>
        public static void Update()
        {
            if (Main.gameMenu)
            {
                queue.Clear();
                waitingFor = null;
                return;
            }

            if (IsBusy) Run(Main.LocalPlayer);
        }

        private static void Run(Player player)
        {
            if (Main.netMode == 1)
            {
                RunOnline(player);
                return;
            }

            var touched = false;

            while (queue.Count > 0)
            {
                var target = queue.Dequeue();
                var index = Chest.FindChest(target.Chest.X, target.Chest.Y);
                if (index < 0) continue;

                Fill(player, Main.chest[index], index, target, false);
                touched = true;
            }

            if (touched) Recipe.UpdateRecipeList();
            Report(player);
        }

        private static void RunOnline(Player player)
        {
            if (waitingFor != null)
            {
                if (++waited <= WaitForChest) return;

                // No answer: someone else has it open. It gets one more try once the others are done.
                var late = waitingFor;
                waitingFor = null;

                if (late.Tries++ == 0) queue.Enqueue(late);
                else TallyOf(late.Kind).Busy++;
            }

            // One chest at a time, and never while the player has one of their own open.
            while (waitingFor == null && queue.Count > 0)
            {
                if (player.chest != -1 || player.HasLockedInventory()) return;

                var target = queue.Dequeue();
                if (!HasAny(player, target.Kind, target.Only)) continue;

                var x = target.Chest.X;
                var y = target.Chest.Y;

                // Where the world around it has arrived, it can be checked first. Elsewhere the server is simply
                // asked: it opens a chest anywhere, and does not answer for one that is not there.
                if (ChestLinks.IsLoaded(x, y))
                {
                    if (ChestLinks.ChestAt(x, y) != target.Chest) continue;

                    if (WorldGen.IsChestRigged(x, y))
                    {
                        TallyOf(target.Kind).Rigged++;
                        continue;
                    }
                }

                waitingFor = target;
                waited = 0;
                inventoryWasOpen = Main.playerInventory;
                NetMessage.SendData(31, -1, -1, null, x, y);
            }

            if (!IsBusy) Report(player);
        }

        /// <summary>
        /// Fills the chest asked for as soon as it has arrived. Called at the start of the local player's update,
        /// after the game has read what the server sent and before it closes chests out of reach.
        /// </summary>
        public static void OnLocalPlayerPreUpdate(Player player)
        {
            if (Main.netMode != 1 || waitingFor == null) return;

            var index = player.chest;
            if (index < 0 || index >= Main.chest.Length || Main.chest[index] == null) return;
            if (player.chestX != waitingFor.Chest.X || player.chestY != waitingFor.Chest.Y) return;

            var target = waitingFor;
            waitingFor = null;

            Fill(player, Main.chest[index], index, target, true);

            // Closed here, the way the game closes a chest: the player's next sync tells the server. The next chest
            // is asked for on the next update, once the server has been told.
            player.chest = -1;
            Main.playerInventory = inventoryWasOpen;
            Recipe.UpdateRecipeList();

            if (!IsBusy) Report(player);
        }

        #endregion

        #region Moving the items

        private static bool Matches(Item item, int kind, HashSet<int> only)
        {
            if (item == null || item.IsAir || item.favorited) return false;
            if (only != null && !only.Contains(item.type)) return false;

            return StorageCategories.Of(item.type) == kind;
        }

        private static bool HasAny(Player player, int kind, HashSet<int> only)
        {
            for (var slot = FirstSlot; slot <= LastSlot; slot++)
                if (Matches(player.inventory[slot], kind, only)) return true;

            return false;
        }

        /// <summary>
        /// The name of the first item of a kind in the inventory, to say what has no chest.
        /// </summary>
        private static string FirstOf(Player player, int kind)
        {
            for (var slot = FirstSlot; slot <= LastSlot; slot++)
                if (Matches(player.inventory[slot], kind, null)) return player.inventory[slot].Name;

            return "";
        }

        /// <summary>
        /// Moves what fits from the inventory into one chest, then sorts the chest if anything went in.
        /// </summary>
        private static void Fill(Player player, Chest chest, int index, Target target, bool online)
        {
            var changed = new HashSet<int>();
            var tally = TallyOf(target.Kind);

            for (var slot = FirstSlot; slot <= LastSlot; slot++)
            {
                var item = player.inventory[slot];
                if (!Matches(item, target.Kind, target.Only)) continue;

                tally.Moved += Put(chest, item, changed);

                if (item.stack <= 0) player.inventory[slot].TurnToAir();
                else tally.Full = true;
            }

            if (changed.Count == 0) return;

            if (online)
                foreach (var slot in changed)
                    NetMessage.SendData(32, -1, -1, null, index, slot);

            // The game's own sorting, the same as its button in an open chest.
            try
            {
                ItemSorting.SortInventory(chest, online, false);
            }
            catch (Exception)
            {
                // Unsorted, but nothing lost.
            }
        }

        /// <summary>
        /// Moves as much of an item as fits into a chest: onto stacks of the same item first, then into empty slots.
        /// Takes it off the item given, and returns how many went in.
        /// </summary>
        public static int Put(Chest chest, Item item, HashSet<int> changed)
        {
            var moved = 0;

            for (var slot = 0; slot < chest.item.Length && item.stack > 0; slot++)
            {
                var there = chest.item[slot];
                if (there == null || there.IsAir || there.type != item.type || there.prefix != item.prefix) continue;
                if (there.stack >= there.maxStack) continue;

                var amount = Math.Min(item.stack, there.maxStack - there.stack);
                there.stack += amount;
                item.stack -= amount;
                moved += amount;
                if (changed != null) changed.Add(slot);
            }

            for (var slot = 0; slot < chest.item.Length && item.stack > 0; slot++)
            {
                if (chest.item[slot] != null && !chest.item[slot].IsAir) continue;

                var copy = item.Clone();
                copy.favorited = false;
                copy.newAndShiny = false;
                chest.item[slot] = copy;

                moved += item.stack;
                item.stack = 0;
                if (changed != null) changed.Add(slot);
            }

            return moved;
        }

        #endregion

        #region Telling the player

        private static readonly Color Warn = new Color(255, 170, 90);

        private static Tally TallyOf(int kind)
        {
            Tally tally;
            if (!tallies.TryGetValue(kind, out tally)) tallies[kind] = tally = new Tally();
            return tally;
        }

        /// <summary>
        /// One line for each kind, as the game tells of things: what went in, and what had no room.
        /// </summary>
        private static void Report(Player player)
        {
            foreach (var pair in tallies)
            {
                var category = StorageCategories.Get(pair.Key);
                if (category == null) continue;

                var tally = pair.Value;

                if (tally.Moved > 0)
                    Tell(tally.Moved + (tally.Moved == 1 ? " item depositado em " : " itens depositados em ") + category.Name +
                         ".", category.Color);

                if (tally.Full && HasAny(player, pair.Key, null))
                    Tell("Os baús de " + category.Name + " estão cheios. O resto ficou no inventário.", Warn);
                else if (tally.Busy > 0 && !quiet && HasAny(player, pair.Key, null))
                    Tell((tally.Busy == 1 ? "Um baú" : tally.Busy + " baús") + " de " + category.Name +
                         " estava aberto com outro jogador. Tente de novo daqui a pouco.", Warn);

                if (tally.Rigged > 0 && !quiet && HasAny(player, pair.Key, null))
                    Tell((tally.Rigged == 1 ? "Um baú" : tally.Rigged + " baús") + " de " + category.Name +
                         " está ligado a fios e não é usado, para não disparar os fios.", Warn);

            }

            tallies.Clear();
        }

        public static void Tell(string text, Color color)
        {
            Main.NewText("Pilha Rápida: " + text, color.R, color.G, color.B);
        }

        #endregion
    }
}
