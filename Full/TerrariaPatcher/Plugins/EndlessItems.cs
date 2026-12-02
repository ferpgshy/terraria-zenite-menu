using System;
using System.Collections.Generic;
using PluginLoader;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using TranscendPlugins.Shared.UI;

namespace TranscendPlugins
{
    [PluginDescription("Keeps what you use from running out: blocks, walls, potions, food, thrown weapons, bombs, " +
                       "seeds, boss summons, bait, paint, wire, actuators, minecart tracks and what building wands " +
                       "build with. Ammo, coins, keys and wormhole potions are still used up, and so is whatever " +
                       "turns into something else, as in crafting, bags, buckets and the Extractinator. FillStacks " +
                       "fills every stack you carry except coins, even while the rest is off. Works in multiplayer, " +
                       "but there the server still takes the wire that the Multicolor Wrench and The Grand Design " +
                       "place.")]
    public class EndlessItems : PluginBase, IPluginPlayerPreUpdate, IPluginPlayerUpdateBuffs,
                                IPluginPlayerUpdateArmorSets, IPluginUpdate, IPluginPlayerQuickBuff
    {
        [SettingDescription("Fills every stack you carry except coins.")]
        private static readonly HotkeySetting FillStacks = new Hotkey { Action = Fill };

        /// <summary>
        /// The inventory slot that stands for the item on the cursor, which comes after all the others.
        /// </summary>
        private const int CursorSlot = 58;

        /// <summary>
        /// Something that could be used up, as it was before.
        /// </summary>
        private struct Watched
        {
            public Item[] Slots;
            public int Slot;
            public bool InHand;

            public Item Item;
            public int Type;
            public int Stack;
            public byte Prefix;
            public bool Favorited;
        }

        private readonly List<Watched> watched = new List<Watched>();

        /// <summary>
        /// Whether items are being watched, even if there turned out to be none to watch.
        /// </summary>
        private bool watching;

        /// <summary>
        /// The type of the held item while the game takes it for one that is not used up, and what the game had
        /// said of that type.
        /// </summary>
        private int keptType;
        private bool? keptOnlyNeedOne;

        /// <summary>
        /// The type of item that the wand in the player's hand builds with.
        /// </summary>
        private int wandMaterial;

        public EndlessItems() : base(enabledByDefault: false)
        {
            EnabledChanged += OnEnabledChanged;
        }

        /// <summary>
        /// Filling the stacks is done once rather than left on, so its key works either way.
        /// </summary>
        public override bool RespondsWhileDisabled
        {
            get { return true; }
        }

        private void OnEnabledChanged()
        {
            if (Enabled) return;

            Forget();
            Release();
        }

        #region When things are used

        /// <summary>
        /// Quick Heal, Quick Mana and Quick Buff come first in the player's update. They use up a stack directly, so
        /// what they used is given back once they have had their turn.
        /// </summary>
        public void OnPlayerPreUpdate(Player player)
        {
            if (player.whoAmI == Main.myPlayer) Watch(player, IsPotion);
        }

        public void OnPlayerUpdateBuffs(Player player)
        {
            if (player.whoAmI == Main.myPlayer) GiveBack(player);
        }

        /// <summary>
        /// Everything else is used after this, by the player's own update or by a projectile they control. Until
        /// that is over, only using an item makes a stack smaller. Dropping, moving, selling and crafting, and what
        /// the server says, all have their turn at another time.
        /// </summary>
        public void OnPlayerUpdateArmorSets(Player player)
        {
            if (player.whoAmI != Main.myPlayer) return;

            var held = player.HeldItem;

            Release();

            // Over an Extractinator, an item is turned into others rather than placed.
            if (!IsForExtractinator(held)) Keep(held);

            wandMaterial = FindWandMaterial(player, held);
            Watch(player, IsMaterial, player.selectedItem);

            if (IsSpentInHand(held)) WatchSlot(player.inventory, player.selectedItem, true);
        }

        public void OnUpdate()
        {
            if (Main.gameMenu) Forget();
            else GiveBack(Main.LocalPlayer);

            Release();
        }

        /// <summary>
        /// The favourite buffs action uses Quick Buff outside of the player's update. Calling it again from here,
        /// when it goes ahead as usual, is the only way to know when it is done.
        /// </summary>
        public bool OnPlayerQuickBuff(Player player)
        {
            if (watching || player.whoAmI != Main.myPlayer) return false;

            Watch(player, IsPotion);

            try
            {
                player.QuickBuff();
            }
            finally
            {
                GiveBack(player);
            }

            return true;
        }

        #endregion

        #region The held item

        /// <summary>
        /// Has the game take an item for one that is not used up until Release is called. Its stack never changes,
        /// so there is nothing to give back or to send to a server. Swapping a block first adds one to the stack to
        /// make up for the one about to be used, but only to one that is used up, so this stops both.
        /// </summary>
        private void Keep(Item item)
        {
            if (!item.consumable || item.IsACoin) return;

            keptType = item.type;
            item.consumable = false;

            // Picking something up also asks whether an item is used up, and would stop adding to a favourite stack.
            // This comes before that and answers the same as it would have.
            keptOnlyNeedOne = ItemID.Sets.OnlyNeedOneInInventoryOverride[keptType];
            if (!keptOnlyNeedOne.HasValue) ItemID.Sets.OnlyNeedOneInInventoryOverride[keptType] = false;
        }

        private void Release()
        {
            if (keptType == ItemID.None) return;

            foreach (var item in Main.LocalPlayer.inventory) Release(item);

            // While an item on the cursor is used, the game copies it, as it was changed, over the one it came from.
            Release(Main.mouseItem);

            ItemID.Sets.OnlyNeedOneInInventoryOverride[keptType] = keptOnlyNeedOne;
            keptType = ItemID.None;
        }

        private void Release(Item item)
        {
            if (item.type == keptType) item.consumable = true;
        }

        #endregion

        #region Everything else

        private static bool IsPotion(Item item)
        {
            return item.healLife > 0 || item.healMana > 0 || item.buffType > 0;
        }

        /// <summary>
        /// Whether an item can be used up while another is held. Mana potions are drunk by the Mana Flower.
        /// </summary>
        private bool IsMaterial(Item item)
        {
            return item.PaintOrCoating || item.bait > 0 || item.healMana > 0 ||
                   item.type == wandMaterial && !item.IsACoin ||
                   item.type == ItemID.Wire || item.type == ItemID.Actuator || item.type == ItemID.MinecartTrack ||
                   IsSummon(item);
        }

        /// <summary>
        /// Whether an item is used up in a way of its own while it is held, which Keep does not prevent. The game
        /// marks the potions that are, and a wall also fills the gaps beside it.
        /// </summary>
        private static bool IsSpentInHand(Item item)
        {
            return ItemID.Sets.ForceConsumption[item.type] == false || item.createWall > 0 ||
                   item.type == ItemID.ChestLock || item.type == ItemID.MinecartTrack || IsSummon(item);
        }

        /// <summary>
        /// Whether using an item now would put it in an Extractinator. The game's own extractinateHover leaves out
        /// Desert Fossil and moss, and is off while Smart Cursor points at something else.
        /// </summary>
        private static bool IsForExtractinator(Item item)
        {
            if (ItemID.Sets.ExtractinatorMode[item.type] < 0) return false;

            var tile = Main.tile[Player.tileTargetX, Player.tileTargetY];

            return tile != null && tile.active() &&
                   (tile.type == TileID.Extractinator || tile.type == TileID.ChlorophyteExtractinator);
        }

        /// <summary>
        /// The two summons that are used by clicking on something else, whether or not they are held.
        /// </summary>
        private static bool IsSummon(Item item)
        {
            return item.type == ItemID.LihzahrdPowerCell || item.type == ItemID.DD2ElderCrystal;
        }

        private static int FindWandMaterial(Player player, Item held)
        {
            var wand = held.GetFlexibleTileWand();

            if (wand != null && wand.ConsumesAmmoItem)
            {
                FlexibleTileWand.PlacementOption option;
                Item material;

                if (wand.TryGetPlacementOption(player, Player.FlexibleWandRandomSeed, Player.FlexibleWandCycleOffset,
                    out option, out material)) return material.type;
            }

            return held.tileWand;
        }

        private void Watch(Player player, Predicate<Item> canBeUsed, int except = -1)
        {
            Forget();
            watching = true;

            for (var slot = 0; slot < CursorSlot; slot++)
                if (slot != except && canBeUsed(player.inventory[slot])) WatchSlot(player.inventory, slot, false);

            if (!player.useVoidBag()) return;

            for (var slot = 0; slot < player.bank4.item.Length; slot++)
                if (player.bank4.item[slot] != null && canBeUsed(player.bank4.item[slot]))
                    WatchSlot(player.bank4.item, slot, false);
        }

        private void WatchSlot(Item[] slots, int slot, bool inHand)
        {
            var item = slots[slot];

            watched.Add(new Watched
            {
                Slots = slots, Slot = slot, InHand = inHand, Item = item, Type = item.type, Stack = item.stack,
                Prefix = item.prefix, Favorited = item.favorited
            });
        }

        private void Forget()
        {
            watched.Clear();
            watching = false;
        }

        private void GiveBack(Player player)
        {
            // Dying can drop everything the player carries, which looks the same as using it.
            if (!player.dead && !player.ghost)
            {
                foreach (var before in watched) GiveBack(player, before);
            }

            Forget();
        }

        /// <summary>
        /// Goes by the item itself rather than by what is in its slot now, because using an item changes it, while
        /// throwing it away or moving it to another slot does not.
        /// </summary>
        private static void GiveBack(Player player, Watched before)
        {
            var item = before.Item;

            if (item.type == before.Type ? item.stack >= before.Stack : !item.IsAir) return;

            // The held item may have been put in an item frame or in something like it.
            if (before.InHand && player.JustDroppedAnItem) return;

            if (Array.IndexOf(before.Slots, item) < 0)
            {
                // Some things are replaced when they run out, rather than emptied. Whatever is gone without having
                // run out was thrown away after some of it was used.
                if (!item.IsAir || !before.Slots[before.Slot].IsAir) return;

                item = new Item();
                before.Slots[before.Slot] = item;
            }

            if (item.type != before.Type)
            {
                item.SetDefaults(before.Type);
                item.Prefix(before.Prefix);
                item.favorited = before.Favorited;
            }

            item.stack = before.Stack;

            if (before.InHand && before.Slot == CursorSlot) Main.mouseItem = item.Clone();
        }

        #endregion

        /// <summary>
        /// The game itself sends a server whatever changed in the inventory. Slots that are waiting for the server
        /// to put them away in a chest are left alone.
        /// </summary>
        private static void Fill()
        {
            var count = 0;

            for (var slot = 0; slot < CursorSlot; slot++)
            {
                var item = Player.inventory[slot];

                if (item.IsAir || item.IsACoin || item.questItem || item.stack >= item.maxStack ||
                    Player.inventoryChestStack[slot])
                    continue;

                item.stack = item.maxStack;
                count++;
            }

            Recipe.UpdateRecipeList();
            SoundEngine.PlaySound(SoundID.Grab);

            Panel.Tell(count == 0 ? "Não há montes para completar." : "Montes completados: " + count + ".");
        }
    }
}
