using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using Terraria.GameInput;

namespace TranscendPlugins.Shared.UI.Game
{
    /// <summary>
    /// Over the game's full map: a bar with the world and the time, the players, residents and markers on the left,
    /// what is drawn over the map on the right, the whole world in small with where the map is looking, and the place
    /// under the mouse. Clicking a name shows it on the map. The markers are kept per world, on this computer.
    /// </summary>
    public static class GameMap
    {
        public static bool Broken;

        private sealed class Marker
        {
            public string Name;
            public int X;
            public int Y;
            public int Color;
        }

        private static readonly Color[] MarkerColors =
        {
            new Color(255, 206, 72), new Color(255, 120, 90), new Color(120, 200, 255), new Color(140, 240, 150), new Color(200, 140, 255)
        };

        private static List<Marker> markers;
        private static string markersWorld;
        private static int hoveredMarker = -1;

        /// <summary>
        /// The marker whose card is open, and where the card and its pin are, so it stays open while the mouse goes
        /// from the pin to the card's buttons.
        /// </summary>
        private static int cardMarker = -1;
        private static Rectangle cardArea;

        private static readonly Dictionary<int, string> moods = new Dictionary<int, string>();
        private static int moodTimer;
        private static float explored = -1f;
        private static int exploredTimer;

        private static Vector2 topLeft;
        private static float scale;

        private static bool showMarkers = true, playerNames = true, residentNames;

        /// <summary>
        /// The marker whose name is being typed, and the box it is typed in.
        /// </summary>
        private static Marker renaming;

        private static readonly TextBox renameBox = new TextBox
        {
            Committed = text =>
            {
                var name = (text ?? "").Trim();
                if (renaming != null && name.Length > 0)
                {
                    renaming.Name = name.Length > 24 ? name.Substring(0, 24) : name;
                    SaveMarkers();
                }

                renaming = null;
            },
            Cancelled = () => renaming = null
        };

        public static void Update()
        {
            if (!Main.mapFullscreen)
            {
                explored = -1f;
                hoveredMarker = -1;
                if (renaming != null)
                {
                    if (renameBox.Focused) TextBox.Unfocus();
                    renaming = null;
                }
            }
            else if (renaming != null && renameBox.Focused) TextBox.UpdateFocused();
        }

        #region Markers

        private static string WorldKey()
        {
            return Main.ActiveWorldFileData == null ? "" : Main.ActiveWorldFileData.UniqueId.ToString();
        }

        private static List<Marker> Markers()
        {
            var key = WorldKey();
            if (markers != null && markersWorld == key) return markers;

            markersWorld = key;
            markers = new List<Marker>();
            var saved = MenuStore.Read("Marcadores", key, "");
            foreach (var entry in saved.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = entry.Split('|');
                int x, y, color;
                if (parts.Length < 4 || !int.TryParse(parts[1], out x) || !int.TryParse(parts[2], out y) || !int.TryParse(parts[3], out color)) continue;
                markers.Add(new Marker { Name = parts[0], X = x, Y = y, Color = color });
            }

            return markers;
        }

        private static void SaveMarkers()
        {
            var text = string.Join(";", Markers().Select(each => each.Name.Replace("|", "").Replace(";", "") + "|" + each.X + "|" + each.Y + "|" + each.Color).ToArray());
            MenuStore.Write("Marcadores", WorldKey(), text);
        }

        private static void AddMarker(int x, int y)
        {
            var list = Markers();
            var number = 1;
            while (list.Any(each => each.Name == "Marcador " + number)) number++;
            list.Add(new Marker { Name = "Marcador " + number, X = x, Y = y, Color = list.Count % MarkerColors.Length });
            SaveMarkers();
        }

        #endregion

        /// <summary>
        /// Drawn after the game's map, with the map's own position: tile (0, 0) at <paramref name="mapTopLeft"/> in the
        /// screen's pixels, and <paramref name="mapScale"/> pixels per tile.
        /// </summary>
        public static void Draw(Vector2 mapTopLeft, float mapScale)
        {
            topLeft = mapTopLeft;
            scale = mapScale;

            PlayerInput.SetZoom_UI();
            Paint.Begin();
            try
            {
                var ui = Main.UIScale;
                Pins(ui);
                TopBar();
                var left = LeftPanel();
                var right = RightPanel();
                Overview();
                Zoom();
                Under(left, right);
                Main.DrawCursor(Main.DrawThickCursor(false), false);
            }
            finally
            {
                Main.spriteBatch.End();
            }
        }

