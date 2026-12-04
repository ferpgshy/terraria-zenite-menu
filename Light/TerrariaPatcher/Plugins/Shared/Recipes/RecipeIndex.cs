using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.Map;

namespace TranscendPlugins.Shared.Recipes
{
    /// <summary>
    /// One ingredient of a recipe, with the group it takes already worked out.
    /// </summary>
    public sealed class Ingredient
    {
        /// <summary>
        /// The item the recipe shows, which for "any wood" and the like is one of the group.
        /// </summary>
        public int Item;
        public int Stack;

        /// <summary>
        /// The group the slot takes any item of, or null.
        /// </summary>
        public RecipeGroup Group;

        /// <summary>
        /// Every item that counts for it.
        /// </summary>
        public int[] Accepts;

        /// <summary>
        /// In the game's own words and current language: "Qualquer Madeira" for a group.
        /// </summary>
        public string Name
        {
            get { return Group != null ? Group.GetText() : Lang.GetItemNameValue(Item); }
        }

        /// <summary>
        /// What the counts of what the player owns are kept under: the item, or the game's number for the group.
        /// </summary>
        public int CountKey
        {
            get { return Group != null ? Group.GetGroupFakeItemId() : Item; }
        }
    }

    /// <summary>
    /// A place a recipe is made at, with an item that places it, for its picture.
    /// </summary>
    public sealed class Station
    {
        public int Tile;
        public int Style;

        private int item = -1;

        /// <summary>
        /// An item that places the station, for its picture, or 0. Looked up when first drawn, since the game's
        /// samples of every item may not be ready yet when the recipes are read.
        /// </summary>
        public int Item
        {
            get
            {
                if (item < 0) item = RecipeIndex.PlacerOf(Tile, Style);
                return Math.Max(0, item);
            }
        }

        /// <summary>
        /// Asked for while drawing, since the game names tiles from its map, which is set up after the recipes.
        /// </summary>
        public string Name
        {
            get { return RecipeIndex.StationName(Tile, Style); }
        }
    }

    /// <summary>
    /// A copy of one of the game's recipes, read once.
    /// </summary>
    public sealed class RecipeEntry
    {
        public int Index;
        public int Result;
        public int Stack;
        public int Tile = -1;
        public bool IsReverse;

        public readonly List<Ingredient> Ingredients = new List<Ingredient>();
        public readonly List<Station> Stations = new List<Station>();

        public bool Water, Honey, Lava, Snow, Graveyard, TorchGod, Mechdusa;

        private List<string> needs;
        private List<string> also;

        /// <summary>
        /// Anything else the recipe needs, such as water nearby, written out the first time it is shown.
        /// </summary>
        public List<string> Needs
        {
            get { return needs ?? (needs = RecipeIndex.NeedsOf(this)); }
        }

        /// <summary>
        /// Other stations that count as the one it asks for, written out the first time they are shown.
        /// </summary>
        public List<string> Also
        {
            get { return also ?? (also = RecipeIndex.AlsoFor(this)); }
        }
    }

    /// <summary>
    /// Something else that gives an item, with an item to show beside it, or 0.
    /// </summary>
    public sealed class Source
    {
        public int Item;
        public string Text;
    }

    /// <summary>
    /// The game's recipes, read once so that "how is this made" and "what is this used for" are quick to answer, and
    /// what else is known about getting an item.
    /// </summary>
    /// <remarks>
    /// Read before any world is entered. Creative crafting empties the stations and conditions of every recipe while
    /// it is on, and only in a world.
    /// </remarks>
    public static class RecipeIndex
    {
        private const string Mechdusa = "Mundo com as sementes \"Don't dig up\" e \"For the worthy\"";

        private static readonly Dictionary<int, List<RecipeEntry>> made = new Dictionary<int, List<RecipeEntry>>();
        private static readonly Dictionary<int, List<int>> usedFor = new Dictionary<int, List<int>>();
        private static readonly List<RecipeEntry> noRecipes = new List<RecipeEntry>();
        private static readonly List<int> noItems = new List<int>();

        private static bool built;

        public static void Build()
        {
            // Asked again later if the game has not set its recipes up yet.
            if (built || Recipe.numRecipes <= 0 || Main.recipe == null) return;
            built = true;

            try
            {
                Read();
            }
            catch (Exception)
            {
                // Half a book is still worth having.
            }
        }

