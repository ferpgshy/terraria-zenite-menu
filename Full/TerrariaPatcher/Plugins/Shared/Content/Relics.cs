using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.GameContent.UI;
using Terraria.UI;

namespace TranscendPlugins.Shared.Content
{
    using NPC = Terraria.NPC;

    /// <summary>
    /// Finds the relics among the game's items, gives them their name, numbers and look, and runs their powers.
    /// </summary>
    public static partial class Relics
    {
        /// <summary>
        /// The relics' prefix numbers start after this. The game's own end below 100, and a byte ends at 255.
        /// </summary>
        public const int First = 200;

        private static readonly Dictionary<int, Relic> byId = new Dictionary<int, Relic>();
        private static readonly List<Relic> list = new List<Relic>();

        /// <summary>
        /// Off, every relic is its plain carrier again (the game makes it again from its type the next time it loads it).
        /// </summary>
        public static bool On = true;

        public static IList<Relic> All
        {
            get
            {
                if (list.Count == 0) Register();
                return list;
            }
        }

        public static Relic Get(int id)
        {
            if (list.Count == 0) Register();
            Relic relic;
            return byId.TryGetValue(id, out relic) ? relic : null;
        }

        private static void Add(Relic relic)
        {
            byId[relic.Id] = relic;
            list.Add(relic);
        }

        private static readonly Dictionary<int, Item> samples = new Dictionary<int, Item>();

        /// <summary>
        /// A relic as an item, for showing its icon and description in lists. Not to be handed out.
        /// </summary>
        public static Item Sample(Relic relic)
        {
            Item item;
            if (!samples.TryGetValue(relic.Id, out item))
            {
                item = Make(relic);
                samples[relic.Id] = item;
            }

            Apply(item);
            return item;
        }

        private static Item Make(Relic relic)
        {
            var item = new Item();
            item.SetDefaults(relic.Carrier);
            item.Prefix(relic.Prefix);
            if (item.prefix != relic.Prefix) item.prefix = relic.Prefix;
            Apply(item);
            return item;
        }

        /// <summary>
        /// Puts a relic in the first free slot of the player's bag, and tells the server, as the game does with what a
        /// player picks up. With a full bag it falls at the player's feet instead. Returns whether it went in the bag.
        /// </summary>
        public static bool Give(Player player, Relic relic)
        {
            for (var slot = 0; slot < 50; slot++)
            {
                if (player.inventory[slot] != null && !player.inventory[slot].IsAir) continue;

                player.inventory[slot] = Make(relic);
                if (Main.netMode == 1) NetMessage.SendData(5, -1, -1, null, player.whoAmI, PlayerItemSlotID.Inventory0 + slot);
                return true;
            }

            Creatures.Drop(player.Center, relic.Carrier, 1, relic.Prefix);
            return false;
        }

        // ---------------------------------------------------------------- Keeping the prefix on load

        private static readonly Dictionary<System.Reflection.FieldInfo, int[]> plainLists = new Dictionary<System.Reflection.FieldInfo, int[]>();
        private static bool prepared;

