using System;
using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;
using PluginLoader;
using Terraria.ID;
#if !LIGHT
using TranscendPlugins.Shared.Finding;
#endif

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// The values a content id class such as <c>TileID</c> or <c>BuffID</c> declares, ready to be offered as a list
    /// to pick from. Built once per id class, since reflecting over <c>ItemID</c> turns up several thousand of them.
    /// </summary>
    public class IdDomain
    {
        public class Entry
        {
            public int Id;

            /// <summary>
            /// The name of the constant, which is what a collection of strings stores.
            /// </summary>
            public string Constant;

            /// <summary>
            /// The name the game itself uses, where there is one, so that the list reads the way the item does in
            /// game rather than the way it is spelled in the source.
            /// </summary>
            public string Display;

            /// <summary>
            /// What to show at the end of the row instead of the id, or null for the id.
            /// </summary>
            public string Detail;

            /// <summary>
            /// Both names without capitals or accents, for searching by either.
            /// </summary>
            public string Search;

            /// <summary>
            /// What this entry looks like in Plugins.ini.
            /// </summary>
            public string KeyFor(bool byName)
            {
                return byName ? Constant : Id.ToString();
            }
        }

        private static readonly Dictionary<Type, IdDomain> cache = new Dictionary<Type, IdDomain>();

        public Type IdClass { get; private set; }
        public List<Entry> Entries { get; private set; }

        private readonly Dictionary<string, Entry> byKeyAsName = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<int, Entry> byId = new Dictionary<int, Entry>();

        public static IdDomain For(Type idClass)
        {
            if (idClass == null) return null;

            IdDomain domain;
            if (!cache.TryGetValue(idClass, out domain))
            {
                domain = new IdDomain(idClass);
                cache[idClass] = domain;
            }

            return domain;
        }

        private IdDomain(Type idClass)
        {
            IdClass = idClass;
            Entries = new List<Entry>();

            foreach (var field in idClass.GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (!IsIdField(field)) continue;

                // Not a piece of content, just how many there are.
                if (field.Name == "Count") continue;

                var id = Convert.ToInt32(field.GetValue(null));
                if (id < 0 || byId.ContainsKey(id)) continue;

                var entry = new Entry
                {
                    Id = id,
                    Constant = field.Name,
                    Display = DisplayName(idClass, id, field.Name)
                };

#if !LIGHT
                // The id means nothing to the player here, and the group does. It can be searched for as well.
                var target = idClass == typeof(MapTargetID) ? MapTargets.Find(id) : null;
                if (target != null) entry.Detail = target.Group;

#endif
                entry.Search = PtBr.Fold(entry.Display + " " + entry.Constant + " " + entry.Detail);

                Entries.Add(entry);
                byId[id] = entry;
                if (!byKeyAsName.ContainsKey(entry.Constant)) byKeyAsName[entry.Constant] = entry;
            }

            Entries.Sort((left, right) =>
            {
                var leftIsName = char.IsLetterOrDigit(left.Display[0]);
                var rightIsName = char.IsLetterOrDigit(right.Display[0]);

                if (leftIsName != rightIsName) return leftIsName ? -1 : 1;

                return string.Compare(left.Display, right.Display, StringComparison.CurrentCultureIgnoreCase);
            });

#if !LIGHT
            // These keep the order of their table, which has them in groups and each ore next to its alternative.
            if (idClass == typeof(MapTargetID))
                Entries.Sort((left, right) => OrderOf(left).CompareTo(OrderOf(right)));
#endif
        }
#if !LIGHT

        private static int OrderOf(Entry entry)
        {
            return MapTargets.All.FindIndex(target => target.Id == entry.Id);
        }
#endif

        /// <summary>
        /// Whether a field holds a content id. The id classes do not agree on a width: <c>ItemID</c> uses int,
        /// <c>NPCID</c> short, and <c>TileID</c> and <c>WallID</c> ushort.
        /// </summary>
        private static bool IsIdField(FieldInfo field)
        {
            var type = field.FieldType;
            return type == typeof(int) || type == typeof(uint)
                || type == typeof(short) || type == typeof(ushort)
                || type == typeof(sbyte) || type == typeof(byte);
        }

        /// <summary>
        /// Finds the entry a value written in Plugins.ini stands for, whether that is an id or a constant name.
        /// Returns null for a value the id class does not declare, which is left in the setting untouched so that
        /// opening the picker can never quietly drop something.
        /// </summary>
        public Entry Find(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;

            int id;
            if (int.TryParse(key, out id))
            {
                Entry byNumber;
                return byId.TryGetValue(id, out byNumber) ? byNumber : null;
            }

            Entry byName;
            return byKeyAsName.TryGetValue(key, out byName) ? byName : null;
        }

        /// <summary>
        /// The entry for an id, or null for one the id class does not declare.
        /// </summary>
        public Entry ById(int id)
        {
            Entry entry;
            return byId.TryGetValue(id, out entry) ? entry : null;
        }

        private static Dictionary<int, string> tileNames;

        /// <summary>
        /// What to call each tile. The game only names the things that can be held, so a tile goes by the name of
        /// the item that places it.
        /// </summary>
        private static Dictionary<int, string> TileNames
        {
            get
            {
                if (tileNames != null) return tileNames;

                tileNames = new Dictionary<int, string>();

                foreach (var item in ContentSamples.ItemsByType.Values)
                {
                    if (item.createTile < 0 || item.placeStyle != 0 || string.IsNullOrEmpty(item.Name)) continue;
                    if (!tileNames.ContainsKey(item.createTile)) tileNames[item.createTile] = item.Name;
                }

                return tileNames;
            }
        }

        private static string DisplayName(Type idClass, int id, string constant)
        {
            try
            {
                if (idClass == typeof(ItemID))
                {
                    var name = Lang.GetItemNameValue(id);
                    if (!string.IsNullOrEmpty(name)) return name;
                }
                else if (idClass == typeof(BuffID))
                {
                    var name = Lang.GetBuffName(id);
                    if (!string.IsNullOrEmpty(name)) return name;
                }
                else if (idClass == typeof(NPCID))
                {
                    var name = Lang.GetNPCNameValue(id);
                    if (!string.IsNullOrEmpty(name)) return name;
                }
                else if (idClass == typeof(PrefixID))
                {
                    var text = id >= 0 && id < Lang.prefix.Length ? Lang.prefix[id] : null;
                    if (text != null && !string.IsNullOrEmpty(text.Value)) return text.Value.Trim('(', ')');
                }
                else if (idClass == typeof(ProjectileID))
                {
                    var text = Lang.GetProjectileName(id);
                    if (text != null && !string.IsNullOrEmpty(text.Value)) return text.Value;
                }
#if !LIGHT
                else if (idClass == typeof(MapTargetID))
                {
                    var target = MapTargets.Find(id);
                    if (target != null) return target.Name;
                }
#endif
                else if (idClass == typeof(TileID))
                {
                    string name;
                    if (TileNames.TryGetValue(id, out name)) return name;
                }
            }
            catch
            {
                // A name the language files have nothing for. The constant reads well enough on its own.
            }

            return PluginBase.Prettify(constant);
        }

        /// <summary>
        /// Draws an entry's icon where the id class is one with artwork worth showing. Returns whether anything was
        /// drawn, so that a domain without icons does not leave a gap in every row.
        /// </summary>
        public bool DrawIcon(Entry entry, Rectangle area)
        {
            try
            {
                Texture2D texture;
                Rectangle frame;
                var color = Color.White;

                var item = ItemFor(entry.Id);

                if (item > 0)
                {
                    if (item >= TextureAssets.Item.Length) return false;

                    Main.instance.LoadItem(item);
                    texture = TextureAssets.Item[item].Value;

                    var animation = item < Main.itemAnimations.Length ? Main.itemAnimations[item] : null;
                    frame = animation != null ? animation.GetFrame(texture) : texture.Bounds;
                }
                else if (IdClass == typeof(ProjectileID))
                {
                    // A projectile no item makes, drawn as itself: the first of its frames.
                    if (entry.Id <= 0 || entry.Id >= TextureAssets.Projectile.Length) return false;

                    Main.instance.LoadProjectile(entry.Id);
                    texture = TextureAssets.Projectile[entry.Id].Value;
                    frame = new Rectangle(0, 0, texture.Width, texture.Height / Math.Max(1, Main.projFrames[entry.Id]));
                }
                else if (IdClass == typeof(BuffID))
                {
                    if (entry.Id <= 0 || entry.Id >= TextureAssets.Buff.Length) return false;

                    texture = TextureAssets.Buff[entry.Id].Value;
                    frame = texture.Bounds;
                }
                else if (IdClass == typeof(NPCID))
                {
                    // A variant, under a negative id, is drawn with the picture of the creature it varies.
                    Terraria.NPC npc;
                    var known = ContentSamples.NpcsByNetId.TryGetValue(entry.Id, out npc);
                    var type = entry.Id < 0 && known ? npc.type : entry.Id;

                    if (type <= 0 || type >= TextureAssets.Npc.Length) return false;

                    Main.instance.LoadNPC(type);
                    texture = TextureAssets.Npc[type].Value;
                    frame = new Rectangle(0, 0, texture.Width, texture.Height / Math.Max(1, Main.npcFrameCount[type]));

                    // Slimes and a few others share one grey image, which the game colours in.
                    if (known && npc.color != default(Color)) color = new Color(npc.color.R, npc.color.G, npc.color.B);

                }
                else return false;

                if (texture == null || frame.Width <= 0 || frame.Height <= 0) return false;

                var scale = Math.Min(1f, Math.Min(area.Width / (float) frame.Width, area.Height / (float) frame.Height));
                var size = new Vector2(frame.Width, frame.Height) * scale;

                Main.spriteBatch.Draw(texture,
                    new Vector2(area.X + (area.Width - size.X) / 2f, area.Y + (area.Height - size.Y) / 2f),
                    frame, color, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);

                return true;
            }
            catch
            {
                // Artwork that is not loaded and cannot be. The row still reads fine without it.
                return false;
            }
        }

        /// <summary>
        /// What the game says an entry does, or null where it says nothing.
        /// </summary>
        public string Describe(Entry entry)
        {
            if (IdClass != typeof(BuffID) || entry.Id <= 0 || entry.Id >= BuffID.Count) return null;

            try
            {
                return Lang.GetBuffDescription(entry.Id);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>
        /// Whether this id class has artwork, so that a list can leave room for it up front.
        /// </summary>
        public bool HasIcons
        {
            get
            {
#if !LIGHT
                if (IdClass == typeof(MapTargetID)) return true;

#endif
                return IdClass == typeof(ItemID) || IdClass == typeof(BuffID) || IdClass == typeof(NPCID) ||
                       IdClass == typeof(TileID) || IdClass == typeof(ProjectileID) || IdClass == typeof(PrefixID);
            }
        }

        /// <summary>
        /// The item drawn for an entry: the item itself, the one that places a block, the one that fires or calls a
        /// projectile, or one weapon or accessory for each kind of prefix. 0 when there is none.
        /// </summary>
        private int ItemFor(int id)
        {
            if (IdClass == typeof(ItemID)) return id;
#if !LIGHT
            if (IdClass == typeof(MapTargetID))
            {
                var target = MapTargets.Find(id);
                return target == null ? id : target.Item;
            }
#endif
            if (IdClass == typeof(TileID)) return Lookup(ref placers, item => item.createTile, 0, id);
            if (IdClass == typeof(ProjectileID)) return Lookup(ref shooters, item => item.shoot, 1, id);

            if (IdClass == typeof(PrefixID))
            {
                switch (Categories.PrefixKind(id))
                {
                    case "Acessórios": return ItemID.ShinyRedBalloon;
                    case "Corpo a corpo": return ItemID.IronBroadsword;
                    case "À distância": return ItemID.WoodenBow;
                    case "Mágicas": return ItemID.WandofSparking;
                    case "Invocação": return ItemID.SlimeStaff;
                    default: return ItemID.IronAnvil;
                }
            }

            return 0;
        }

        private static Dictionary<int, int> placers;
        private static Dictionary<int, int> shooters;

        /// <summary>
        /// The first item, in the game's order, whose field holds an id, read once for every item. Blocks start at
        /// 0, which is dirt; projectiles at 1.
        /// </summary>
        private static int Lookup(ref Dictionary<int, int> table, Func<Item, int> field, int lowest, int id)
        {
            if (table == null)
            {
                table = new Dictionary<int, int>();

                for (var type = 1; type < ItemID.Count; type++)
                {
                    Item item;
                    if (!ContentSamples.ItemsByType.TryGetValue(type, out item) || item.type != type) continue;
                    if (type < ItemID.Sets.Deprecated.Length && ItemID.Sets.Deprecated[type]) continue;

                    var value = field(item);
                    if (value >= lowest && !table.ContainsKey(value)) table[value] = type;
                }
            }

            int found;
            return table.TryGetValue(id, out found) ? found : 0;
        }
    }
}
