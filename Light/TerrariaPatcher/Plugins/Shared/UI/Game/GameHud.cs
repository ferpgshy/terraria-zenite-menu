using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.Graphics.Capture;
using Terraria.UI;

namespace TranscendPlugins.Shared.UI.Game
{
    /// <summary>
    /// Which of the Zênite's game screens are on. Each can be switched off in the menu, and then the game's own
    /// comes back.
    /// </summary>
    public static class GameScreensSettings
    {
        private static readonly Dictionary<string, bool> cache = new Dictionary<string, bool>();

        /// <summary>
        /// Set by the plugin: off, every screen is the game's own.
        /// </summary>
        public static bool PluginOn;

        private static bool Read(string key)
        {
            bool value;
            if (!cache.TryGetValue(key, out value))
            {
                value = MenuStore.Read("TelasJogo", key, "1") == "1";
                cache[key] = value;
            }

            return PluginOn && value;
        }

        public static bool Stored(string key)
        {
            bool value;
            if (!cache.TryGetValue(key, out value))
            {
                value = MenuStore.Read("TelasJogo", key, "1") == "1";
                cache[key] = value;
            }

            return value;
        }

        public static void Write(string key, bool on)
        {
            cache[key] = on;
            MenuStore.Write("TelasJogo", key, on ? "1" : "0");
        }

        public static bool Hud { get { return Read("Hud") && !GameHud.Broken; } }
        public static bool Inventory { get { return Read("Inventario") && !GameInventory.Broken; } }
        public static bool Map { get { return Read("Mapa") && !GameMap.Broken; } }
        public static bool Options { get { return Read("Opcoes") && !GameOptions.Broken; } }
        public static bool Menu { get { return Read("Menu"); } }

        /// <summary>
        /// Whether what is on screen now takes the Zênite's look: at the title, the main menu's switch; in a world,
        /// the HUD's.
        /// </summary>
        public static bool Look { get { return Main.gameMenu ? Menu : Hud; } }
    }

    /// <summary>
    /// The HUD of the Zênite: the character's card with life, mana and buffs, the hotbar at the bottom, the
    /// minimap with the biome and the time, the quest and the list of what is on under it, and what was picked up.
    /// </summary>
    public static class GameHud
    {
        public static bool Broken;

        public static bool On { get { return GameScreensSettings.Hud; } }

        private static int respawnStart;
        private static bool jumpWasDown = true;

        /// <summary>
        /// Death, as a card: how long until coming back, with a bar; the coins left behind; how far from the spawn it
        /// was; and, when the game allows it, the jump key to come back now.
        /// </summary>
        public static void DeathCard()
        {
            var player = Main.LocalPlayer;
            if (!player.dead) return;

            if (player.respawnTimer > respawnStart) respawnStart = player.respawnTimer;

            Main.spriteBatch.End();
            Paint.Begin();

            var fade = MathHelper.Clamp(1f - player.respawnTimer / (float) Math.Max(1, respawnStart) * 0f, 0f, 1f);
            var width = Math.Min(560, Main.screenWidth - 60);
            var height = player.lostCoins > 0 ? 210 : 180;
            var card = new Rectangle((Main.screenWidth - width) / 2, Main.screenHeight / 2 - height / 2 - 40, width, height);
            Paint.Shine(card, new Color(200, 40, 70) * 0.35f * fade, 18);
            Paint.Box(card, Paint.Back * 0.95f, new Color(200, 70, 90), 16);
            Paint.Fade(new Rectangle(card.X + 20, card.Y + 1, card.Width - 40, 2), new Color(255, 90, 110), Paint.Purple, true);

            var y = card.Y + 40;
            var title = Lang.inter[38].Value;
            var size = Paint.MeasureTitle(title, 0.8f);
            Paint.Title(title, card.Center.X - size.X / 2f, y, 0.8f, new Color(255, 110, 120));
            y += 46;

            var seconds = (int) Math.Ceiling(player.respawnTimer / 60f);
            var bar = new Rectangle(card.X + 40, y, card.Width - 80, 16);
            var share = respawnStart <= 0 ? 1f : 1f - player.respawnTimer / (float) respawnStart;
            Paint.Bar(bar, MathHelper.Clamp(share, 0f, 1f), Paint.Purple, Paint.Gold);
            y += 30;
            Paint.TextCentered(seconds > 0 ? "Voltando em " + seconds + " s" : "Voltando...", card.Center.X, y, Paint.Ink, 0.9f);
            y += 28;

            if (player.lostCoins > 0)
            {
                Paint.TextCentered("Ficaram no chão: " + player.lostCoinString, card.Center.X, y, Paint.Gold, 0.8f);
                y += 26;
            }

            var spawn = new Vector2(Main.spawnTileX * 16f, Main.spawnTileY * 16f);
            var where = player.lastDeathPostion;
            if (where != Vector2.Zero)
            {
                var feet = (int) (Math.Abs(where.X - spawn.X) / 16f * 0.5f);
                var side = where.X < spawn.X ? "a oeste" : "a leste";
                Paint.TextCentered(feet < 10 ? "Caiu perto do spawn." : "Caiu " + feet + " m " + side + " do spawn. A lápide fica no mapa.",
                    card.Center.X, y, Paint.Dim, 0.75f);
            }

            if (player.AllowsRespawnTimerSkip())
            {
                Paint.TextCentered("Pule para voltar agora", card.Center.X, card.Bottom + 18, Paint.Gold, 0.85f);
                var jump = PlayerInput.Triggers.Current.Jump;
                if (jump && !jumpWasDown)
                {
                    player.releaseJump = false;
                    player.SkipRespawnTime();
                }

                jumpWasDown = jump;
            }
            else
            {
                jumpWasDown = true;
            }
        }

