using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.GameContent.UI;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.UI;

namespace TranscendPlugins.Shared.UI.Game
{
    /// <summary>
    /// The inventory of the Zênite: the equipment around the character on the left, the backpack and crafting in the
    /// middle, the chest and the item's details on the right. Every slot is handled by the game's own ItemSlot code, so
    /// clicks, shift, favourites, the trash and chests online behave as the game's own. Anything unusual (a shop, the
    /// reforge, the guide, housing, Journey's menu, renaming a chest, a gamepad, too little room) gets the game's own
    /// inventory back, and so does "Clássico" until the inventory closes.
    /// </summary>
    public static class GameInventory
    {
        public static bool Broken;

        /// <summary>
        /// The Zênite's inventory is the one shown this frame.
        /// </summary>
        public static bool Showing;

        private static bool classic;
        private static int tab;
        private static int craftCategory;
        private static float craftScroll;
        private static int chestRow;

        /// <summary>
        /// Whether the big chest's scroll bar is held with the mouse.
        /// </summary>
        private static bool draggingChest;
        private static Item detail;
        private static Player clone;
        private static int cloneTimer;
        private static readonly TextBox bagSearch = new TextBox();
        private static readonly TextBox craftSearch = new TextBox();

        private const int Margin = 16;
        private const int EquipWidth = 360;
        private const int BuilderGap = 48;
        private const int Gap = 5;

        /// <summary>
        /// Where everything goes this frame, worked out from the room there is.
        /// </summary>
        private struct Layout
        {
            public int Slot;
            public Rectangle Equip, Bag, Chest, Craft, Detail;
        }

        private static bool TryLayout(out Layout layout)
        {
            layout = new Layout();
            var width = Main.screenWidth;
            var height = Main.screenHeight;
            var room = width - Margin * 2 - EquipWidth - BuilderGap - Margin;
            var slot = (int) ((room / 2f - 32 - 9 * Gap) / 10f);
            slot = Math.Min(50, slot);
            if (slot < 34 || height < 700) return false;

            var panel = 10 * slot + 9 * Gap + 32;
            var bagHeight = 66 + slot + 14 + 4 * (slot + Gap) - Gap + 34 + slot + 18;

            // The whole of it in the middle of the screen, with what is left over shared on both sides.
            var whole = EquipWidth + BuilderGap + panel + Margin + panel;
            var left = Math.Max(Margin, (width - whole) / 2);
            layout.Slot = slot;
            layout.Equip = new Rectangle(left, Margin, EquipWidth, height - Margin * 2);
            layout.Bag = new Rectangle(left + EquipWidth + BuilderGap, Margin, panel, bagHeight);
            layout.Chest = new Rectangle(layout.Bag.Right + Margin, Margin, panel, bagHeight);
            layout.Craft = new Rectangle(layout.Bag.X, layout.Bag.Bottom + 14, panel, height - Margin - (layout.Bag.Bottom + 14));
            var chestOpen = Main.LocalPlayer.chest != -1 || Main.npcShop > 0;
            var detailTop = chestOpen ? layout.Chest.Bottom + 14 : Margin;
            layout.Detail = new Rectangle(layout.Chest.X, detailTop, panel, height - 50 - detailTop);
            return layout.Craft.Height >= 250;
        }

        /// <summary>
        /// Whether the Zênite's inventory can stand in for the game's this frame.
        /// </summary>
        public static bool Wanted()
        {
            if (!Main.playerInventory || classic || Main.gameMenu) return false;
            var player = Main.LocalPlayer;
            if (player == null || player.dead || player.ghost) return false;
            if (Main.InReforgeMenu || Main.editChest) return false;
            if ((Main.CreativeMenu != null && Main.CreativeMenu.Enabled) || player.tileEntityAnchor.InUse) return false;
            if (PlayerInput.UsingGamepad || PlayerInput.SteamDeckIsUsed || Main.inFancyUI || Main.ingameOptionsWindow) return false;
            if (player.chest != -1 && Chest(player) == null) return false;

            Layout layout;
            return TryLayout(out layout);
        }

        private static readonly System.Reflection.FieldInfo craftingInstance = typeof(NewCraftingUI).GetField("_instance",
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);