        /// <summary>
        /// When the game loads a character or a world, it takes away any prefix the item could not have rolled
        /// (Item.FixAgainstExploit). So the relics' numbers are added to the game's lists of prefixes for their carriers,
        /// while the mod runs; the game's own rolls never pick them (see <see cref="Roll"/>). Without the mod, the lists
        /// are the game's own again and a relic loads as its plain carrier.
        /// </summary>
        public static void Prepare(bool on)
        {
            if (on == prepared) return;
            if (list.Count == 0) Register();

            var fields = typeof(Terraria.GameContent.Prefixes.PrefixLegacy.Prefixes).GetFields(
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);

            if (!on)
            {
                foreach (var pair in plainLists) pair.Key.SetValue(null, pair.Value);
                prepared = false;
                return;
            }

            plainLists.Clear();
            foreach (var field in fields)
                if (field.FieldType == typeof(int[])) plainLists[field] = (int[]) field.GetValue(null);

            var extra = new Dictionary<System.Reflection.FieldInfo, List<int>>();
            foreach (var relic in list)
            {
                var probe = new Item();
                probe.netDefaults(relic.Carrier);
                var rolls = probe.GetRollablePrefixes();
                foreach (var pair in plainLists)
                {
                    if (!ReferenceEquals(pair.Value, rolls)) continue;
                    List<int> more;
                    if (!extra.TryGetValue(pair.Key, out more)) extra[pair.Key] = more = new List<int>();
                    more.Add(relic.Prefix);
                }
            }

            foreach (var pair in extra)
            {
                var plain = plainLists[pair.Key];
                var grown = new int[plain.Length + pair.Value.Count];
                plain.CopyTo(grown, 0);
                pair.Value.CopyTo(grown, plain.Length);
                pair.Key.SetValue(null, grown);
            }

            prepared = true;
        }

        /// <summary>
        /// A roll of the game's (crafting, drops, the Goblin Tinkerer) for an item whose list has the relics' numbers in
        /// it: picked among the game's own prefixes only, as the game would. A relic keeps its own.
        /// </summary>
        public static bool Roll(Item item, Terraria.Utilities.UnifiedRandom random, ref int rolledPrefix)
        {
            if (Is(item))
            {
                rolledPrefix = item.prefix;
                return true;
            }

            if (!prepared) return false;
            var rolls = item.GetRollablePrefixes();
            if (rolls == null || rolls.Length == 0 || rolls[rolls.Length - 1] <= First) return false;

            var count = 0;
            foreach (var p in rolls)
                if (p <= First) count++;
            if (count == 0) return false;

            var pick = random.Next(count);
            foreach (var p in rolls)
            {
                if (p > First) continue;
                if (pick-- == 0)
                {
                    rolledPrefix = p;
                    return true;
                }
            }

            return false;
        }

        public static int CarrierFor(RelicType type)
        {
            switch (type)
            {
                case RelicType.Bow:
                    return ItemID.WoodenBow;
                case RelicType.Staff:
                case RelicType.Book:
                    return ItemID.WandofSparking;
                case RelicType.Pickaxe:
                    return ItemID.CopperPickaxe;
                case RelicType.Accessory:
                case RelicType.Head:
                case RelicType.Body:
                case RelicType.Legs:
                    return ItemID.Shackle;
                default:
                    return ItemID.WoodenSword;
            }
        }

        /// <summary>
        /// The relic an item is, or null.
        /// </summary>
        public static Relic Of(Item item)
        {
            if (item == null || item.type <= 0 || item.prefix <= First || item.stack <= 0) return null;
            var relic = Get(item.prefix - First);
            return relic != null && relic.Carrier == item.type ? relic : null;
        }

        public static bool Is(Item item)
        {
            return Of(item) != null;
        }

        /// <summary>
        /// The item to list a tooltip's lines from. For a relic, a copy without its prefix number, or the game would
        /// compare it with its plain carrier and add lines like "+414% de dano". Only a copy: the item itself is saved.
        /// </summary>
        public static Item ForLines(Item item)
        {
            if (!Is(item)) return item;
            var copy = item.Clone();
            copy.prefix = 0;
            return copy;
        }

        // ---------------------------------------------------------------- Numbers