        /// <summary>
        /// Where a tile is on the screen, in the interface's own space.
        /// </summary>
        private static Vector2 OnScreen(float tileX, float tileY)
        {
            return new Vector2(topLeft.X + tileX * scale, topLeft.Y + tileY * scale) / Main.UIScale;
        }

        private static Vector2 TileUnderMouse()
        {
            return new Vector2((Main.mouseX * Main.UIScale - topLeft.X) / scale, (Main.mouseY * Main.UIScale - topLeft.Y) / scale);
        }

        private static void Show(float tileX, float tileY)
        {
            Main.mapFullscreenPos = new Vector2(tileX, tileY);
            Terraria.Audio.SoundEngine.PlaySound(12, -1, -1, 1, 1f, 0f);
        }

        #region On the map

        private static void Pins(float ui)
        {
            var area = cardArea;
            area.Inflate(14, 14);
            var keep = cardMarker >= 0 && cardMarker < Markers().Count && showMarkers && (Paint.Over(area) || renaming == Markers()[cardMarker]);
            hoveredMarker = keep ? cardMarker : -1;
            if (playerNames)
                for (var i = 0; i < Main.maxPlayers; i++)
                {
                    var player = Main.player[i];
                    if (player == null || !player.active || player.dead || i == Main.myPlayer) continue;
                    var at = OnScreen(player.Center.X / 16f, player.Center.Y / 16f);
                    Paint.TextCentered(player.name, at.X, at.Y + 22, Main.teamColor[player.team], 0.75f);
                }

            if (residentNames)
                foreach (var npc in Main.npc.Where(each => each != null && each.active && each.townNPC))
                {
                    var at = OnScreen(npc.Center.X / 16f, npc.Center.Y / 16f);
                    Paint.TextCentered(npc.GivenOrTypeName, at.X, at.Y + 20, Paint.Soft, 0.65f);
                }

            if (!showMarkers) return;

            var list = Markers();
            for (var i = 0; i < list.Count; i++)
            {
                var marker = list[i];
                var at = OnScreen(marker.X + 0.5f, marker.Y + 0.5f);
                var color = MarkerColors[marker.Color % MarkerColors.Length];
                var head = new Rectangle((int) at.X - 13, (int) at.Y - 40, 26, 26);
                var hot = Paint.Over(new Rectangle(head.X - 4, head.Y - 4, head.Width + 8, 44));
                if (hot && !keep) hoveredMarker = i;
                if (hoveredMarker == i) Paint.Shine(head, color * 0.6f, 10);
                for (var row = 0; row < 14; row++)
                {
                    var half = Math.Max(0, 8 - row * 8 / 14);
                    Paint.Rect(new Rectangle((int) at.X - half, head.Bottom - 4 + row, half * 2 + 1, 1), new Color(20, 12, 30));
                }

                Main.spriteBatch.Draw(Paint.Dot, new Rectangle(head.X - 2, head.Y - 2, head.Width + 4, head.Height + 4), new Color(20, 12, 30));
                Main.spriteBatch.Draw(Paint.Dot, head, color);
                Main.spriteBatch.Draw(Paint.Dot, new Rectangle(head.Center.X - 5, head.Center.Y - 5, 10, 10), Color.White);

                var width = (int) Paint.Measure(marker.Name, 0.72f).X + 20;
                var label = new Rectangle((int) at.X - width / 2, head.Y - 32, width, 26);
                Paint.Box(label, Paint.Back * 0.92f, color, 13);
                Paint.TextCentered(marker.Name, label.Center.X, label.Center.Y, Color.White, 0.72f);
            }

            cardMarker = hoveredMarker;
            if (hoveredMarker < 0) return;

            var hovered = list[hoveredMarker];
            var spot = OnScreen(hovered.X + 0.5f, hovered.Y + 0.5f);
            var card = new Rectangle((int) spot.X + 16, (int) spot.Y - 100, 360, 96);
            cardArea = Rectangle.Union(card, new Rectangle((int) spot.X - 17, (int) spot.Y - 44, 34, 44));
            Paint.Box(card, Paint.Back * 0.96f, MarkerColors[hovered.Color % MarkerColors.Length], 14);
            Paint.Take(card);

            if (renaming == hovered)
            {
                // The name being typed: Enter keeps it, Esc puts the old one back.
                var field = new Rectangle(card.X + 12, card.Y + 8, card.Width - 24, 30);
                Paint.Box(field, Paint.Field, Paint.Gold, 10);
                var caret = Main.GlobalTimeWrappedHourly % 1f < 0.5f ? "|" : "";
                Paint.Text(Paint.Fit(renameBox.Text, field.Width - 24, 0.85f) + caret, field.X + 10, field.Center.Y, Color.White, 0.85f);
                Paint.Text("Enter salva  ·  Esc cancela", card.X + 16, card.Y + 50, Paint.Dim, 0.66f);
            }
            else
            {
                Paint.Text(hovered.Name, card.X + 16, card.Y + 22, Color.White, 0.9f);
                Paint.Text(Distance(hovered.X, hovered.Y), card.X + 16, card.Y + 44, Paint.Dim, 0.68f);
            }

            var rename = new Rectangle(card.X + 16, card.Bottom - 40, 104, 30);
            var colorButton = new Rectangle(card.X + 128, card.Bottom - 40, 104, 30);
            var delete = new Rectangle(card.X + 240, card.Bottom - 40, 104, 30);
            if (Paint.Button(rename, renaming == hovered ? "Salvar" : "Renomear", renaming == hovered, 0.7f))
            {
                if (renaming == hovered) TextBox.Unfocus();
                else
                {
                    renaming = hovered;
                    renameBox.Text = hovered.Name;
                    renameBox.Focus();
                }
            }

            if (Paint.Button(colorButton, "Trocar cor", false, 0.7f))
            {
                hovered.Color = (hovered.Color + 1) % MarkerColors.Length;
                SaveMarkers();
            }

            if (Paint.Button(delete, "Apagar", false, 0.7f))
            {
                list.Remove(hovered);
                SaveMarkers();
                hoveredMarker = -1;
                cardMarker = -1;
            }
        }