        public static bool IsMade(int type)
        {
            Build();
            return made.ContainsKey(type);
        }

        /// <summary>
        /// Every recipe that makes an item, the ones that undo walls and platforms last.
        /// </summary>
        public static List<RecipeEntry> MadeBy(int type)
        {
            Build();

            List<RecipeEntry> list;
            return made.TryGetValue(type, out list) ? list : noRecipes;
        }

        /// <summary>
        /// The items made with an item, each once, in the order of their names.
        /// </summary>
        public static List<int> UsedFor(int type)
        {
            Build();

            List<int> list;
            return usedFor.TryGetValue(type, out list) ? list : noItems;
        }

        #region Reading the recipes

        private static void Read()
        {
            var uses = new Dictionary<int, HashSet<int>>();
            var count = Math.Min(Recipe.numRecipes, Main.recipe.Length);

            for (var i = 0; i < count; i++)
            {
                var recipe = Main.recipe[i];
                if (recipe == null || recipe.createItem == null || recipe.createItem.type <= 0) continue;

                var entry = ReadOne(i, recipe);

                List<RecipeEntry> list;
                if (!made.TryGetValue(entry.Result, out list)) made[entry.Result] = list = new List<RecipeEntry>();
                list.Add(entry);

                foreach (var ingredient in entry.Ingredients)
                {
                    foreach (var accepted in ingredient.Accepts)
                    {
                        HashSet<int> results;
                        if (!uses.TryGetValue(accepted, out results)) uses[accepted] = results = new HashSet<int>();
                        results.Add(entry.Result);
                    }
                }
            }

            foreach (var list in made.Values)
            {
                // Stable, so the game's own order is kept otherwise.
                var normal = list.FindAll(entry => !entry.IsReverse);
                normal.AddRange(list.FindAll(entry => entry.IsReverse));

                list.Clear();
                list.AddRange(normal);
            }

            foreach (var pair in uses)
            {
                var list = new List<int>(pair.Value);
                list.Sort((left, right) =>
                    string.Compare(Lang.GetItemNameValue(left), Lang.GetItemNameValue(right),
                        StringComparison.CurrentCultureIgnoreCase));

                usedFor[pair.Key] = list;
            }
        }

        private static RecipeEntry ReadOne(int index, Recipe recipe)
        {
            var entry = new RecipeEntry
            {
                Index = index, Result = recipe.createItem.type, Stack = Math.Max(1, recipe.createItem.stack),
                Tile = recipe.requiredTile, IsReverse = IsReverse(index, recipe)
            };

            // The game stops at the first empty slot.
            foreach (var item in recipe.requiredItem)
            {
                if (item == null || item.IsAir) break;

                var group = GroupFor(recipe, item.type);
                var ingredient = new Ingredient { Item = item.type, Stack = Math.Max(1, item.stack), Group = group };

                if (group == null) ingredient.Accepts = new[] { item.type };
                else
                {
                    // The item the recipe shows comes first.
                    var accepts = new List<int> { item.type };
                    foreach (var member in group.Items)
                        if (member != item.type && !accepts.Contains(member)) accepts.Add(member);

                    ingredient.Accepts = accepts.ToArray();
                }

                entry.Ingredients.Add(ingredient);
            }

            if (entry.Tile >= 0) AddStation(entry);

            entry.Water = recipe.needWater;
            entry.Honey = recipe.needHoney;
            entry.Lava = recipe.needLava;
            entry.Snow = recipe.needSnowBiome;
            entry.Graveyard = recipe.needGraveyardBiome;
            entry.TorchGod = recipe.needTorchGodsFavor;
            entry.Mechdusa = recipe.needMechdusa;

            return entry;
        }

        /// <summary>
        /// What else a recipe needs, in the words the game's crafting window uses.
        /// </summary>
        public static List<string> NeedsOf(RecipeEntry entry)
        {
            var needs = new List<string>();
            if (entry.Water) needs.Add(Lang.inter[53].Value);
            if (entry.Honey) needs.Add(Lang.inter[58].Value);
            if (entry.Lava) needs.Add(Lang.inter[56].Value);
            if (entry.Snow) needs.Add(Lang.inter[123].Value);
            if (entry.Graveyard) needs.Add(Lang.inter[124].Value);
            if (entry.TorchGod) needs.Add(Lang.inter[125].Value);
            if (entry.Mechdusa) needs.Add(Mechdusa);

            var lines = new List<string>();
            if (needs.Count > 0) lines.Add("Também precisa: " + string.Join(", ", needs) + ".");

            return lines;
        }