        /// <summary>
        /// Gives an item its relic's numbers. Done again every update, since the game makes its items again from their
        /// type when they load, arrive online or are copied. None of this is saved: only type, stack and prefix are.
        /// </summary>
        public static void Apply(Item item)
        {
            var relic = Of(item);
            if (relic == null || !On) return;

            if (item.alpha == 255 && item.rare == relic.Rare && item.damage == relic.Damage && item.defense == relic.Defense) return;

            item.SetNameOverride(relic.Name);
            item.ToolTip = Terraria.UI.ItemTooltip.FromHardcodedText(relic.Tip);
            item.alpha = 255;
            item.color = Color.Transparent;
            item.rare = relic.Rare;
            item.value = relic.Value;
            item.maxStack = 1;
            item.material = false;
            item.damage = relic.Damage;
            item.knockBack = relic.Knockback;
            item.crit = relic.Crit;
            item.mana = relic.Mana;
            item.useTime = relic.UseTime;
            item.useAnimation = relic.UseTime;
            item.reuseDelay = 0;
            item.autoReuse = relic.AutoReuse;
            item.scale = relic.Scale;
            item.shoot = 0;
            item.shootSpeed = 0f;
            item.useAmmo = 0;
            item.channel = false;
            item.defense = relic.Defense;
            item.pick = relic.Pick;
            item.axe = relic.Axe;
            item.hammer = relic.Hammer;
            item.tileBoost = relic.TileBoost;
            item.melee = relic.Class == DamageKind.Melee;
            item.ranged = relic.Class == DamageKind.Ranged;
            item.magic = relic.Class == DamageKind.Magic;
            item.summon = relic.Class == DamageKind.Summon;
            item.noUseGraphic = true;
            if (relic.UseSound != null) item.UseSound = relic.UseSound;

            // Nothing of the carrier's own look on the player.
            item.handOnSlot = -1;
            item.handOffSlot = -1;
            item.backSlot = -1;
            item.frontSlot = -1;
            item.shoeSlot = -1;
            item.waistSlot = -1;
            item.wingSlot = -1;
            item.shieldSlot = -1;
            item.neckSlot = -1;
            item.faceSlot = -1;
            item.balloonSlot = -1;
            item.beardSlot = -1;
            item.headSlot = -1;
            item.bodySlot = -1;
            item.legSlot = -1;

            switch (relic.Type)
            {
                case RelicType.Sword:
                    item.useStyle = ItemUseStyleID.Swing;
                    item.noMelee = false;
                    break;
                case RelicType.Thrown:
                    item.useStyle = ItemUseStyleID.Swing;
                    item.noMelee = true;
                    break;
                case RelicType.Bow:
                case RelicType.Staff:
                case RelicType.Book:
                    item.useStyle = ItemUseStyleID.Shoot;
                    item.noMelee = true;
                    break;
                case RelicType.Pickaxe:
                    item.useStyle = ItemUseStyleID.Swing;
                    item.noMelee = false;
                    break;
                case RelicType.Gadget:
                    item.useStyle = ItemUseStyleID.HoldUp;
                    item.noMelee = true;
                    break;
                case RelicType.Accessory:
                    item.accessory = true;
                    item.useStyle = 0;
                    break;
                case RelicType.Head:
                case RelicType.Body:
                case RelicType.Legs:
                    // Fits an armour slot, with its own picture the game draws (RelicArmor).
                    item.accessory = false;
                    item.useStyle = 0;
                    item.vanity = false;
                    if (relic.Type == RelicType.Head) item.headSlot = ArmorHead;
                    if (relic.Type == RelicType.Body) item.bodySlot = ArmorBody;
                    if (relic.Type == RelicType.Legs) item.legSlot = ArmorLegs;
                    break;
            }
        }

        /// <summary>
        /// The armour numbers whose pictures are the relics' own (RelicArmor). Only if the game cannot take them, real
        /// pieces of the game's lists, so that it lets the relic into an armour slot; then the player is drawn without
        /// them, with the relic's picture on top.
        /// </summary>
        private static int ArmorHead
        {
            get { return RelicArmor.Native ? RelicArmor.Head : 1; }
        }

        private static int ArmorBody
        {
            get { return RelicArmor.Native ? RelicArmor.Body : 1; }
        }

        private static int ArmorLegs
        {
            get { return RelicArmor.Native ? RelicArmor.Legs : 1; }
        }