        private static string Distance(float tileX, float tileY)
        {
            var me = Main.LocalPlayer.Center / 16f;
            var blocks = (int) Vector2.Distance(me, new Vector2(tileX, tileY));
            return blocks + " blocos de você";
        }

        #endregion

        #region Panels

        private static void TopBar()
        {
            var bar = new Rectangle(0, 0, Main.screenWidth, 58);
            Paint.Fade(bar, new Color(34, 22, 62) * 0.94f, new Color(18, 12, 34) * 0.94f, false);
            Paint.Fade(new Rectangle(0, bar.Bottom - 2, bar.Width, 2), Paint.Purple, Paint.Gold, true);
            Paint.Take(bar);

            Paint.Tag(0, 0, new Vector2(30, 29));
            Paint.Title(Paint.Fit(Main.worldName, 360, 0.5f), 54, 30, 0.5f);
            var x = 70 + (int) Paint.MeasureTitle(Paint.Fit(Main.worldName, 360, 0.5f), 0.5f).X;
            foreach (var label in WorldLabels())
            {
                var width = Paint.ChipWidth(label, 0.68f, 12);
                var chip = new Rectangle(x, 14, width, 30);
                Paint.Box(chip, Paint.Back2, Paint.EdgeSoft, 15);
                Paint.TextCentered(label, chip.Center.X, chip.Center.Y, Paint.Soft, 0.68f);
                x += width + 8;
            }

            var middle = Main.screenWidth / 2;
            Paint.Tag(Main.dayTime ? 4 : 5, 2, new Vector2(middle - 60, 29), 0.9f);
            Paint.Text(GameHud.Clock(), middle - 38, 30, Color.White, 0.95f);
            Paint.Text(Main.dayTime ? "Dia" : "Noite", middle + 30, 31, Paint.Dim, 0.72f);

            var hint = "Esc fecha o mapa";
            var hintWidth = (int) Paint.Measure(hint, 0.72f).X + 30;
            var pill = new Rectangle(Main.screenWidth - 16 - hintWidth, 12, hintWidth, 34);
            Paint.Box(pill, Paint.Back2, Paint.EdgeSoft, 17);
            Paint.TextCentered(hint, pill.Center.X, pill.Center.Y, Paint.Soft, 0.72f);
        }