        /// <summary>
        /// The group a slot takes, the way the game works it out: the group, among those the recipe lists, that has
        /// the slot's item. A recipe can list a group none of its slots uses.
        /// </summary>
        private static RecipeGroup GroupFor(Recipe recipe, int type)
        {
            RecipeGroup found = null;

            foreach (var id in recipe.acceptedGroups)
            {
                if (id < 0) break;

                RecipeGroup group;
                if (RecipeGroup.recipeGroups.TryGetValue(id, out group) && group.ValidItems.Contains(type)) found = group;
            }

            return found;
        }

        /// <summary>
        /// The recipes the game adds to turn walls and platforms back into their block, right after the recipe they
        /// undo.
        /// </summary>
        private static bool IsReverse(int index, Recipe recipe)
        {
            if (!recipe.notDecraftable || index <= 0) return false;
            if (recipe.requiredItem[0].IsAir || !recipe.requiredItem[1].IsAir) return false;

            var piece = recipe.requiredItem[0];
            var wall = piece.createWall > 0;
            var platform = piece.createTile >= 0 && piece.createTile < TileID.Sets.Platforms.Length &&
                           TileID.Sets.Platforms[piece.createTile];

            if (!wall && !platform) return false;

            var before = Main.recipe[index - 1];
            return before != null && before.createItem.type == piece.type &&
                   before.requiredItem[0].type == recipe.createItem.type;
        }

        #endregion

        #region Stations

        private static Dictionary<long, int> placers;

        private static void AddStation(RecipeEntry entry)
        {
            var tile = entry.Tile;

            entry.Stations.Add(new Station { Tile = tile, Style = 0 });

            // Which altar a world has depends on the world, and the book is read before there is one.
            if (tile == TileID.DemonAltar) entry.Stations.Add(new Station { Tile = tile, Style = 1 });
        }

        /// <summary>
        /// An item that places a tile, or -1 while the game's samples of every item are not there yet.
        /// </summary>
        public static int PlacerOf(int tile, int style)
        {
            if (ContentSamples.ItemsByType == null || ContentSamples.ItemsByType.Count == 0) return -1;

            return ItemThatPlaces(tile, style);
        }

        public static string StationName(int tile, int style)
        {
            if (tile != TileID.DemonAltar && style == 0)
            {
                try
                {
                    var name = Recipe.GetRequiredTileName(tile);
                    if (!string.IsNullOrEmpty(name)) return name;
                }
                catch (Exception)
                {
                    // The map's names below.
                }
            }

            var own = TileName(tile, style);
            if (own.Length > 0) return own;

            var item = ItemThatPlaces(tile, style);
            return item > 0 ? Lang.GetItemNameValue(item) : "?";
        }

        /// <summary>
        /// The other stations that count as the one a recipe asks for, and the other ways to have water.
        /// </summary>
        public static List<string> AlsoFor(RecipeEntry entry)
        {
            var lines = new List<string>();

            if (entry.Tile >= 0)
            {
                var also = new List<string>();

                for (var other = 0; other < Recipe.TileCountsAs.Length; other++)
                {
                    if (other == entry.Tile || !CountsAs(other, entry.Tile, 0)) continue;

                    for (var style = 0; style < 2; style++)
                    {
                        if (style > 0 && !MapHelper.HasOption(other, style)) break;

                        var name = TileName(other, style);
                        if (name.Length > 0 && !also.Contains(name)) also.Add(name);
                    }
                }

                if (also.Count > 0) lines.Add("Também serve: " + string.Join(", ", also) + ".");
            }

            if (entry.Water) lines.Add("A água pode ser uma pia ou uma fonte de água.");

            return lines;
        }

        /// <summary>
        /// Whether a tile stands in for another at crafting, the way the game follows it.
        /// </summary>
        private static bool CountsAs(int tile, int wanted, int depth)
        {
            if (depth > 16) return false;

            var list = Recipe.TileCountsAs[tile];
            if (list == null) return false;

            foreach (var next in list)
                if (next == wanted || CountsAs(next, wanted, depth + 1)) return true;

            return false;
        }

