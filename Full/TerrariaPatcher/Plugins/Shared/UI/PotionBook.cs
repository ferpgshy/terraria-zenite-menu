using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// Potions, flasks and food: what each one does, for how long, whether it is on now and how to make it.
    /// </summary>
    public sealed class PotionBook : GuideBook
    {
        private const string Potions = "Poções";
        private const string Healing = "Cura e mana";
        private const string Flasks = "Frascos";
        private const string Food = "Comidas";

        protected override string Placeholder
        {
            get { return "Buscar poção, frasco ou comida"; }
        }

        protected override string[] Groups
        {
            get { return new[] { Potions, Healing, Flasks, Food }; }
        }

        protected override string[] Intro
        {
            get
            {
                return new[]
                {
                    "Escolha uma poção para ver o efeito, quanto tempo dura e como fazer.",
                    "As que estão ativas em você agora aparecem com o tempo que falta.",
                    "Clique num ingrediente para ver a receita dele."
                };
            }
        }

        protected override List<GuideEntry> Load()
        {
            var list = new List<GuideEntry>();
            var seen = new HashSet<string>();

            for (var type = 1; type < ItemID.Count; type++)
            {
                Item item;
                if (!ContentSamples.ItemsByType.TryGetValue(type, out item) || item.type != type) continue;
                if (type < ItemID.Sets.Deprecated.Length && ItemID.Sets.Deprecated[type]) continue;

                var group = GroupOf(item);
                if (group == null) continue;

                var name = Lang.GetItemNameValue(type);
                if (string.IsNullOrEmpty(name) || !seen.Add(name)) continue;

                list.Add(new GuideEntry { Id = type, Item = type, Name = name, Group = group });
            }

            list.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
            return list;
        }

        private static string GroupOf(Item item)
        {
            if (!item.consumable) return null;

            if (item.type < ItemID.Sets.IsFood.Length && ItemID.Sets.IsFood[item.type]) return Food;
            if (item.healLife > 0 || item.healMana > 0) return Healing;
            if (item.buffType <= 0 || item.buffTime <= 0 || item.buffType >= Main.meleeBuff.Length) return null;
            if (Main.meleeBuff[item.buffType]) return Flasks;

            return Potions;
        }

        protected override string Summary(GuideEntry entry)
        {
            Item item;
            if (!ContentSamples.ItemsByType.TryGetValue(entry.Id, out item)) return entry.Group;

            if (item.buffType > 0 && item.buffTime > 0)
                return entry.Group + ". " + Lang.GetBuffName(item.buffType) + " por " + Duration(item.buffTime) + ".";

            return entry.Group + ".";
        }

        protected override int PlaceDetails(GuideEntry entry, int x, int y, int width, bool draw)
        {
            var top = y;

            Item item;
            if (!ContentSamples.ItemsByType.TryGetValue(entry.Id, out item)) return 0;

            y += Block(x, y, width, draw, (left, at, room, now) =>
            {
                var start = at;
                at += Title("Efeito", left, at, now);

                if (item.healLife > 0) at += Text("Cura " + item.healLife + " de vida na hora.", left, at, room, now);
                if (item.healMana > 0) at += Text("Recupera " + item.healMana + " de mana na hora.", left, at, room, now);

                if (item.buffType > 0 && item.buffTime > 0)
                {
                    at += Text(Lang.GetBuffName(item.buffType) + ", por " + Duration(item.buffTime) + ".", left, at, room, now);

                    var effect = Lang.GetBuffDescription(item.buffType);
                    if (!string.IsNullOrWhiteSpace(effect)) at += Text(effect, left, at, room, now, Theme.Now.Soft);
                }

                var tip = Tooltip(item.type);
                if (tip.Length > 0) at += 6 + Small(tip, left, at + 6, room, now);

                if (item.potion)
                    at += 6 + Small("Depois de tomar, a Doença de Poção impede outra poção de cura por um tempo.", left, at + 6,
                        room, now);

                if (Main.meleeBuff.Length > item.buffType && item.buffType > 0 && Main.meleeBuff[item.buffType])
                    at += 6 + Small("Só um frasco vale por vez. Funciona em armas corpo a corpo e chicotes.", left, at + 6,
                        room, now);

                if (ItemID.Sets.IsFood.Length > item.type && ItemID.Sets.IsFood[item.type])
                    at += 6 + Small("Só uma comida vale por vez: a mais forte troca a mais fraca.", left, at + 6, room, now);

                return at - start;
            }) + BlockGap;

            var active = TimeLeft(item);

            if (active != null)
            {
                y += Block(x, y, width, draw, (left, at, room, now) =>
                {
                    var start = at;
                    at += Title("Agora", left, at, now);
                    at += Text(active, left, at, room, now);
                    return at - start;
                }) + BlockGap;
            }

            y += Block(x, y, width, draw, (left, at, room, now) =>
            {
                var start = at;
                at += Title("Como fazer", left, at, now);
                at += HowToGet(item.type, left, at, room, now);
                return at - start;
            });

            return y - top;
        }

        private static string TimeLeft(Item item)
        {
            if (Main.gameMenu || item.buffType <= 0) return null;

            var player = Main.LocalPlayer;
            var index = player.FindBuffIndex(item.buffType);

            if (index < 0) return "Você não está com este efeito.";

            return "Ativo em você. Falta " + Duration(player.buffTime[index]) + ".";
        }
    }
}
