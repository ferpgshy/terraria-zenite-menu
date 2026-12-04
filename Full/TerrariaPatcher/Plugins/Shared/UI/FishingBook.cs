using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.FishDropRules;
using Terraria.ID;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// Everything that can be fished, where and how rarely, read from the game's own fishing rules, and the player's
    /// fishing gear and the Angler's quest of the day.
    /// </summary>
    public sealed class FishingBook : GuideBook
    {
        private sealed class Catch
        {
            public string Where;
            public string Rarity;
            public int Numerator;
            public int Denominator;
            public int Others;
            public bool Quest;
        }

        private const string Quest = "Missão do Pescador";
        private const string Crates = "Caixotes";
        private const string Gear = "Equipamentos";
        private const string Fish = "Peixes e outros";
        private const string Junk = "Lixo";
        private const int GearId = -1;

        /// <summary>
        /// The pt-BR words for the fields the game keeps its fishing conditions in.
        /// </summary>
        private static readonly Dictionary<string, string> conditionWords = new Dictionary<string, string>
        {
            { "HardMode", "no Modo Difícil" },
            { "EarlyMode", "antes do Modo Difícil" },
            { "InLava", "na lava" },
            { "InHoney", "no mel" },
            { "Junk", "" },
            { "Crate", "" },
            { "AnyEnemies", "" },
            { "CanFishInLava", "com vara ou isca que pesca na lava" },
            { "Dungeon", "na Masmorra" },
            { "Beach", "na praia" },
            { "Hallow", "no Sagrado" },
            { "GlowingMushrooms", "no bioma de cogumelos" },
            { "TrueDesert", "no deserto" },
            { "TrueSnow", "na neve" },
            { "Remix", "em mundo remix" },
            { "Height0", "no céu" },
            { "Height1", "na superfície" },
            { "Height1And2", "na superfície ou no subsolo" },
            { "HeightAbove1", "do subsolo para baixo" },
            { "HeightAboveAnd1", "da superfície para baixo" },
            { "HeightUnder2", "no céu ou na superfície" },
            { "HeightAbove2", "das cavernas para baixo" },
            { "Height2", "no subsolo" },
            { "Height3", "nas cavernas" },
            { "UnderRockLayer", "abaixo da camada de pedra" },
            { "Corruption", "na Corrupção" },
            { "Crimson", "no Carmim" },
            { "Jungle", "na Selva" },
            { "Snow", "na neve" },
            { "Desert", "no deserto" },
            { "RolledHallowDesert", "no deserto do Sagrado" },
            { "OriginalOcean", "no oceano" },
            { "RemixOcean", "no oceano" },
            { "Ocean", "no oceano" },
            { "Water1000", "em lago com mais de 1000 blocos de água" },
            { "BloodMoon", "na Lua de Sangue" },
            { "DidNotUseCombatBook", "antes de usar o Livro de Combate" }
        };

        private static readonly Dictionary<string, string> rarityWords = new Dictionary<string, string>
        {
            { "Any", "" },
            { "Legendary", "lendário" },
            { "VeryRare", "muito raro" },
            { "Rare", "raro" },
            { "Uncommon", "incomum" },
            { "Common", "comum" },
            { "BombRarityOfNotLegendaryAndNotVeryRareAndUncommon", "incomum" },
            { "UncommonOrCommon", "comum ou incomum" }
        };

        private static Dictionary<int, List<Catch>> catches;
        private static HashSet<int> junk;

        protected override string Placeholder
        {
            get { return "Buscar peixe ou item"; }
        }

        protected override string[] Groups
        {
            get { return new[] { Quest, Crates, Gear, Fish, Junk }; }
        }

        protected override string[] Intro
        {
            get
            {
                return new[]
                {
                    "Tudo o que dá para pescar, com o lugar e a raridade, lido das regras de pesca do próprio jogo.",
                    "Comece por Sua pescaria, no alto da lista: o poder de pesca e o peixe que o Pescador quer hoje.",
                    "Quanto maior o poder de pesca, mais aparecem os raros. A chance mostrada vale depois de a raridade ser sorteada."
                };
            }
        }

        private uint loadedAt;

        protected override bool IsOutOfDate
        {
            get { return Main.GameUpdateCount - loadedAt > 300; }
        }

        protected override List<GuideEntry> Load()
        {
            loadedAt = Main.GameUpdateCount;
            Read();

            var list = new List<GuideEntry>();
            var quest = TodaysQuest();

            list.Add(new GuideEntry { Id = GearId, Name = "Sua pescaria", Group = "", Item = ItemID.WoodFishingPole });

            foreach (var pair in catches)
            {
                Item item;
                if (!ContentSamples.ItemsByType.TryGetValue(pair.Key, out item)) continue;

                var name = Lang.GetItemNameValue(pair.Key);
                if (string.IsNullOrEmpty(name)) continue;

                list.Add(new GuideEntry
                {
                    Id = pair.Key, Item = pair.Key, Name = name, Group = GroupOf(item, pair.Value),
                    Dim = item.questItem && quest > 0 && pair.Key != quest
                });
            }

            list.Sort((left, right) =>
            {
                if (left.Id == GearId) return -1;
                if (right.Id == GearId) return 1;

                return string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase);
            });

            return list;
        }

        private static string GroupOf(Item item, List<Catch> found)
        {
            if (item.questItem) return Quest;
            if (item.type < ItemID.Sets.IsFishingCrate.Length && ItemID.Sets.IsFishingCrate[item.type]) return Crates;
            if (junk.Contains(item.type)) return Junk;
            if (item.accessory || item.damage > 0 || item.fishingPole > 0 || item.headSlot >= 0 || item.bodySlot >= 0 ||
                item.legSlot >= 0 || item.mountType >= 0) return Gear;

            return Fish;
        }

        protected override string Summary(GuideEntry entry)
        {
            if (entry.Id == GearId) return "Poder de pesca, vara, isca e a missão de hoje.";

            if (entry.Group == Quest)
                return entry.Id == TodaysQuest() ? "É o peixe que o Pescador quer hoje." : "Missão do Pescador, em outro dia.";

            return entry.Group + ".";
        }

        protected override int PlaceDetails(GuideEntry entry, int x, int y, int width, bool draw)
        {
            if (entry.Id == GearId) return PlaceGear(x, y, width, draw);

            var top = y;

            List<Catch> found;
            if (catches == null || !catches.TryGetValue(entry.Id, out found)) found = new List<Catch>();

            y += Block(x, y, width, draw, (left, at, room, now) =>
            {
                var start = at;
                at += Title("Onde pescar", left, at, now);

                if (found.Count == 0) at += Text("Não está nas regras de pesca.", left, at, room, now, Gui.TextDim);

                foreach (var line in found)
                {
                    at += Text(Describe(line), left, at, room, now);
                    at += 4;
                }

                if (entry.Group == Quest)
                    at += 4 + Small("Peixe de missão só morde no dia em que o Pescador pede, e só um por dia.", left, at + 4,
                        room, now);

                return at - start;
            }) + BlockGap;

            var tip = Tooltip(entry.Id);

            if (tip.Length > 0)
            {
                y += Block(x, y, width, draw, (left, at, room, now) =>
                {
                    var start = at;
                    at += Title("O que é", left, at, now);
                    at += Text(tip, left, at, room, now);
                    return at - start;
                }) + BlockGap;
            }

            y += Block(x, y, width, draw, (left, at, room, now) =>
            {
                var start = at;
                at += Title("Outros jeitos de conseguir", left, at, now);
                at += HowToGet(entry.Id, left, at, room, now);
                return at - start;
            });

            return y - top;
        }

        private static string Describe(Catch line)
        {
            var text = line.Where.Length > 0 ? line.Where : "Em qualquer lugar";
            text = char.ToUpper(text[0]) + text.Substring(1);

            if (line.Rarity.Length > 0) text += ". Raridade: " + line.Rarity;

            if (line.Denominator > line.Numerator && line.Numerator > 0)
                text += ". Chance de " + (line.Numerator == 1 ? "1 em " + line.Denominator : line.Numerator + " em " + line.Denominator);

            if (line.Others > 0) text += ", dividida com mais " + line.Others + (line.Others == 1 ? " item" : " itens");

            return text + ".";
        }

        private int PlaceGear(int x, int y, int width, bool draw)
        {
            if (Main.gameMenu) return Text("Entre num mundo para ver sua pescaria.", x, y, width, draw, Gui.TextDim);

            var top = y;
            var player = Main.LocalPlayer;

            PlayerFishingConditions gear;
            try
            {
                gear = player.GetFishingConditions();
            }
            catch (Exception)
            {
                gear = default(PlayerFishingConditions);
            }

            y += Block(x, y, width, draw, (left, at, room, now) =>
            {
                var start = at;
                at += Title("Seu equipamento", left, at, now);

                if (gear.PoleItemType <= 0)
                {
                    at += Text("Nenhuma vara de pesca no inventário.", left, at, room, now, Gui.TextDim);
                    return at - start;
                }

                at += ItemLine(gear.PoleItemType, Lang.GetItemNameValue(gear.PoleItemType) + ": poder " + gear.PolePower + "%",
                    left, at, room, now) + 2;

                if (gear.BaitItemType > 0)
                    at += ItemLine(gear.BaitItemType, Lang.GetItemNameValue(gear.BaitItemType) + ": isca " + gear.BaitPower + "%",
                        left, at, room, now) + 2;
                else at += Text("Sem isca: a vara não pesca nada.", left, at, room, now, Gui.TextWarn);

                at += 6 + Text("Poder de pesca total: " + gear.FinalFishingLevel + ".", left, at + 6, room, now, Theme.Now.Soft);
                at += Small("Somam a vara, a isca, acessórios e a Poção de Pesca. Lua de Sangue, chuva e hora do dia também mexem.",
                    left, at, room, now);

                return at - start;
            }) + BlockGap;

            var quest = TodaysQuest();

            y += Block(x, y, width, draw, (left, at, room, now) =>
            {
                var start = at;
                at += Title("Missão do Pescador", left, at, now);

                if (quest <= 0)
                {
                    at += Text("Sem missão agora.", left, at, room, now, Gui.TextDim);
                    return at - start;
                }

                var done = Main.anglerWhoFinishedToday != null && Main.anglerWhoFinishedToday.Contains(player.name);

                at += ItemLine(quest, Lang.GetItemNameValue(quest) + (done ? ": já entregue hoje." : ": é o que ele quer hoje."),
                    left, at, room, now) + 2;

                List<Catch> found;
                if (catches != null && catches.TryGetValue(quest, out found))
                    foreach (var line in found) at += Text(Describe(line), left, at, room, now);

                at += 6 + Small("Missões entregues por você: " + player.anglerQuestsFinished + ".", left, at + 6, room, now);

                return at - start;
            });

            return y - top;
        }

        private static int TodaysQuest()
        {
            try
            {
                if (Main.gameMenu || Main.anglerQuestItemNetIDs == null) return 0;
                if (Main.anglerQuest < 0 || Main.anglerQuest >= Main.anglerQuestItemNetIDs.Length) return 0;

                return Main.anglerQuestItemNetIDs[Main.anglerQuest];
            }
            catch (Exception)
            {
                return 0;
            }
        }

        /// <summary>
        /// Builds a fresh copy of the game's fishing rules with the game's own builder, so each condition can be
        /// named after the field the builder keeps it in.
        /// </summary>
        private static void Read()
        {
            if (catches != null) return;

            catches = new Dictionary<int, List<Catch>>();
            junk = new HashSet<int>();

            try
            {
                var list = new FishDropRuleList();
                var builder = new GameContentFishDropPopulator(list);
                builder.Populate();

                var names = new Dictionary<object, string>();
                for (var type = typeof(GameContentFishDropPopulator); type != null; type = type.BaseType)
                {
                    foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public |
                                                         BindingFlags.DeclaredOnly))
                    {
                        if (!typeof(AFishingCondition).IsAssignableFrom(field.FieldType)) continue;

                        var value = field.GetValue(builder);
                        if (value != null && !names.ContainsKey(value)) names[value] = field.Name;
                    }
                }

                var rarities = new Dictionary<object, string>();
                var rarityType = typeof(AFishDropRulePopulator).GetNestedType("Rarity", BindingFlags.NonPublic | BindingFlags.Public);
                if (rarityType != null)
                {
                    foreach (var field in rarityType.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                    {
                        var value = field.GetValue(null);
                        if (value != null && !rarities.ContainsKey(value)) rarities[value] = field.Name;
                    }
                }

                var rulesField = typeof(FishDropRuleList).GetField("_rules", BindingFlags.Instance | BindingFlags.NonPublic);
                var rules = rulesField == null ? null : rulesField.GetValue(list) as IEnumerable;
                if (rules == null) return;

                foreach (FishDropRule rule in rules) Keep(rule, names, rarities);
            }
            catch (Exception)
            {
                // Whatever was read is still right.
            }
        }

        private static void Keep(FishDropRule rule, Dictionary<object, string> names, Dictionary<object, string> rarities)
        {
            if (rule.PossibleItems == null || rule.PossibleItems.Length == 0) return;

            var where = new List<string>();
            var quest = false;
            var isJunk = false;

            if (rule.Conditions != null)
            {
                foreach (var condition in rule.Conditions)
                {
                    if (condition == null) continue;

                    if (condition.GetType().Name.StartsWith("QuestFish"))
                    {
                        quest = true;
                        continue;
                    }

                    string field;
                    if (!names.TryGetValue(condition, out field)) continue;
                    if (field == "Junk") isJunk = true;

                    string word;
                    if (conditionWords.TryGetValue(field, out word) && word.Length > 0 && !where.Contains(word)) where.Add(word);
                }
            }

            string rarityField;
            string rarity;
            if (rule.Rarity == null || !rarities.TryGetValue(rule.Rarity, out rarityField) ||
                !rarityWords.TryGetValue(rarityField, out rarity)) rarity = "";

            foreach (var item in rule.PossibleItems)
            {
                if (item <= 0) continue;
                if (isJunk) junk.Add(item);

                List<Catch> found;
                if (!catches.TryGetValue(item, out found)) catches[item] = found = new List<Catch>();

                var line = new Catch
                {
                    Where = string.Join(", ", where), Rarity = rarity, Numerator = rule.ChanceNumerator,
                    Denominator = rule.ChanceDenominator, Others = rule.PossibleItems.Length - 1, Quest = quest
                };

                // The same rule, kept for remix worlds, says the same thing again.
                if (!found.Exists(other => other.Where == line.Where && other.Rarity == line.Rarity &&
                                           other.Denominator == line.Denominator && other.Others == line.Others))
                    found.Add(line);
            }
        }
    }
}