        /// <summary>
        /// The name the map gives a tile. A style the tile does not have would give the next tile's name.
        /// </summary>
        private static string TileName(int tile, int style)
        {
            try
            {
                var counts = MapHelper.tileOptionCounts;
                if (counts == null || tile < 0 || tile >= counts.Length || counts[tile] <= 0) return "";
                if (style < 0 || !MapHelper.HasOption(tile, style)) style = 0;

                return Lang.GetMapObjectName(MapHelper.TileToLookup(tile, style)) ?? "";
            }
            catch (Exception)
            {
                return "";
            }
        }

        private static long Key(int tile, int style)
        {
            return ((long) tile << 32) | (uint) style;
        }

        /// <summary>
        /// An item that places a tile, for its picture.
        /// </summary>
        private static int ItemThatPlaces(int tile, int style)
        {
            if (placers == null)
            {
                var map = new Dictionary<long, int>();

                foreach (var pair in ContentSamples.ItemsByType)
                {
                    var item = pair.Value;
                    var id = pair.Key;

                    if (item == null || id <= 0 || item.type != id || item.createTile < 0) continue;
                    if (id < ItemID.Sets.Deprecated.Length && ItemID.Sets.Deprecated[id]) continue;

                    int known;
                    var exact = Key(item.createTile, item.placeStyle);
                    var any = Key(item.createTile, -1);

                    if (!map.TryGetValue(exact, out known) || id < known) map[exact] = id;
                    if (!map.TryGetValue(any, out known) || id < known) map[any] = id;
                }

                placers = map;
            }

            int found;
            if (placers.TryGetValue(Key(tile, style), out found)) return found;
            if (style != 0 && placers.TryGetValue(Key(tile, 0), out found)) return found;

            return placers.TryGetValue(Key(tile, -1), out found) ? found : 0;
        }

        #endregion

        #region What the player owns

        private static Dictionary<int, int> owned = new Dictionary<int, int>();
        private static uint ownedAt = uint.MaxValue;

        /// <summary>
        /// How many of an ingredient the player has where crafting looks for it: the inventory, the open chest, the
        /// Void Vault with a Void Bag, and nearby chests when the game is set to craft from them. Counted once a tick.
        /// </summary>
        public static int CountOwned(Player player, Ingredient ingredient)
        {
            if (player == null) return 0;

            if (ownedAt != Main.GameUpdateCount)
            {
                ownedAt = Main.GameUpdateCount;

                try
                {
                    owned = Count(player);
                }
                catch (Exception)
                {
                    owned = new Dictionary<int, int>();
                }
            }

            int have;
            return owned.TryGetValue(ingredient.CountKey, out have) ? have : 0;
        }

        private static Dictionary<int, int> Count(Player player)
        {
            var counts = new Dictionary<int, int>();
            Add(counts, player.inventory, 58);

            var chests = new List<Chest>();

            if (player.chest != -1)
            {
                var open = player.GetCurrentContainer();
                if (open != null) chests.Add(open);
            }

            if (player.useVoidBag() && player.chest != -5) chests.Add(player.bank4);

            if (Player.Settings.CraftFromNearbyChests)
            {
                // Both fill and hand back the same list, so each is finished before the next is asked for.
                foreach (var found in NearbyChests.GetBanksInRangeOf(player, 0f))
                    if (!chests.Contains(found.chest)) chests.Add(found.chest);

                foreach (var found in NearbyChests.GetChestsInRangeOf(player.position, 0f))
                    if (!found.chest.IsLockedOrInUse() && !chests.Contains(found.chest)) chests.Add(found.chest);
            }

            foreach (var chest in chests)
                if (chest != null) Add(counts, chest.item, chest.maxItems);

            foreach (var group in RecipeGroup.recipeGroups.Values)
                counts[group.GetGroupFakeItemId()] = group.CountUsableItems(counts);

            return counts;
        }

        private static void Add(Dictionary<int, int> counts, Item[] items, int slots)
        {
            if (items == null) return;

            for (var i = 0; i < slots && i < items.Length; i++)
            {
                var item = items[i];
                if (item == null || item.IsAir) continue;

                int have;
                counts.TryGetValue(item.type, out have);
                counts[item.type] = have + item.stack;
            }
        }