        private static readonly System.Reflection.MethodInfo settingsPlace = typeof(Main).GetMethod("RefreshSettingsButtonStatus",
            System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);

        /// <summary>
        /// The game's Configurações button, where it puts it, as one of the Zênite's buttons.
        /// </summary>
        public static void SettingsButton()
        {
            if (!Main.playerInventory && !Main.ingameOptionsWindow && !Main.LocalPlayer.dead) return;

            int x = Main.screenWidth - 90, y = Main.screenHeight - 30;
            if (settingsPlace != null && settingsPlace.GetParameters().Length == 2)
            {
                var place = new object[2];
                settingsPlace.Invoke(null, place);
                x = (int) place[0];
                y = (int) place[1];
            }

            Main.spriteBatch.End();
            Paint.Begin();

            var area = new Rectangle(x - 100, y - 20, 200, 40);
            area.X = Math.Min(area.X, Main.screenWidth - area.Width - 10);
            area.Y = Math.Min(area.Y, Main.screenHeight - area.Height - 8);
            var hot = Paint.Over(area);
            Paint.Box(area, hot ? Paint.Raised : Paint.Back2 * 0.95f, hot ? Paint.Gold : Paint.Edge, 20);
            Paint.Draw(Paint.Picture("Images/UI/Camera_1"), new Vector2(area.X + 26, area.Center.Y), null, 0.75f);
            Paint.TextCentered("Configurações", area.Center.X + 12, area.Center.Y, hot ? Paint.Gold : Paint.Ink, 0.85f);
            if (hot) Main.LocalPlayer.mouseInterface = true;
            if (Paint.Clicked(area))
            {
                if (Main.ingameOptionsWindow) IngameOptions.Close();
                else IngameOptions.Open();
            }
        }

        private const int Slot = 54;
        private const int Gap = 7;

        /// <summary>
        /// Where the next card on the right goes, under the minimap and the lines of the information accessories.
        /// Worked out each frame before the menu's cards are drawn.
        /// </summary>
        public static int RightTop;
        public static int RightLeft;
        public static int RightWidth = 330;

        /// <summary>
        /// Where the hotbar was drawn this frame, for the buttons that sit beside it.
        /// </summary>
        public static Rectangle HotbarArea;

        #region The card

        /// <summary>
        /// Drawn in place of the game's hearts and stars.
        /// </summary>
        public static void DrawResources()
        {
            var player = Main.LocalPlayer;
            if (player.spectating >= 0) return;

            Main.spriteBatch.End();
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None,
                RasterizerState.CullCounterClockwise, null, Main.UIScaleMatrix);

            Main.DrawInterface_Resources_Breath();
            Main.DrawInterface_Resources_ClearBuffs();

            MinimapFrame();

            // With the game's own inventory open (a shop, the reforge), the game's hearts come back, at the top right
            // where they do not cover it.
            if (Main.playerInventory && !GameInventory.Showing) Main.ResourceSetsManager.Draw();
            else if (!Main.playerInventory) Card(player);

            if (!Main.ingameOptionsWindow && !Main.playerInventory && !Main.inFancyUI && !CaptureManager.Instance.Active)
                Buffs(player);

            if (!Main.playerInventory && !Main.hideUI) Pickups.Draw();
        }