        /// <summary>
        /// Every item the local game shows or uses gets its numbers: the players', the one on the mouse, the open chest,
        /// the shop and the ones on the ground.
        /// </summary>
        private static void ApplyEverywhere()
        {
            for (var p = 0; p < Main.maxPlayers; p++)
            {
                var player = Main.player[p];
                if (player == null || !player.active) continue;
                ApplyAll(player.inventory);
                ApplyAll(player.armor);
                ApplyAll(player.miscEquips);
                if (p != Main.myPlayer) continue;
                ApplyAll(player.bank.item);
                ApplyAll(player.bank2.item);
                ApplyAll(player.bank3.item);
                ApplyAll(player.bank4.item);
                Apply(player.trashItem);
                if (player.chest >= 0 && player.chest < Main.maxChests && Main.chest[player.chest] != null) ApplyAll(Main.chest[player.chest].item);
            }

            Apply(Main.mouseItem);
            Apply(Main.reforgeItem);
            Apply(Main.guideItem);
            for (var i = 0; i < Main.maxItems; i++)
                if (Main.item[i] != null && Main.item[i].active) Apply(Main.item[i].inner);
        }

        private static void ApplyAll(Item[] items)
        {
            if (items == null) return;
            foreach (var item in items) Apply(item);
        }

        // ---------------------------------------------------------------- Each update

        private static int lastAnimation;
        private static bool toldReforge;

        public static void Update()
        {
            if (Main.dedServ || Main.gameMenu) return;
            if (list.Count == 0) Register();
            if (!On) return;

            ApplyEverywhere();

            var player = Main.LocalPlayer;
            if (player == null || !player.active) return;

            KeepFromReforge(player);
            UseHeld(player);
            Mined(player);
            Cocoon(player);
            HideArmor();
        }

        /// <summary>
        /// A relic's prefix is what makes it a relic, so it never goes to the Goblin Tinkerer.
        /// </summary>
        private static void KeepFromReforge(Player player)
        {
            if (!Is(Main.reforgeItem)) return;

            var left = player.GetItem(Main.reforgeItem, GetItemSettings.ReturnItemFromSlot);
            Main.reforgeItem = new Item();
            if (left != null && !left.IsAir) Creatures.Drop(player.Center, left.type, left.stack, left.prefix);

            if (toldReforge) return;
            toldReforge = true;
            Main.NewText("Relíquias Zênite não podem ser reforjadas: o poder delas já vem pronto.", 255, 206, 72);
        }

        private static void UseHeld(Player player)
        {
            var item = player.HeldItem;
            var relic = Of(item);

            if (relic != null && !player.dead)
            {
                if (relic.Held != null) relic.Held(player);

                // A use starts when the game starts the item's animation.
                var starts = player.itemAnimation > 0 && player.itemAnimation == player.itemAnimationMax && lastAnimation != player.itemAnimation;
                if (starts) Aim(player, relic);
                if (relic.Use != null && starts)
                {
                    Echoes.LastVariant = 0f;
                    relic.Use(player, item, Main.MouseWorld);
                    Echoes.Send(relic.Id, player.RotatedRelativePoint(player.MountedCenter, true), Main.MouseWorld, Echoes.LastVariant);
                }
            }

            lastAnimation = player.itemAnimation;
        }