        #endregion

        #region Other ways to get an item

        private const int MostDrops = 10;
        private const int AnyCreature = int.MinValue;

        private sealed class Drop
        {
            public int Npc;
            public int Item;
            public int StackMin;
            public int StackMax;
            public float Chance;
            public List<IItemDropRuleCondition> Conditions;
        }

        private static Dictionary<int, List<Drop>> drops;
        private static Dictionary<int, List<Drop>> dropsByNpc;
        private static Dictionary<int, List<int>> shimmeredFrom;
        private static Dictionary<int, List<int>> caughtFrom;

        private static readonly Dictionary<int, List<Source>> sources = new Dictionary<int, List<Source>>();
        private static string sourcesWorld;

        /// <summary>
        /// Shimmer, enemies and the bug net, as far as the game keeps them in tables. Bags, crates, shops, fishing
        /// and the world itself are written into the game's code, so they are only hinted at.
        /// </summary>
        public static List<Source> SourcesOf(int type)
        {
            // What can drop depends on the world: its difficulty, its evil and whether it is in hard mode.
            var world = Main.gameMenu + "|" + Main.expertMode + "|" + Main.masterMode + "|" + WorldGen.crimson + "|" +
                        Main.hardMode + "|" + Main.remixWorld + "|" + Main.worldID;

            if (world != sourcesWorld)
            {
                sourcesWorld = world;
                sources.Clear();
            }

            List<Source> list;
            if (sources.TryGetValue(type, out list)) return list;

            list = new List<Source>();

            try
            {
                FindSources(type, list);
            }
            catch (Exception)
            {
                // Whatever was found before the trouble is still right.
            }

            sources[type] = list;
            return list;
        }

        private static void FindSources(int type, List<Source> list)
        {
            Item sample;
            if (!ContentSamples.ItemsByType.TryGetValue(type, out sample)) return;

            var to = ShimmerTransforms.GetTransformToItem(sample.GetShimmerEquivalentType(false));
            if (to > 0 && to != type) list.Add(new Source { Item = to, Text = "No Shimmer, vira " + Lang.GetItemNameValue(to) + "." });

            BuildTables();

            List<int> from;
            if (shimmeredFrom.TryGetValue(type, out from))
            {
                // Creatures are kept as negative numbers beside the items.
                foreach (var item in from)
                    list.Add(item > 0
                        ? new Source { Item = item, Text = Lang.GetItemNameValue(item) + " vira este item no Shimmer." }
                        : new Source { Text = "A criatura " + Lang.GetNPCNameValue(-item) + " vira este item no Shimmer." });
            }

            List<int> critters;
            if (caughtFrom.TryGetValue(type, out critters))
            {
                var names = new List<string>();
                foreach (var npc in critters)
                {
                    var name = Lang.GetNPCNameValue(npc);
                    if (name.Length > 0 && !names.Contains(name)) names.Add(name);
                }

                if (names.Count > 0) list.Add(new Source { Text = "Pegue com a rede de insetos: " + string.Join(", ", names) + "." });
            }

            AddDrops(type, list);

            if (list.Count > 0 || made.ContainsKey(type)) return;

            if (sample.expert)
                list.Add(new Source { Text = "Item do Modo Perito: vem da bolsa de tesouro de um chefe." });
            else if (type < ItemID.Sets.IsFishingCrate.Length && ItemID.Sets.IsFishingCrate[type])
                list.Add(new Source { Text = "Vem da pescaria." });
            else if (sample.questItem)
                list.Add(new Source { Text = "Peixe de missão: pesque quando o Pescador pedir." });
            else if (sample.createTile >= 0 && sample.createTile < TileID.Sets.Ore.Length && TileID.Sets.Ore[sample.createTile])
                list.Add(new Source { Text = "Minério: quebre no mundo com uma picareta forte o bastante." });
        }