        private static readonly System.Reflection.FieldInfo craftingFilter = typeof(NewCraftingUI).GetField("_filter",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        /// <summary>
        /// The crafting station the game was asked to show recipes for, as when the player clicks a workbench.
        /// </summary>
        private static object station;

        /// <summary>
        /// The game's new crafting window has its place taken by the Zênite's crafting, which keeps the station it was
        /// opened for. Closed without closing the inventory, which the game's own close does unless told otherwise.
        /// </summary>
        private static void TakeCraftingWindow()
        {
            if (!NewCraftingUI.Visible) return;

            try
            {
                var instance = craftingInstance == null ? null : craftingInstance.GetValue(null);
                station = instance == null || craftingFilter == null ? null : craftingFilter.GetValue(instance);
            }
            catch
            {
                station = null;
            }

            craftScroll = 0;
            NewCraftingUI.Close(true, true);
        }

        private static bool StationAccepts(Recipe recipe)
        {
            if (station == null) return true;
            try
            {
                var accepts = station.GetType().GetMethod("Accepts", new[] { typeof(Recipe) });
                return accepts == null || (bool) accepts.Invoke(station, new object[] { recipe });
            }
            catch
            {
                return true;
            }
        }

        private static string StationName()
        {
            try
            {
                var describe = station.GetType().GetMethod("GetWindowDescription", Type.EmptyTypes);
                var text = describe == null ? null : describe.Invoke(station, null) as string;
                return string.IsNullOrEmpty(text) ? "Estação" : text;
            }
            catch
            {
                return "Estação";
            }
        }

        public static void Update()
        {
            Showing = !Broken && GameScreensSettings.Inventory && Wanted();
            if (Showing) TakeCraftingWindow();
            if (!Main.playerInventory)
            {
                housing = false;
                station = null;
                classic = false;
                if (bagSearch.Focused || craftSearch.Focused) TextBox.Unfocus();
            }
            else if ((bagSearch.Focused || craftSearch.Focused) && !Main.gameMenu) TextBox.UpdateFocused();
        }

        private static Chest Chest(Player player)
        {
            if (player.chest > -1) return player.chest < Main.chest.Length ? Main.chest[player.chest] : null;
            switch (player.chest)
            {
                case -2: return player.bank;
                case -3: return player.bank2;
                case -4: return player.bank3;
                case -5: return player.bank4;
            }

            return null;
        }

        private static int ChestContext(Player player)
        {
            if (player.chest > -1) return 3;
            return player.chest == -5 ? 32 : 4;
        }

        private static string ChestName(Player player, Chest chest)
        {
            switch (player.chest)
            {
                case -2: return "Cofrinho";
                case -3: return "Cofre";
                case -4: return "Forja defensiva";
                case -5: return "Cofre do Vazio";
            }

            return string.IsNullOrEmpty(chest.name) ? "Baú" : chest.name;
        }

        #region Drawing

        /// <summary>
        /// The item picked in the hotbar when the last frame was drawn. The game turns the wheel into a change of item in
        /// its update, before anything of the Zênite runs (and on another path while paused), so a list that takes the
        /// wheel puts the item back.
        /// </summary>
        private static int selectedBefore = -1;

        private static void GiveWheelBack(Player player)
        {
            if (selectedBefore >= 0 && selectedBefore < 10 && player.selectedItem != selectedBefore && player.itemAnimation == 0)
                player.selectedItemState.Select(selectedBefore);
        }

        public static void Draw()
        {
            Layout layout;
            if (!TryLayout(out layout)) return;

            var player = Main.LocalPlayer;
            try
            {
                DrawAll(layout, player);
            }
            finally
            {
                selectedBefore = player.selectedItem;
            }
        }

        private static void DrawAll(Layout layout, Player player)
        {

            TakeCraftingWindow();

            // The Guide's help ends as the game ends it: when the talk ends or a chest opens, giving back the material.
            if (Main.InGuideCraftMenu && (player.chest != -1 || Main.npcShop != 0 || player.talkNPC == -1 || Main.InReforgeMenu))
            {
                Main.InGuideCraftMenu = false;
                NewCraftingUI.Close(true, true);
                player.dropItemCheck();
            }

            // The game picks its equipment page again every frame; here it follows the Zênite's own choice. The
            // housing page is what makes the game show the houses' banners in the world.
            Main.EquipPage = Main.EquipPageSelected = housing ? 1 : 0;

            Main.spriteBatch.End();
            Paint.Begin();

            Main.inventoryScale = layout.Slot / 52f;

            // Choosing houses needs the world in view: only the residents' panel is drawn, over the game.
            if (housing)
            {
                Housing(layout, player);
                Paint.Take(layout.Equip);
                return;
            }

            Paint.Rect(new Rectangle(0, 0, Main.screenWidth, Main.screenHeight), new Color(10, 6, 22) * 0.62f);

            // A shop stays open only while its resident is being talked to, as in the game.
            if (Main.npcShop > 0 && player.talkNPC == -1) Main.SetNPCShopIndex(0);

            Equipment(layout, player);
            Bag(layout, player);
            if (Main.npcShop > 0) ShopPanel(layout, player);
            else if (player.chest != -1) ChestPanel(layout, player);
            Crafting(layout, player);
            DetailArea = layout.Detail;
            Details(layout);

            Paint.Take(layout.Equip);
            Paint.Take(layout.Bag);
            Paint.Take(layout.Craft);
            Paint.Take(layout.Detail);
            if (player.chest != -1 || Main.npcShop > 0) Paint.Take(layout.Chest);

            Loader_DrawInventory();
        }

        /// <summary>
        /// The other plugins that draw over the game's inventory still get their turn.
        /// </summary>
        private static void Loader_DrawInventory()
        {
            try { PluginLoader.Loader.OnDrawInventory(); }
            catch { }
        }

        /// <summary>
        /// A slot handled and drawn the way the game's own is, in the Zênite's look.
        /// </summary>
        private static void Slot(Item[] items, int context, int index, Rectangle area, bool allow = true, int number = -1, bool faded = false)
        {
            if (Paint.Over(area))
            {
                Main.LocalPlayer.mouseInterface = true;
                ItemSlot.Handle(items, context, index, allow);
                detail = items[index];
            }

            Paint.Slot(area, items[index], false, number, faded);

            // An empty equipment slot shows what goes in it, with the game's own faded picture and its name.
            if (items[index] == null || items[index].IsAir)
            {
                var ghost = Ghost(context, index);
                if (ghost >= 0)
                {
                    var sheet = TextureAssets.Extra[54].Value;
                    var frame = sheet.Frame(3, 7, ghost % 3, ghost / 3);
                    frame.Width -= 2;
                    frame.Height -= 2;
                    Main.spriteBatch.Draw(sheet, area.Center.ToVector2(), frame, Color.White * 0.4f, 0f, frame.Size() / 2f, 1f,
                        SpriteEffects.None, 0f);
                }

                var name = SlotName(context, index);
                if (name != null && Paint.Over(area) && Main.mouseItem.IsAir) Main.instance.MouseText(name);
            }
        }

        /// <summary>
        /// Which of the game's faded pictures an empty slot shows, as the game's own slots do.
        /// </summary>
        private static int Ghost(int context, int index)
        {
            switch (context)
            {
                case 8: return index == 0 ? 0 : index == 1 ? 6 : 12;
                case 9: return index == 10 ? 3 : index == 11 ? 9 : 15;
                case 10: return 11;
                case 11: return 2;
                case 12:
                case 33: return 1;
                case 16: return 4;
                case 17: return 13;
                case 18: return 7;
                case 19: return 10;
                case 20: return 17;
            }

            return -1;
        }

        private static string SlotName(int context, int index)
        {
            switch (context)
            {
                case 8: return index == 0 ? "Capacete" : index == 1 ? "Peitoral" : "Calças";
                case 9: return index == 10 ? "Capacete visual" : index == 11 ? "Peitoral visual" : "Calças visuais";
                case 10: return "Acessório";
                case 11: return "Acessório visual";
                case 12: return "Tinta";
                case 33: return "Tinta deste equipamento";
                case 16: return "Gancho";
                case 17: return "Montaria";
                case 18: return "Carrinho";
                case 19: return "Pet";
                case 20: return "Luz";
            }

            return null;
        }

        #endregion

        #region Equipment

        private static readonly string[] Tabs = { "Armadura", "Visual", "Tintas", "Outros" };

        private static void Equipment(Layout layout, Player player)
        {
            var panel = layout.Equip;
            Paint.TitledPanel(panel, "Equipamento");

            // The loadouts, as the game's three buttons.
            for (var i = player.Loadouts.Length - 1; i >= 0; i--)
            {
                var box = new Rectangle(panel.Right - 20 - (player.Loadouts.Length - i) * 32, panel.Y + 16, 28, 28);
                var chosen = i == player.CurrentLoadoutIndex;
                Paint.Box(box, chosen ? ItemSlot.GetLoadoutColor(i) : Paint.Back2, chosen ? Paint.Gold : ItemSlot.GetLoadoutColor(i), 8);
                Paint.TextCentered((i + 1).ToString(), box.Center.X, box.Center.Y, Color.White, 0.75f);
                if (Paint.Over(box)) Main.instance.MouseText(Language.GetTextValue("UI.Loadout" + (i + 1)));
                if (!chosen && Paint.Clicked(box)) player.TrySwitchingLoadout(i);
            }

            var chipWidth = (panel.Width - 32 - 18) / 4;
            for (var i = 0; i < 4; i++)
            {
                var chip = new Rectangle(panel.X + 16 + i * (chipWidth + 6), panel.Y + 68, chipWidth, 30);
                if (Paint.Chip(chip, Tabs[i], tab == i, 0.7f)) tab = i;
            }

            var size = Math.Min(layout.Slot, 46);
            var top = panel.Y + 132;
            var left = panel.X + 16;
            var right = panel.Right - 16 - size;
            var rows = 7;

            var stage = new Rectangle(left + size + 10, top, right - 10 - (left + size + 10), rows * (size + 6) - 6);
            Paint.FadeBox(stage, new Color(60, 40, 110), new Color(22, 16, 42), false, 14);
            Character(player, stage);

            // What each column holds, over it.
            var titles = new[] { new[] { "Armadura", "Acessórios" }, new[] { "Visual", "Visuais" }, new[] { "Tintas", "Tintas" }, new[] { "Equipar", "Tintas" } };
            Paint.Text(titles[tab][0], left, top - 12, Paint.Gold, 0.62f);
            Paint.TextRight(titles[tab][1], right + size, top - 12, Paint.Gold, 0.62f);

            switch (tab)
            {
                case 0:
                    Column(player.armor, 8, 0, 3, left, top, size, player);
                    Accessories(player.armor, 3, 10, right, top, size, player, true);
                    break;
                case 1:
                    Column(player.armor, 9, 10, 3, left, top, size, player);
                    Accessories(player.armor, 13, 11, right, top, size, player, false);
                    break;
                case 2:
                    Column(player.dye, 12, 0, 3, left, top, size, player);
                    Accessories(player.dye, 3, 12, right, top, size, player, false);
                    break;
                default:
                    var contexts = new[] { 19, 20, 18, 17, 16 };
                    for (var i = 0; i < 5; i++)
                    {
                        var area = new Rectangle(left, top + i * (size + 6), size, size);
                        Slot(player.miscEquips, contexts[i], i, area);
                        var each = i;
                        if (i < 2) HideToggle(area, () => player.hideMisc[each], () => player.hideMisc[each] = !player.hideMisc[each]);
                    }

                    for (var i = 0; i < 5; i++) Slot(player.miscDyes, 33, i, new Rectangle(right, top + i * (size + 6), size, size));
                    break;
            }

            var hint = tab == 3 ? "Pet · Luz · Carrinho · Montaria · Gancho" : null;
            var below = stage.Bottom + 10;
            if (hint != null) Paint.TextCentered(hint, panel.Center.X, below + 8, Paint.Dim, 0.66f);

            Stats(player, new Rectangle(panel.X + 16, below + 24, panel.Width - 32, 3 * 50 - 6));
            Buttons(player, panel);
        }

        private static void Column(Item[] items, int context, int first, int count, int x, int top, int size, Player player)
        {
            for (var i = 0; i < count; i++) Slot(items, context, first + i, new Rectangle(x, top + i * (size + 6), size, size));
        }

        /// <summary>
        /// The accessory slots the character has opened, each with the game's switch to hide it.
        /// </summary>
        private static void Accessories(Item[] items, int first, int context, int x, int top, int size, Player player, bool hideToggles)
        {
            var row = 0;
            for (var index = 3; index < 10; index++)
            {
                if (index == 8 && !player.CanDemonHeartAccessoryBeShown()) continue;
                if (index == 9 && !player.CanMasterModeAccessoryBeShown()) continue;

                var slot = first + index - 3;
                var area = new Rectangle(x, top + row * (size + 6), size, size);
                var usable = player.IsItemSlotUnlockedAndUsable(index);
                if (usable) Slot(items, context, slot, area);
                else Paint.Slot(area, items[slot], false, -1, true);

                var each = index;
                if (hideToggles && usable) HideToggle(area, () => player.hideVisibleAccessory[each], () => player.hideVisibleAccessory[each] = !player.hideVisibleAccessory[each]);
                row++;
            }
        }

        private static void HideToggle(Rectangle slot, Func<bool> hidden, Action flip)
        {
            var eye = new Rectangle(slot.X - 16, slot.Y + 2, 14, 14);
            var off = hidden();
            Main.spriteBatch.Draw(Paint.Dot, eye, off ? new Color(90, 80, 120) : Paint.Gold);
            if (Paint.Over(new Rectangle(eye.X - 2, eye.Y - 2, eye.Width + 4, eye.Height + 4)))
            {
                Main.LocalPlayer.mouseInterface = true;
                Main.instance.MouseText(off ? "Escondido: clique para mostrar" : "Visível: clique para esconder");
                if (Main.mouseLeft && Main.mouseLeftRelease)
                {
                    Main.mouseLeftRelease = false;
                    SoundEngine.PlaySound(12, -1, -1, 1, 1f, 0f);
                    flip();
                }
            }
        }

        /// <summary>
        /// The character as it is, drawn as the character screens do, from a copy so the real one is left alone.
        /// </summary>
        private static void Character(Player player, Rectangle stage)
        {
            try
            {
                if (clone == null || --cloneTimer <= 0 || clone.whoAmI != player.whoAmI)
                {
                    clone = player.SerializedClone();
                    cloneTimer = 20;

                    // The copy's relics are plain items until given their numbers, so before the game sets what the copy
                    // wears from them: otherwise every new copy shows a frame without the relic armour.
                    TranscendPlugins.Shared.Content.Relics.ForPreview(clone);
                }

                // The game keeps the block reach in one place for everyone, and resetting the copy would put it back to
                // the game's own for the real player too, closing a chest the mod's reach keeps open.
                var reachX = Player.tileRangeX;
                var reachY = Player.tileRangeY;
                try
                {
                    clone.ResetEffects();
                    clone.ResetVisibleAccessories();
                    clone.UpdateMiscCounter();
                    clone.UpdateDyes();
                    clone.PlayerFrame();
                    TranscendPlugins.Shared.Content.Relics.ForPreview(clone);
                }
                finally
                {
                    Player.tileRangeX = reachX;
                    Player.tileRangeY = reachY;
                }
                var held = clone.inventory[clone.selectedItem];
                clone.inventory[clone.selectedItem] = new Item();
                var scale = stage.Width >= 280 && stage.Height >= 300 ? 4f : 3f;
                // The game grows a character from its feet, so the feet are placed under the middle of the stage.
                var feet = new Vector2(stage.Center.X, stage.Center.Y + clone.height * scale / 2f + 6);
                var at = feet - new Vector2(clone.width / 2f, clone.height);

                // The game lights the hair where the character itself stands, and the rest where it is drawn; the copy
                // stands nowhere (the corner of the world, in the dark), so it is put where it is drawn.
                clone.position = at + Main.screenPosition;

                // The game draws characters straight to the screen, not through the queue the panels are in, so the
                // panels are drawn first and the character over them, with the same interface scale.
                // Drawn as the game draws characters on its own screens (the menu): in full light, not in the light of
                // the world behind the panel, so the colours are the character's own, day or night.
                Main.spriteBatch.End();
                var menu = Main.gameMenu;
                try
                {
                    Main.gameMenu = true;
                    Main.PlayerRenderer.DrawPlayer(Main.Camera, clone, at + Main.screenPosition, 0f, Vector2.Zero, 0f, scale);
                }
                finally
                {
                    Main.gameMenu = menu;
                    clone.inventory[clone.selectedItem] = held;
                    Paint.Begin();
                }

                // The relic armour, which the game does not draw, over the character.
                TranscendPlugins.Shared.Content.Relics.DrawPreview(clone, feet, scale);
            }
            catch
            {
                Main.PlayerRenderer.DrawPlayerHead(Main.Camera, player, stage.Center.ToVector2(), 1f, 2f, Color.Transparent);
            }
        }

        private static void Stats(Player player, Rectangle area)
        {
            var stats = new[]
            {
                new[] { "Defesa", player.statDefense.ToString() },
                new[] { "Vida", player.statLife + " / " + player.statLifeMax2 },
                new[] { "Mana", player.statMana + " / " + player.statManaMax2 },
                new[] { "Menos dano", (int) Math.Round(player.endurance * 100f) + "%" },
                new[] { "Lacaios", player.maxMinions.ToString() },
                new[] { "Sorte", player.luck.ToString("0.00") },
            };
            var width = (area.Width - 8) / 2;
            for (var i = 0; i < stats.Length; i++)
            {
                var box = new Rectangle(area.X + i % 2 * (width + 8), area.Y + i / 2 * 50, width, 44);
                Paint.Box(box, Paint.Back2, Paint.EdgeSoft, 10);
                Paint.Text(stats[i][0], box.X + 12, box.Y + 14, Paint.Dim, 0.64f);
                Paint.Text(stats[i][1], box.X + 12, box.Y + 31, Color.White, 0.85f);
            }
        }

        private static void Buttons(Player player, Rectangle panel)
        {
            var y = panel.Bottom - 16 - 40;
            var width = (panel.Width - 32 - 12) / 3;
            if (Paint.Button(new Rectangle(panel.X + 16, y, width, 40), "Casas", false, 0.8f)) housing = true;

            if (Paint.Button(new Rectangle(panel.X + 16 + width + 6, y, width, 40), "Bestiário", false, 0.8f))
            {
                Main.LocalPlayer.SetTalkNPC(-1);
                Main.npcChatCornerItem = 0;
                Main.npcChatText = "";
                IngameFancyUI.OpenUIState(Main.BestiaryUI);
                Main.BestiaryUI.OnOpenPage();
            }

            if (Paint.Button(new Rectangle(panel.X + 16 + (width + 6) * 2, y, width, 40), "Emotes", false, 0.8f))
            {
                Main.LocalPlayer.SetTalkNPC(-1);
                Main.npcChatCornerItem = 0;
                Main.npcChatText = "";
                IngameFancyUI.OpenUIState(new Terraria.GameContent.UI.States.UIEmotesMenu());
            }

            // Online, the team and fighting other players, as the game's own buttons do it.
            if (Main.netMode == 1)
            {
                var row = y - 46;
                Paint.Text("Time", panel.X + 16, row + 16, Paint.Dim, 0.75f);

                // The six colours fit between the two words, whatever the panel's width.
                var pvp = new Rectangle(panel.Right - 16 - 52, row + 3, 52, 28);
                var pvpLabel = pvp.X - 10 - (int) Paint.Measure("PvP", 0.75f).X;
                var first = panel.X + 16 + (int) Paint.Measure("Time", 0.75f).X + 14;
                var step = Math.Min(32, (pvpLabel - 12 - first) / 6);
                var size = Math.Max(12, Math.Min(26, step - 6));
                for (var team = 0; team < 6; team++)
                {
                    var dot = new Rectangle(first + team * step + (step - size) / 2, row + 4 + (26 - size) / 2, size, size);
                    var color = team == 0 ? new Color(200, 200, 200) : Main.teamColor[team];
                    Main.spriteBatch.Draw(Paint.Dot, new Rectangle(dot.X - 2, dot.Y - 2, size + 4, size + 4), player.team == team ? Paint.Gold : new Color(20, 14, 36));
                    Main.spriteBatch.Draw(Paint.Dot, dot, color);
                    if (!Paint.Over(dot)) continue;
                    player.mouseInterface = true;
                    if (!Main.mouseLeft || !Main.mouseLeftRelease || player.team == team || Main.teamCooldown != 0) continue;
                    Main.mouseLeftRelease = false;
                    if (!player.TeamChangeAllowed())
                    {
                        Main.NewText(Lang.misc[84].Value, Microsoft.Xna.Framework.Color.LightGray);
                        continue;
                    }

                    Main.teamCooldown = Main.teamCooldownLen;
                    SoundEngine.PlaySound(12, -1, -1, 1, 1f, 0f);
                    player.team = team;
                    NetMessage.SendData(157, -1, -1, null, Main.myPlayer);
                }

                Paint.Text("PvP", pvpLabel, row + 16, Paint.Dim, 0.75f);
                if (Main.ShouldPVPDraw && Main.teamCooldown == 0 && Paint.Toggle(pvp, player.hostile))
                {
                    Main.teamCooldown = Main.teamCooldownLen;
                    player.hostile = !player.hostile;
                    NetMessage.SendData(30, -1, -1, null, Main.myPlayer);
                }
                else if (!Main.ShouldPVPDraw || Main.teamCooldown != 0) Paint.Toggle(pvp, player.hostile);
            }

            // Where the game's switches for the information accessories are moved to.
            InfoArea = new Rectangle(panel.X + 16, y - (Main.netMode == 1 ? 46 : 0) - 34, panel.Width - 32, 28);
        }

        /// <summary>
        /// Where the information accessories' switches go, and the building switches; the plugin draws the game's own
        /// there, moved.
        /// </summary>
        public static Rectangle InfoArea;

        /// <summary>
        /// Where the Pilha Rápida's two buttons go, in the backpack's header.
        /// </summary>
        public static Rectangle[] StorageButtons = new Rectangle[0];

        public static Point BuilderSpot;

        /// <summary>
        /// The residents' page: the world stays in view to pick their houses.
        /// </summary>
        private static bool housing;

        private static readonly List<int> heads = new List<int>();

        /// <summary>
        /// The residents as the game lists them on its housing page, one per head, with the house check first. A
        /// click puts one on the mouse, and a click on a house in the world moves them there, as in the game.
        /// </summary>
        private static void Housing(Layout layout, Player player)
        {
            var panel = layout.Equip;
            Paint.TitledPanel(panel, "Moradores");
            var back = new Rectangle(panel.Right - 16 - 100, panel.Y + 14, 100, 32);
            if (Paint.Button(back, "Voltar", false, 0.78f))
            {
                housing = false;
                Main.instance.SetMouseNPC(-1, -1);
                return;
            }

            heads.Clear();
            var holder = new Dictionary<int, int>();
            for (var i = 0; i < Main.maxNPCs; i++)
            {
                var npc = Main.npc[i];
                if (npc == null || !npc.active) continue;
                var head = Terraria.GameContent.TownNPCProfiles.GetHeadIndexSafe(npc);
                if (head <= 0 || head > NPCHeadID.Count || NPCHeadID.Sets.CannotBeDrawnInHousingUI[head] || holder.ContainsKey(head)) continue;
                holder[head] = i;
            }

            foreach (var head in NPCHeadID.Sets.HeadListOrder)
                if (head == 0 || holder.ContainsKey(head)) heads.Add(head);

            Paint.Text("Clique num morador e depois numa casa.", panel.X + 18, panel.Y + 74, Paint.Soft, 0.72f);
            Paint.Text("Clique direito solta.", panel.X + 18, panel.Y + 94, Paint.Dim, 0.66f);

            var y = panel.Y + 114;
            var shown = 0;
            foreach (var head in heads)
            {
                if (y + 44 > panel.Bottom - 16)
                {
                    Paint.Text("e mais " + (heads.Count - shown), panel.X + 18, y + 10, Paint.Dim, 0.68f);
                    break;
                }

                var row = new Rectangle(panel.X + 12, y, panel.Width - 24, 42);
                var index = head == 0 ? -1 : holder[head];
                var held = head == 0 ? Main.instance.mouseNPCType == 0 : Main.instance.mouseNPCIndex == index && Main.instance.mouseNPCType > 0;
                var hot = Paint.Over(row);
                Paint.Box(row, held ? new Color(70, 46, 120) : hot ? Paint.Raised : Paint.Back2, held ? Paint.Gold : hot ? Paint.Edge : Paint.EdgeSoft, 10);
                var texture = TextureAssets.NpcHead[head].Value;
                Paint.Draw(texture, new Vector2(row.X + 24, row.Center.Y), null, Math.Min(1f, 32f / Math.Max(texture.Width, texture.Height)));
                if (head == 0)
                {
                    Paint.Text("Ver se é uma casa", row.X + 48, row.Center.Y, Color.White, 0.8f);
                }
                else
                {
                    var npc = Main.npc[index];
                    Paint.Text(Paint.Fit(npc.FullName, row.Width - 150, 0.78f), row.X + 48, row.Y + 14, Color.White, 0.78f);
                    Paint.Text(npc.homeless ? "Sem casa" : "Com casa", row.X + 48, row.Y + 31, npc.homeless ? Paint.Bad : Paint.Dim, 0.62f);
                }

                if (hot && Main.mouseLeft && Main.mouseLeftRelease && Main.mouseItem.IsAir)
                {
                    Main.mouseLeftRelease = false;
                    SoundEngine.PlaySound(12, -1, -1, 1, 1f, 0f);
                    if (head == 0) Main.instance.SetMouseNPC_ToHousingQuery();
                    else Main.instance.SetMouseNPC(index, Main.npc[index].type);
                }

                y += 48;
                shown++;
            }
        }

        #endregion

        #region Backpack

        private static bool Matches(Item item, string query)
        {
            return query.Length == 0 || item != null && !item.IsAir && item.Name.ToLowerInvariant().Contains(query);
        }

        private static void Bag(Layout layout, Player player)
        {
            var panel = layout.Bag;
            var s = layout.Slot;
            var count = 0;
            for (var i = 0; i < 50; i++)
                if (!player.inventory[i].IsAir) count++;
            Paint.TitledPanel(panel, "Mochila", count + "/50");

            var search = new Rectangle(panel.X + 130, panel.Y + 12, panel.Width - 130 - 160 - 92, 36);
            Paint.SearchBox(search, bagSearch.Text, "Procurar na mochila", bagSearch.Focused);
            StorageButtons = new[] { new Rectangle(search.Right + 8, panel.Y + 12, 40, 36), new Rectangle(search.Right + 54, panel.Y + 12, 40, 36) };
            if (Paint.Clicked(search)) bagSearch.Focus();
            else if (Main.mouseLeft && Main.mouseLeftRelease && bagSearch.Focused && !Paint.Over(search)) TextBox.Unfocus();

            var sort = new Rectangle(search.Right + 100, panel.Y + 12, 40, 36);
            if (IconButton(sort, "Images/UI/Sort_0", "Organizar a mochila")) ItemSorting.SortInventory();
            var stack = new Rectangle(sort.Right + 6, panel.Y + 12, 40, 36);
            if (IconButton(stack, "Images/UI/ChestStack_0", "Guardar nos baús perto")) player.QuickStackAllChests();

            var query = bagSearch.Text.Trim().ToLowerInvariant();
            var x0 = panel.X + 16;
            var y0 = panel.Y + 66;
            for (var i = 0; i < 50; i++)
            {
                var column = i % 10;
                var row = i / 10;
                var area = new Rectangle(x0 + column * (s + Gap), y0 + row * (s + Gap) + (row > 0 ? 14 : 0), s, s);
                if (player.inventoryChestStack[i] && player.inventory[i].IsAir) player.inventoryChestStack[i] = false;
                var chosen = i == player.selectedItem && i < 10;
                var item = player.inventory[i];
                if (Paint.Over(area))
                {
                    player.mouseInterface = true;
                    detail = item;
                    if (TrashPicker.IsActive)
                    {
                        // Marking for the automatic trash: a click marks the item, and nothing is picked up.
                        if (!item.IsAir)
                        {
                            Main.instance.MouseText(TrashPicker.IsMarked(item.type) ? "Clique para tirar do lixo automático" : "Clique para pôr no lixo automático");
                            if (Main.mouseLeft && Main.mouseLeftRelease)
                            {
                                Main.mouseLeftRelease = false;
                                TrashPicker.Toggle(item.type);
                            }
                        }

                        if (Main.mouseRight) Main.mouseRightRelease = false;
                    }
                    else ItemSlot.Handle(player.inventory, 0, i, !player.inventoryChestStack[i]);
                }

                Paint.Slot(area, item, chosen, row == 0 ? (i + 1) % 10 : -1, !Matches(item, query));
                if (TrashPicker.IsActive && !item.IsAir && TrashPicker.IsMarked(item.type))
                {
                    Paint.Box(area, new Color(230, 70, 70) * 0.28f, new Color(230, 70, 70), 8, 3);
                    Paint.Small("X", area.Right - 14, area.Y + 3, new Color(255, 120, 120), 0.8f);
                }
            }

            var line = y0 + s + 6;
            Paint.Rect(new Rectangle(x0, line, panel.Width - 32, 2), Paint.Edge);
            var lockBox = new Rectangle(panel.Right - 16 - 76, line - 9, 76, 20);
            Paint.Box(lockBox, player.hbLocked ? new Color(70, 46, 120) : Paint.Back, player.hbLocked ? Paint.Gold : Paint.EdgeSoft, 10);
            Paint.TextCentered(player.hbLocked ? "Travada" : "Travar", lockBox.Center.X, lockBox.Center.Y, Color.White, 0.6f);
            if (Paint.Clicked(lockBox)) player.hbLocked = !player.hbLocked;

            var labels = y0 + 5 * (s + Gap) + 14 + 6;
            var ammoX = x0 + 4 * (s + Gap) + 16;
            var trashX = panel.Right - 16 - s;
            Paint.Text("Moedas", x0, labels + 8, Paint.Dim, 0.66f);
            Paint.Text("Munição", ammoX, labels + 8, Paint.Dim, 0.66f);
            Paint.Text("Lixeira", trashX - 4, labels + 8, Paint.Dim, 0.66f);
            var slotsY = labels + 22;
            for (var i = 0; i < 4; i++) Slot(player.inventory, 1, 50 + i, new Rectangle(x0 + i * (s + Gap), slotsY, s, s));
            for (var i = 0; i < 4; i++) Slot(player.inventory, 2, 54 + i, new Rectangle(ammoX + i * (s + Gap), slotsY, s, s));

            var trash = new Rectangle(trashX, slotsY, s, s);
            if (Paint.Over(trash))
            {
                player.mouseInterface = true;
                ItemSlot.Handle(ref player.trashItem, 6);
                detail = player.trashItem;
            }

            Paint.Slot(trash, player.trashItem);
            if (player.trashItem.IsAir) Paint.Draw(TextureAssets.Trash.Value, trash.Center.ToVector2(), null, 1f, Color.White * 0.35f);

            BuilderSpot = new Point(panel.X - BuilderGap + 8, panel.Y + 66);
        }

        private static bool IconButton(Rectangle area, string picture, string tip)
        {
            var hot = Paint.Over(area);
            Paint.Box(area, hot ? Paint.Raised : Paint.Back2, hot ? Paint.Gold : new Color(80, 62, 136), 10);
            Paint.Draw(Paint.Picture(picture), area.Center.ToVector2(), null, 0.9f);
            if (hot)
            {
                Main.LocalPlayer.mouseInterface = true;
                Main.instance.MouseText(tip);
            }

            return Paint.Clicked(area);
        }

        #endregion

        #region Chest

        private static void ChestPanel(Layout layout, Player player)
        {
            var chest = Chest(player);
            if (chest == null) return;

            var panel = layout.Chest;
            var s = layout.Slot;
            var items = chest.item;
            var used = items.Count(each => each != null && !each.IsAir);
            Paint.TitledPanel(panel, "", used + "/" + items.Length);
            Paint.Title(Paint.Fit(ChestName(player, chest), panel.Width - 140, 0.5f), panel.X + 20, panel.Y + 30, 0.5f);

            var rows = (int) Math.Ceiling(items.Length / 10f);
            var maxRow = Math.Max(0, rows - 4);
            var grid = new Rectangle(panel.X + 16, panel.Y + 66, 10 * (s + Gap), 4 * (s + Gap));
            // The wheel moves a row for each notch it turns (the game counts 120 to a notch).
            if (Paint.Over(grid) && PlayerInput.ScrollWheelDeltaForUI != 0)
            {
                var notches = PlayerInput.ScrollWheelDeltaForUI / 120;
                if (maxRow > 0) chestRow -= notches != 0 ? notches : Math.Sign(PlayerInput.ScrollWheelDeltaForUI);
                PlayerInput.ScrollWheelDeltaForUI = 0;
                GiveWheelBack(player);
            }

            // A big chest (BigChests) has more rows than show: a bar beside the slots. Pressed on it, the bar's thumb
            // follows the mouse for as long as the button is held, wherever the mouse goes.
            var track = new Rectangle(grid.Right - Gap + 3, grid.Y, 6, grid.Height - Gap);
            var thumb = maxRow > 0 ? Math.Max(24, track.Height * 4 / rows) : track.Height;
            if (!Main.mouseLeft || maxRow == 0) draggingChest = false;
            else if (Main.mouseLeftRelease && Paint.Over(new Rectangle(track.X - 6, track.Y, track.Width + 12, track.Height))) draggingChest = true;

            if (draggingChest)
            {
                var along = (Main.mouseY - track.Y - thumb / 2f) / Math.Max(1f, track.Height - thumb);
                chestRow = (int) Math.Round(along * maxRow);
                Main.LocalPlayer.mouseInterface = true;
            }

            chestRow = Math.Max(0, Math.Min(maxRow, chestRow));
            if (maxRow > 0)
            {
                Paint.Box(track, Paint.Field, Color.Transparent, 3, 0);
                var at = (track.Height - thumb) * chestRow / maxRow;
                Paint.Box(new Rectangle(track.X, track.Y + at, track.Width, thumb), draggingChest ? Paint.Gold : Paint.Purple, Color.Transparent, 3, 0);
            }

            ItemSlot.PrepareForChest(chest);
            var context = ChestContext(player);
            for (var row = 0; row < 4; row++)
                for (var column = 0; column < 10; column++)
                {
                    var index = (row + chestRow) * 10 + column;
                    if (index >= items.Length) continue;
                    Slot(items, context, index, new Rectangle(grid.X + column * (s + Gap), grid.Y + row * (s + Gap), s, s));
                }

            var top = grid.Bottom + 10;
            var width = (panel.Width - 32 - 12) / 3;
            var labels = new[] { "Pegar tudo", "Depositar tudo", "Pilha rápida", "Reabastecer", "Organizar", "Renomear" };
            for (var i = 0; i < labels.Length; i++)
            {
                if (i == 5 && player.chest < 0) continue;
                var button = new Rectangle(panel.X + 16 + i % 3 * (width + 6), top + i / 3 * 46, width, 40);
                if (!Paint.Button(button, labels[i], i == 1, 0.8f)) continue;

                // A button that fails says so and is written to the log; it never takes the whole inventory down.
                try
                {
                    switch (i)
                    {
                        case 0: ChestUI.LootAll(); break;
                        case 1: ChestUI.DepositAll(); break;
                        case 2: ChestUI.QuickStack(player.chest == -5); break;
                        case 3: ChestUI.Restock(); break;
                        case 4:
                            // The game's sorting fails on a chest bigger than its own 40 (BigChests).
                            if (chest.item.Length > Terraria.Chest.DefaultMaxItems) SortBig(chest, player.chest);
                            else ItemSorting.SortChest();
                            break;
                        case 5: ChestUI.RenameChest(); break;
                    }
                }
                catch (Exception ex)
                {
                    TranscendPlugins.Shared.Content.Fx.Report("baú: " + labels[i], ex);
                    Main.NewText("\"" + labels[i] + "\" não deu certo neste baú. Os itens ficaram onde estavam.", 255, 150, 120);
                }
            }

            if (maxRow > 0)
                Paint.TextRight("Linhas " + (chestRow + 1) + "-" + (chestRow + 4) + " de " + rows + ": role para ver mais", panel.Right - 20,
                    panel.Bottom - 12, Paint.Dim, 0.62f);
        }

        /// <summary>
        /// Sorts a big chest the way the game sorts its own: equal items joined into full stacks, then in the game's
        /// order of kinds (weapons, tools, armour and so on), then by item, then the bigger stacks first, all from the
        /// first slot on. Online, every slot that changed is sent to the server, as the game does.
        /// </summary>
        private static void SortBig(Terraria.Chest chest, int index)
        {
            var items = chest.item;
            var before = items.Select(item => item == null ? "" : item.type + ":" + item.prefix + ":" + item.stack).ToArray();

            var kept = new List<Item>();
            foreach (var item in items)
            {
                if (item == null || item.IsAir) continue;
                foreach (var other in kept)
                {
                    if (item.stack <= 0) break;
                    if (other.type != item.type || other.prefix != item.prefix || other.stack >= other.maxStack) continue;
                    var moved = Math.Min(item.stack, other.maxStack - other.stack);
                    other.stack += moved;
                    item.stack -= moved;
                }

                if (item.stack > 0) kept.Add(item);
            }

            var order = kept.Select((item, at) => new { item, at })
                .OrderBy(each =>
                {
                    var layer = ItemSorting.GetSortingLayerIndex(each.item.type);
                    return layer < 0 ? int.MaxValue : layer;
                })
                .ThenBy(each => each.item.type).ThenBy(each => each.item.prefix).ThenByDescending(each => each.item.stack).ThenBy(each => each.at)
                .Select(each => each.item).ToList();

            for (var slot = 0; slot < items.Length; slot++) items[slot] = slot < order.Count ? order[slot] : new Item();

            SoundEngine.PlaySound(7);
            if (Main.netMode != 1 || index < 0) return;
            for (var slot = 0; slot < items.Length; slot++)
            {
                var now = items[slot].type + ":" + items[slot].prefix + ":" + items[slot].stack;
                if (now != before[slot]) NetMessage.SendData(32, -1, -1, null, index, slot);
            }
        }

        #endregion

        #region Shop

        /// <summary>
        /// The resident's shop in the chest's place: what they sell with its price under it, bought and sold through
        /// the game's own shop slots, and how the resident's mood moves the prices.
        /// </summary>
        private static void ShopPanel(Layout layout, Player player)
        {
            var panel = layout.Chest;
            var s = layout.Slot;
            var shop = Main.instance.shop[Main.npcShop];
            var npc = player.talkNPC >= 0 ? Main.npc[player.talkNPC] : null;
            Paint.TitledPanel(panel, "Loja", npc == null ? null : npc.GivenOrTypeName);

            var price = player.currentShoppingSettings.PriceAdjustment;
            var mood = price <= 0.93f ? "Feliz" : price >= 1.07f ? "Triste" : "Normal";
            var moodColor = mood == "Feliz" ? Paint.Good : mood == "Triste" ? Paint.Bad : new Color(240, 220, 120);
            if (npc != null)
            {
                var head = TownNPCProfiles.GetHeadIndexSafe(npc);
                if (head > 0 && head < TextureAssets.NpcHead.Length)
                {
                    var texture = TextureAssets.NpcHead[head].Value;
                    Paint.Draw(texture, new Vector2(panel.X + 104, panel.Y + 30), null, Math.Min(1f, 30f / Math.Max(texture.Width, texture.Height)));
                }
            }

            Paint.Text(mood + "  ·  preços " + (int) Math.Round(price * 100f) + "%", panel.X + 126, panel.Y + 31, moodColor, 0.72f);

            var step = s + Gap + 16;
            for (var i = 0; i < Math.Min(40, shop.item.Length); i++)
            {
                var area = new Rectangle(panel.X + 16 + i % 10 * (s + Gap), panel.Y + 66 + i / 10 * step, s, s);
                Slot(shop.item, 15, i, area);
                var item = shop.item[i];
                if (item == null || item.IsAir) continue;

                long sell, buy;
                player.GetItemExpectedPrice(item, out sell, out buy);
                Price(buy, area.X + 2, area.Bottom + 9);
            }

            var bottom = panel.Y + 66 + 4 * step;
            Paint.Text("Para vender: Shift e clique num item da mochila, ou solte o item aqui na loja.", panel.X + 18, bottom + 6, Paint.Dim, 0.66f);
            var close = new Rectangle(panel.Right - 16 - 180, panel.Bottom - 16 - 44, 180, 44);
            if (Paint.Button(close, "Fechar loja", false, 0.85f))
            {
                Main.SetNPCShopIndex(0);
                player.SetTalkNPC(-1);
                Main.playerInventory = false;
            }

            long savings = 0;
            for (var i = 50; i < 54; i++) savings += GameHud.Value(player.inventory[i]);
            for (var i = 0; i < 50; i++) savings += GameHud.Value(player.inventory[i]);
            Paint.Text("Suas moedas", panel.X + 18, close.Center.Y, Paint.Dim, 0.7f);
            Price(savings, panel.X + 120, close.Center.Y, 0.78f);
        }

        /// <summary>
        /// An amount in coins: the largest coin it has with how many, and the next one beside it.
        /// </summary>
        private static void Price(long copper, int x, int middle, float scale = 0.62f)
        {
            var parts = new[] { copper / 1000000, copper / 10000 % 100, copper / 100 % 100, copper % 100 };
            var types = new[] { 74, 73, 72, 71 };
            var shown = 0;
            for (var i = 0; i < 4 && shown < 2; i++)
            {
                if (parts[i] <= 0) continue;
                var coin = ContentSamples.ItemsByType[types[i]];
                ItemSlot.DrawItemIcon(coin, 0, Main.spriteBatch, new Vector2(x + 6, middle), 1f, 14f, Color.White);
                Paint.Text(parts[i].ToString(), x + 14, middle, Color.White, scale);
                x += 20 + (int) Paint.Measure(parts[i].ToString(), scale).X;
                shown++;
            }

            if (shown == 0) Paint.Text("grátis", x, middle, Paint.Dim, scale);
        }

        #endregion

        #region Crafting

        private static readonly string[] Categories = { "Tudo", "Armas", "Armaduras", "Ferramentas", "Poções", "Blocos" };

        private static bool InCategory(Item item, int category)
        {
            switch (category)
            {
                case 1: return item.damage > 0 && item.pick == 0 && item.axe == 0 && item.hammer == 0 && item.ammo == 0 && !item.accessory;
                case 2: return item.headSlot >= 0 || item.bodySlot >= 0 || item.legSlot >= 0 || item.accessory;
                case 3: return item.pick > 0 || item.axe > 0 || item.hammer > 0 || item.fishingPole > 0;
                case 4: return item.consumable && (item.buffType > 0 || item.healLife > 0 || item.healMana > 0);
                case 5: return item.createTile >= 0 || item.createWall >= 0;
            }

            return true;
        }

        private static void Crafting(Layout layout, Player player)
        {
            var panel = layout.Craft;
            var s = layout.Slot;
            Recipe.UpdateRecipeList();
            var guide = Main.InGuideCraftMenu;
            Paint.TitledPanel(panel, guide ? "Guia" : "Criação", Main.numAvailableRecipes + " receitas");

            if (guide)
            {
                // The Guide's slot: a material in it shows what can be made with it, and nothing is made here.
                var slot = new Rectangle(panel.X + 100, panel.Y + 8, 44, 44);
                if (Paint.Over(slot))
                {
                    player.mouseInterface = true;
                    Main.craftingHide = true;
                    ItemSlot.Handle(ref Main.guideItem, 7);
                    detail = Main.guideItem;
                }

                Paint.Slot(slot, Main.guideItem, true);
                Paint.Text(Main.guideItem.IsAir ? "Coloque um material para ver o que dá para fazer" : "Receitas com " + Main.guideItem.Name,
                    slot.Right + 12, slot.Center.Y, Paint.Soft, 0.7f);
            }
            else
            {
                var search = new Rectangle(panel.X + 130, panel.Y + 12, panel.Width - 130 - 140, 36);
                Paint.SearchBox(search, craftSearch.Text, "Procurar receita", craftSearch.Focused);
                if (Paint.Clicked(search)) craftSearch.Focus();
                else if (Main.mouseLeft && Main.mouseLeftRelease && craftSearch.Focused && !Paint.Over(search)) TextBox.Unfocus();
            }

            var scale = 0.68f;
            var widths = Categories.Select(each => Paint.ChipWidth(each, scale, 10)).ToArray();
            while (widths.Sum() + 6 * (widths.Length - 1) > panel.Width - 32 && scale > 0.5f)
            {
                scale -= 0.04f;
                widths = Categories.Select(each => Paint.ChipWidth(each, scale, 8)).ToArray();
            }

            var cx = panel.X + 16;
            if (station != null)
            {
                // Opened from a crafting station: only what it makes, until the chip is clicked.
                var label = Paint.Fit(StationName(), 220, scale) + "   x";
                var width = Paint.ChipWidth(label, scale, 10);
                if (Paint.Chip(new Rectangle(cx, panel.Y + 66, width, 30), label, true, scale))
                {
                    station = null;
                    craftScroll = 0;
                }

                cx += width + 6;
            }

            for (var i = 0; i < Categories.Length; i++)
            {
                if (cx + widths[i] > panel.Right - 16) break;
                if (Paint.Chip(new Rectangle(cx, panel.Y + 66, widths[i], 30), Categories[i], craftCategory == i, scale))
                {
                    craftCategory = i;
                    craftScroll = 0;
                }

                cx += widths[i] + 6;
            }

            var query = craftSearch.Text.Trim().ToLowerInvariant();
            var shown = new List<int>();
            for (var i = 0; i < Main.numAvailableRecipes; i++)
            {
                var made = Main.recipe[Main.availableRecipe[i]].createItem;
                if (!InCategory(made, craftCategory)) continue;
                if (!StationAccepts(Main.recipe[Main.availableRecipe[i]])) continue;
                if (query.Length > 0 && !made.Name.ToLowerInvariant().Contains(query)) continue;
                shown.Add(i);
            }

            var detailHeight = 118;
            var grid = new Rectangle(panel.X + 16, panel.Y + 106, 10 * (s + Gap) - Gap, panel.Height - 106 - detailHeight - 22);
            var rows = Math.Max(1, (grid.Height + Gap) / (s + Gap));
            var totalRows = (int) Math.Ceiling(shown.Count / 10f);
            if (Paint.Over(grid) && PlayerInput.ScrollWheelDeltaForUI != 0)
            {
                craftScroll -= Math.Sign(PlayerInput.ScrollWheelDeltaForUI);
                PlayerInput.ScrollWheelDeltaForUI = 0;
                GiveWheelBack(Main.LocalPlayer);
            }

            craftScroll = MathHelper.Clamp(craftScroll, 0, Math.Max(0, totalRows - rows));
            var first = (int) craftScroll * 10;
            if (shown.Count == 0)
                Paint.TextCentered(Main.InGuideCraftMenu ? (Main.guideItem.IsAir ? "O Guia mostra as receitas do material que você colocar." : "Nada é feito com isso.") :
                    Main.numAvailableRecipes == 0 ? "Chegue perto de uma bancada ou junte materiais." : "Nada nessa busca.",
                    grid.Center.X, grid.Y + 30, Paint.Dim, 0.78f);

            for (var n = 0; n < rows * 10 && first + n < shown.Count; n++)
            {
                var index = shown[first + n];
                var area = new Rectangle(grid.X + n % 10 * (s + Gap), grid.Y + n / 10 * (s + Gap), s, s);
                if (Paint.Over(area) && !PlayerInput.IgnoreMouseInterface)
                {
                    Main.HoverOverCraftingItemButton(index);
                    detail = Main.recipe[Main.availableRecipe[index]].createItem;
                }

                Paint.Slot(area, Main.recipe[Main.availableRecipe[index]].createItem, index == Main.focusRecipe);
            }

            if (totalRows > rows)
                Paint.TextRight((int) craftScroll + 1 + "–" + Math.Min(totalRows, (int) craftScroll + rows) + " de " + totalRows + " linhas",
                    panel.Right - 20, grid.Bottom + 10, Paint.Dim, 0.6f);

            Focused(new Rectangle(panel.X + 16, panel.Bottom - 16 - detailHeight, panel.Width - 32, detailHeight), player, s);
        }

        /// <summary>
        /// The chosen recipe: what it makes, what it takes, and the button that makes it, which works like clicking
        /// the recipe in the game's list (held down, it keeps making; with Shift, ten at a time).
        /// </summary>
        private static void Focused(Rectangle box, Player player, int s)
        {
            Paint.Box(box, Paint.Back2, new Color(80, 62, 136), 14);
            if (Main.numAvailableRecipes == 0 || Main.focusRecipe < 0 || Main.focusRecipe >= Main.numAvailableRecipes) return;

            var recipe = Main.recipe[Main.availableRecipe[Main.focusRecipe]];
            var result = new Rectangle(box.X + 14, box.Y + 14, s + 12, s + 12);
            Paint.Slot(result, recipe.createItem, true);
            if (Paint.Over(result))
            {
                Main.HoverOverCraftingItemButton(Main.focusRecipe);
                detail = recipe.createItem;
            }

            var name = recipe.createItem.stack > 1 ? recipe.createItem.Name + " (" + recipe.createItem.stack + ")" : recipe.createItem.Name;
            Paint.Text(Paint.Fit(name, box.Width - result.Width - 170, 0.9f), result.Right + 14, box.Y + 26, Paint.Rarity(recipe.createItem), 0.9f);
            Paint.Text("Precisa", result.Right + 14, box.Y + 52, Paint.Dim, 0.62f);

            var x = result.Right + 14;
            var y = box.Y + 64;
            for (var i = 0; i < recipe.requiredItem.Length; i++)
            {
                var need = recipe.requiredItem[i];
                if (need == null || need.IsAir) break;
                var text = need.stack.ToString();
                var chip = new Rectangle(x, y, 40 + (int) Paint.Measure(text, 0.72f).X, 34);
                if (chip.Right > box.Right - 130) break;
                Paint.Box(chip, Paint.Field, new Color(80, 62, 136), 10);
                ItemSlot.DrawItemIcon(need, 0, Main.spriteBatch, new Vector2(chip.X + 18, chip.Center.Y), 1f, 24f, Color.White);
                Paint.Text(text, chip.X + 32, chip.Center.Y, Color.White, 0.72f);
                if (Paint.Over(chip))
                {
                    player.mouseInterface = true;
                    Main.HoverItem = need.Clone();
                    Main.hoverItemName = need.Name;
                }

                x = chip.Right + 6;
            }

            if (Main.InGuideCraftMenu)
            {
                Paint.TextRight("Só para ver: crie na sua bancada", box.Right - 16, box.Center.Y, Paint.Dim, 0.66f);
                return;
            }

            var make = new Rectangle(box.Right - 14 - 110, box.Y + box.Height / 2 - 24, 110, 48);
            var hot = Paint.Over(make);
            Paint.FadeBox(make, hot ? new Color(255, 228, 130) : new Color(255, 214, 96), Paint.GoldDark, false, 12);
            Paint.Box(make, Color.Transparent, new Color(120, 70, 10), 12);
            Paint.Plain("Criar", make.Center.X, make.Center.Y, new Color(50, 26, 0), 1f);
            if (hot) Main.HoverOverCraftingItemButton(Main.focusRecipe);
            Paint.TextCentered("Shift: 10 de uma vez", make.Center.X, make.Bottom + 10, Paint.Dim, 0.56f);
        }

        #endregion

        #region Details

        private static readonly string[] lines = new string[30];
        private static readonly Color[] lineColors = new Color[30];

        private static void Details(Layout layout)
        {
            var panel = layout.Detail;
            if (TrashPicker.IsActive)
            {
                TrashPanel(panel);
                return;
            }

            Paint.TitledPanel(panel, "Detalhes");
            var item = Main.mouseItem != null && !Main.mouseItem.IsAir ? Main.mouseItem : detail;
            if (item == null || item.IsAir)
            {
                Paint.TextCentered("Passe o mouse num item para ver tudo sobre ele.", panel.Center.X, panel.Y + 100, Paint.Dim, 0.75f);
                if (Main.LocalPlayer.chest == -1)
                    Paint.TextCentered("Abra um baú para vê-lo aqui ao lado.", panel.Center.X, panel.Y + 126, Paint.Dim, 0.7f);
                return;
            }

            var color = Paint.Rarity(item);
            var icon = new Rectangle(panel.X + 20, panel.Y + 74, 96, 96);
            Paint.Shine(icon, color * 0.4f, 10);
            Paint.Box(icon, new Color(40, 20, 40), color, 14);
            TranscendPlugins.Shared.Content.Relics.DrawIcon(item, 0, Main.spriteBatch, icon.Center.ToVector2(), 2f, 80f, Color.White);

            var count = 0;
            var yoyo = -1;
            for (var i = 0; i < lines.Length; i++)
            {
                lines[i] = null;
                lineColors[i] = Color.White;
            }

            try { Main.MouseText_DrawItemTooltip_GetLinesInfo(TranscendPlugins.Shared.Content.Relics.ForLines(item), ref yoyo, item.knockBack, ref count, lines, lineColors); }
            catch { count = 0; }

            var name = item.AffixName();
            Paint.Text(Paint.Fit(name, panel.Width - 160, 0.95f), icon.Right + 18, icon.Y + 18, color, 0.95f);
            if (item.stack > 1) Paint.Text("x" + item.stack, icon.Right + 18, icon.Y + 44, Paint.Soft, 0.75f);

            var y = icon.Bottom + 16;
            var width = panel.Width - 40;
            for (var i = 0; i < count && y < panel.Bottom - 24; i++)
            {
                if (string.IsNullOrEmpty(lines[i])) continue;
                var lineColor = lineColors[i] == default(Color) ? Paint.Soft : lineColors[i];
                foreach (var part in GameLook.Wrap(lines[i], width, 0.74f))
                {
                    if (y >= panel.Bottom - 24) break;
                    Paint.Text(part, panel.X + 20, y, lineColor, 0.74f);
                    y += 20;
                }

                y += 2;
            }
        }

        #endregion

        /// <summary>
        /// Marking the automatic trash's list: what to do, how many are marked, and the buttons to finish.
        /// </summary>
        private static void TrashPanel(Rectangle panel)
        {
            var warn = new Color(230, 70, 70);
            Paint.Box(panel, Paint.Back * 0.95f, warn, 14);
            Paint.Fade(new Rectangle(panel.X + 16, panel.Y + 1, panel.Width - 32, 2), warn, Paint.Purple, true);
            Paint.Title("Lixo automático", panel.X + 20, panel.Y + 30, 0.5f, new Color(255, 120, 120));
            Paint.Rect(new Rectangle(panel.X + 16, panel.Y + 56, panel.Width - 32, 2), Paint.Line);

            var y = panel.Y + 80;
            var width = panel.Width - 40;
            foreach (var line in new[]
                     {
                         "Clique nos itens da mochila para marcar ou desmarcar.",
                         "O que estiver marcado vai direto para o lixo quando você pegar do chão.",
                         "Ao confirmar, os marcados que já estão na mochila também vão para o lixo. A barra rápida e os favoritos ficam."
                     })
                y += Game.QuestLook.Paragraph(line, panel.X + 20, y, width, true, Paint.Soft, 0.8f) + 10;

            var count = new Rectangle(panel.X + 20, y + 6, width, 56);
            Paint.Box(count, new Color(60, 24, 34), warn, 12);
            Paint.Text("Marcados", count.X + 16, count.Center.Y, Paint.Soft, 0.8f);
            Paint.TextRight(TrashPicker.MarkedCount.ToString(), count.Right - 16, count.Center.Y, Color.White, 1.1f);

            var buttons = panel.Bottom - 20 - 48;
            var half = (width - 12) / 2;
            if (Paint.Button(new Rectangle(panel.X + 20, buttons, half, 48), "Confirmar", true, 0.9f))
            {
                TrashPicker.Finish();
                return;
            }

            if (Paint.Button(new Rectangle(panel.X + 32 + half, buttons, half, 48), "Cancelar", false, 0.9f)) TrashPicker.Stop(true);
            Paint.TextCentered("Esc também cancela", panel.Center.X, buttons - 16, Paint.Dim, 0.66f);
        }

        #region The game's own pieces, moved

        /// <summary>
        /// Draws one of the game's own pieces somewhere else: moved on the screen, with the mouse moved back the same
        /// way while it runs, so it still knows where it was clicked.
        /// </summary>
        public static void Moved(Point offset, Func<bool> draw)
        {
            Main.spriteBatch.End();
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, null, null, null, null, null,
                Matrix.CreateTranslation(offset.X, offset.Y, 0f) * Main.UIScaleMatrix);
            Main.mouseX -= offset.X;
            Main.mouseY -= offset.Y;
            try
            {
                draw();
            }
            finally
            {
                Main.mouseX += offset.X;
                Main.mouseY += offset.Y;
                Main.spriteBatch.End();
                Main.spriteBatch.Begin(SpriteSortMode.Deferred, null, null, null, null, null, Main.UIScaleMatrix);
            }
        }

        /// <summary>
        /// The building switches go between the equipment and the backpack.
        /// </summary>
        /// <summary>
        /// The chat goes to the bottom of the details panel while the inventory is open, off the equipment's buttons.
        /// </summary>
        public static Point ChatOffset()
        {
            return new Point(DetailArea.X + 12 - 78, DetailArea.Bottom - 24 - (Main.screenHeight - 36));
        }

        public static Rectangle DetailArea;

        public static Point BuilderOffset()
        {
            return new Point(BuilderSpot.X - 10, BuilderSpot.Y - 77);
        }

        /// <summary>
        /// The information switches go to the bottom of the equipment panel, in a row.
        /// </summary>
        public static Point InfoOffset()
        {
            var top = 94 + (Main.mapStyle == 1 && Main.mapEnabled ? 261 : 0) + 74 + 52;
            return new Point(InfoArea.X - (Main.screenWidth - 290), InfoArea.Y - top);
        }

        #endregion
    }
}