        private static IEnumerable<string> WorldLabels()
        {
            var width = Main.maxTilesX;
            yield return width <= 1800 ? "Miúdo" : width <= 4200 ? "Pequeno" : width <= 6400 ? "Médio" : width <= 8400 ? "Grande" : width <= 10500 ? "Imenso" : "Mega";
            switch (Main.GameMode)
            {
                case 1: yield return "Expert"; break;
                case 2: yield return "Mestre"; break;
                case 3: yield return "Jornada"; break;
                default: yield return "Clássico"; break;
            }

            yield return WorldGen.crimson ? "Carmesim" : "Corrupção";
            if (Main.hardMode) yield return "Modo difícil";
        }

        private static Rectangle LeftPanel()
        {
            var height = Math.Min(Main.screenHeight - 90, 900);
            var panel = new Rectangle(16, 74, 330, height);
            Paint.Panel(panel);
            Paint.Take(panel);

            var y = panel.Y + 14;
            var players = Main.player.Where(each => each != null && each.active).ToList();
            Paint.Title("JOGADORES  " + players.Count, panel.X + 18, y + 12, 0.42f);
            y += 30;
            foreach (var player in players.Take(4))
            {
                var row = new Rectangle(panel.X + 12, y, panel.Width - 24, 48);
                var hot = Paint.Over(row);
                Paint.Box(row, hot ? Paint.Raised : Paint.Back2, player.whoAmI == Main.myPlayer ? Paint.Gold * 0.7f : Paint.EdgeSoft, 12);
                Main.spriteBatch.Draw(Paint.Dot, new Rectangle(row.X + 8, row.Y + 6, 36, 36), new Color(20, 14, 36));
                Main.MapPlayerRenderer.DrawPlayerHead(Main.Camera, player, new Vector2(row.X + 26, row.Y + 24), 1f, 0.8f,
                    player.whoAmI == Main.myPlayer ? Paint.Gold : Main.teamColor[player.team]);
                var name = player.whoAmI == Main.myPlayer ? player.name + "  (você)" : player.name;
                Paint.Text(Paint.Fit(name, row.Width - 70, 0.8f), row.X + 54, row.Y + 16, Color.White, 0.8f);
                Paint.Text(player.whoAmI == Main.myPlayer ? GameHud.Depth(player) : Distance(player.Center.X / 16f, player.Center.Y / 16f),
                    row.X + 54, row.Y + 35, Paint.Dim, 0.64f);
                if (Paint.Clicked(row)) Show(player.Center.X / 16f, player.Center.Y / 16f);
                y += 54;
            }

            y += 8;
            var residents = Main.npc.Where(each => each != null && each.active && each.townNPC && Terraria.NPC.TypeToDefaultHeadIndex(each.type) > 0).ToList();
            Paint.Title("MORADORES  " + residents.Count, panel.X + 18, y + 12, 0.42f);
            y += 30;
            Moods(residents);
            var markersTop = panel.Bottom - 14 - 30 - Math.Min(5, Markers().Count) * 42 - 52 - 150;
            var room = Math.Max(0, (markersTop - y - 10) / 42);
            foreach (var npc in residents.Take(room))
            {
                var row = new Rectangle(panel.X + 12, y, panel.Width - 24, 40);
                var hot = Paint.Over(row);
                if (hot) Paint.Box(row, Paint.Raised, Paint.Edge, 10);
                var head = TextureAssets.NpcHead[Terraria.NPC.TypeToDefaultHeadIndex(npc.type)].Value;
                Paint.Draw(head, new Vector2(row.X + 22, row.Center.Y), null, Math.Min(1f, 30f / Math.Max(head.Width, head.Height)));
                Paint.Text(Paint.Fit(npc.GivenOrTypeName, row.Width - 120, 0.78f), row.X + 46, row.Y + 13, Color.White, 0.78f);
                Paint.Text(npc.homeless ? "Sem casa" : "Com casa", row.X + 46, row.Y + 30, Paint.Dim, 0.62f);
                string mood;
                moods.TryGetValue(npc.whoAmI, out mood);
                if (mood != null)
                    Paint.TextRight(mood, row.Right - 10, row.Center.Y, mood == "Feliz" ? Paint.Good : mood == "Triste" ? Paint.Bad : new Color(240, 220, 120), 0.7f);
                if (Paint.Clicked(row)) Show(npc.Center.X / 16f, npc.Center.Y / 16f);
                y += 42;
            }

            if (residents.Count > room) Paint.Text("e mais " + (residents.Count - room), panel.X + 24, y + 8, Paint.Dim, 0.68f);

            y = markersTop;
            var list = Markers();
            Paint.Title("MARCADORES  " + list.Count, panel.X + 18, y + 12, 0.42f);
            y += 30;
            foreach (var marker in list.Take(5))
            {
                var row = new Rectangle(panel.X + 12, y, panel.Width - 24, 38);
                var hot = Paint.Over(row);
                if (hot) Paint.Box(row, Paint.Raised, Paint.Edge, 10);
                Main.spriteBatch.Draw(Paint.Dot, new Rectangle(row.X + 12, row.Center.Y - 9, 18, 18), MarkerColors[marker.Color % MarkerColors.Length]);
                Paint.Text(Paint.Fit(marker.Name, row.Width - 150, 0.8f), row.X + 40, row.Center.Y, Color.White, 0.8f);
                Paint.TextRight(Distance(marker.X, marker.Y).Replace(" de você", ""), row.Right - 10, row.Center.Y, Paint.Dim, 0.66f);
                if (Paint.Clicked(row)) Show(marker.X, marker.Y);
                y += 42;
            }

            var add = new Rectangle(panel.X + 12, y + 4, panel.Width - 24, 40);
            if (Paint.Button(add, "+  Marcar o meio do mapa", true, 0.8f))
                AddMarker((int) Main.mapFullscreenPos.X, (int) Main.mapFullscreenPos.Y);

            var stats = new Rectangle(panel.X + 12, panel.Bottom - 136, panel.Width - 24, 124);
            Paint.Box(stats, Paint.Back2, Paint.EdgeSoft, 12);
            Explored();
            Paint.Text("Explorado", stats.X + 16, stats.Y + 20, Paint.Dim, 0.72f);
            Paint.TextRight(explored < 0 ? "..." : (int) (explored * 100f) + "%", stats.Right - 16, stats.Y + 20, Color.White, 0.9f);
            Paint.Bar(new Rectangle(stats.X + 16, stats.Y + 36, stats.Width - 32, 14), Math.Max(0f, explored), new Color(130, 80, 220), Paint.Gold);
            var bosses = Bosses();
            Paint.Text("Chefes derrotados", stats.X + 16, stats.Y + 70, Paint.Dim, 0.7f);
            Paint.TextRight(bosses[0] + " de " + bosses[1], stats.Right - 16, stats.Y + 70, Color.White, 0.74f);
            Paint.Text("Modo difícil", stats.X + 16, stats.Y + 96, Paint.Dim, 0.7f);
            Paint.TextRight(Main.hardMode ? "Sim" : "Ainda não", stats.Right - 16, stats.Y + 96, Color.White, 0.74f);

            return panel;
        }