        private static void AddDrops(int type, List<Source> list)
        {
            List<Drop> found;
            if (!drops.TryGetValue(type, out found)) return;

            var seen = new HashSet<string>();
            var lines = new List<KeyValuePair<float, string>>();

            foreach (var drop in found)
            {
                if (!CanHappen(drop)) continue;

                var name = drop.Npc == AnyCreature ? "Qualquer criatura" : Lang.GetNPCNameValue(drop.Npc);
                if (string.IsNullOrEmpty(name)) continue;

                var text = name + ": " + Chance(drop.Chance) +
                           (drop.StackMax > 1 ? " (" + drop.StackMin + (drop.StackMax != drop.StackMin ? "-" + drop.StackMax : "") + ")" : "");

                var why = Why(drop);
                if (why.Length > 0) text += ". " + why;

                // Variants of one creature, segments of one boss and the difficulties each repeat the rule.
                if (seen.Add(text)) lines.Add(new KeyValuePair<float, string>(drop.Chance, text));
            }

            lines.Sort((left, right) => right.Key.CompareTo(left.Key));

            for (var i = 0; i < lines.Count && i < MostDrops; i++)
                list.Add(new Source { Text = "Cai de " + lines[i].Value + (lines[i].Value.EndsWith(".") ? "" : ".") });

            if (lines.Count > MostDrops)
                list.Add(new Source { Text = "E de mais " + (lines.Count - MostDrops) + " criaturas, com menos chance." });
        }

        /// <summary>
        /// What a creature drops in this world, most likely first, each line once, with the item to show beside it.
        /// </summary>
        public static List<Source> DropsOf(int npc)
        {
            var list = new List<Source>();

            try
            {
                BuildTables();

                List<Drop> found;
                if (!dropsByNpc.TryGetValue(npc, out found)) return list;

                var seen = new HashSet<string>();
                var lines = new List<KeyValuePair<float, Source>>();

                foreach (var drop in found)
                {
                    if (!CanHappen(drop)) continue;

                    var text = Lang.GetItemNameValue(drop.Item) + ": " + Chance(drop.Chance) +
                               (drop.StackMax > 1 ? " (" + drop.StackMin + (drop.StackMax != drop.StackMin ? "-" + drop.StackMax : "") + ")" : "");

                    var why = Why(drop);
                    if (why.Length > 0) text += ". " + why;

                    if (seen.Add(text)) lines.Add(new KeyValuePair<float, Source>(drop.Chance, new Source { Item = drop.Item, Text = text }));
                }

                lines.Sort((left, right) => right.Key.CompareTo(left.Key));
                foreach (var line in lines) list.Add(line.Value);
            }
            catch (Exception)
            {
                // Whatever was found is still right.
            }

            return list;
        }

        /// <summary>
        /// The same test the Bestiary makes: false for what this world can never give.
        /// </summary>
        private static bool CanHappen(Drop drop)
        {
            if (drop.Conditions == null) return true;

            foreach (var condition in drop.Conditions)
            {
                try
                {
                    if (condition != null && !condition.CanShowItemDropInUI()) return false;
                }
                catch (Exception)
                {
                    return false;
                }
            }

            return true;
        }

        private static string Chance(float chance)
        {
            if (chance >= 1f) return "100%";

            return Utils.PrettifyPercentDisplay(chance, chance < 0.001f ? "P4" : "P");
        }

        private static readonly Dictionary<string, string> conditionTexts = new Dictionary<string, string>
        {
            { "NotExpert", "Só no modo Clássico" },
            { "NotMasterMode", "Fora do modo Mestre" },
            { "LegacyHack_IsBossAndNotExpert", "Só no modo Clássico" },
            { "IsCrimsonAndNotExpert", "Mundo de Carmim, modo Clássico" },
            { "IsCorruptionAndNotExpert", "Mundo Corrompido, modo Clássico" },
            { "NotFromStatue", "Não vale se veio de estátua" },
            { "IsBloodMoonAndNotFromStatue", "Na Lua de Sangue, não de estátua" },
            { "IsHardmode", "No Modo Difícil" },
            { "Easymode", "Antes do Modo Difícil" },
            { "DownedPlantera", "Depois da Plantera" },
            { "DownedAllMechBosses", "Depois dos três chefes mecânicos" },
            { "MissingTwin", "Quando o outro Gêmeo já morreu" },
            { "IsPumpkinMoon", "Na Lua de Abóbora" },
            { "FrostMoonDropGateForTrophies", "Lua Gélida, ondas finais" },
            { "PumpkinMoonDropGateForTrophies", "Lua de Abóbora, ondas finais" }
        };

