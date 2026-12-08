using System;
using System.Collections.Generic;
using System.Linq;
using PluginLoader;
using Terraria;
using Terraria.GameContent.Events;
using Terraria.ID;

using TranscendPlugins.Shared.Storage;
using TranscendPlugins.Shared.Team;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// Everything the menu offers, arranged by what it is for rather than by the plugin that does it.
    /// </summary>
    /// <remarks>
    /// Plugins are only ever reached through the loader, by name. The shared sources are also compiled beside a
    /// single plugin when the plugins cannot be compiled together, where the other plugins' classes do not exist.
    /// </remarks>
    public static class FeatureList
    {
        public static readonly List<Tab> Tabs = new List<Tab>();

        private static readonly Dictionary<string, Feature> byId = new Dictionary<string, Feature>();

        private static readonly string[] BuildingParts =
        {
            "MaxPickSpeed", "MaxTileSpeed", "MaxWallSpeed", "EnableBonusBlockReach", "EnableBonusItemPickupRange",
            "FasterItems"
        };

        private static readonly string[] SeasonParts = { "Xmas", "Halloween" };

        private static readonly string[] LightParts = { "OnCursor", "OnPlayer" };

        private static readonly string[] SurvivalParts =
        {
            "FreeMana", "LessDamage", "Regeneration", "MoreLife", "MoreMana", "NoKnockback", "SafeSurroundings",
            "PotionsWithoutWait", "LongerInvincibility", "FastRespawn"
        };

        private static readonly string[] PerkParts = { "Information", "HiddenThings", "MaximumLuck", "BetterFishing" };

        private static readonly string[] MovementParts =
        {
            "FasterMovement", "FasterFlight", "HigherJumps", "InfiniteJumps", "NoFallDamage", "PassThroughBlocks",
            "WalkOnLiquids", "DashAnytime"
        };

        private static readonly string[] DamageParts = { "MultiplyDamage", "AlwaysCritical", "IgnoreDefense" };

        private static readonly string[] ShotParts =
        {
            "ExtraShots", "FasterShots", "ThroughEnemies", "ThroughBlocks"
        };

        private static readonly string[] KillingParts = { "OneHit", "DeathAura" };

        private static readonly string[] LootParts = { "MoreItems", "RareItems", "MoreMoney" };

        private static readonly string[] WorldParts =
        {
            "StopTime", "ChangeTimeSpeed", "StopInfection", "FasterGrowth", "ChangeDifficulty", "FasterResidents"
        };

#if LIGHT
        // The Essencial gives no more than the game itself does. See the same limits in each plugin.
        private const int MostLight = 100;
        private const int MostLightSize = 4;
        private const int MostReach = 10;
        private const int MostPickup = 9;
        private const int MostVein = 60;
#else
        // The same in the Absoluto's Essencial mode, which keeps the Absoluto's limits.
        private const int MostLight = 500;
        private const int MostLightSize = 40;
        private const int MostReach = 300;
        private const int MostPickup = 15;
        private const int MostVein = 1000;
#endif

        private static readonly string[] Coins = { "CopperCoin", "SilverCoin", "GoldCoin", "PlatinumCoin" };

        /// <summary>
        /// Plugins that do nothing until they are asked to, and have no switch of their own in the menu.
        /// </summary>
        private static readonly string[] Services =
        {
            "ItemSpawner", "NPC", "Bind", "Weather", "EasyBuild", "SummonBosses", "RecipeBook", "Quests", "Allies", "ChestStacker", "BaseGuard",
            "TeamMode"

#if LIGHT
            , "FastSplash"
#endif
        };

        private static bool built;

        #region Lookup

        public static IEnumerable<Feature> All
        {
            get { return Tabs.SelectMany(tab => tab.Features); }
        }

        public static Feature Find(string id)
        {
            Feature feature;
            if (!byId.TryGetValue(id, out feature)) return null;

            // In the Legit mode, favourites and profiles reach only what the Legit has.
            return feature.FullOnly && Edition.Legit ? null : feature;
        }

        /// <summary>
        /// The mods that are on right now.
        /// </summary>
        public static List<Feature> Active()
        {
            return All.Where(feature => !feature.Quiet && feature.On).ToList();
        }

        public static int CountActive(Tab tab)
        {
            return tab.Features.Count(feature => !feature.Quiet && feature.On);
        }

        public static void TurnAllOff()
        {
            foreach (var feature in Active())
                if (feature.Blocked == null) feature.Set(false);
        }

        #endregion

        #region Building blocks

        private static PluginBase Plugin(string name)
        {
            // The Legit's menu, put together in the Full, leaves out what the Legit edition does not have.
            if (legitBuild && !Edition.IsLegitPlugin(name)) return null;

            return Loader.GetPlugin(name);
        }

        private static Setting Setting(string plugin, string name)
        {
#if !LIGHT
            if (legitBuild && Edition.IsFullOnlySetting(plugin, name)) return null;
#endif

            var owner = Plugin(plugin);
            return owner == null ? null : owner.GetSetting(name);
        }

        private static bool IsTrue(Setting setting)
        {
            return setting != null && setting.Serialize() == "true";
        }

        private static void Put(Setting setting, string value)
        {
            if (setting != null) setting.SetFrom(value);
        }

        private static Feature Make(string id, PluginBase plugin, string name, string about, Func<bool> get,
            Action<bool> set)
        {
            var feature = new Feature { Id = id, Plugin = plugin, Name = name, About = about, Get = get, Set = set };

            byId[id] = feature;
            return feature;
        }

        /// <summary>
        /// A feature that is a whole plugin. A key that switches the plugin becomes the feature's key, and announces
        /// itself under the name the menu uses.
        /// </summary>
        private static Feature Whole(string id, string plugin, string name, string about)
        {
            var owner = Plugin(plugin);
            if (owner == null) return null;

            var feature = Make(id, owner, name, about, () => owner.Enabled, on => owner.Enabled = on);

            if (owner.ToggleKeySetting != null)
            {
                feature.KeySetting = owner.ToggleKeySetting;
                owner.ToggleKeySetting.Value.Action = feature.ToggleWithKey;
            }

            return feature;
        }

        /// <summary>
        /// A feature that is one of several inside a plugin, which is left on for as long as any of them is.
        /// </summary>
        private static Feature Part(string id, string plugin, string setting, string[] parts, string name, string about)
        {
            var owner = Plugin(plugin);
            var own = Setting(plugin, setting);
            if (own == null) return null;

            return Make(id, owner, name, about, () => owner.Enabled && IsTrue(own), on =>
            {
                // Switching the plugin back on for one part would bring back every other that was left on inside it.
                if (on && !owner.Enabled)
                {
                    foreach (var part in parts) Put(owner.GetSetting(part), "false");
                }

                Put(own, on ? "true" : "false");
                owner.Enabled = parts.Any(part => IsTrue(owner.GetSetting(part)));
            });
        }

        /// <summary>
        /// A feature that is a setting of a plugin that always stays on.
        /// </summary>
        private static Feature Flag(string id, string plugin, string setting, string name, string about)
        {
            var own = Setting(plugin, setting);

            return own == null
                ? null
                : Make(id, Plugin(plugin), name, about, () => IsTrue(own), on => Put(own, on ? "true" : "false"));
        }

        private static Feature Survive(string id, string setting, string name, string about)
        {
            return Part(id, "Survival", setting, SurvivalParts, name, about);
        }

        private static Feature Perk(string id, string setting, string name, string about)
        {
            return Part(id, "Perks", setting, PerkParts, name, about);
        }

        private static Feature Move(string id, string setting, string name, string about)
        {
            return Part(id, "Movement", setting, MovementParts, name, about);
        }

        private static Feature Damage(string id, string setting, string name, string about)
        {
            return Part(id, "DamageBoost", setting, DamageParts, name, about);
        }

        private static Feature Shoot(string id, string setting, string name, string about)
        {
            return Part(id, "Shots", setting, ShotParts, name, about);
        }

        private static Feature Drop(string id, string setting, string name, string about)
        {
            return Noted(Part(id, "Loot", setting, LootParts, name, about), Note.Solo);
        }

        private static Feature Rule(string id, string setting, string name, string about)
        {
            return Noted(Part(id, "WorldControl", setting, WorldParts, name, about), Note.Solo);
        }

        /// <summary>
        /// One of the world's rules that a server also takes from its host, through the Journey mode powers.
        /// </summary>
        private static Feature HostRule(string id, string setting, string name, string about)
        {
            return Noted(Part(id, "WorldControl", setting, WorldParts, name, about), Note.Partial);
        }

        /// <summary>
        /// Something that is done rather than switched on, which the plugin's own key does too, even while the plugin
        /// is off.
        /// </summary>
        private static Feature Once(string id, string plugin, string key, string name, string about)
        {
            var owner = Plugin(plugin);
            if (owner == null || owner.GetSetting(key) == null) return null;

            var feature = Make(id, owner, name, about, () => false, on => { });

            feature.Once = () => Press(owner, key);
            feature.KeySetting = owner.GetSetting(key);

            return feature;
        }

        /// <summary>
        /// One of the uses of the tool for marking areas. There is only one tool, so picking one replaces the other.
        /// The tool is used in the world, so the menu gets out of its way.
        /// </summary>
        private static Feature Marking(string id, AreaWork work, string name, string about)
        {
            var owner = Plugin("EasyBuild");
            var tool = owner as IAreaTool;
            if (tool == null) return null;

            var feature = Make(id, owner, name, about, () => tool.Work == work, on =>
            {
                if (on) tool.Work = work;
                else if (tool.Work == work) tool.Work = AreaWork.None;
            });

            feature.ClosesMenu = true;
            return feature;
        }

        /// <summary>
        /// One of the modes of God Mode. There is only room for one at a time, so picking one replaces the other.
        /// </summary>
        private static Feature GodMode(string id, string mode, string key, string name, string about)
        {
            var own = Setting("GodMode", "Mode");
            if (own == null) return null;

            var feature = Make(id, Plugin("GodMode"), name, about, () => own.Serialize() == mode, on =>
            {
                if (on) own.SetFrom(mode);
                else if (own.Serialize() == mode) own.SetFrom("Off");
            });

            feature.KeySetting = Setting("GodMode", key);
            return feature;
        }

        /// <summary>
        /// Something going on in the world, which the plugin's key starts when it is not happening and stops when it
        /// is.
        /// </summary>
        private static Feature Happening(string id, string plugin, string key, string name, string about,
            Func<bool> get)
        {
            var owner = Plugin(plugin);
            if (owner == null || owner.GetSetting(key) == null) return null;

            return Make(id, owner, name, about, get, on =>
            {
                if (get() != on) Press(owner, key);
            });
        }

        private static Feature Event(string id, string key, string name, Func<bool> get, Func<string> cannotStart = null)
        {
            var feature = Happening(id, "Events", key, name, "Começa ou para: " + name + ".", get);
            if (feature == null) return null;

            feature.Quiet = true;
            feature.Blocker = () =>
            {
                if (get()) return Main.netMode == 0 || ServerLink.Active ? null : "Só o servidor pode parar.";

                return cannotStart == null ? null : cannotStart();
            };

            return feature;
        }

        /// <summary>
        /// An event with room for an explanation and a key.
        /// </summary>
        private static Feature Special(string id, string key, string name, string about, Func<bool> get,
            Func<string> cannotStart = null)
        {
            var feature = Noted(Keyed(Quiet(Happening(id, "WorldActions", key, name, about, get)), "WorldActions", key),
                Note.Solo);

            if (feature != null && cannotStart != null) feature.Blocker = () => get() ? null : cannotStart();

            return feature;
        }

        private static Feature Invasion(string id, string key, string name, int type)
        {
            return Event(id, key, name, () => Main.invasionType == type && Main.invasionSize > 0, () =>
            {
                if (Main.invasionType > 0) return "Pare a invasão atual e espere ela terminar.";

                // The game leaves out players with less, and starts nothing when that leaves nobody.
                return Main.netMode == 0 && Main.LocalPlayer.statLifeMax < 200
                    ? "Você precisa ter pelo menos 200 de vida máxima."
                    : null;
            });
        }

        private static Feature Noted(Feature feature, Note note)
        {
            if (feature != null) feature.Note = note;
            return feature;
        }

        private static Feature Quiet(Feature feature)
        {
            if (feature != null) feature.Quiet = true;
            return feature;
        }

        private static Feature Keyed(Feature feature, string plugin, string setting)
        {
            if (feature != null) feature.KeySetting = Setting(plugin, setting);
            return feature;
        }

        private static Feature With(Feature feature, params Option[] options)
        {
            if (feature != null) feature.Options.AddRange(options.Where(option => option != null));
            return feature;
        }

        private static RangeOption Range(string plugin, string setting, string name, double minimum, double maximum,
            double step = 1, string unit = "", double scale = 1)
        {
            var own = Setting(plugin, setting);

            return own == null ? null : new RangeOption
            {
                Settings = new[] { own }, Name = name, Minimum = minimum, Maximum = maximum, Step = step, Unit = unit,
                Scale = scale
            };
        }

        private static RangeOption Percent(string setting, string name)
        {
            return Range("BuffRates", setting, name, 0, 100, 1, "%", 100);
        }

        private static RangeOption Solo(RangeOption option)
        {
            if (option != null) option.Solo = true;
            return option;
        }

        private static SwitchOption Switch(string plugin, string setting, string name)
        {
            var own = Setting(plugin, setting);
            return own == null ? null : new SwitchOption { Settings = new[] { own }, Name = name };
        }

        private static ActionOption Choose(string plugin, string setting, string name)
        {
            var own = Setting(plugin, setting);

            return own == null || !IdPicker.CanEdit(own)
                ? null
                : new ActionOption { Name = name, Opens = Page.Picker, List = own };
        }

        /// <summary>
        /// Lists that are ready to take the place of the one the plugin has.
        /// </summary>
        private static ChoiceOption Presets(string plugin, string name)
        {
            var owner = Plugin(plugin) as IPresetList;

            return owner == null ? null : new ChoiceOption
            {
                Name = name, Labels = owner.PresetNames, Get = () => owner.Preset, Set = index => owner.Preset = index
            };
        }

        /// <summary>
        /// All the values a setting can have, as buttons.
        /// </summary>
        private static ChoiceOption Choice(string plugin, string setting, string name)
        {
            var own = Setting(plugin, setting);
            if (own == null) return null;

            var names = Enum.GetNames(own.ValueType);

            return new ChoiceOption
            {
                Name = name,
                Labels = names.Select(PtBr.Option).ToArray(),
                Get = () => Array.IndexOf(names, own.Serialize()),
                Set = index => own.SetFrom(names[index])
            };
        }

        private static ActionOption More(string plugin)
        {
            var owner = Plugin(plugin);

            return owner == null
                ? null
                : new ActionOption { Name = "Mais opções", Opens = Page.Advanced, Plugin = owner };
        }

        private static ButtonGroup Buttons(params ActionOption[] buttons)
        {
            var group = new ButtonGroup();
            group.Buttons.AddRange(buttons.Where(button => button != null));

            return group.Buttons.Count == 0 ? null : group;
        }

        private static TileGroup Tiles(params Feature[] features)
        {
            var group = new TileGroup();
            group.Features.AddRange(features.Where(feature => feature != null));

            return group.Features.Count == 0 ? null : group;
        }

        /// <summary>
        /// Runs one of a plugin's chat commands as if it had been typed.
        /// </summary>
        public static void Command(string plugin, string command, params string[] args)
        {
            var handler = Plugin(plugin) as IPluginChatCommand;
            if (handler != null) handler.OnChatCommand(command, args);
        }

        private static void Press(PluginBase plugin, string name)
        {
            var setting = plugin.GetSetting(name) as Setting<Hotkey>;
            if (setting != null && setting.Value.Action != null) setting.Value.Action();
        }

        private static ActionOption Do(string name, string tip, string plugin, string command, params string[] args)
        {
            if (Plugin(plugin) == null) return null;

            return new ActionOption { Name = name, Tip = tip, Run = () => Command(plugin, command, args) };
        }

        /// <summary>
        /// Asks for a second click before doing something that cannot be undone.
        /// </summary>
        private static ActionOption Confirmed(ActionOption action)
        {
            if (action != null) action.Confirm = true;
            return action;
        }

        private static ActionOption Time(string name, string hour, string time)
        {
            return Do(name, hour + ". No multiplayer, muda para todos, se o servidor deixar.", "Time", "time", time);
        }

        private static Feature Urgent(Feature feature)
        {
            if (feature != null) feature.Urgent = true;
            return feature;
        }

        private static ActionOption Travel(string name, string tip, string place)
        {
            var action = Do(name, tip, "Teleport", "teleport", place);
            if (action != null) action.ClosesMenu = true;

            return action;
        }

        private static ActionOption Ally(ActionOption action)
        {
            if (action != null) action.ClosesMenu = true;
            return action;
        }

        private static ActionOption Useful(string key, string name, bool closesMenu = false)
        {
            var owner = Plugin("HelpfulHotkeys");
            var setting = Setting("HelpfulHotkeys", key);
            if (setting == null) return null;

            return new ActionOption
            {
                Name = name, Tip = PtBr.Tip(setting), ClosesMenu = closesMenu, Run = () => Press(owner, key)
            };
        }

        /// <summary>
        /// Something the plugin starts with a button and finishes in its next update, which it only has while on.
        /// </summary>
        private static ActionOption NeedsKeys(ActionOption action)
        {
            var owner = Plugin("HelpfulHotkeys");

            if (action != null)
                action.Blocker = () => owner.Enabled ? null : "Ligue Teclas das ações úteis, mais abaixo.";

            return action;
        }

        #endregion

        #region The list

        /// <summary>
        /// Puts the list together. Called from an update, by when every plugin has been loaded.
        /// </summary>
        public static void Build()
        {
            if (built) return;
            built = true;

            Prepare();

#if LIGHT
            legitBuild = true;
            Tabs.AddRange(MakeTabs());
            ArrangeLight(Tabs);
            GiveKeys(Tabs);
#else
            // The Full's own menu, and the one its Legit mode shows: the same as the Legit edition's, put together
            // from the same features, which keep their keys.
            legitBuild = false;
            fullTabs.AddRange(MakeTabs());
            GiveKeys(fullTabs);
            var full = new Dictionary<string, Feature>();
            foreach (var feature in fullTabs.SelectMany(tab => tab.Features)) full[feature.Id] = feature;

            legitBuild = true;
            legitTabs.AddRange(MakeTabs());
            ArrangeLight(legitTabs);
            legitBuild = false;

            var legitIds = new HashSet<string>();
            foreach (var feature in legitTabs.SelectMany(tab => tab.Features))
            {
                legitIds.Add(feature.Id);

                Feature same;
                if (full.TryGetValue(feature.Id, out same))
                {
                    feature.OwnKey = same.OwnKey;
                    byId[feature.Id] = same;
                }
            }

            // The Legit's menu also made, and left out, what only the Full has. Those copies are in no tab, so every id
            // goes back to the Full's own feature, which favourites and profiles find in its tab.
            foreach (var feature in full.Values)
            {
                feature.FullOnly = !legitIds.Contains(feature.Id);
                byId[feature.Id] = feature;
            }

            Tabs.AddRange(Edition.Legit ? legitTabs : fullTabs);
            Edition.Changed += SwitchTabs;
#endif
        }

        private static List<Tab> MakeTabs()
        {
            var tabs = new[]
            {
                Player(), Movement(), Combat(), Items(), Recipes(), Building(), World(), Enemies(), Bosses(), Places(),
                Team(), Settings()
            };

            // With fewer plugins, as in the Legit, there can be nothing left in some of them.
            return tabs.Where(tab => tab != null && (tab.Sections.Count > 0 || tab.Body != null)).ToList();
        }

        private static void GiveKeys(List<Tab> tabs)
        {
            var features = tabs.SelectMany(tab => tab.Features).ToList();
            var tiles = new HashSet<Feature>(tabs.SelectMany(tab => tab.Sections).SelectMany(section => section.Items)
                .OfType<TileGroup>().SelectMany(group => group.Features));

            // The tiles have no room for a key. The plugin gives those events keys already, on the page for keys.
            foreach (var feature in features)
                if (!feature.HasKey && !feature.NoKey && !tiles.Contains(feature))
                    feature.OwnKey = new MenuKey(feature.Id, feature.ToggleWithKey);
        }

        /// <summary>
        /// Whether the menu being put together is the Legit's: always in the Legit edition, and the second time in the
        /// Full, for its Legit mode.
        /// </summary>
        private static bool legitBuild;

#if !LIGHT
        private static readonly List<Tab> fullTabs = new List<Tab>();
        private static readonly List<Tab> legitTabs = new List<Tab>();

        /// <summary>
        /// Shows the menu of the mode the Full is now in.
        /// </summary>
        private static void SwitchTabs()
        {
            Tabs.Clear();
            Tabs.AddRange(Edition.Legit ? legitTabs : fullTabs);
        }

        /// <summary>
        /// Something of the Full's own, left out of the Legit's menu.
        /// </summary>
        private static T FullOnly<T>(T item) where T : class
        {
            return legitBuild ? null : item;
        }
#endif

        #region The Legit's tabs

        /// <summary>
        /// The Legit has only a few options in some tabs, so they are put together in fewer: Construir,
        /// Itens, Jogador (with what was in Combate and Viagem), the guide and Ajustes.
        /// </summary>
        private static void ArrangeLight(List<Tab> Tabs)
        {
            var building = TabWith(Tabs, "construir");
            var items = TabWith(Tabs, "itens");
            var player = TabWith(Tabs, "jogador");
            var combat = TabWith(Tabs, "combate");
            var places = TabWith(Tabs, "viagem");

            var automatic = new List<object>();

            if (building != null)
            {
                var blocks = new List<object>();
                blocks.AddRange(Take(building, "Velocidade"));
                blocks.AddRange(Take(building, "Mineração"));
                automatic.AddRange(Take(building, "Todos os itens"));

                if (blocks.Count > 0) building.Sections.Insert(Math.Min(1, building.Sections.Count), new Section("Blocos", blocks.ToArray()));
            }

            if (items != null)
            {
                var stores = Take(items, "Lojas");
                var inventory = items.Sections.Find(section => section.Name == "Inventário");

                if (inventory != null)
                {
                    inventory.Name = "Inventário e lojas";
                    inventory.Items.AddRange(stores);
                }
                else if (stores.Count > 0)
                {
                    items.Sections.Add(new Section("Lojas", stores.ToArray()));
                }

                var crafting = items.Sections.Find(section => section.Name == "Criar e duplicar");
                if (crafting != null) crafting.Name = "Criação";
            }

            var weapons = new List<object>(automatic);
            if (combat != null) foreach (var section in combat.Sections) weapons.AddRange(section.Items);

            var travel = new List<object>();
            if (places != null) foreach (var section in places.Sections) travel.AddRange(section.Items);

            if (weapons.Count > 0 || travel.Count > 0)
            {
                if (player == null)
                {
                    player = new Tab("jogador", "Jogador", "heart");
                    Tabs.Add(player);
                }

                if (weapons.Count > 0) player.Sections.Add(new Section("Armas", weapons.ToArray()));
                if (travel.Count > 0) player.Sections.Add(new Section("Viagem", travel.ToArray()));
            }

            Tabs.Remove(combat);
            Tabs.Remove(places);

            // The Legit is mostly about building, so that comes first.
            var order = new[] { "construir", "itens", "jogador", "time", RecipeView.TabId, "ajustes" };
            Tabs.Sort((left, right) => Rank(order, left).CompareTo(Rank(order, right)));
        }

        private static int Rank(string[] order, Tab tab)
        {
            var index = Array.IndexOf(order, tab.Id);
            return index < 0 ? order.Length : index;
        }

        private static Tab TabWith(List<Tab> Tabs, string id)
        {
            return Tabs.Find(tab => tab.Id == id);
        }

        /// <summary>
        /// Takes a section out of a tab and hands back what was in it.
        /// </summary>
        private static List<object> Take(Tab tab, string name)
        {
            var section = tab.Sections.Find(each => each.Name == name);
            if (section == null) return new List<object>();

            tab.Sections.Remove(section);
            return section.Items;
        }

        #endregion

        /// <summary>
        /// Settles plugins the menu has no single switch for, keeping whatever was off looking and working as off.
        /// </summary>
        private static void Prepare()
        {
#if !LIGHT
            // In the Essencial mode, the Absoluto's plugins were switched off by the mode, not by the player. They are
            // on again for a moment, as they were, so that nothing here takes them for off. The mode switches them off
            // again in the same update.
            if (Edition.Legit) LegitMode.SwitchKeptOn();
#endif

            foreach (var name in Services)
                TurnOn(name);

            KeepOn("GodMode", "Mode", "Off");
            KeepOn("ItemPrefix", "EnableFixedPrefixes", "false");
            KeepOn("Teleport", "CursorAndMap", "false");

            // Left on with neither season picked, this one holds back even the real dates.
            var season = Plugin("Season");
            if (season != null && season.Enabled && !SeasonParts.Any(part => IsTrue(season.GetSetting(part))))
                season.Enabled = false;
        }

        private static void TurnOn(string name)
        {
            var plugin = Plugin(name);
            if (plugin != null && !plugin.Enabled) plugin.Enabled = true;
        }

        private static void KeepOn(string name, string setting, string off)
        {
            var plugin = Plugin(name);
            if (plugin == null || plugin.Enabled) return;

            Put(plugin.GetSetting(setting), off);
            plugin.Enabled = true;
        }

        private static Tab Player()
        {
            return new Tab("jogador", "Jogador", "heart",
                new Section("Sobrevivência",
                    GodMode("god", "God", "GodKey", "Invencível",
                        "Você não toma dano. Vida, mana e fôlego ficam cheios."),
                    GodMode("semi", "DemiGod", "DemiGodKey", "Imortal", "Você toma dano, mas não morre."),
                    With(Survive("resistir", "LessDamage", "Tomar menos dano",
                            "Aumenta sua defesa e corta parte do dano de cada golpe."),
                        Range("Survival", "Defense", "Defesa a mais", 0, 500, 10),
                        Range("Survival", "DamageCut", "Dano cortado", 0, 90, 5, "%")),
                    With(Survive("intervalo", "LongerInvincibility", "Mais tempo sem dano",
                            "Depois de tomar dano, você fica mais tempo sem tomar outro."),
                        Range("Survival", "InvincibleSeconds", "Duração", 1, 10, 1, " s")),
                    Survive("empurrao", "NoKnockback", "Sem recuo", "Os golpes não empurram mais você."),
                    Survive("ambiente", "SafeSurroundings", "Imune ao ambiente",
                        "Lava, espinhos e armadilhas não machucam, e você não se afoga."),
                    Survive("renascer", "FastRespawn", "Renascer na hora",
                        "Você volta meio segundo depois de morrer. Não vale para Hardcore.")),
                new Section("Vida e mana",
                    Once("curaragora", "Survival", "HealNow", "Curar agora",
                        "Enche sua vida e sua mana e tira os efeitos ruins."),
                    With(Survive("vida", "MoreLife", "Vida máxima extra",
                            "Aumenta sua vida máxima enquanto estiver ligado."),
                        Range("Survival", "ExtraLife", "Vida a mais", 100, 5000, 100)),
                    With(Survive("regenerar", "Regeneration", "Regeneração de vida",
                            "Você recupera vida o tempo todo, até com veneno ou fogo."),
                        Range("Survival", "LifePerSecond", "Vida por segundo", 1, 200)),
                    Survive("curas", "PotionsWithoutWait", "Poções de cura sem espera",
                        "Tome uma atrás da outra, sem Enjoo por Poção."),
                    Survive("mana", "FreeMana", "Mana infinita", "Armas e itens mágicos não gastam mana."),
                    With(Survive("manamaxima", "MoreMana", "Mana máxima extra",
                            "Aumenta sua mana máxima. O jogo só deixa chegar a 400."),
                        Range("Survival", "ExtraMana", "Mana a mais", 20, 400, 20))),
                new Section("Bônus e efeitos",
                    With(Whole("livres", "FreeBuffs", "Bônus sem poção",
                            "Os bônus da lista ficam sempre ativos, sem gastar nada."),
                        Presets("FreeBuffs", "Listas prontas"),
                        Choose("FreeBuffs", "Buffs", "Escolher bônus")),
                    Whole("bandeiras", "AllBanners", "Todas as bandeiras",
                        "Mais dano e defesa contra todo inimigo que tem bandeira."),
                    With(Whole("bonus", "PermaBuffs", "Bônus com poções guardadas",
                            "O bônus não acaba se você tiver poções suficientes guardadas."),
                        Range("PermaBuffs", "ItemRequiredCount", "Poções necessárias", 1, 100),
                        Switch("PermaBuffs", "CumulativeTotal", "Somar montes separados"),
                        Choose("PermaBuffs", "AllowedItemBuffs", "Escolher bônus")),
                    With(Whole("pocoes", "BuffRates", "Mudar força das poções",
                            "Escolha a força de cada bônus de combate."),
                        Percent("Wrath", "Ira"), Percent("Rage", "Raiva"), Percent("Endurance", "Resistência"),
                        Percent("IceBarrier", "Barreira de Gelo"), Percent("Magic", "Poder Mágico")),
                    With(Whole("imune", "BuffImmunity", "Imune a efeitos ruins",
                            "Bloqueia os que você escolher, como Trevas e Envenenado."),
                        Presets("BuffImmunity", "Listas prontas"),
                        Choose("BuffImmunity", "Buffs", "Escolher efeitos"))),
                new Section("Visão",
                    Whole("luz", "FullBright", "Luz total", "Ilumina tudo, até as cavernas."),
                    With(Part("lanterna", "Flashlight", "OnCursor", LightParts, "Lanterna no cursor",
                            "Ilumina em volta do cursor."),
                        Range("Flashlight", "CursorStrength", "Força", 10, MostLight, 10, "%"),
                        Range("Flashlight", "CursorSize", "Tamanho", 1, MostLightSize, 1, " blocos")),
                    With(Part("lanternapersonagem", "Flashlight", "OnPlayer", LightParts, "Lanterna no personagem",
                            "Ilumina em volta de você, aonde for."),
                        Range("Flashlight", "PlayerStrength", "Força", 10, MostLight, 10, "%"),
                        Range("Flashlight", "PlayerSize", "Tamanho", 1, MostLightSize, 1, " blocos")),
                    Perk("informacoes", "Information", "Informações na tela",
                        "Mostra tudo o que o Telefone Celular mostra, sem precisar dele."),
                    Perk("escondidos", "HiddenThings", "Ver fios e blocos ocultos",
                        "Mostra os fios e os blocos com Revestimento Eco.")));
        }

        private static Tab Movement()
        {
            return new Tab("movimento", "Movimento", "forward",
                new Section("Velocidade",
                    With(Move("andar", "FasterMovement", "Movimento mais rápido",
                            "Você anda, corre, nada e cavalga mais rápido. Vagonetas não mudam."),
                        Range("Movement", "MovementSpeed", "Quantas vezes mais rápido", 1.5, 10, 0.5, "x")),
                    With(Move("voar", "FasterFlight", "Voo mais rápido",
                            "Asas, Botas Foguete, Tapete Mágico e montarias voam mais rápido."),
                        Range("Movement", "FlightSpeed", "Quantas vezes mais rápido", 1.5, 5, 0.5, "x")),
                    Whole("voo", "InfiniteFlight", "Voo infinito",
                        "Asas, Botas Foguete e Tapete Mágico não param no ar."),
                    Move("investida", "DashAnytime", "Investida sem acessório",
                        "Toque duas vezes para um lado e faça uma investida, como com o Tabi.")),
                new Section("Pulo e queda",
                    With(Move("pular", "HigherJumps", "Pulo mais alto",
                            "Segure o botão de pular para subir mais. Cair não machuca."),
                        Range("Movement", "JumpHeight", "Quantas vezes mais alto", 1.5, 10, 0.5, "x")),
                    Move("pulos", "InfiniteJumps", "Pulos infinitos",
                        "Pule no ar sem parar. Asas, foguetes e pulos extras são usados primeiro."),
                    Move("queda", "NoFallDamage", "Sem dano de queda",
                        "Você não se machuca ao cair, de qualquer altura.")),
                new Section("Blocos e líquidos",
                    With(Urgent(Move("atravessar", "PassThroughBlocks", "Atravessar blocos",
                            "Voe por dentro de tudo. Ao desligar, você vai para o espaço livre mais perto.")),
                        Range("Movement", "PassingSpeed", "Blocos por segundo", 10, 150, 10)),
                    Move("liquidos", "WalkOnLiquids", "Andar sobre líquidos",
                        "Fique em pé na água e até na lava. Aperte para baixo para entrar.")));
        }

        private static Tab Combat()
        {
            return new Tab("combate", "Combate", "sword",
                new Section("Dano",
                    With(Damage("dano", "MultiplyDamage", "Multiplicar dano",
                            "Seus golpes causam várias vezes o dano. No multiplayer, o extra sai em outro golpe."),
                        Range("DamageBoost", "DamageTimes", "Dano", 2, 100, 1, "x")),
                    Damage("critico", "AlwaysCritical", "Sempre crítico",
                        "Seus golpes viram críticos, até os de lacaios e sentinelas."),
                    Damage("defesa", "IgnoreDefense", "Ignorar defesa",
                        "A defesa dos inimigos não diminui mais o seu dano.")),
                new Section("Tiros",
                    Whole("teleguiado", "HomingBullets", "Tiros teleguiados",
                        "Balas, flechas e a maioria dos projéteis perseguem inimigos próximos."),
                    Noted(With(Shoot("multitiro", "ExtraShots", "Mais tiros por vez",
                            "Cada tiro vira vários. Muitos podem expulsar você de servidores com secure=1."),
                        Range("Shots", "ShotCount", "Tiros", 2, 10, 1, "x")), Note.Careful),
                    With(Shoot("tirorapido", "FasterShots", "Tiros mais rápidos",
                            "Os tiros voam mais rápido, pelo mesmo caminho."),
                        Range("Shots", "ShotSpeed", "Velocidade", 2, 5, 1, "x")),
                    Shoot("atravessaminimigos", "ThroughEnemies", "Tiros atravessam inimigos",
                        "O tiro segue depois de acertar. Os que explodem, grudam ou se dividem não mudam."),
                    Noted(Shoot("atravessamblocos", "ThroughBlocks", "Tiros atravessam blocos",
                        "Acerte atrás dos blocos. Perto de colmeias, pode chamar a Abelha Rainha."), Note.Careful)),
                new Section("Armas e munição",
                    With(Whole("armagrande", "BiggerWeapons", "Armas maiores",
                            "Espadas e chicotes ficam maiores e alcançam mais longe."),
                        Range("BiggerWeapons", "Size", "Tamanho", 1.5, 5, 0.5, "x")),
                    Whole("explosoes", "SafeExplosions", "Explosões sem estragos",
                        "Suas bombas, dinamites e foguetes não quebram mais os blocos."),
                    With(Whole("municao", "PermaAmmo", "Munição infinita",
                            "Com esta quantidade no mesmo espaço, a munição não acaba."),
                        Range("PermaAmmo", "RequiredCount", "Munição no espaço", 1, 9999),
                        Range("PermaAmmo", "ThrownRequiredCount", "Armas de arremesso no espaço", 1, 9999)),
                    Whole("roubo", "InfiniteLifeSteal", "Roubo de vida sem limite",
                        "Tira o limite de cura das Facas Vampiro e da armadura Espectral."),
                    With(Whole("moedas", "CoinGun", "Pistola de Moedas forte",
                            "Muda o dano das moedas. As moedas ainda são gastas."),
                        AllCoins("Damage", "Dano por moeda"), CoinsFollow()),
                    With(Whole("dardos", "DartUnNerfs", "Dardos mais fortes",
                        "Desfaz as reduções dos Dardos de Cristal, de Ichor e Amaldiçoados."), More("DartUnNerfs")),
                    Whole("areia", "SandgunTidy", "Arma de Areia sem sujeira", "Os tiros não viram blocos de areia.")),
                new Section("Lacaios e chicotes",
                    With(Whole("lacaios", "Minions", "Lacaios extras", "Aumenta quantos lacaios você pode ter."),
                        Range("Minions", "Bonus", "Quantos a mais", 1, 200)),
                    With(Whole("sentinelas", "Turrets", "Sentinelas extras",
                        "Aumenta quantas sentinelas você pode ter."), Range("Turrets", "Bonus", "Quantas a mais", 1, 200)),
                    With(Whole("acertam", "MinionLocalIFrames", "Todos os lacaios acertam",
                            "Lacaios iguais não atrapalham o dano uns dos outros."),
                        Choose("MinionLocalIFrames", "AffectedProjectiles", "Escolher lacaios e projéteis")),
                    With(Whole("chicotes", "WhipBuffStacking", "Juntar efeitos de chicotes",
                            "Mantém os efeitos de vários chicotes ao mesmo tempo."),
                        Range("WhipBuffStacking", "MaxTagEffects", "Efeitos juntos", 1, 5))));
        }

        /// <summary>
        /// The same number for the four kinds of coin.
        /// </summary>
        private static RangeOption AllCoins(string setting, string name)
        {
            var own = Coins.Select(coin => Setting("CoinGun", coin + setting)).Where(found => found != null).ToArray();

            return own.Length == 0 ? null : new RangeOption { Settings = own, Name = name, Minimum = 1, Maximum = 1000 };
        }

        private static SwitchOption CoinsFollow()
        {
            var own = Coins.Select(coin => Setting("CoinGun", coin + "EnemyTracking")).Where(found => found != null)
                .ToArray();

            return own.Length == 0 ? null : new SwitchOption { Settings = own, Name = "Moedas perseguem inimigos" };
        }

        private static Tab Items()
        {
            return new Tab("itens", "Itens", "chest",
                new Section("Pegar itens", Plugin("ItemSpawner") == null ? null : new Catalog(Catalog.Kind.Items))
                {
                    Wide = true
                },
                new Section("Usar sem gastar",
                    Whole("infinitos", "EndlessItems", "Itens infinitos",
                        "Blocos, poções, iscas, tintas e itens de arremesso não acabam ao usar."),
                    Once("completar", "EndlessItems", "FillStacks", "Completar os montes",
                        "Enche todos os montes do inventário, menos as moedas.")),
                new Section("Itens dos inimigos",
                    With(Drop("maisitens", "MoreItems", "Mais itens dos inimigos",
                            "Cada inimigo solta os itens várias vezes, com um sorteio novo em cada uma."),
                        Range("Loot", "ItemTimes", "Quantas vezes", 2, 10, 1, "x")),
                    Drop("raros", "RareItems", "Itens raros garantidos",
                        "Cada inimigo solta pelo menos um de cada item que só cairia às vezes."),
                    With(Drop("dinheiro", "MoreMoney", "Mais dinheiro dos inimigos",
                            "Multiplica as moedas que os inimigos soltam."),
                        Range("Loot", "MoneyTimes", "Quantas vezes", 2, 10, 1, "x")))
                {
                    Solo = true
                },
                new Section("Sorte e pescaria",
                    Perk("sorte", "MaximumLuck", "Sorte máxima",
                        "Itens, criaturas e peixes raros aparecem com mais frequência."),
                    With(Perk("pescar", "BetterFishing", "Pescaria melhorada",
                            "Os peixes mordem mais rápido, e o fio de pesca não quebra."),
                        Range("Perks", "FishingPower", "Poder de pescaria a mais", 10, 1000, 10),
                        Switch("Perks", "LavaFishing", "Pescar na lava")),
                    Noted(Whole("missoes", "AnglerQuests", "Pescador sem limite",
                        "Faça várias missões por dia. No multiplayer, o peixe só muda ao amanhecer."), Note.Partial)),
                new Section("Inventário",
                    Noted(Whole("bausgrandes", "BigChests", "Baús grandes",
                        "Baús achados guardam de 80 a 160 itens, conforme o tipo; os comuns, 40. Online, no servidor Zênite."), Note.Partial),
                    Whole("barralimpa", "PickupToInventory", "Barra de atalhos limpa",
                        "O que você pega do chão vai para o inventário, nunca para um espaço vazio da barra de atalhos."),
                    With(Keyed(Whole("autolixo", "AutoTrash", "Lixo automático",
                                "Itens da lista vão para o lixo ao pegar do chão, menos o monte da barra. A tecla marca o item."),
                            "AutoTrash", "MarkKey"),
                        Choose("AutoTrash", "Items", "Escolher itens"),
                        Plugin("AutoTrash") == null ? null : new ActionOption
                        {
                            Name = "Marcar no inventário",
                            Tip = "Fecha o menu e abre o inventário: clique nos itens para pôr ou tirar do lixo. Ao confirmar, " +
                                  "os marcados que estão no inventário vão para o lixo.",
                            ClosesMenu = true, Run = TrashPicker.Start
                        },
                        Confirmed(Do("Jogar fora os que já tenho",
                            "Manda para o lixo os itens da lista que estão no inventário. A barra de atalhos e os favoritos ficam.",
                            "AutoTrash", "autolixo", "agora")))),
                new Section("Criar e duplicar",
                    Whole("janelacriacao", "CraftingWindow", "Abrir janela de criação",
                        "Abre a janela de criação do jogo junto com o inventário, no lugar da lista em coluna."),
                    Whole("criar", "CreativeCrafting", "Criação livre",
                        "Cria qualquer receita sem materiais nem estação."),
                    Keyed(Whole("duplicar", "ItemReplication", "Duplicar itens",
                            "Segure a tecla e clique com o botão direito. Com Shift, completa o monte."),
                        "ItemReplication", "ReplicateKey"),
                    Keyed(Whole("guia", "PortableCraftingGuide", "Guia portátil",
                        "A tecla abre as receitas do Guia em qualquer lugar."), "PortableCraftingGuide", "ToggleKey"),
                    Whole("editados", "ItemConfig", "Usar itens editados",
                        "Aplica os atributos que você escreveu no ItemConfig.ini, na pasta do jogo.")),
                new Section("Prefixos",
                    With(Flag("prefixo", "ItemPrefix", "EnableFixedPrefixes", "Sempre o melhor prefixo",
                        "Os itens não sorteiam mais o prefixo."), AccessoryPrefix(),
                        Choose("ItemPrefix", "FixedAccessoryPrefix", "Outro prefixo para acessórios")),
                    Whole("ioios", "LegendaryYoyos", "Ioiôs lendários",
                        "Qualquer ioiô pode ganhar o Lendário do Terrariano."),
                    Whole("recuo", "GunsMinimumKnockback", "Recuo em armas de fogo",
                        "Permite prefixos como Surreal em todas."),
                    Whole("lixo", "TrashRemovesPrefix", "Lixo tira o prefixo",
                        "Coloque no lixo e pegue de volta para tirar o prefixo."),
                    Buttons(Plugin("ItemPrefix") == null ? null : new ActionOption
                    {
                        Name = "Mudar prefixo do item na mão", Opens = Page.Prefixes,
                        Tip = "Segure o item antes de abrir o menu."
                    })),
                new Section("Lojas",
                    Whole("driade", "DryadSeeds", "Dríade com todas as sementes",
                        "Vende uma semente de cada erva. Para comprar mais, abra a loja de novo."),
                    Whole("comerciante", "ShopSellsScalingPotions", "Poções do Comerciante",
                        "Ele vende poções melhores conforme sua vida e mana aumentam."),
                    Whole("felizes", "HappyResidents", "Melhor preço nas lojas",
                        "Todo morador cobra o menor preço que a felicidade permite.")));
        }

        /// <summary>
        /// The recipe book, which takes the whole page.
        /// </summary>
        private static Tab Recipes()
        {
            return Plugin("RecipeBook") == null ? null : new Tab(RecipeView.TabId, "Guia", "book", GuideView.Instance);
        }

        private static ChoiceOption AccessoryPrefix()
        {
            var own = Setting("ItemPrefix", "FixedAccessoryPrefix");
            if (own == null) return null;

            var ids = new[] { PrefixID.Warding, PrefixID.Menacing, PrefixID.Violent, PrefixID.Arcane }
                .Select(id => Convert.ToString(id)).ToArray();
            var names = IdDomain.For(typeof(PrefixID));

            return new ChoiceOption
            {
                Name = "Acessórios",
                Labels = ids.Select(id => names.Find(id) == null ? id : names.Find(id).Display).ToArray(),
                Get = () => Array.IndexOf(ids, own.Serialize()),
                Set = index => own.SetFrom(ids[index])
            };
        }

        private static Tab Building()
        {
            const string risky = "Desligue em servidores com secure=1, que podem expulsar você.";

            return new Tab("construir", "Construir", "pick",
                new Section("Áreas inteiras",
                    Marking("construirfacil", AreaWork.Build, "Construir fácil",
                        "Marque uma área, mesmo longe, e construa com o bloco ou a parede da mão.")
#if !LIGHT
                    , FullOnly(Marking("quebrarfacil", AreaWork.Break, "Quebrar fácil",
                        "Marque uma área e quebre tudo. Os itens vão para o seu inventário."))
#endif
                    ),
                new Section("Velocidade",
                    Part("minerar", "UseTime", "MaxPickSpeed", BuildingParts, "Quebrar instantâneo",
                        "Picaretas, machados e martelos quebram com um golpe o que já podiam quebrar."),
                    Noted(Part("blocos", "UseTime", "MaxTileSpeed", BuildingParts, "Blocos instantâneos", risky),
                        Note.Careful),
                    Noted(Part("paredes", "UseTime", "MaxWallSpeed", BuildingParts, "Paredes instantâneas", risky),
                        Note.Careful)),
                new Section("Alcance",
                    With(Part("alcance", "UseTime", "EnableBonusBlockReach", BuildingParts, "Alcance para construir",
                            "Quebre, construa, abra baús e fale com moradores de longe."),
                        Range("UseTime", "BonusBlockReach", "Blocos a mais", 1, MostReach)),
                    With(Part("puxar", "UseTime", "EnableBonusItemPickupRange", BuildingParts, "Puxar itens de longe",
                            "Os itens do chão vêm até você."),
#if LIGHT
                        Range("UseTime", "BonusItemPickupRange", "Blocos a mais", 1, MostPickup, 1, "", 1 / 16.0))),
#else
                        Range("UseTime", "BonusItemPickupRange", "Blocos a mais", 1, 200, 1, "", 1 / 16.0))),
#endif
                new Section("Mineração",
                    With(Whole("veio", "VeinMiner", "Minerar o veio inteiro",
                            "Quebre um bloco e o resto do veio vai junto."),
                        Range("VeinMiner", "MaxBlocks", "Máximo de blocos", 10, MostVein, 10),
                        Switch("VeinMiner", "RangeLimit", "Só até o meu alcance"),
                        Switch("VeinMiner", "RequireMana", "Gastar mana"),
                        Choose("VeinMiner", "Tiles", "Escolher blocos"))),
                Protection(),
                new Section("Todos os itens",

                    Noted(With(Part("rapido", "UseTime", "FasterItems", BuildingParts, "Velocidade máxima",
                            "Acelera armas, ferramentas e blocos. Pode expulsar você de servidores com secure=1."),
                        Range("UseTime", "ItemSpeed", "Velocidade", 2, 10, 1, "x")), Note.Careful),
                    Make("automatico", null, "Uso automático",
                        "Segure o botão para continuar usando qualquer arma. É a opção Dispara automático do jogo.",
                        () => Main.SettingsEnabled_AutoReuseAllItems, on =>
                        {
                            Main.SettingsEnabled_AutoReuseAllItems = on;
                            Main.SaveSettings();
                        })));
        }

        /// <summary>
        /// The base's protection: building mode and marking blocks, in the menu. With the team, the Modo Zênite keeps
        /// everyone's the same.
        /// </summary>
        private static Section Protection()
        {
            var guard = Plugin("BaseGuard");
            if (guard == null) return new Section("Proteção da base");

            return new Section("Proteção da base",
                Keyed(Make("modoobra", guard, "Modo obra",
                    "Ligado, os blocos protegidos podem quebrar. Desligado, nada neles quebra.",
                    () => Guard.BuildMode, on => Guard.BuildMode = on), "BaseGuard", "BuildKey"),
                Buttons(
                    new ActionOption
                    {
                        Name = "Marcar blocos",
                        Label = () => Guard.Count == 0
                            ? "Marcar blocos"
                            : "Marcar blocos (" + (Guard.Count == 1 ? "1 área" : Guard.Count + " áreas") + ")",
                        Tip = "Fecha o menu. Arraste com o botão esquerdo para proteger uma área, ou clique num bloco. " +
                              "O botão direito tira. Esc termina.",
                        ClosesMenu = true, Run = GuardPicker.Start
                    },
                    new ActionOption
                    {
                        Name = "Tirar toda a proteção", Tip = "Tira a proteção de todos os blocos deste mundo.",
                        Confirm = true, Shown = () => Guard.Count > 0, Run = Guard.Clear, Done = "Proteção tirada"
                    }));
        }

        private static Tab World()
        {
            var meteor = Setting("Events", "Meteor") == null ? null : new ActionOption
            {
                Name = "Derrubar meteorito", Tip = "Não dá para desfazer.", Solo = true, Confirm = true,
                Run = () => Press(Plugin("Events"), "Meteor")
            };

            // Not through the key, which leaves a server alone.
            var rain = Plugin("Weather") == null ? null : Make("chuva", Plugin("Weather"), "Chuva",
                "Começa ou para a chuva. No multiplayer, muda para todos, se o servidor deixar.", () => Main.raining,
                on =>
                {
                    if (Main.raining != on) Command("Weather", "chuva");
                });
            var slimes = Happening("geleias", "Weather", "ToggleSlimeRain", "Chuva de Geleias",
                "No multiplayer, só dá para pedir para começar.", () => Main.slimeRain);

            if (slimes != null)
                slimes.Blocker = () => Main.netMode != 0 && !ServerLink.Active && Main.slimeRain ? "Só o servidor pode parar." : null;

            return new Tab("mundo", "Mundo", "moon",
                new Section("Hora do dia", Buttons(
                        Time("Amanhecer", "4h30", "dawn"), Time("Meio-dia", "12h", "noon"),
                        Time("Entardecer", "19h30", "dusk"), Time("Meia-noite", "0h", "midnight")),
                    HostRule("parartempo", "StopTime", "Parar o tempo", "O relógio para. No multiplayer, só se você for o host."),
                    With(HostRule("ritmo", "ChangeTimeSpeed", "Velocidade do tempo",
                            "Dias e noites mais rápidos ou lentos. No multiplayer, só acelera, e só para o host."),
                        Range("WorldControl", "TimeSpeed", "Velocidade", 0.5, 24, 0.5, "x")),
                    Noted(Once("fasedalua", "WorldActions", "MoonPhase", "Mudar a fase da Lua",
                        "Passa para a próxima fase e mostra qual é."), Note.Solo)),
                new Section("Clima e datas",
                    Keyed(Quiet(rain), "Weather", "ToggleRain"),
                    Noted(Keyed(Quiet(slimes), "Weather", "ToggleSlimeRain"), Note.Partial),
                    Noted(Part("natal", "Season", "Xmas", SeasonParts, "Natal",
                        "Ativa o Natal. No multiplayer, só muda a decoração."), Note.Partial),
                    Noted(Part("halloween", "Season", "Halloween", SeasonParts, "Halloween",
                        "Ativa o Halloween. No multiplayer, só muda a decoração."), Note.Partial)),
                new Section("Eventos",
                    Tiles(
                        Event("lua", "BloodMoon", "Lua de Sangue", () => Main.bloodMoon),
                        Event("eclipse", "SolarEclipse", "Eclipse", () => Main.eclipse),
                        Invasion("goblins", "GoblinArmy", "Exército Goblin", InvasionID.GoblinArmy),
                        Invasion("legiao", "FrostLegion", "Legião Congelada", InvasionID.SnowLegion),
                        Invasion("piratas", "PirateInvasion", "Invasão Pirata", InvasionID.PirateInvasion),
                        Invasion("marte", "MartianMadness", "Loucura de Marte", InvasionID.MartianMadness),
                        Event("abobora", "PumpkinMoon", "Lua de Abóbora", () => Main.pumpkinMoon, NightOnly),
                        Event("congelada", "FrostMoon", "Lua Congelada", () => Main.snowMoon, NightOnly),
                        Noted(Event("pilares", "LunarApocalypse", "Eventos Lunares",
                                () => Terraria.NPC.LunarApocalypseIsUp && !MoonLordIsComing(),
                                () => MoonLordIsComing() ? "O Senhor da Lua já está vindo." : null),
                            Note.Solo),
                        Event("senhor", "MoonLord", "Senhor da Lua", MoonLordIsComing,
                            () => Terraria.NPC.LunarApocalypseIsUp ? "Pare os Eventos Lunares primeiro." : null)),
                    Buttons(meteor)),
                new Section("Mais eventos",
                    Noted(Special("festa", "Party", "Festa",
                        "Começa ou para uma festa. No multiplayer, é um pedido ao servidor.",
                        () => BirthdayParty.PartyIsUp), Note.Partial),
                    Special("lanternas", "Lanterns", "Noite das Lanternas",
                        "Aumenta sua sorte. Só começa à noite e acaba ao amanhecer.",
                        () => LanternNight.LanternsUp, NightOnly),
                    Special("tempestade", "Sandstorms", "Tempestade de Areia",
                        "Começa ou para a tempestade no deserto, com vento forte.", () => Sandstorm.Happening),
                    Special("estrelas", "Stars", "Chuva de estrelas",
                        "Caem muito mais Estrelas Cadentes até o fim da noite.", StarsAreFalling,
                        () => Main.remixWorld ? null : NightOnly())),
                new Section("Moradores",
                    Noted(Whole("imortais", "Townsfolk", "Moradores imortais",
                        "Moradores, quem espera resgate e o Cristal de Eternia não perdem vida."), Note.Solo),
                    Rule("chegam", "FasterResidents", "Moradores chegam rápido",
                        "De dia, quem falta chega em segundos, se houver casa. Vale para quem morreu."),
                    Noted(Once("trazer", "WorldActions", "BringResidents", "Trazer moradores",
                        "Traz todos até você. À noite, eles voltam para casa."), Note.Solo),
                    Noted(Once("caixeiro", "WorldActions", "CallMerchant", "Chamar Caixeiro-viajante",
                        "Chega perto de um morador. Só vem de dia, antes das 18h."), Note.Solo),
                    Noted(Once("produtos", "WorldActions", "NewGoods", "Trocar produtos do Caixeiro",
                        "Sorteia outros, só para você. Abra a loja dele de novo."), Note.Partial)),
                new Section("Natureza",
                    HostRule("infeccao", "StopInfection", "Parar a infecção",
                        "A Corrupção, o Carmim e o Sagrado não se espalham. No multiplayer, só para o host."),
                    With(Rule("plantas", "FasterGrowth", "Plantas crescem rápido",
                            "Acelera plantas, árvores e ervas, sem acelerar a infecção."),
                        Range("WorldControl", "GrowthSpeed", "Velocidade", 2, 24, 1, "x"))),
                new Section("Extras",
                    Noted(Whole("relogios", "InfiniteSundial", "Relógios sem espera",
                        "Use os Relógios Solar e Lunar Encantados quantas vezes quiser."), Note.Solo),
                    Noted(Whole("jornada", "JourneyModeUnlocked", "Menu do modo Jornada",
                        "Libera o menu em qualquer mundo. Ao desligar, tempo, chuva e vento voltam ao normal."), Note.Careful),
                    Noted(Once("limpar", "WorldActions", "ClearItems", "Limpar itens do chão",
                        "Apaga os itens caídos, menos as Bolsas do Tesouro. Pede para confirmar."), Note.Partial)));
        }

        /// <summary>
        /// Whether there are as many falling stars as the menu brings, which is more than any night has by itself.
        /// </summary>
        private static bool StarsAreFalling()
        {
            return Star.starfallBoost >= 20f && (!Main.dayTime || Main.remixWorld);
        }

        private static string NightOnly()
        {
            return Main.dayTime ? "Só dá para começar à noite." : null;
        }

        private static bool MoonLordIsComing()
        {
            return Terraria.NPC.MoonLordCountdown > 0 || Terraria.NPC.AnyNPCs(NPCID.MoonLordCore);
        }

        private static Tab Enemies()
        {
            var limit = Setting("NPC", "SpawnLimit");
            var summon = Plugin("NPC") == null ? null : new Catalog(Catalog.Kind.Npcs);
            var stop = limit == null ? null : Happening("parar", "NPC", "Toggle", "Sem inimigos",
                "Para o surgimento e remove os que já apareceram, menos os moradores.", () => limit.Serialize() == "0");

            return new Tab("inimigos", "Inimigos", "skull",
                new Section("Matar",
                    Urgent(Part("hitkill", "EnemyLife", "OneHit", KillingParts, "Hit kill",
                        "Tudo que você, seus lacaios ou sentinelas acertarem morre na hora.")),
                    Noted(With(Part("aura", "EnemyLife", "DeathAura", KillingParts, "Aura da morte",
                            "Mata quem chegar perto, até chefes. A Parede de Carne inicia o Modo Difícil."),
                        Range("EnemyLife", "AuraRadius", "Alcance da aura", 5, 150, 5, " blocos")), Note.Careful),
                    Switch("EnemyLife", "SpareBosses", "Poupar chefes do hit kill, da aura e dos botões"),
                    Once("matar", "EnemyLife", "KillKey", "Matar todos em volta",
                        "Mata os inimigos em volta. Animais e moradores ficam de fora."),
                    Once("enfraquecer", "EnemyLife", "WeakenKey", "Deixar com 1 de vida",
                        "Deixa os inimigos em volta com só 1 de vida."),
                    Range("EnemyLife", "KeyRadius", "Alcance dos dois botões", 5, 150, 5, " blocos")),
                new Section("Força dos inimigos",
                    With(Noted(Whole("vidainimigos", "EnemyMaxLife", "Vida dos inimigos",
                            "Muda a vida dos inimigos, até dos que já apareceram."), Note.Solo),
                        Range("EnemyMaxLife", "CommonLife", "Inimigos comuns", 10, 1000, 10, "%"),
                        Range("EnemyMaxLife", "BossLife", "Chefes", 10, 1000, 10, "%")),
                    With(Noted(Whole("lentos", "SlowEnemies", "Inimigos em câmera lenta",
                            "Deixa os inimigos mais lentos. Em 0%, eles quase param."), Note.Solo),
                        Range("SlowEnemies", "Speed", "Velocidade", 0, 90, 10, "%")),
                    With(Rule("dificuldade", "ChangeDifficulty", "Mudar a dificuldade",
                            "Vale na hora para quase tudo, até para o dinheiro perdido ao morrer. O mundo salvo " +
                            "não muda."),
                        Choice("WorldControl", "Difficulty", "Dificuldade")))
                {
                    Solo = true
                },
                new Section("Quantidade",
                    Noted(Keyed(stop, "NPC", "Toggle"), Note.Solo),
                    Solo(Range("NPC", "SpawnRate", "Taxa de surgimento", 0, 1000, 10, "%")),
                    Solo(Range("NPC", "SpawnLimit", "Limite de inimigos", 0, 150))) { Solo = true },
                new Section("Invocar", summon)
                {
                    Solo = true,
                    SoloNow = () => summon == null || summon.OnlyInSolo,
                    Wide = true
                });
        }

        private static Tab Bosses()
        {
            var owner = Plugin("SummonBosses");
            var list = owner as IBossList;

            var sections = list == null ? new List<Section>() : list.Cards.GroupBy(boss => boss.Group)
                .Select(group => new Section(group.Key, group.Select(boss => Boss(owner, boss)).ToArray<object>()))
                .ToList();

            if (list != null)
            {
                sections.Insert(0, new Section("Em andamento", Buttons(new ActionOption
                {
                    Name = "Cancelar", Tip = "Para a busca, a viagem ou a espera pelo chefe.", Run = list.Cancel,
                    Blocker = () => list.IsBusy ? null : "Não tem nada em andamento."
                })));
            }

            sections.Add(new Section("Durante a luta",
                Noted(Once("tirarchefes", "SummonBosses", "SendAway", "Tirar os chefes",
                    "Tira todos os chefes do mundo, sem soltar itens e sem contar como vitória."), Note.Solo)));

            return new Tab("chefes", "Chefes", "crown", sections.ToArray());
        }

        private static Card Boss(PluginBase owner, BossCard boss)
        {
            var feature = Make("chefe." + boss.Id, owner, boss.Name, boss.About, () => false, on => { });

            feature.Once = boss.Summon;
            feature.UseLabel = "Invocar";
            feature.Blocker = boss.CannotSummon;

            // Some of them ask a server to make it night for everyone, which a key could do by accident.
            feature.NoKey = true;

            return new Card
            {
                Feature = feature,
                Picture = boss.Picture,
                State = () => boss.IsBeaten() ? "derrotado" : null,
                Other = new ActionOption
                {
                    Name = "Ir até o lugar", Run = boss.Go, Blocker = boss.CannotGo,
                    Tip = "Leva você para lá com o horário certo, mas não invoca."
                }
            };
        }

        private static Tab Places()
        {
            return new Tab("viagem", "Viagem", "gate",
                new Section("Ir para", Buttons(
                    Travel("Início do mundo", "Vai para onde personagens novos aparecem.", "spawn"),
                    Travel("Onde morri", "Vai para o lugar da sua última morte.", "death"),
                    Travel("Calabouço", "Vai para a entrada do Calabouço.", "dungeon"),
                    Travel("Bulbo da Plantera", "Procura só na parte explorada do mapa.", "plantera"),
                    Travel("Planta Estranha", "Procura só na parte explorada do mapa.", "strangeplant"))),
                new Section("Teletransporte",
                    Keyed(Flag("cursor", "Teleport", "CursorAndMap", "Ir até o cursor",
                        "Aperte a tecla. No mapa em tela cheia, use o botão direito."), "Teleport", "TeleportKey"),
                    Noted(Keyed(Whole("mapa", "Reveal", "Revelar o mapa",
                        "Abra o mapa em tela cheia e aperte a tecla."), "Reveal", "RevealKey"), Note.Partial),
                    Noted(With(Whole("localizar", "MapFinder", "Localizar no mapa",
#if LIGHT
                            "Mostra no mapa o ícone de minérios, gemas, baús e mais, com a distância até você."),
#else
                            legitBuild
                                ? "Mostra no mapa o ícone de minérios, gemas, baús e mais, com a distância até você."
                                : "Mostra no mapa o ícone de minérios, gemas, baús e mais. Clique com o direito para ir."),
#endif

                        Presets("MapFinder", "O que mostrar"),
                        Choose("MapFinder", "Targets", "Escolher um por um"),
                        Range("MapFinder", "MaxIcons", "Máximo de ícones no mapa", 50, 500, 50)), Note.Partial),
                    Whole("posicao", "SavePosition", "Voltar onde saí",
                        "Ao entrar de novo no mundo, você aparece onde estava.")),
                new Section("Telefone Celular",
                    Noted(With(Whole("celular", "EnhancedCellPhone", "Mais destinos no Celular",
                            "Segure o Telefone Celular e use o botão direito para trocar."),
                        Choice("EnhancedCellPhone", "Mode", "Destino")), Note.Partial)));
        }

        #region Time

        /// <summary>
        /// How many players the list of whom to go to has room for.
        /// </summary>
        private const int MostPlayers = 16;

        /// <summary>
        /// The Modo Zênite and getting about with the others: the room of the world, what is followed in it, going to
        /// someone, and back to where you died.
        /// </summary>
        private static Tab Team()
        {
            var sections = new List<Section>();

            if (Plugin("TeamMode") != null)
            {
                sections.Add(new Section("Modo Zênite",
                    With(Quiet(Flag("modozenite", "TeamMode", "Active", "Modo Zênite",
                            "Entra na sala deste mundo. O que você segue fica igual para todos, na hora, solo ou online.")),
                        Switch("TeamMode", "FollowProtection", "Seguir a proteção da base"),
                        Switch("TeamMode", "FollowChests", "Seguir os baús da Pilha Rápida"),
                        Switch("TeamMode", "FollowTrash", "Seguir a lista do Lixo automático")),
                    new Notice { Lines = RoomLines }));
            }

            if (Plugin("Allies") != null)
            {
                var people = new List<ActionOption>();
                for (var i = 0; i < MostPlayers; i++)
                {
                    var index = i;
                    people.Add(new ActionOption
                    {
                        Name = "Ir até um jogador",
                        Label = () =>
                        {
                            var other = PlayerAt(index);
                            return other == null ? "" : "Ir até " + other.name;
                        },
                        Tip = "Vai até essa pessoa, como a Poção do Buraco de Minhoca.",
                        Shown = () => PlayerAt(index) != null,
                        Blocker = () => CannotGoTo(PlayerAt(index)),
                        ClosesMenu = true,
                        Run = () =>
                        {
                            var other = PlayerAt(index);
                            if (other != null) Command("Allies", "aliado", "#" + other.whoAmI);
                        }
                    });
                }

                sections.Add(new Section("Ir até alguém",
                    new Notice { Lines = PeopleLines },
                    Buttons(people.ToArray()),
                    Buttons(
                        Ally(Do("Ir até o próximo", "Cada clique vai para outra pessoa do seu time.", "Allies", "aliado")),
                        new ActionOption
                        {
                            Name = "Voltar onde morri",
                            Tip = "Vai para perto do lugar da sua última morte, fora de lava e de blocos.",
                            Blocker = () => Main.LocalPlayer.showLastDeath ? null : "Você ainda não morreu desde que entrou.",
                            ClosesMenu = true, Run = () => Command("Allies", "morte")
                        })));
            }

            return sections.Count == 0 ? null : new Tab("time", "Time", "team", sections.ToArray());
        }

        private static List<NoticeLine> RoomLines()
        {
            var lines = new List<NoticeLine> { new NoticeLine { Text = TeamSync.Status, Dim = true } };
            if (!TeamSync.Connected) return lines;

            foreach (var member in TeamSync.Members)
                lines.Add(new NoticeLine
                {
                    Text = member.Name + "   " + Edition.Display(member.Edition) + " " + member.Version, Dot = TeamColour(member.Team)
                });

            return lines;
        }

        private static List<NoticeLine> PeopleLines()
        {
            if (Main.netMode != 1)
                return new List<NoticeLine> { new NoticeLine { Text = "Só no multiplayer.", Dim = true } };

            if (PlayerAt(0) == null)
                return new List<NoticeLine> { new NoticeLine { Text = "Ninguém mais está no mundo agora.", Dim = true } };
#if LIGHT
            return new List<NoticeLine>
            {
                new NoticeLine { Text = "Só dá para ir até quem está no seu time: escolha a bandeira no inventário.", Dim = true }
            };
#else
            if (!Edition.Legit) return new List<NoticeLine>();

            return new List<NoticeLine>
            {
                new NoticeLine { Text = "Só dá para ir até quem está no seu time: escolha a bandeira no inventário.", Dim = true }
            };
#endif
        }

        private static Microsoft.Xna.Framework.Color TeamColour(int team)
        {
            return team > 0 && team < Main.teamColor.Length ? Main.teamColor[team] : new Microsoft.Xna.Framework.Color(150, 150, 160);
        }

        /// <summary>
        /// The other players in the world, in the order they joined.
        /// </summary>
        private static Player PlayerAt(int index)
        {
            if (Main.netMode != 1) return null;

            var seen = 0;
            for (var i = 0; i < Main.maxPlayers; i++)
            {
                var other = Main.player[i];
                if (i == Main.myPlayer || other == null || !other.active) continue;
                if (seen++ == index) return other;
            }

            return null;
        }

        /// <summary>
        /// The same rule as the plugin's, which this file cannot reach directly.
        /// </summary>
        private static string CannotGoTo(Player other)
        {
            if (other == null) return "Saiu do mundo.";
            if (other.dead || other.ghost) return other.name + " está morto agora.";
            if (Main.LocalPlayer.dead) return "Espere renascer.";
            if (Edition.Legit && (Main.LocalPlayer.team == 0 || other.team != Main.LocalPlayer.team))
                return "Só alguém do seu time. Escolha a bandeira do time de " + other.name + " no inventário.";
            return null;
        }

        #endregion

        private static Tab Settings()
        {
            return new Tab("ajustes", "Ajustes", "sliders",
                new Section("Ações úteis", Buttons(
                    NeedsKeys(Useful("AutoRecall", "Voltar para casa", true)),
                    Useful("QuickBuffFavoritedOnly", "Bônus favoritos"),
                    Useful("StackToNearbyChests", "Pilha Rápida nos baús"),
                    Useful("SwapArmorVanity", "Armadura decorativa"),
                    Useful("SwapArmorInventory", "Armadura guardada"),
                    Useful("SwapAccessoryVanityAll", "Trocar os acessórios"),
                    Useful("SwapHotbar", "Trocar a barra de itens"),
                    Useful("CycleAmmo", "Trocar a munição"),
                    Useful("RulerHotkey", "Régua"),
                    Useful("ToggleAutoPause", "Pausa automática"),
                    Useful("SwitchFrameSkipMode", "Mudar o Frame Skip"),
                    Plugin("HelpfulHotkeys") == null ? null : More("HelpfulHotkeys"))),
                new Section("Perfis",
                    new ChoiceOption
                    {
                        Labels = Profiles.Names, Get = () => Profiles.Current, Set = Profiles.Switch
                    },
                    Buttons(new ActionOption
                        {
                            Name = "Salvar neste perfil", Run = Profiles.Save, Done = "Perfil salvo",
                            Tip = "Guarda tudo que está ligado e os ajustes, menos as teclas e os eventos do mundo."
                        },
                        new ActionOption
                        {
                            Name = "Teclas e atalhos", Opens = Page.Keys,
                            Tip = "As teclas que não aparecem ao lado das funções."
                        })),
                new Section("Cor do menu",
                    new ChoiceOption
                    {
                        Labels = Theme.All.Select(theme => theme.Name).ToArray(),
                        Get = () => Array.IndexOf(Theme.All, Theme.Now), Set = index => Theme.Use(Theme.All[index])
                    }),
                new Section("Criaturas e relíquias",
                    With(Whole("criaturas", "ZeniteCreatures", "Criaturas Zênite",
                            "30 criaturas novas nos biomas, cada uma com seu jeito de lutar e uma relíquia para deixar."),
                        Range("ZeniteCreatures", "SpawnRate", "Frequência", 0, 300, 10, "%"))),
                new Section("Menu e jogo",
                    With(Quiet(Make("lista", null, "Mostrar o que está ligado", "Mostra a lista no canto da tela.",
                            () => Hud.Visible, on => Hud.Visible = on)),
                        new ChoiceOption
                        {
                            Name = "Lado da tela", Labels = new[] { "Direita", "Esquerda" },
                            Get = () => Hud.OnLeft ? 1 : 0, Set = index => Hud.OnLeft = index == 1
                        }),
                    Quiet(Whole("uteis", "HelpfulHotkeys", "Teclas das ações úteis",
                        "Desligue se elas atrapalharem. O botão Voltar para casa precisa delas ligadas.")),
                    Quiet(WorldKeys()),
#if !LIGHT
                    FullOnly(Quiet(Whole("abertura", "FastSplash", "Abertura rápida",
                        "Pula quase toda a tela inicial da Re-Logic."))),
#endif
                    Quiet(Whole("telainicial", "TitleScreen", "Tela inicial Zênite",
                        "A tela inicial do Terraria Zênite: logo, botões, Continuar e novidades. Desligada, volta a do jogo.")),
                    Quiet(Whole("telasjogo", "GameScreens", "Telas do jogo Zênite",
                        "HUD, inventário, mapa e configurações com o visual do Zênite. Desligada, voltam as do jogo.")),
                    Quiet(Screen("telahud", "Hud", "HUD Zênite", "Vida, mana e buffs num cartão, barra rápida embaixo e minimapa com bioma e hora.")),
                    Quiet(Screen("telainventario", "Inventario", "Inventário Zênite", "Equipamento, mochila, criação e baú lado a lado.")),
                    Quiet(Screen("telamapa", "Mapa", "Mapa Zênite", "Mapa em tela cheia com jogadores, moradores e marcadores.")),
                    Quiet(Screen("telaopcoes", "Opcoes", "Configurações Zênite", "As configurações do jogo em categorias, com busca.")),
                    Quiet(Screen("telamenu", "Menu", "Menu principal Zênite", "Tela inicial, personagens, mundos e configurações no visual 2.0.")),
                    Quiet(Whole("criarmundo", "WorldCreator", "Tela de criar mundo",
                        "Mais tamanhos, dificuldades, infecções e seeds na tela de criar mundo do jogo.")),
                    Quiet(Whole("comandos", "SlashCommandPrivacy", "Comandos fora do chat",
                        "Um comando digitado errado não aparece para todo mundo."))));
        }

        /// <summary>
        /// One of the Zênite's game screens, each of which can go back to the game's own.
        /// </summary>
        private static Feature Screen(string id, string key, string name, string about)
        {
            var owner = Plugin("GameScreens");
            if (owner == null) return null;

            return Make(id, null, name, about, () => Game.GameScreensSettings.Stored(key), on => Game.GameScreensSettings.Write(key, on));
        }

        /// <summary>
        /// The keys for the time of day and for events, most of which are on the number pad and easy to hit by
        /// accident.
        /// </summary>
        private static Feature WorldKeys()
        {
            var owners = new[] { Plugin("Time"), Plugin("Events") }.Where(owner => owner != null).ToArray();
            if (owners.Length == 0) return null;

            return Make("teclasmundo", null, "Teclas de hora e eventos",
                "Desligue para não começar um evento sem querer. Os botões continuam funcionando.",
                () => owners.Any(owner => owner.Enabled), on =>
                {
                    foreach (var owner in owners) owner.Enabled = on;
                });
        }

        #endregion
    }
}