        /// <summary>
        /// Draws, as pictures only, what another player's relic just did in that player's game.
        /// </summary>
        public static void Replay(Player who, int code, Vector2 from, Vector2 aim, float variant)
        {
            if (!On || who == null) return;
            Echoes.Replaying = true;
            Echoes.ReplayOwner = who.whoAmI;
            Echoes.ReplayVariant = variant;
            try
            {
                var relic = Get(code);
                if (relic != null)
                {
                    if (relic.Use == null) return;
                    var item = new Item();
                    item.netDefaults(relic.Carrier);
                    item.Prefix(relic.Prefix);
                    Apply(item);
                    relic.Use(who, item, aim);
                    return;
                }

                var feet = new Vector2(who.Center.X, who.position.Y + who.height);
                switch (code)
                {
                    case Echoes.Flash:
                        Fx.Burst(who.Center, new Color(255, 235, 150), 30, 6f, 24);
                        Fx.Sound(SoundID.Item9, who.Center, 0.5f);
                        break;
                    case Echoes.Dodge:
                        Fx.Burst(who.Center, new Color(255, 220, 170), 24, 4f, 26);
                        break;
                    case Echoes.Thunder:
                        Kit.Wave(feet, 0, false, 10, 200, 24, new Color(170, 220, 255), "");
                        Fx.Burst(feet, new Color(190, 225, 255), 30, 6f, 24);
                        Fx.Sound(SoundID.Item122, feet, 0.4f);
                        break;
                    case Echoes.Spores:
                        Fx.Burst(who.Center, new Color(120, 170, 255), 24, 3f, 40);
                        break;
                    case Echoes.Cocoon:
                        Echoes.StartCocoon(who.whoAmI);
                        Fx.Sound(SoundID.Item97, who.Center, -0.3f);
                        break;
                    case Echoes.Heartbeat:
                        Kit.Wave(who.Center, 0, false, 10, 150, 20, new Color(255, 90, 110), "");
                        break;
                    case Echoes.Embers:
                        Kit.Wave(who.Center, 0, false, 10, 220, 22, new Color(255, 130, 50), "");
                        Fx.Burst(who.Center, new Color(255, 140, 50), 36, 6f, 30, 2f, 0.05f);
                        break;
                }
            }
            catch (Exception ex)
            {
                Fx.Report("eco de relíquia", ex);
            }
            finally
            {
                Echoes.Replaying = false;
            }
        }

        /// <summary>
        /// Bows, staves and books point at the mouse, as the game does for what shoots its own projectiles; the
        /// others online are told the angle the way the game tells them.
        /// </summary>
        private static void Aim(Player player, Relic relic)
        {
            if (relic.Type != RelicType.Bow && relic.Type != RelicType.Staff && relic.Type != RelicType.Book) return;

            var delta = Main.MouseWorld - player.RotatedRelativePoint(player.MountedCenter, true);
            player.ChangeDir(delta.X < 0f ? -1 : 1);
            player.itemRotation = (float) Math.Atan2(delta.Y * player.direction, delta.X * player.direction);
            if (Main.netMode == 1) NetMessage.SendData(41, -1, -1, null, player.whoAmI, 0f, 0f, 0f, 0, 0, 0);
        }

        /// <summary>
        /// For the swing of a relic sword, after it hits anything.
        /// </summary>
        public static void OnMeleeHit(Player player, Item item, Vector2 at)
        {
            var relic = Of(item);
            if (relic != null && relic.SwingHit != null) relic.SwingHit(player, at);
        }

        // ---------------------------------------------------------------- Worn

        /// <summary>
        /// The powers of what the local player wears, from the game's own equipment update.
        /// </summary>
        public static void UpdateEquips(Player player)
        {
            if (!On) return;

            // Before the game looks for armour sets: the borrowed pieces never make one of the game's.
            HideArmorOf(player);
            if (player.whoAmI != Main.myPlayer) return;

            for (var slot = 0; slot < 10 && slot < player.armor.Length; slot++)
            {
                var relic = Of(player.armor[slot]);
                if (relic == null || relic.Equip == null) continue;
                if (slot >= 3 && !player.IsItemSlotUnlockedAndUsable(slot)) continue;
                relic.Equip(player);
            }
        }

        public static bool Wears(Player player, int id)
        {
            for (var slot = 0; slot < 10 && slot < player.armor.Length; slot++)
            {
                var relic = Of(player.armor[slot]);
                if (relic != null && relic.Id == id) return true;
            }

            return false;
        }