        private static void Card(Player player)
        {
            var card = new Rectangle(16, 14, 470, 112);
            Paint.Panel(card);

            var portrait = new Rectangle(26, 24, 92, 92);
            Paint.FadeBox(portrait, new Color(70, 44, 120), new Color(30, 20, 56), false, 10);
            Paint.Box(portrait, Color.Transparent, Paint.Gold, 10);
            Main.PlayerRenderer.DrawPlayerHead(Main.Camera, player, portrait.Center.ToVector2() + new Vector2(0f, 2f), 1f, 3f, Color.Transparent);

            Paint.Title(Paint.Fit(player.name, 250, 0.45f), 132, 38, 0.45f);

            var defense = player.statDefense.ToString();
            var right = card.Right - 16;
            Paint.TextRight(defense, right, 39, Color.White, 0.9f);
            var icon = Paint.Picture("Images/UI/Bestiary/Icon_Rank_Light");
            DrawShield(right - (int) Paint.Measure(defense, 0.9f).X - 14, 38);
            if (Paint.Over(new Rectangle(right - 60, 26, 60, 26))) Main.instance.MouseText(player.statDefense + " de defesa");

            var life = new Rectangle(140, 56, 334, 26);
            var lifeShare = player.statLifeMax2 <= 0 ? 0f : player.statLife / (float) player.statLifeMax2;
            Paint.Bar(life, lifeShare, new Color(180, 26, 52), new Color(255, 96, 110));
            Paint.Draw(TextureAssets.Heart.Value, new Vector2(134, 69), null, 1.4f);
            Paint.TextCentered(player.statLife + " / " + player.statLifeMax2, life.Center.X, life.Center.Y, Color.White, 0.8f);

            var mana = new Rectangle(140, 89, 334, 20);
            var manaShare = player.statManaMax2 <= 0 ? 0f : player.statMana / (float) player.statManaMax2;
            Paint.Bar(mana, manaShare, new Color(40, 70, 200), new Color(110, 170, 255));
            Paint.Draw(TextureAssets.Mana.Value, new Vector2(134, 99), null, 1f);
            Paint.TextCentered(player.statMana + " / " + player.statManaMax2, mana.Center.X, mana.Center.Y, Color.White, 0.72f);

            Paint.Take(card);
        }

        /// <summary>
        /// The Bestiary's shield, the game's sign for defense.
        /// </summary>
        private static void DrawShield(int x, int middle)
        {
            var sheet = Paint.Picture("Images/UI/Bestiary/Stat_Defense");
            Main.spriteBatch.Draw(sheet, new Vector2(x - 12, middle), new Rectangle(4, 4, 24, 24), Color.White, 0f, new Vector2(12f, 12f), 0.85f,
                SpriteEffects.None, 0f);
        }

        /// <summary>
        /// The buffs in rows under the card, drawn and clicked by the game's own code, so taking one off still works.
        /// </summary>
        private static void Buffs(Player player)
        {
            var shown = -1;
            var count = 0;
            const int perRow = 9;
            for (var i = 0; i < Player.maxBuffs; i++)
            {
                var type = player.buffType[i];
                if (type <= 0)
                {
                    Main.buffAlpha[i] = 0.4f;
                    continue;
                }

                var x = 16 + count % perRow * 52;
                var y = 136 + count / perRow * 64;
                int time;
                var ending = Main.TryGetBuffTime(i, out time) && time > 2 && time < 600 && !Main.debuff[type];
                var debuff = Main.debuff[type];
                Paint.Box(new Rectangle(x, y, 44, 58), Paint.Back2 * 0.92f,
                    ending ? new Color(232, 70, 90) : debuff ? new Color(170, 60, 70) : new Color(78, 60, 130), 10);
                shown = Main.DrawBuffIcon(shown, i, x + 6, y + 4);
                count++;
            }

            if (shown < 0) return;

            var buff = player.buffType[shown];
            if (buff <= 0) return;

            var name = Lang.GetBuffName(buff);
            var tip = Main.GetBuffTooltip(player, buff);
            if (buff == 147) Main.bannerMouseOver = true;
            if (Main.meleeBuff[buff]) Main.instance.MouseTextHackZoom(name, -10, 0, tip);
            else Main.instance.MouseTextHackZoom(name, tip);
        }

        #endregion

        #region Hotbar

        /// <summary>
        /// Drawn in place of the game's hotbar: at the bottom, bigger, with the held item's name over it.
        /// </summary>
        public static void DrawHotbar()
        {
            var player = Main.LocalPlayer;
            if (Main.playerInventory || player.ghost || player.spectating >= 0) return;

            Main.spriteBatch.End();
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None,
                RasterizerState.CullCounterClockwise, null, Main.UIScaleMatrix);

            var total = 10 * Slot + 9 * Gap;
            var x0 = (Main.screenWidth - total) / 2;
            var y0 = Main.screenHeight - 22 - Slot - (BossBarShowing() ? 74 : 0);
            var plate = new Rectangle(x0 - 18, y0 - 14, total + 36, Slot + 26);
            HotbarArea = plate;
            Paint.Panel(plate, 0.9f);

