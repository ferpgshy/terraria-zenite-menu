using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using PluginLoader;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// Picking the automatic trash's items straight from the open inventory: a click marks or unmarks the item instead
    /// of taking it, and confirming keeps the list and throws away what is marked in the inventory, past the hotbar.
    /// </summary>
    public static class TrashPicker
    {
        /// <summary>
        /// The inventory's slots as the game lays them out: ten across, five down, from 20 pixels in, 56 apart at its
        /// scale of 0.85.
        /// </summary>
        private const float Scale = 0.85f;

        private const int Columns = 10, Rows = 5;

        private static readonly HashSet<int> marked = new HashSet<int>();
        private static bool inventoryWasOpen;

        public static bool IsActive { get; private set; }

        public static bool IsMarked(int type)
        {
            return marked.Contains(type);
        }

        public static int MarkedCount
        {
            get { return marked.Count; }
        }

        /// <summary>
        /// Marks an item, or takes it off, from the Zênite's inventory.
        /// </summary>
        public static void Toggle(int type)
        {
            if (type <= 0) return;
            if (!marked.Remove(type)) marked.Add(type);
            SoundEngine.PlaySound(SoundID.MenuTick);
        }

        public static void Finish()
        {
            Confirm();
        }

        public static void Start()
        {
            marked.Clear();
            foreach (var item in ListedItems()) marked.Add(item);

            IsActive = true;
            inventoryWasOpen = Main.playerInventory;
            Main.playerInventory = true;
            SoundEngine.PlaySound(SoundID.MenuOpen);
        }

        public static void Stop(bool sound)
        {
            if (!IsActive) return;

            IsActive = false;
            marked.Clear();
            if (sound) SoundEngine.PlaySound(SoundID.MenuClose);
        }

        #region The list

        private static Setting ListSetting
        {
            get
            {
                var trash = Loader.GetPlugin("AutoTrash");
                return trash == null ? null : trash.GetSetting("Items");
            }
        }

        /// <summary>
        /// The items on the automatic trash's list.
        /// </summary>
        public static List<int> ListedItems()
        {
            var setting = ListSetting;
            var ids = new List<int>();
            if (setting == null) return ids;

            var items = IdDomain.For(typeof(ItemID));
            foreach (var value in SettingEditor.Split(setting.Serialize()))
            {
                int id;
                if (!int.TryParse(value.Trim(), out id))
                {
                    var entry = items.Find(value.Trim());
                    if (entry == null) continue;
                    id = entry.Id;
                }

                if (id > 0 && !ids.Contains(id)) ids.Add(id);
            }

            return ids;
        }

        /// <summary>
        /// Puts these items on the automatic trash's list, in place of the ones there were.
        /// </summary>
        public static void SetListed(IEnumerable<int> items)
        {
            var setting = ListSetting;
            if (setting != null) setting.SetFrom(string.Join(", ", items.Select(id => id.ToString()).ToArray()));
        }

        /// <summary>
        /// Keeps the marked items as the list, switches the automatic trash on, and throws away what is marked in the
        /// inventory past the hotbar, as its own button would.
        /// </summary>
        private static void Confirm()
        {
            var setting = ListSetting;
            if (setting == null)
            {
                Stop(true);
                return;
            }

            setting.SetFrom(string.Join(", ", marked.Select(id => id.ToString()).ToArray()));

            var trash = Loader.GetPlugin("AutoTrash");
            if (trash != null && !trash.Enabled) trash.Enabled = true;

            var command = trash as IPluginChatCommand;
            if (command != null) command.OnChatCommand("autolixo", new[] { "agora" });

            Stop(true);
            Main.playerInventory = inventoryWasOpen || Main.playerInventory;
        }

        #endregion

        #region In the inventory

        private static Rectangle SlotArea(int slot)
        {
            // The game's slot picture is 52 pixels square.
            var size = (int) (52 * Scale);
            var column = slot % Columns;
            var row = slot / Columns;
            return new Rectangle((int) (20f + column * 56 * Scale), (int) (20f + row * 56 * Scale), size, size);
        }

        private static int SlotUnderMouse()
        {
            for (var slot = 0; slot < Columns * Rows; slot++)
                if (SlotArea(slot).Contains(Main.mouseX, Main.mouseY)) return slot;

            return -1;
        }

        /// <summary>
        /// Runs in a layer just before the game's inventory, which takes its clicks while it draws: a click on an item
        /// marks it, and is used up so the game does not pick the item up.
        /// </summary>
        public static void BeforeInventory()
        {
            // The Zênite's inventory takes the marking clicks itself, on its own slots.
            if (Game.GameInventory.Showing) return;

            if (!IsActive) return;

            if (Main.gameMenu || !Main.playerInventory || Main.LocalPlayer.chest != -1)
            {
                // Closing the inventory is leaving without keeping anything.
                Stop(true);
                return;
            }

            var slot = SlotUnderMouse();
            if (slot < 0) return;

            var item = Main.LocalPlayer.inventory[slot];

            if (Main.mouseLeft && Main.mouseLeftRelease)
            {
                Main.mouseLeftRelease = false;

                if (item != null && !item.IsAir && !item.IsACoin)
                {
                    if (!marked.Remove(item.type)) marked.Add(item.type);
                    SoundEngine.PlaySound(SoundID.MenuTick);
                }
            }

            if (Main.mouseRight && Main.mouseRightRelease) Main.mouseRightRelease = false;
        }

        /// <summary>
        /// Drawn over the inventory: what is marked, and the bar to finish.
        /// </summary>
        public static void Draw()
        {
            if (!IsActive || !Main.playerInventory) return;

            Gui.BeginFrame("lixo");

            try
            {
                DrawBar();
            }
            finally
            {
                Gui.EndFrame();
            }
        }

        private static void DrawBar()
        {
            if (Main.keyState.IsKeyDown(Keys.Escape) && !Main.oldKeyState.IsKeyDown(Keys.Escape))
            {
                Stop(true);
                return;
            }

            var player = Main.LocalPlayer;
            var warn = new Color(230, 70, 70);

            // The Zênite's inventory shows the marks and the buttons in its own panels.
            if (Game.GameInventory.Showing) return;

            for (var slot = 0; slot < Columns * Rows; slot++)
            {
                var item = player.inventory[slot];
                if (item == null || item.IsAir || !marked.Contains(item.type)) continue;

                var box = SlotArea(slot);
                Gui.Fill(box, warn * 0.3f);
                Gui.Border(box, warn, 2);
            }

            var hovered = SlotUnderMouse();
            if (hovered >= 0 && !player.inventory[hovered].IsAir)
                Main.instance.MouseText(marked.Contains(player.inventory[hovered].type)
                    ? "Clique para tirar do lixo automático"
                    : "Clique para pôr no lixo automático");

            var bar = new Rectangle(Math.Max(600, Main.screenWidth / 2 - 300), 110, 600, 110);
            if (bar.Contains(Main.mouseX, Main.mouseY)) player.mouseInterface = true;

            GameLook.Panel(bar, GameLook.Back, warn);
            GameLook.Say("Lixo automático: marque no inventário", bar.X + 16, bar.Y + 12, warn, 0.9f);
            GameLook.Say("Clique num item para marcar ou desmarcar. Marcados: " + marked.Count + ".   Esc cancela.",
                bar.X + 16, bar.Y + 40, GameLook.Soft, 0.75f);
            GameLook.Say("Ao confirmar, os marcados que estão no inventário vão para o lixo. A barra e os favoritos ficam.",
                bar.X + 16, bar.Y + 62, GameLook.Gray, 0.7f);

            if (GameLook.Button(new Rectangle(bar.Right - 250, bar.Bottom - 42, 120, 34), "Confirmar", true))
            {
                Confirm();
                return;
            }

            if (GameLook.Button(new Rectangle(bar.Right - 124, bar.Bottom - 42, 110, 34), "Cancelar")) Stop(true);
        }

        #endregion
    }
}