        private static void Moods(List<Terraria.NPC> residents)
        {
            if (moodTimer-- > 0 && moods.Count > 0) return;
            moodTimer = 60;
            moods.Clear();
            foreach (var npc in residents)
            {
                try
                {
                    var price = Main.ShopHelper.GetShoppingSettings(Main.LocalPlayer, npc).PriceAdjustment;
                    moods[npc.whoAmI] = price <= 0.93f ? "Feliz" : price >= 1.07f ? "Triste" : "Normal";
                }
                catch
                {
                    // Some residents have no say on prices.
                }
            }
        }

        private static void Explored()
        {
            if (explored >= 0 && exploredTimer-- > 0) return;
            exploredTimer = 600;
            var seen = 0;
            var all = 0;
            for (var x = 0; x < Main.maxTilesX; x += 12)
                for (var y = 0; y < Main.maxTilesY; y += 12)
                {
                    all++;
                    if (Main.Map.IsRevealed(x, y)) seen++;
                }

            explored = all == 0 ? 0f : seen / (float) all;
        }

        private static int[] Bosses()
        {
            var flags = new[]
            {
                Terraria.NPC.downedSlimeKing, Terraria.NPC.downedBoss1, Terraria.NPC.downedBoss2, Terraria.NPC.downedBoss3, Terraria.NPC.downedQueenBee, Terraria.NPC.downedDeerclops,
                Main.hardMode, Terraria.NPC.downedQueenSlime, Terraria.NPC.downedMechBoss1, Terraria.NPC.downedMechBoss2, Terraria.NPC.downedMechBoss3, Terraria.NPC.downedPlantBoss,
                Terraria.NPC.downedGolemBoss, Terraria.NPC.downedFishron, Terraria.NPC.downedEmpressOfLight, Terraria.NPC.downedAncientCultist, Terraria.NPC.downedMoonlord
            };
            return new[] { flags.Count(each => each), flags.Length };
        }