            var extra = player.selectedItemState.HasActiveOverride || player.selectedItem >= 10;
            for (var i = 0; i < 10; i++)
            {
                var chosen = i == player.selectedItem && !extra;
                var area = new Rectangle(x0 + i * (Slot + Gap), y0 - (chosen ? 8 : 0), Slot, Slot);
                Paint.Slot(area, player.inventory[i], chosen, (i + 1) % 10);
                Click(player, i, area);
            }

            if (extra && player.selectedItem != 58 && !player.HeldItem.IsAir)
            {
                var area = new Rectangle(plate.Right + 10, y0 - 8, Slot, Slot);
                Paint.Slot(area, player.HeldItem, true);
            }

            Name(player, plate);
            Ammo(player, plate);
            Coins(player, plate);
        }

        private static void Click(Player player, int i, Rectangle area)
        {
            if (player.hbLocked || PlayerInput.IgnoreMouseInterface || player.controlTorch || player.channel) return;
            if (!Paint.Over(area)) return;

            player.mouseInterface = true;
            player.cursorItemIconEnabled = false;
            if (Main.mouseLeft && !Main.blockMouse) player.changeItem = i;

            var item = player.inventory[i];
            Main.hoverItemName = item.AffixName();
            if (item.stack > 1) Main.hoverItemName = Main.hoverItemName + " (" + item.stack + ")";
            Main.rare = item.rare;
            if (item.expert) Main.rare = -12;
        }

        private static void Name(Player player, Rectangle plate)
        {
            var item = player.HeldItem;
            if (item == null || item.IsAir) return;

            var name = item.AffixName();
            var detail = item.damage > 0 && !item.accessory ? player.GetWeaponDamage(item) + " de dano" : null;
            var nameSize = Paint.Measure(name, 0.95f).X;
            var detailSize = detail == null ? 0 : Paint.Measure(detail, 0.7f).X + 16;
            var width = (int) (nameSize + detailSize + 36);
            var pill = new Rectangle(plate.Center.X - width / 2, plate.Y - 44, width, 34);
            var color = Paint.Rarity(item);
            if (item.rare <= 0 && !item.expert) color = Paint.Edge;
            Paint.Box(pill, Paint.Back * 0.92f, color, 17);
            Paint.Text(name, pill.X + 18, pill.Center.Y, item.rare > 0 || item.expert ? Paint.Rarity(item) : Color.White, 0.95f);
            if (detail != null) Paint.Text(detail, pill.X + 18 + nameSize + 16, pill.Center.Y + 1, Paint.Soft, 0.7f);
        }

        private static void Ammo(Player player, Rectangle plate)
        {
            var rows = new List<Item>();
            for (var i = 54; i < 58; i++)
                if (!player.inventory[i].IsAir) rows.Add(player.inventory[i]);
            if (rows.Count == 0) return;

            rows = rows.Take(2).ToList();
            var box = new Rectangle(plate.X - 12 - 122, plate.Y + 6, 122, plate.Height - 12);
            Paint.Box(box, Paint.Back * 0.9f, Paint.EdgeSoft, 12);
            for (var i = 0; i < rows.Count; i++)
            {
                var middle = box.Y + 15 + i * 26;
                TranscendPlugins.Shared.Content.Relics.DrawIcon(rows[i], 0, Main.spriteBatch, new Vector2(box.X + 20, middle), 1f, 22f, Color.White);
                Paint.Text(rows[i].stack.ToString(), box.X + 38, middle, Color.White, 0.75f);
            }

            Paint.TextRight("Munição", box.Right - 10, box.Y + 15, Paint.Dim, 0.6f);
        }

        private static void Coins(Player player, Rectangle plate)
        {
            long copper = 0;
            for (var i = 0; i < 58; i++) copper += Value(player.inventory[i]);
            if (copper <= 0) return;

            var parts = new[] { copper / 1000000, copper / 10000 % 100, copper / 100 % 100, copper % 100 };
            var box = new Rectangle(plate.Right + 12, plate.Y + 6, 132, plate.Height - 12);
            if (player.selectedItemState.HasActiveOverride || player.selectedItem >= 10) box.X += Slot + 10;
            Paint.Box(box, Paint.Back * 0.9f, Paint.EdgeSoft, 12);
            var types = new[] { 74, 73, 72, 71 };
            for (var i = 0; i < 4; i++)
            {
                var cx = box.X + 18 + i % 2 * 60;
                var middle = box.Y + 15 + i / 2 * 26;
                var coin = new Item();
                coin.SetDefaults(types[i]);
                ItemSlot.DrawItemIcon(coin, 0, Main.spriteBatch, new Vector2(cx, middle), 1f, 20f, Color.White);
                Paint.Text(parts[i].ToString(), cx + 12, middle, parts[i] > 0 ? Color.White : Paint.Dim, 0.72f);
            }
        }

        public static long Value(Item item)
        {
            if (item == null || item.IsAir) return 0;
            switch (item.type)
            {
                case 71: return item.stack;
                case 72: return item.stack * 100L;
                case 73: return item.stack * 10000L;
                case 74: return item.stack * 1000000L;
            }

            return 0;
        }

        private static readonly FieldInfo currentBar = typeof(Terraria.GameContent.UI.BigProgressBar.BigProgressBarSystem)
            .GetField("_currentBar", BindingFlags.Instance | BindingFlags.NonPublic);

        private static bool BossBarShowing()
        {
            if (Main.HealthBarDrawSettings == 0 || currentBar == null || Main.BigBossProgressBar == null) return false;
            return currentBar.GetValue(Main.BigBossProgressBar) != null;
        }

        #endregion

        #region Minimap

        private static readonly FieldInfo activeFrame = FindField(typeof(Terraria.GameContent.UI.Minimap.MinimapFrameManager), "ActiveSelection");
        private static readonly FieldInfo frameTexture = FindField(typeof(Terraria.GameContent.UI.Minimap.MinimapFrame), "_frameTexture");
        private static readonly Dictionary<object, Texture2D> hiddenFrames = new Dictionary<object, Texture2D>();
        private static Texture2D clear;

        private static FieldInfo FindField(Type type, string name)
        {
            for (var each = type; each != null; each = each.BaseType)
            {
                var field = each.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (field != null) return field;
            }

            return null;
        }

        /// <summary>
        /// Hides the frame the player chose for the minimap while the Zênite's is drawn, and gives it back after.
        /// </summary>
        public static void KeepMinimapFrame(bool ours)
        {
            if (activeFrame == null || frameTexture == null || Main.MinimapFrameManagerInstance == null) return;

            var frame = activeFrame.GetValue(Main.MinimapFrameManagerInstance);
            if (ours && frame != null && !hiddenFrames.ContainsKey(frame))
            {
                var asset = frameTexture.GetValue(frame) as Asset<Texture2D>;
                if (asset == null || !asset.IsLoaded) return;

                if (clear == null)
                {
                    clear = new Texture2D(Main.instance.GraphicsDevice, 1, 1);
                    clear.SetData(new[] { Color.Transparent });
                }

                hiddenFrames[frame] = asset.Value;
                AssetValue.Set(asset, clear);
            }

            foreach (var hidden in hiddenFrames.ToList())
            {
                if (ours && hidden.Key == frame) continue;

                var asset = frameTexture.GetValue(hidden.Key) as Asset<Texture2D>;
                if (asset != null) AssetValue.Set(asset, hidden.Value);
                hiddenFrames.Remove(hidden.Key);
            }
        }

        public static Rectangle MinimapArea()
        {
            var size = (int) (240f * Main.MapScale);
            return new Rectangle(Main.screenWidth - 52 - size, 90, size, size);
        }

        private static void MinimapFrame()
        {
            RightLeft = Main.screenWidth - 16 - RightWidth;
            RightTop = 20;

            var minimap = Main.mapEnabled && Main.mapStyle == 1 && !Main.mapFullscreen && !Main.hideUI && !(Main.playerInventory && GameInventory.Showing);
            RightWidth = 330;
            if (minimap)
            {
                var map = MinimapArea();
                var frame = new Rectangle(map.X - 6, map.Y - 52, map.Width + 12, map.Height + 58);
                Paint.Shine(frame, new Color(120, 80, 200) * 0.3f, 14);
                Paint.Box(frame, Color.Transparent, Paint.Gold, 14);
                var header = new Rectangle(frame.X + 2, frame.Y + 2, frame.Width - 4, 44);
                Paint.FadeBox(header, new Color(56, 38, 102), new Color(30, 20, 58), false, 12);
                Paint.Rect(new Rectangle(header.X, header.Bottom - 12, header.Width, 12), new Color(30, 20, 58));
                Paint.Rect(new Rectangle(frame.X + 2, header.Bottom, frame.Width - 4, 2), Paint.Edge);
                Paint.Box(new Rectangle(frame.X, frame.Y, frame.Width, frame.Height), Color.Transparent, Paint.Gold, 14);

                int column, row;
                var biome = Biome(Main.LocalPlayer, out column, out row);
                Paint.Tag(column, row, new Vector2(header.X + 22, header.Center.Y), 0.9f);
                Paint.Text(Paint.Fit(biome, header.Width - 150, 0.82f), header.X + 42, header.Y + 15, Color.White, 0.82f);
                Paint.Text(Depth(Main.LocalPlayer), header.X + 42, header.Y + 33, Paint.Dim, 0.62f);

                Paint.TextRight(Clock(), header.Right - 12, header.Y + 16, Color.White, 0.9f);
                Paint.TextRight(Main.dayTime ? "Dia" : "Noite", header.Right - 12, header.Y + 34, Paint.Dim, 0.62f);
                Paint.Tag(Main.dayTime ? 4 : 5, 2, new Vector2(header.Right - 80, header.Center.Y), 0.8f);

                ZoomButtons(map);

                RightTop = frame.Bottom + 12;
                RightLeft = frame.X;
                RightWidth = frame.Width;
            }

            // The lines of the information accessories, which the game writes under the minimap.
            var count = Terraria.UI.Gamepad.UILinkPointNavigator.Shortcuts.INFOACCCOUNT;
            if (count > 0 && !Main.playerInventory)
            {
                var top = -32 + (minimap ? 261 : 0) + 74 + 48;
                var line = Main.screenHeight < 650 ? 20 : 22;
                RightTop = Math.Max(RightTop, top + count * line + 30);
            }
        }

        /// <summary>
        /// The minimap's zoom, which the game draws as part of the frame the Zênite hides: closer and farther while
        /// held, as the game's own buttons do, and back to normal.
        /// </summary>
        private static void ZoomButtons(Rectangle map)
        {
            var labels = new[] { "+", "–", "1x" };
            for (var i = 0; i < 3; i++)
            {
                var button = new Rectangle(map.Right - 32, map.Y + 8 + i * 30, 26, 26);
                var hot = Paint.Over(button);
                Paint.Box(button, hot ? Paint.Raised : Paint.Back * 0.85f, hot ? Paint.Gold : Paint.Edge, 8);
                Paint.TextCentered(labels[i], button.Center.X, button.Center.Y, Color.White, i < 2 ? 0.85f : 0.6f);
                if (!hot) continue;

                Main.LocalPlayer.mouseInterface = true;
                if (!Main.mouseLeft) continue;
                if (i == 0) Main.mapMinimapScale = Math.Min(3f, Main.mapMinimapScale * 1.025f);
                else if (i == 1) Main.mapMinimapScale = Math.Max(0.2f, Main.mapMinimapScale * 0.975f);
                else Main.mapMinimapScale = 1.05f;
            }
        }

        public static string Clock()
        {
            var hours = (Main.dayTime ? 4.5 : 19.5) + Main.time / 3600.0;
            if (hours >= 24) hours -= 24;
            var h = (int) hours;
            var m = (int) ((hours - h) * 60);
            return h.ToString("00") + ":" + m.ToString("00");
        }

        public static string Depth(Player player)
        {
            if (player.ZoneUnderworldHeight) return "Submundo";
            if (player.ZoneRockLayerHeight) return "Cavernas";
            if (player.ZoneDirtLayerHeight) return "Subterrâneo";
            if (player.ZoneSkyHeight) return "Espaço";
            return "Superfície";
        }

        public static string Biome(Player player, out int column, out int row)
        {
            column = 0;
            row = 0;
            if (player.ZoneLihzhardTemple) { column = 15; row = 1; return "Templo"; }
            if (player.ZoneDungeon) { column = 0; row = 2; return "Masmorra"; }
            if (player.ZoneUnderworldHeight) { column = 1; row = 2; return "Submundo"; }
            if (player.ZoneHive) { column = 3; row = 3; return "Colmeia"; }
            if (player.ZoneShimmer) { column = 12; row = 1; return "Brilho"; }
            if (player.ZoneGraveyard) { column = 2; row = 2; return "Cemitério"; }
            if (player.ZoneGlowshroom) { column = 8; row = 1; return "Cogumelos"; }
            if (player.ZoneCorrupt) { column = 7; row = 0; return "Corrupção"; }
            if (player.ZoneCrimson) { column = 12; row = 0; return "Carmesim"; }
            if (player.ZoneHallow) { column = 1; row = 1; return "Sagrado"; }
            if (player.ZoneJungle) { column = player.ZoneRockLayerHeight ? 7 : 6; row = 1; return "Selva"; }
            if (player.ZoneSnow) { column = player.ZoneRockLayerHeight ? 6 : 5; row = 0; return "Neve"; }
            if (player.ZoneUndergroundDesert) { column = 4; row = 0; return "Deserto subterrâneo"; }
            if (player.ZoneDesert) { column = 3; row = 0; return "Deserto"; }
            if (player.ZoneGranite) { column = 14; row = 1; return "Granito"; }
            if (player.ZoneMarble) { column = 13; row = 1; return "Mármore"; }
            if (player.ZoneBeach) { column = 11; row = 1; return "Oceano"; }
            if (player.ZoneSkyHeight) { column = 10; row = 1; return "Ilhas do céu"; }
            if (player.ZoneRockLayerHeight) { column = 2; row = 0; return "Cavernas"; }
            if (player.ZoneDirtLayerHeight) { column = 1; row = 0; return "Subterrâneo"; }
            return "Floresta";
        }

        #endregion

        #region The cards on the right

        /// <summary>
        /// The quest being followed, as a card under the minimap.
        /// </summary>
        public static void QuestCard(string title, string goal, int done, int target, bool counted, int toClaim)
        {
            var width = RightWidth;
            var lines = goal == null ? new List<string>() : GameLook.Wrap(goal, width - 32, 0.72f);
            var height = 40 + 26 + lines.Count * 18 + (counted ? 26 : 0) + (toClaim > 0 ? 22 : 0) + 8;
            var box = new Rectangle(RightLeft, RightTop, width, height);
            if (box.Bottom > Main.screenHeight - 140) return;

            Paint.Panel(box);
            Paint.Title("MISSÃO", box.X + 16, box.Y + 20, 0.4f);
            var y = box.Y + 40;
            if (title != null)
            {
                Paint.Text(Paint.Fit(title, width - 32, 0.92f), box.X + 16, y + 4, Color.White, 0.92f);
                y += 24;
                foreach (var line in lines)
                {
                    Paint.Text(line, box.X + 16, y + 6, Paint.Soft, 0.72f);
                    y += 18;
                }

                if (counted)
                {
                    y += 4;
                    Paint.Bar(new Rectangle(box.X + 16, y, width - 110, 16), done / (float) Math.Max(1, target), new Color(200, 140, 30), Paint.Gold);
                    Paint.TextRight(done + " / " + target, box.Right - 16, y + 8, Color.White, 0.72f);
                    y += 22;
                }
            }

            if (toClaim > 0)
                Paint.Text(toClaim == 1 ? "1 recompensa para pegar" : toClaim + " recompensas para pegar", box.X + 16, y + 8, Paint.Gold, 0.72f);

            Paint.Take(box);
            RightTop = box.Bottom + 10;
        }

        /// <summary>
        /// What is on, folded into one line; the mouse over it unfolds the names.
        /// </summary>
        public static void FeaturesCard(List<string> names, int total)
        {
            var box = new Rectangle(RightLeft, RightTop, RightWidth, 52);
            if (box.Bottom > Main.screenHeight - 100) return;

            Paint.Panel(box);
            var hot = Paint.Over(box);
            var lettering = Lettering.Draw(box.X + 14, box.Center.Y);
            var label = total == 1 ? "1 ligado" : total + " ligados";
            var chip = new Rectangle(box.X + 14 + lettering + 12, box.Y + 10, Paint.ChipWidth(label, 0.72f, 12), 32);
            Paint.Box(chip, new Color(70, 46, 120), Paint.Gold, 16);
            Paint.TextCentered(label, chip.Center.X, chip.Center.Y, Color.White, 0.72f);

            // The key only where there is room for it after the count.
            if (chip.Right + 12 + Paint.Measure("Insert", 0.66f).X <= box.Right - 14)
                Paint.TextRight("Insert", box.Right - 14, box.Center.Y, Paint.Dim, 0.66f);

            if (!hot || names.Count == 0) return;

            Main.LocalPlayer.mouseInterface = true;
            var list = new Rectangle(box.X, box.Bottom + 6, box.Width, 16 + names.Count * 22);
            if (list.Bottom > Main.screenHeight - 20) list.Y = box.Y - 6 - list.Height;
            Paint.Panel(list, 0.96f);
            for (var i = 0; i < names.Count; i++) Paint.Text(Paint.Fit(names[i], list.Width - 32, 0.75f), list.X + 16, list.Y + 19 + i * 22, Paint.Soft, 0.75f);
        }

        /// <summary>
        /// ZÊNITE in the menu's own lettering.
        /// </summary>
        private static class Lettering
        {
            /// <summary>
            /// Returns how wide it was drawn.
            /// </summary>
            public static int Draw(int x, int middle)
            {
                var art = PixelArt.Get("Zenite", 1, true);
                if (art != null)
                {
                    Main.spriteBatch.Draw(art, new Vector2(x, middle - art.Height / 2), Color.White);
                    return art.Width;
                }

                Paint.Title("ZÊNITE", x, middle, 0.5f);
                return (int) Paint.MeasureTitle("ZÊNITE", 0.5f).X;
            }
        }

        #endregion

        /// <summary>
        /// Run every update: what was picked up, and the minimap's frame.
        /// </summary>
        public static void Update()
        {
            var on = On && !Main.gameMenu;
            if (!Main.gameMenu && !Main.LocalPlayer.dead) respawnStart = 0;
            KeepMinimapFrame(on);
            Paint.Swap(TextureAssets.TextBack, on, Paint.Bar);
            if (on) Pickups.Update();
            else Pickups.Clear();
        }
    }

    /// <summary>
    /// What came into the inventory with it closed, as short notes on the left.
    /// </summary>
    public static class Pickups
    {
        private sealed class Note
        {
            /// <summary>
            /// The item's type, and for a relic its prefix above it (Key).
            /// </summary>
            public int Type;
            public long Amount;
            public bool Coins;
            public int Age;
        }

        private const int Life = 300;
        private static readonly List<Note> notes = new List<Note>();
        private static Dictionary<int, int> last;
        private static long lastCoins;
        private static int lastPlayer = -1;

        public static void Clear()
        {
            notes.Clear();
            last = null;
        }

        public static void Update()
        {
            var player = Main.LocalPlayer;
            if (player == null || !player.active) return;

            var now = new Dictionary<int, int>();
            long coins = 0;
            for (var i = 0; i < 58; i++)
            {
                var item = player.inventory[i];
                if (item == null || item.IsAir) continue;
                if (item.IsACoin)
                {
                    coins += GameHud.Value(item);
                    continue;
                }

                int had;
                now.TryGetValue(Key(item), out had);
                now[Key(item)] = had + item.stack;
            }

            var watching = last != null && lastPlayer == Main.myPlayer && !Main.playerInventory && Main.mouseItem.IsAir &&
                           player.chest == -1 && player.talkNPC == -1 && !player.dead;
            if (watching)
            {
                foreach (var pair in now)
                {
                    int had;
                    last.TryGetValue(pair.Key, out had);
                    if (pair.Value > had) Add(pair.Key, pair.Value - had, false);
                }

                if (coins > lastCoins) Add(73, coins - lastCoins, true);
            }

            last = now;
            lastCoins = coins;
            lastPlayer = Main.myPlayer;

            foreach (var note in notes) note.Age++;
            notes.RemoveAll(note => note.Age > Life);
        }

        /// <summary>
        /// A relic is its carrier's type with its own prefix, so it is told apart from the plain item.
        /// </summary>
        private static int Key(Item item)
        {
            return TranscendPlugins.Shared.Content.Relics.Is(item) ? item.type | item.prefix << 16 : item.type;
        }

        private static void Add(int type, long amount, bool coins)
        {
            var same = notes.FirstOrDefault(note => note.Coins == coins && (coins || note.Type == type) && note.Age < Life - 120);
            if (same != null)
            {
                same.Amount += amount;
                same.Age = 0;
                notes.Remove(same);
                notes.Insert(0, same);
                return;
            }

            notes.Insert(0, new Note { Type = type, Amount = amount, Coins = coins });
            if (notes.Count > 5) notes.RemoveAt(notes.Count - 1);
        }

        public static void Draw()
        {
            if (notes.Count == 0) return;

            var bottom = Main.screenHeight - 280;
            for (var i = 0; i < notes.Count; i++)
            {
                var note = notes[i];
                var fade = note.Age > Life - 60 ? (Life - note.Age) / 60f : 1f;
                fade *= 1f - i * 0.12f;
                var box = new Rectangle(16, bottom - (i + 1) * 44, 300, 38);
                Paint.Box(box, Paint.Back * (0.9f * fade), (i == 0 ? Paint.Edge : Paint.EdgeSoft) * fade, 12);
                if (i == 0) Paint.Rect(new Rectangle(box.X + 2, box.Y + 6, 3, box.Height - 12), Paint.Gold * fade);

                var item = new Item();
                item.SetDefaults(note.Type & 0xFFFF);
                if (note.Type >> 16 != 0)
                {
                    item.Prefix(note.Type >> 16);
                    TranscendPlugins.Shared.Content.Relics.Apply(item);
                }

                TranscendPlugins.Shared.Content.Relics.DrawIcon(item, 0, Main.spriteBatch, new Vector2(box.X + 26, box.Center.Y), 1f, 26f, Color.White * fade);

                var amount = note.Coins ? CoinText(note.Amount) : "+" + note.Amount;
                Paint.Text(amount, box.X + 48, box.Center.Y, Paint.Gold * fade, 0.8f);
                if (!note.Coins)
                    Paint.Text(Paint.Fit(item.Name, box.Width - 70 - Paint.Measure(amount, 0.8f).X, 0.8f), box.X + 56 + Paint.Measure(amount, 0.8f).X,
                        box.Center.Y, Color.White * fade, 0.8f);
            }
        }

        private static string CoinText(long copper)
        {
            var parts = new List<string>();
            if (copper >= 1000000) parts.Add(copper / 1000000 + " platina");
            if (copper / 10000 % 100 > 0) parts.Add(copper / 10000 % 100 + " ouro");
            if (copper / 100 % 100 > 0) parts.Add(copper / 100 % 100 + " prata");
            if (copper % 100 > 0) parts.Add(copper % 100 + " cobre");
            return "+" + string.Join(" ", parts.ToArray());
        }
    }
}