        /// <summary>
        /// The game would draw the armour list's piece the relic borrowed; the player goes without it, and the relic is
        /// drawn over.
        /// </summary>
        private static void HideArmor()
        {
            for (var p = 0; p < Main.maxPlayers; p++)
            {
                var player = Main.player[p];
                if (player != null && player.active) HideArmorOf(player);
            }
        }

        /// <summary>
        /// A copy of a player drawn in a screen (the equipment's preview) is made again from the save, so its relics
        /// are plain carriers: they get their numbers, and the borrowed armour pieces are not drawn.
        /// </summary>
        public static void ForPreview(Player copy)
        {
            if (!On || copy == null) return;
            ApplyAll(copy.armor);
            ApplyAll(copy.inventory);
            // Only the borrowed pieces go; a vanity piece over the relic still shows, as the game does.
            HideArmorOf(copy);
        }

        private static void HideArmorOf(Player player)
        {
            if (RelicArmor.Native) return;
            if (Borrowed(player, 0) && (player.head == 1 || player.head == RelicArmor.Head)) player.head = -1;
            if (Borrowed(player, 1) && (player.body == 1 || player.body == RelicArmor.Body)) player.body = -1;
            if (Borrowed(player, 2) && (player.legs == 1 || player.legs == RelicArmor.Legs)) player.legs = -1;
        }

        private static bool Borrowed(Player player, int part)
        {
            return Of(player.armor[part]) != null || Of(player.armor[10 + part]) != null;
        }

        /// <summary>
        /// The relic shown on a part of the body: the vanity slot first, as the game does.
        /// </summary>
        private static Relic Shown(Player player, int part)
        {
            var vanity = player.armor[10 + part];
            if (vanity != null && !vanity.IsAir) return Of(vanity);
            return Of(player.armor[part]);
        }

        // ---------------------------------------------------------------- Drawing

        /// <summary>
        /// Draws a relic's picture in a slot of the Zênite's screens. False if the item is no relic.
        /// </summary>
        public static bool Icon(Item item, Vector2 center, float limit, Color color, float grow = 1f)
        {
            var relic = Of(item);
            if (relic == null || !On) return false;

            Sprites.Icon(relic.Sprite, center, limit, color, grow);
            return true;
        }

        /// <summary>
        /// The game's own icon, or the relic's.
        /// </summary>
        public static void DrawIcon(Item item, int context, SpriteBatch batch, Vector2 center, float scale, float limit, Color color,
            float opacity = 1f)
        {
            if (Icon(item, center, limit, color * opacity, scale)) return;
            ItemSlot.DrawItemIcon(item, context, batch, center, scale, limit, color, opacity);
        }

        /// <summary>
        /// The relics in the world: on the ground, in hands and on bodies. Drawn in world space.
        /// </summary>
        public static void DrawWorld()
        {
            if (!On) return;

            for (var i = 0; i < Main.maxItems; i++)
            {
                var ground = Main.item[i];
                if (ground == null || !ground.active) continue;
                var relic = Of(ground.inner);
                if (relic == null) continue;

                var bob = (float) Math.Sin((Main.GameUpdateCount + i * 17) / 20f) * 2f;
                var center = ground.Center + new Vector2(0f, bob - Sprites.Size(relic.Sprite).Y / 2f + ground.height / 2f);
                Fx.Glow(center, 18f, RarityColor(relic));
                Sprites.World(relic.Sprite, center);
            }

            for (var p = 0; p < Main.maxPlayers; p++)
            {
                var player = Main.player[p];
                if (player == null || !player.active || player.dead || player.ShouldNotDraw) continue;
                DrawCape(player);
                DrawArmor(player);
                DrawHeld(player);
            }

            Echo.Draw();
            DrawCocoon();
        }