        private static Rectangle RightPanel()
        {
            var panel = new Rectangle(Main.screenWidth - 16 - 300, 74, 300, 210);
            Paint.Panel(panel);
            Paint.Take(panel);
            Paint.Title("CAMADAS", panel.X + 18, panel.Y + 26, 0.42f);
            var rows = new[] { "Marcadores", "Nomes dos jogadores", "Nomes dos moradores" };
            for (var i = 0; i < rows.Length; i++)
            {
                var y = panel.Y + 50 + i * 50;
                var on = i == 0 ? showMarkers : i == 1 ? playerNames : residentNames;
                Paint.Text(rows[i], panel.X + 18, y + 18, on ? Color.White : Paint.Soft, 0.8f);
                if (Paint.Toggle(new Rectangle(panel.Right - 18 - 52, y + 4, 52, 28), on))
                {
                    if (i == 0) showMarkers = !showMarkers;
                    else if (i == 1) playerNames = !playerNames;
                    else residentNames = !residentNames;
                }

                if (i < rows.Length - 1) Paint.Rect(new Rectangle(panel.X + 16, y + 44, panel.Width - 32, 1), Paint.Line);
            }

            return panel;
        }

        private static readonly FieldInfo targetsField = typeof(MapRenderer).GetField("mapTarget", BindingFlags.Static | BindingFlags.NonPublic);

