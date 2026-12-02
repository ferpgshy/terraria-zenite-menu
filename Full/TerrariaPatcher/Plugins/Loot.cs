using System;
using System.Collections.Generic;
using System.Linq;
using PluginLoader;
using Terraria;
using Terraria.GameContent.ItemDropRules;

namespace TranscendPlugins
{
    [PluginDescription("Gets more out of the creatures you beat. MoreItems goes through a creature's drops several times " +
                       "over, treasure bags included. RareItems makes sure of one of each thing that only that creature " +
                       "drops and only some of the time. MoreMoney multiplies its coins. They only work in single " +
                       "player, since a server makes the drops itself, and none of them repeats what a kill does for the " +
                       "world.")]
    public class Loot : PluginBase, IPluginNPCLoot, IDisposable
    {
        [SettingDescription("Whether creatures go through their drops more than once.")]
        private static readonly Setting<bool> MoreItems = false;

        [SettingRange(MinimumTimes, MaximumTimes)]
        [SettingDescription("How many times they go through them.")]
        private static readonly Setting<int> ItemTimes = 2;

        [SettingDescription("Whether creatures always drop one of each thing that only they drop.")]
        private static readonly Setting<bool> RareItems = false;

        [SettingDescription("Whether creatures drop more money.")]
        private static readonly Setting<bool> MoreMoney = false;

        [SettingRange(MinimumTimes, MaximumTimes)]
        [SettingDescription("How many times more money they drop.")]
        private static readonly Setting<int> MoneyTimes = 2;

        private const int MinimumTimes = 2;
        private const int MaximumTimes = 10;

        /// <summary>
        /// How many of the 400 items the ground has room for are left for everything else. Once there is no room at
        /// all, the game gets rid of the oldest ones.
        /// </summary>
        private const int RoomToLeave = 100;

        /// <summary>
        /// A drop that every creature has and that never drops anything itself. The game only gets to it when a
        /// creature really is about to leave something behind, after the other drops all creatures share, but before
        /// the creature's own and before its money.
        /// </summary>
        private sealed class Extra : IItemDropRule
        {
            private readonly Loot loot;

            public List<IItemDropRuleChainAttempt> ChainedRules { get; private set; }

            public Extra(Loot loot)
            {
                this.loot = loot;
                ChainedRules = new List<IItemDropRuleChainAttempt>();
            }

            public bool CanDrop(DropAttemptInfo info)
            {
                return true;
            }

            public ItemDropAttemptResult TryDroppingItem(DropAttemptInfo info)
            {
                loot.DropMore(info);

                return new ItemDropAttemptResult { State = ItemDropAttemptResultState.DidNotRunCode };
            }

            public void ReportDroprates(List<DropRateInfo> drops, DropRateInfoChainFeed ratesInfo)
            { }
        }

        private bool added;
        private bool repeating;
        private bool retired;

        public Loot() : base(enabledByDefault: false)
        { }

        /// <summary>
        /// Called when a reload puts a new copy in place of this one, which adds a drop of its own.
        /// </summary>
        public void Dispose()
        {
            retired = true;
        }

        /// <summary>
        /// Raised right before a creature's drops, so this is soon enough for the first of them. It cannot be done
        /// when the plugin is made, because the game has not put its list of drops together by then.
        /// </summary>
        public bool OnNPCLoot(Terraria.NPC npc)
        {
            if (!added && Main.ItemDropsDB != null)
            {
                added = true;
                Main.ItemDropsDB.RegisterToGlobal(new Extra(this));
            }

            return false;
        }

        private void DropMore(DropAttemptInfo info)
        {
            if (repeating || retired || !Enabled || info.IsInSimulation || Main.netMode != 0) return;

            var value = info.npc.value;

            if (RareItems) DropRareItems(info);

            if (MoreItems)
            {
                repeating = true;

                try
                {
                    for (var times = Times(ItemTimes); times > 1 && HasRoom(); times--)
                    {
                        Main.ItemDropSolver.TryDropping(info);

                        // A treasure bag takes the money away, and some other drops go by whether there is any.
                        info.npc.value = value;
                    }
                }
                finally
                {
                    repeating = false;
                }
            }

            // The only drops that go by how much money there is came before this, and a treasure bag still to come
            // takes all of it away as usual. Coins the creature picked up are kept apart, so they do not multiply.
            if (MoreMoney) info.npc.value = value * Times(MoneyTimes);
        }

        /// <summary>
        /// Goes by the same list as the Bestiary, which leaves out the drops all creatures share, such as biome keys.
        /// What is certain to drop needs no help.
        /// </summary>
        private static void DropRareItems(DropAttemptInfo info)
        {
            var drops = new List<DropRateInfo>();
            var dropped = new HashSet<int>();

            foreach (var rule in Main.ItemDropsDB.GetRulesForNPCID(info.npc.netID, false))
                rule.ReportDroprates(drops, new DropRateInfoChainFeed(1));

            foreach (var drop in drops)
            {
                if (drop.dropRate <= 0 || drop.dropRate >= 1 || dropped.Contains(drop.itemId) || !HasRoom()) continue;
                if (drop.conditions != null && !drop.conditions.All(condition => condition.CanDrop(info))) continue;

                dropped.Add(drop.itemId);
                CommonCode.DropItemFromNPC(info.npc, drop.itemId, info.rng.Next(drop.stackMin, drop.stackMax + 1));
            }
        }

        private static int Times(int times)
        {
            return Math.Max(MinimumTimes, Math.Min(times, MaximumTimes));
        }

        private static bool HasRoom()
        {
            var room = 0;

            for (var i = 0; i < Main.maxItems && room < RoomToLeave; i++)
                if (!Main.item[i].active) room++;

            return room >= RoomToLeave;
        }
    }
}
