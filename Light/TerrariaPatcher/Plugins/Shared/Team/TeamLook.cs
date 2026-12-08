using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Xna.Framework;
using Newtonsoft.Json.Linq;
using PluginLoader;
using Terraria;
using Terraria.ID;

namespace TranscendPlugins.Shared.Team
{
    /// <summary>
    /// What the menu changes on a player that only their own game shows: the lights they carry, a bigger sword,
    /// faster swings, and moving faster or through blocks, which the others' games would otherwise pull back. Each
    /// player in the Modo Zênite's room says what they have on, and everyone else's game shows it on them.
    /// </summary>
    public static class TeamLook
    {
        /// <summary>
        /// The largest light anyone can carry, as the full version allows.
        /// </summary>
        private const int MostStrength = 500, MostSize = 40;

        private const float SmallestWeapon = 1.5f, LargestWeapon = 5f;

        private static int swingType;
        private static int swingFrames, useFrames;

        #region What this player has on

        /// <summary>
        /// What is on now, in the room's words: lights ("lp", "lc": strength and size), a bigger sword ("ar"), the
        /// last swing ("an": item, frames of the swing, frames between uses), and moving freely ("mv").
        /// </summary>
        public static JObject Mine()
        {
            var look = new JObject();
            var me = Main.LocalPlayer;

            var light = Loader.GetPlugin("Flashlight");
            if (light != null && light.Enabled)
            {
                if (IsOn(light, "OnCursor")) look["lc"] = new JArray(Number(light, "CursorStrength", 100), Number(light, "CursorSize", 1));
                if (IsOn(light, "OnPlayer")) look["lp"] = new JArray(Number(light, "PlayerStrength", 100), Number(light, "PlayerSize", 6));
            }

            var bigger = Loader.GetPlugin("BiggerWeapons");
            if (bigger != null && bigger.Enabled && me != null && !me.hostile)
            {
                var size = Fraction(bigger, "Size", 2f);
                look["ar"] = Math.Round(Math.Max(SmallestWeapon, Math.Min(size, LargestWeapon)), 2);
            }

            if (swingType > 0) look["an"] = new JArray(swingType, swingFrames, useFrames);

            var movement = Loader.GetPlugin("Movement");
            var flight = Loader.GetPlugin("InfiniteFlight");
            var moving = movement != null && movement.Enabled &&
                         (IsOn(movement, "FasterMovement") || IsOn(movement, "FasterFlight") || IsOn(movement, "PassThroughBlocks") ||
                          IsOn(movement, "WalkOnLiquids") || IsOn(movement, "InfiniteJumps") || IsOn(movement, "DashAnytime"));
            if (moving || flight != null && flight.Enabled) look["mv"] = 1;

            return look;
        }

        /// <summary>
        /// Notes how long this player's swing really is, once it starts: whatever made it faster (the menu, an item's
        /// own settings) has had its say by then.
        /// </summary>
        public static void Noticed(Player player)
        {
            if (player.whoAmI != Main.myPlayer || player.itemAnimationMax <= 0 || player.itemAnimation != player.itemAnimationMax) return;

            var held = player.HeldItem;
            if (held == null || held.IsAir) return;

            swingType = held.type;
            swingFrames = player.itemAnimationMax;
            useFrames = player.itemTimeMax;
        }

        private static bool IsOn(PluginBase plugin, string name)
        {
            var setting = plugin.GetSetting(name);
            return setting != null && setting.Serialize() == "true";
        }