        /// <summary>
        /// The whole world in small, from the pictures the game keeps of its map, with where the map is looking.
        /// </summary>
        private static void Overview()
        {
            var width = 300;
            var thumbHeight = (int) (width * Main.maxTilesY / (float) Math.Max(1, Main.maxTilesX));
            thumbHeight = Math.Max(40, Math.Min(140, thumbHeight));
            var panel = new Rectangle(Main.screenWidth - 16 - width - 20, Main.screenHeight - 16 - thumbHeight - 62, width + 20, thumbHeight + 62);
            Paint.Panel(panel);
            Paint.Take(panel);
            Paint.Title("MUNDO INTEIRO", panel.X + 16, panel.Y + 24, 0.42f);
            Paint.TextRight("Zoom " + (int) (Main.mapFullscreenScale * 100f) + "%", panel.Right - 14, panel.Y + 25, Paint.Dim, 0.66f);

            var thumb = new Rectangle(panel.X + 10, panel.Y + 46, width, thumbHeight);
            Paint.Rect(thumb, Color.Black);
            var targets = targetsField == null ? null : targetsField.GetValue(null) as RenderTarget2D[,];
            var fx = thumb.Width / (float) Main.maxTilesX;
            var fy = thumb.Height / (float) Main.maxTilesY;
            if (targets != null)
            {
                var tw = MapRenderer.textureMaxWidth;
                var th = MapRenderer.textureMaxHeight;
                for (var i = 0; i < targets.GetLength(0); i++)
                    for (var j = 0; j < targets.GetLength(1); j++)
                    {
                        var target = targets[i, j];
                        if (target == null || target.IsDisposed) continue;
                        var dest = new Rectangle(thumb.X + (int) (i * tw * fx), thumb.Y + (int) (j * th * fy),
                            (int) Math.Ceiling(target.Width * fx), (int) Math.Ceiling(target.Height * fy));
                        dest = Rectangle.Intersect(dest, thumb);
                        if (dest.Width > 0 && dest.Height > 0)
                            Main.spriteBatch.Draw(target, dest, new Rectangle(0, 0, (int) (dest.Width / fx), (int) (dest.Height / fy)), Color.White);
                    }
            }

            var shownLeft = -topLeft.X / scale;
            var shownTop = -topLeft.Y / scale;
            var shownWidth = PlayerInput.RealScreenWidth / scale;
            var shownHeight = PlayerInput.RealScreenHeight / scale;
            var view = Rectangle.Intersect(new Rectangle(thumb.X + (int) (shownLeft * fx), thumb.Y + (int) (shownTop * fy),
                Math.Max(4, (int) (shownWidth * fx)), Math.Max(4, (int) (shownHeight * fy))), thumb);
            Paint.Box(view, Color.Transparent, Paint.Gold, 2, 2);
            var me = Main.LocalPlayer.Center / 16f;
            Main.spriteBatch.Draw(Paint.Dot, new Rectangle(thumb.X + (int) (me.X * fx) - 3, thumb.Y + (int) (me.Y * fy) - 3, 7, 7), Paint.Gold);

            if (Paint.Over(thumb) && Main.mouseLeft)
                Main.mapFullscreenPos = new Vector2((Main.mouseX - thumb.X) / fx, (Main.mouseY - thumb.Y) / fy);
        }

        private static void Zoom()
        {
            var x = Main.screenWidth - 16 - 52;
            var y = Main.screenHeight - 16 - 140 - 62 - 20 - 3 * 56;
            var labels = new[] { "+", "–", "1:1" };
            for (var i = 0; i < 3; i++)
            {
                var button = new Rectangle(x, y + i * 56, 52, 48);
                if (!Paint.Button(button, labels[i], false, i < 2 ? 1.1f : 0.75f)) continue;
                if (i == 0) Main.mapFullscreenScale *= 1.25f;
                else if (i == 1) Main.mapFullscreenScale /= 1.25f;
                else Main.mapFullscreenScale = 1f;
            }
        }

        /// <summary>
        /// Where the mouse is on the map, as the compass and the depth meter would say it.
        /// </summary>
        private static void Under(Rectangle left, Rectangle right)
        {
            var tile = TileUnderMouse();
            if (tile.X < 0 || tile.Y < 0 || tile.X >= Main.maxTilesX || tile.Y >= Main.maxTilesY) return;
            if (left.Contains(Main.mouseX, Main.mouseY) || right.Contains(Main.mouseX, Main.mouseY)) return;

            var east = (int) (tile.X * 2 - Main.maxTilesX);
            var depth = (int) (tile.Y * 2 - Main.worldSurface * 2);
            var across = east == 0 ? "No centro" : Math.Abs(east) + (east > 0 ? " a leste" : " a oeste");
            var down = depth == 0 ? "na superfície" : Math.Abs(depth) + (depth > 0 ? " abaixo" : " acima");
            var text = across + "  ·  " + down;
            var width = (int) Paint.Measure(text, 0.8f).X + 40;
            var pill = new Rectangle(Main.screenWidth / 2 - width / 2, Main.screenHeight - 58, width, 40);
            Paint.Box(pill, Paint.Back * 0.94f, Paint.Edge, 20);
            Paint.TextCentered(text, pill.Center.X, pill.Center.Y, Color.White, 0.8f);
        }

        #endregion
    }
}