        private static string Why(Drop drop)
        {
            if (drop.Conditions == null) return "";

            var parts = new List<string>();

            foreach (var condition in drop.Conditions)
            {
                if (condition == null) continue;

                string text = null;
                try
                {
                    text = condition.GetConditionDescription();
                }
                catch (Exception)
                {
                    // Left to the table below.
                }

                if (string.IsNullOrWhiteSpace(text)) conditionTexts.TryGetValue(condition.GetType().Name, out text);
                if (!string.IsNullOrWhiteSpace(text) && !parts.Contains(text.Trim())) parts.Add(text.Trim());
            }

            return parts.Count == 0 ? "" : string.Join(". ", parts) + ".";
        }

        /// <summary>
        /// The tables of what drops what, what turns into what in Shimmer and what the bug net catches, made the first
        /// time they are asked for.
        /// </summary>
        private static void BuildTables()
        {
            if (drops != null) return;

            drops = new Dictionary<int, List<Drop>>();
            dropsByNpc = new Dictionary<int, List<Drop>>();
            shimmeredFrom = new Dictionary<int, List<int>>();
            caughtFrom = new Dictionary<int, List<int>>();

            for (var type = 1; type < ItemID.Count; type++)
            {
                Item sample;
                if (!ContentSamples.ItemsByType.TryGetValue(type, out sample) || sample.type != type) continue;
                if (type < ItemID.Sets.Deprecated.Length && ItemID.Sets.Deprecated[type]) continue;

                int to;
                try
                {
                    to = ShimmerTransforms.GetTransformToItem(sample.GetShimmerEquivalentType(false));
                }
                catch (Exception)
                {
                    continue;
                }

                if (to > 0 && to != type) AddTo(shimmeredFrom, to, type);
            }

            foreach (var pair in ContentSamples.NpcsByNetId)
            {
                if (pair.Value == null) continue;

                if (pair.Value.catchItem > 0) AddTo(caughtFrom, pair.Value.catchItem, pair.Key);

                var critter = pair.Key > 0 && pair.Key < NPCID.Sets.ShimmerTransformToItem.Length
                    ? NPCID.Sets.ShimmerTransformToItem[pair.Key]
                    : -1;

                if (critter > 0) AddTo(shimmeredFrom, critter, -pair.Key);
            }

            if (Main.ItemDropsDB == null) return;

            var reported = new List<DropRateInfo>();

            // Nothing is ever kept under the smallest number, so this hands back only the rules for every creature.
            Report(Main.ItemDropsDB.GetRulesForNPCID(int.MinValue, true), reported);
            Keep(reported, AnyCreature);

            foreach (var pair in ContentSamples.NpcsByNetId)
            {
                if (pair.Key == 0) continue;

                reported.Clear();
                Report(Main.ItemDropsDB.GetRulesForNPCID(pair.Key, false), reported);
                Keep(reported, pair.Key);
            }
        }

        private static void Report(List<IItemDropRule> rules, List<DropRateInfo> reported)
        {
            foreach (var rule in rules)
            {
                // Other plugins can add rules of their own.
                try
                {
                    rule.ReportDroprates(reported, new DropRateInfoChainFeed(1f));
                }
                catch (Exception)
                {
                    // Left out.
                }
            }
        }

        private static void Keep(List<DropRateInfo> reported, int npc)
        {
            foreach (var info in reported)
            {
                if (info.itemId <= 0 || info.dropRate <= 0f) continue;

                List<Drop> list;
                if (!drops.TryGetValue(info.itemId, out list)) drops[info.itemId] = list = new List<Drop>();

                var drop = new Drop
                {
                    Npc = npc, Item = info.itemId, StackMin = info.stackMin, StackMax = info.stackMax,
                    Chance = info.dropRate, Conditions = info.conditions
                };

                list.Add(drop);

                if (!dropsByNpc.TryGetValue(npc, out list)) dropsByNpc[npc] = list = new List<Drop>();
                list.Add(drop);
            }
        }

        private static void AddTo(Dictionary<int, List<int>> map, int key, int value)
        {
            List<int> list;
            if (!map.TryGetValue(key, out list)) map[key] = list = new List<int>();
            if (!list.Contains(value)) list.Add(value);
        }

        #endregion
    }
}