        private static int Number(PluginBase plugin, string name, int fallback)
        {
            var setting = plugin.GetSetting(name);
            int value;
            return setting != null && int.TryParse(setting.Serialize(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value)
                ? value
                : fallback;
        }

        private static float Fraction(PluginBase plugin, string name, float fallback)
        {
            var setting = plugin.GetSetting(name);
            float value;
            return setting != null && float.TryParse(setting.Serialize(), NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                ? value
                : fallback;
        }

        #endregion

        #region On the others

        private sealed class Grown
        {
            public Item Item;
            public int Type;
            public float Before, After;
        }

        private static readonly Dictionary<int, Grown> grown = new Dictionary<int, Grown>();
        private static readonly Dictionary<int, Vector2> before = new Dictionary<int, Vector2>();
        private static readonly Dictionary<int, Vector2> pace = new Dictionary<int, Vector2>();

        /// <summary>
        /// Before another player's update: their sword at the size their own game has it, and where they were, to
        /// carry them on from there if they move freely.
        /// </summary>
        public static void BeforeUpdate(Player player)
        {
            if (player.whoAmI == Main.myPlayer || Main.netMode != 1) return;

            Shrink(player.whoAmI);

            var look = LookOf(player);
            before.Remove(player.whoAmI);
            if (look == null) return;

            var size = (float?) look["ar"];
            var held = player.HeldItem;
            if (size.HasValue && size.Value > 1f && Grows(held))
            {
                var bigger = Math.Max(SmallestWeapon, Math.Min(size.Value, LargestWeapon));
                grown[player.whoAmI] = new Grown { Item = held, Type = held.type, Before = held.scale, After = held.scale * bigger };
                held.scale *= bigger;
            }

            if (look["mv"] != null)
            {
                before[player.whoAmI] = player.position;
                pace[player.whoAmI] = player.velocity;
            }
        }

        /// <summary>
        /// After another player's update: the lights they carry, their swing as long as in their own game, and,
        /// when they move freely, where they really are going rather than where this game's blocks and speed limits
        /// would hold them.
        /// </summary>
        public static void AfterUpdate(Player player, TeamSync.Member member)
        {
            if (player.whoAmI == Main.myPlayer || Main.netMode != 1) return;

            var look = member == null ? null : member.Look;
            if (look == null) return;

            var around = look["lp"] as JArray;
            if (around != null && around.Count == 2) Shine(player.Center, (int) around[0], (int) around[1]);

            var cursor = look["lc"] as JArray;
            if (cursor != null && cursor.Count == 2 && member.Aim.HasValue && Main.GameUpdateCount - member.AimAt < 120)
                Shine(member.Aim.Value, (int) cursor[0], (int) cursor[1]);

            var swing = look["an"] as JArray;
            if (swing != null && swing.Count == 3 && player.HeldItem != null && player.HeldItem.type == (int) swing[0] &&
                player.itemAnimationMax > 0 && player.itemAnimation == player.itemAnimationMax)
            {
                var frames = Math.Max(1, (int) swing[1]);
                if (frames < player.itemAnimationMax)
                {
                    player.itemAnimationMax = frames;
                    player.itemAnimation = frames;
                }

                var use = Math.Max(1, (int) swing[2]);
                if (player.itemTimeMax > 0 && use < player.itemTimeMax)
                {
                    player.itemTimeMax = use;
                    player.itemTime = Math.Min(player.itemTime, use);
                }
            }

            Vector2 from, speed;
            if (look["mv"] != null && before.TryGetValue(player.whoAmI, out from) && pace.TryGetValue(player.whoAmI, out speed))
            {
                player.position = from + speed;
                player.velocity = speed;
            }
        }

        private static TeamSync.Member MemberOf(Player player)
        {
            return TeamSync.MemberNamed(player.name);
        }

        private static JObject LookOf(Player player)
        {
            var member = MemberOf(player);
            return member == null ? null : member.Look;
        }

        /// <summary>
        /// Puts a sword grown last time back as it was, before this game does anything else with it.
        /// </summary>
        private static void Shrink(int who)
        {
            Grown last;
            if (!grown.TryGetValue(who, out last)) return;

            grown.Remove(who);
            if (last.Item != null && last.Item.type == last.Type && last.Item.scale == last.After) last.Item.scale = last.Before;
        }

        /// <summary>
        /// Everything grown goes back, as when the room is left.
        /// </summary>
        public static void ShrinkAll()
        {
            foreach (var who in new List<int>(grown.Keys)) Shrink(who);
            before.Clear();
            pace.Clear();
        }

        /// <summary>
        /// The same swords the menu makes bigger.
        /// </summary>
        private static bool Grows(Item item)
        {
            return item != null && !item.IsAir && item.melee && item.damage > 0 && item.pick <= 0 && item.axe <= 0 && item.hammer <= 0;
        }

        /// <summary>
        /// The same patch of light the menu's flashlight makes.
        /// </summary>
        private static void Shine(Vector2 center, int strength, int size)
        {
            var bright = Math.Max(10, Math.Min(strength, MostStrength)) / 100f;
            var radius = Math.Max(1, Math.Min(size, MostSize)) - 1;
            var middle = center.ToTileCoordinates();

            if (radius == 0)
            {
                Lighting.AddLight(middle.X, middle.Y, bright, bright, bright);
                return;
            }

            var step = radius < 6 ? 1 : radius < 16 ? 2 : 3;

            for (var x = -radius; x <= radius; x += step)
            {
                for (var y = -radius; y <= radius; y += step)
                {
                    if (x * x + y * y > radius * radius) continue;

                    var fade = 1f - 0.5f * (float) Math.Sqrt(x * x + y * y) / radius;
                    var light = bright * fade;

                    Lighting.AddLight(middle.X + x, middle.Y + y, light, light, light);
                }
            }
        }

        #endregion
    }
}