        /// <summary>
        /// The manta's cape opens behind whoever glides with it; the jump key held is known online too.
        /// </summary>
        private static void DrawCape(Player player)
        {
            if (!player.controlJump || player.velocity.Y <= 0f || player.velocity.Y > 2.2f || !Wears(player, 28)) return;
            var texture = Sprites.Get("r_capa_v");
            if (texture == null) return;
            var light = Lighting.GetColor((int) (player.Center.X / 16f), (int) (player.Center.Y / 16f));
            var flap = (float) Math.Sin(Main.GameUpdateCount / 6f) * 0.06f;
            Main.spriteBatch.Draw(texture, player.Center + new Vector2(0f, -6f) - Main.screenPosition, null, light * 0.95f, flap,
                new Vector2(texture.Width / 2f, texture.Height / 2f), 1f, player.direction < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
        }

        public static Color RarityColor(Relic relic)
        {
            return ItemRarity.GetColor(relic.Rare);
        }

        private static void DrawHeld(Player player)
        {
            if (player.itemAnimation <= 0) return;
            var relic = Of(player.HeldItem);
            if (relic == null) return;

            var texture = Sprites.Get(relic.Sprite);
            if (texture == null) return;

            var light = Lighting.GetColor((int) (player.Center.X / 16f), (int) (player.Center.Y / 16f));
            var flip = player.direction < 0;
            var effects = flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            if (player.gravDir < 0) effects |= SpriteEffects.FlipVertically;

            switch (relic.Type)
            {
                case RelicType.Sword:
                case RelicType.Pickaxe:
                case RelicType.Thrown:
                {
                    if (relic.Type == RelicType.Thrown && player.itemAnimation < player.itemAnimationMax * 2 / 3) return;

                    // As the game draws a swung item: held by its bottom corner.
                    var origin = new Vector2(flip ? texture.Width : 0f, player.gravDir < 0 ? 0f : texture.Height);
                    Main.spriteBatch.Draw(texture, player.itemLocation - Main.screenPosition, null, light, player.itemRotation, origin,
                        relic.Scale, effects, 0f);
                    break;
                }

                case RelicType.Staff:
                {
                    // Pictures of staves point up and to the right, so they turn an eighth more.
                    var rotation = player.itemRotation + MathHelper.PiOver4 * player.direction;
                    var hand = player.RotatedRelativePoint(player.MountedCenter, true);
                    var origin = new Vector2(flip ? texture.Width - 6f : 6f, texture.Height - 6f);
                    Main.spriteBatch.Draw(texture, hand - Main.screenPosition, null, light, rotation, origin, 1f, effects, 0f);
                    break;
                }

                case RelicType.Bow:
                case RelicType.Book:
                {
                    var hand = player.RotatedRelativePoint(player.MountedCenter, true);
                    var ahead = new Vector2((float) Math.Cos(player.itemRotation), (float) Math.Sin(player.itemRotation)) * player.direction;
                    var center = hand + ahead * (relic.Type == RelicType.Book ? 14f : 10f);
                    Main.spriteBatch.Draw(texture, center - Main.screenPosition, null, light, player.itemRotation,
                        new Vector2(texture.Width / 2f, texture.Height / 2f), 1f, effects, 0f);
                    break;
                }

                case RelicType.Gadget:
                {
                    var center = player.itemLocation + new Vector2(player.direction * 4f, -8f);
                    Main.spriteBatch.Draw(texture, center - Main.screenPosition, null, light, 0f,
                        new Vector2(texture.Width / 2f, texture.Height / 2f), 1f, effects, 0f);
                    break;
                }
            }
        }

        /// <summary>
        /// Only when the game cannot draw it (RelicArmor.Native false): the relic armour, over the player: helmet on the head, plate on the chest, greaves on the legs. Each follows
        /// the body's walking frames.
        /// </summary>
        private static void DrawArmor(Player player)
        {
            if (RelicArmor.Native) return;
            var head = Shown(player, 0);
            var body = Shown(player, 1);
            var legs = Shown(player, 2);
            if (head == null && body == null && legs == null) return;

            var feet = new Vector2(player.position.X + player.width / 2f, player.position.Y + player.height + player.gfxOffY);
            var light = Lighting.GetColor((int) (player.Center.X / 16f), (int) (player.Center.Y / 16f));
            var effects = player.direction < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            PlaceArmor(player, head, body, legs, (sprite, offset) => Paint(sprite, feet + offset, light, effects));
        }

        /// <summary>
        /// Where each worn piece goes, from the feet, on the game's own body frame (40 by 56 pixels, the feet 4 above
        /// its bottom): the helmet on the head, the plate on the trunk, a greave on each leg, following the steps and the
        /// bob of the walk.
        /// </summary>
        private static void PlaceArmor(Player player, Relic head, Relic body, Relic legs, Action<string, Vector2> draw)
        {
            var dir = player.direction < 0 ? -1f : 1f;
            var frame = player.bodyFrame.Y / 56;
            var bob = frame == 7 || frame == 8 || frame == 9 || frame == 14 || frame == 15 || frame == 16 ? -2f : 0f;

            if (legs != null)
            {
                var step = player.legFrame.Y / 56;
                var swing = 0f;
                var apart = 2f;
                if (step >= 6 && step <= 19) swing = (float) Math.Sin((step - 6) / 14f * MathHelper.TwoPi) * 3f;
                else if (step == 5) apart = 4f;

                // The back leg first, the front one over it.
                draw(legs.Sprite + "_v", new Vector2(dir * (-apart + swing), -6f));
                draw(legs.Sprite + "_v", new Vector2(dir * (apart - swing), -6f));
            }

            if (body != null) draw(body.Sprite + "_v", new Vector2(0f, -21f + bob));
            if (head != null) draw(head.Sprite + "_v", new Vector2(dir, -39f + bob));
        }

        /// <summary>
        /// The relic armour on a character drawn in a screen (the equipment's preview), standing with its feet at
        /// <paramref name="feet"/> and drawn <paramref name="scale"/> times bigger. Screen space, full light.
        /// </summary>
        public static void DrawPreview(Player copy, Vector2 feet, float scale)
        {
            if (!On || copy == null || RelicArmor.Native) return;
            var head = Shown(copy, 0);
            var body = Shown(copy, 1);
            var legs = Shown(copy, 2);
            if (head == null && body == null && legs == null) return;

            var effects = copy.direction < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

            // The same places as on the body in the world.
            PlaceArmor(copy, head, body, legs, (sprite, offset) => PaintScaled(sprite, feet + offset * scale, scale, effects));
        }

        private static void PaintScaled(string sprite, Vector2 center, float scale, SpriteEffects effects)
        {
            var texture = Sprites.Get(sprite);
            if (texture == null) return;
            Main.spriteBatch.Draw(texture, center, null, Color.White, 0f, new Vector2(texture.Width / 2f, texture.Height / 2f), scale, effects, 0f);
        }

        private static void Paint(string sprite, Vector2 center, Color light, SpriteEffects effects)
        {
            var texture = Sprites.Get(sprite);
            if (texture == null) return;
            Main.spriteBatch.Draw(texture, center - Main.screenPosition, null, light, 0f, new Vector2(texture.Width / 2f, texture.Height / 2f),
                1f, effects, 0f);
        }

        /// <summary>
        /// The relic on the mouse, which the game draws invisible. Drawn in screen space.
        /// </summary>
        public static void DrawCursorItem()
        {
            if (!On || Main.mouseItem == null || Main.mouseItem.IsAir) return;
            var relic = Of(Main.mouseItem);
            if (relic == null) return;

            var at = new Vector2(Main.mouseX + 10 + 16, Main.mouseY + 10 + 16);
            Sprites.Icon(relic.Sprite, at, 40f, Color.White);
        }
    }
}
