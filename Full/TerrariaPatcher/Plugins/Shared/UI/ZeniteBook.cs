using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using TranscendPlugins.Shared.Content;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// The Zênite's own bestiary: its thirty creatures, where each lives and what it leaves, and its thirty relics.
    /// </summary>
    public sealed class ZeniteBook : GuideBook
    {
        private const string Creatures = "Criaturas";
        private const string RelicGroup = "Relíquias";
        private const int RelicBase = 1000;

        protected override string Placeholder
        {
            get { return "Buscar criatura, bioma ou relíquia"; }
        }

        protected override string[] Groups
        {
            get { return new[] { Creatures, RelicGroup }; }
        }

        protected override string[] Intro
        {
            get
            {
                return new[]
                {
                    "As 30 criaturas do Zênite e as 30 relíquias que elas deixam.",
                    "Cada criatura vive num bioma e luta do seu jeito. Derrotada, pode deixar a sua relíquia.",
                    "No multijogador, cada um vê as criaturas que nascem em volta de si; o que elas deixam cai para todos."
                };
            }
        }

        protected override List<GuideEntry> Load()
        {
            var list = new List<GuideEntry>();
            var kinds = Content.Creatures.Kinds;
            for (var i = 0; i < kinds.Count; i++)
            {
                var kind = kinds[i];
                list.Add(new GuideEntry
                {
                    Id = i, Name = kind.Name, Group = Creatures, Sprite = kind.Icon, Search = kind.Name + " " + kind.Where,
                    Dim = Bestiary.Kills(kind.Id) == 0
                });
            }

            foreach (var relic in Relics.All)
                list.Add(new GuideEntry
                {
                    Id = RelicBase + relic.Id, Name = relic.Name, Group = RelicGroup, Sprite = relic.Sprite,
                    Search = relic.Name + " " + relic.From + " " + TypeName(relic)
                });

            return list;
        }

        protected override bool IsOutOfDate
        {
            get { return true; }
        }

        private static string TypeName(Relic relic)
        {
            switch (relic.Type)
            {
                case RelicType.Sword:
                    return "Espada";
                case RelicType.Thrown:
                    return "Arma de arremesso";
                case RelicType.Bow:
                    return "Arco";
                case RelicType.Staff:
                    return relic.Class == DamageKind.Summon ? "Cajado de invocação" : "Arma mágica";
                case RelicType.Book:
                    return "Arma mágica";
                case RelicType.Pickaxe:
                    return "Picareta";
                case RelicType.Gadget:
                    return "Ferramenta";
                case RelicType.Accessory:
                    return "Acessório";
                case RelicType.Head:
                    return "Capacete";
                case RelicType.Body:
                    return "Peitoral";
                default:
                    return "Perneiras";
            }
        }

        protected override string Summary(GuideEntry entry)
        {
            if (entry.Id >= RelicBase)
            {
                var relic = Relics.Get(entry.Id - RelicBase);
                return relic == null ? "" : TypeName(relic) + ". Deixada por " + relic.From + ".";
            }

            var kind = Content.Creatures.Kinds[entry.Id];
            return kind.Where + ".";
        }

        protected override int PlaceDetails(GuideEntry entry, int x, int y, int width, bool draw)
        {
            return entry.Id >= RelicBase ? PlaceRelic(Relics.Get(entry.Id - RelicBase), x, y, width, draw) : PlaceCreature(entry.Id, x, y, width, draw);
        }

        private int PlaceCreature(int index, int x, int y, int width, bool draw)
        {
            var top = y;
            var kind = Content.Creatures.Kinds[index];

            y += Block(x, y, width, draw, (left, at, room, now) =>
            {
                var start = at;
                at += Title("Como é", left, at, now);
                at += Text(kind.About, left, at, room, now);
                at += 6 + Small("Onde vive: " + kind.Where + ".", left, at + 6, room, now);
                var kills = Bestiary.Kills(kind.Id);
                at += 4 + Small("Vitórias neste computador: " + kills + ".",
                    left, at + 4, room, now);
                return at - start;
            }) + BlockGap;

            y += Block(x, y, width, draw, (left, at, room, now) =>
            {
                var start = at;
                at += Title("Pode deixar", left, at, now);
                var relic = Relics.Get(kind.Relic);
                if (relic != null)
                {
                    if (now) Sprites.Icon(relic.Sprite, new Vector2(left + ChipIcon / 2f, at + ChipIcon / 2f), ChipIcon, Color.White);
                    at += Math.Max(ChipIcon, Text(relic.Name + " (1 em " + kind.RelicChance + ")", left + ChipIcon + 8, at + 2, room - ChipIcon - 8, now,
                        Relics.RarityColor(relic))) + 4;
                }

                foreach (var loot in kind.Loot)
                {
                    if (loot.Length < 4) continue;
                    var amount = loot[1] == loot[2] ? loot[1].ToString() : loot[1] + " a " + loot[2];
                    at += ItemLine(loot[0], amount + "x " + Lang.GetItemNameValue(loot[0]) + " (1 em " + loot[3] + ")", left, at, room, now) + 2;
                }

                at += 4 + Small("E moedas. Ficam mais fortes, e deixam mais, conforme o mundo avança.", left, at + 4, room, now);
                return at - start;
            });

            return y - top;
        }

        private int PlaceRelic(Relic relic, int x, int y, int width, bool draw)
        {
            if (relic == null) return 0;
            var top = y;

            y += Block(x, y, width, draw, (left, at, room, now) =>
            {
                var start = at;
                at += Title("O que faz", left, at, now);
                foreach (var line in relic.Tip) at += Text(line, left, at, room, now);

                var numbers = new List<string>();
                if (relic.Damage > 0) numbers.Add(relic.Damage + " de dano");
                if (relic.Mana > 0) numbers.Add(relic.Mana + " de mana");
                if (relic.Pick > 0) numbers.Add(relic.Pick + "% de picareta");
                if (relic.Defense > 0) numbers.Add(relic.Defense + " de defesa");
                if (relic.Damage > 0 || relic.Type == RelicType.Gadget) numbers.Add("uso " + Speed(relic.UseTime));
                if (numbers.Count > 0) at += 6 + Small(string.Join(" · ", numbers.ToArray()), left, at + 6, room, now);
                return at - start;
            }) + BlockGap;

            y += Block(x, y, width, draw, (left, at, room, now) =>
            {
                var start = at;
                at += Title("Como conseguir", left, at, now);
                var kind = FindKind(relic.Id);
                at += Text(kind == null ? relic.From : relic.From + ": " + kind.Where + ", 1 em " + kind.RelicChance + ".", left, at, room, now);
                at += 6 + Small("Relíquias não podem ser reforjadas. Sem o mod, viram um item comum do jogo e o save continua seguro. Num mundo hospedado com o servidor Zênite, ficam relíquias em baús, molduras e suportes. Num servidor sem o mod, guarde no inventário ou no cofre: em baú, ela vira item comum quando o servidor reinicia.",
                    left, at + 6, room, now);
                return at - start;
            });

            return y - top;
        }

        private static Kind FindKind(int relic)
        {
            foreach (var kind in Content.Creatures.Kinds)
                if (kind.Relic == relic) return kind;
            return null;
        }

        private static string Speed(int time)
        {
            return time <= 15 ? "muito rápido" : time <= 22 ? "rápido" : time <= 30 ? "médio" : "lento";
        }
    }
}
