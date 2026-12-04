using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Terraria;
using Terraria.ID;
using Terraria.Localization;

namespace TranscendPlugins.Shared.UI
{
    /// <summary>
    /// The town residents: how each one moves in, what they like and dislike, how happy they are now and what they
    /// sell right now.
    /// </summary>
    public sealed class ResidentBook : GuideBook
    {
        private sealed class Resident
        {
            public int Npc;
            public string Group;
            public string How;
        }

        private const string Living = "Moradores";
        private const string Visitors = "Visitantes";
        private const string Pets = "Bichinhos";

        private static readonly Resident[] residents =
        {
            Lives(NPCID.Guide, "Já chega com o mundo."),
            Lives(NPCID.Merchant, "Quando você junta 50 moedas de prata ou mais."),
            Lives(NPCID.Nurse, "Quando você passa de 100 de vida máxima e o Mercador mora no mundo."),
            Lives(NPCID.Demolitionist, "Quando alguém tem um explosivo no inventário e o Mercador mora no mundo."),
            Lives(NPCID.DyeTrader, "Quando alguém tem uma tintura ou material de tintura no inventário, depois de algum chefe."),
            Lives(NPCID.Angler, "Acorde ele: está dormindo na praia do oceano. Fale com ele."),
            Lives(NPCID.BestiaryGirl, "Quando o Bestiário passa de 10% preenchido."),
            Lives(NPCID.Dryad, "Depois de derrotar o Olho de Cthulhu, o Devorador de Mundos, o Cérebro de Cthulhu ou o Esqueletron."),
            Lives(NPCID.Painter, "Quando já moram 8 moradores no mundo."),
            Lives(NPCID.Golfer, "Resgate ele no Deserto subterrâneo. Fale com ele."),
            Lives(NPCID.ArmsDealer, "Quando alguém tem uma arma de fogo ou munição no inventário."),
            Lives(NPCID.DD2Bartender, "Depois do Devorador de Mundos ou do Cérebro, ache ele dormindo na superfície e fale com ele."),
            Lives(NPCID.Stylist, "Resgate ela presa numa teia, nas cavernas de aranha. Fale com ela."),
            Lives(NPCID.GoblinTinkerer, "Depois de vencer o Exército de Goblins, resgate ele nas cavernas."),
            Lives(NPCID.WitchDoctor, "Depois de derrotar a Abelha Rainha."),
            Lives(NPCID.Clothier, "Depois de derrotar o Esqueletron."),
            Lives(NPCID.Mechanic, "Depois do Esqueletron, resgate ela dentro da Masmorra."),
            Lives(NPCID.PartyGirl, "Quando já moram 14 moradores no mundo. Chega num dia ao acaso."),
            Lives(NPCID.Wizard, "No Modo Difícil, resgate ele nas cavernas."),
            Lives(NPCID.TaxCollector, "No Modo Difícil, jogue Água Purificada numa Alma Atormentada no Submundo e fale com ele."),
            Lives(NPCID.Truffle, "No Modo Difícil, com uma casa vazia num bioma de cogumelos na superfície."),
            Lives(NPCID.Pirate, "Depois de vencer a Invasão Pirata."),
            Lives(NPCID.Steampunker, "Depois de derrotar um chefe mecânico."),
            Lives(NPCID.Cyborg, "Depois de derrotar a Plantera."),
            Lives(NPCID.SantaClaus, "Depois de vencer a Legião Gélida, só na época de Natal."),
            Lives(NPCID.Princess, "Quando quase todos os outros moradores já moram no mundo."),
            Visits(NPCID.TravellingMerchant, "Visita em alguns dias, com 2 ou mais moradores. Vai embora ao anoitecer."),
            Visits(NPCID.OldMan, "Fica na porta da Masmorra até o Esqueletron ser derrotado."),
            Visits(NPCID.SkeletonMerchant, "Aparece às vezes nas cavernas. Vende coisas diferentes conforme a lua."),
            Pet(NPCID.TownCat, "Use a Licença de Gato, que a Zoóloga vende."),
            Pet(NPCID.TownDog, "Use a Licença de Cachorro, que a Zoóloga vende."),
            Pet(NPCID.TownBunny, "Use a Licença de Coelho, que a Zoóloga vende."),
            Pet(NPCID.TownSlimeBlue, Slime),
            Pet(NPCID.TownSlimeGreen, Slime),
            Pet(NPCID.TownSlimeOld, Slime),
            Pet(NPCID.TownSlimePurple, Slime),
            Pet(NPCID.TownSlimeRainbow, Slime),
            Pet(NPCID.TownSlimeRed, Slime),
            Pet(NPCID.TownSlimeYellow, Slime),
            Pet(NPCID.TownSlimeCopper, Slime)
        };

        private const string Slime = "Uma das geleias que moram na cidade. Cada uma aparece de um jeito, sempre perto de " +
                                     "onde ela vive. Fale com ela quando achar.";

        private static Resident Lives(int npc, string how)
        {
            return new Resident { Npc = npc, Group = Living, How = how };
        }

        private static Resident Visits(int npc, string how)
        {
            return new Resident { Npc = npc, Group = Visitors, How = how };
        }

        private static Resident Pet(int npc, string how)
        {
            return new Resident { Npc = npc, Group = Pets, How = how };
        }

        protected override string Placeholder
        {
            get { return "Buscar morador"; }
        }

        protected override string[] Groups
        {
            get { return new[] { Living, Visitors, Pets }; }
        }

        protected override string[] Intro
        {
            get
            {
                return new[]
                {
                    "Cada morador: como trazer, o que ele gosta e odeia, se está feliz agora e o que vende agora.",
                    "Os que ainda não moram no mundo aparecem apagados.",
                    "Morador feliz vende mais barato. Ele gosta de alguns biomas e vizinhos, e fica triste com muita gente perto."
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

            var list = new List<GuideEntry>();

            for (var i = 0; i < residents.Length; i++)
            {
                var resident = residents[i];
                var name = Lang.GetNPCNameValue(resident.Npc);
                if (string.IsNullOrEmpty(name)) continue;

                list.Add(new GuideEntry
                {
                    Id = resident.Npc, Npc = resident.Npc, Name = name, Group = resident.Group,
                    Dim = !Main.gameMenu && Find(resident.Npc) == null
                });
            }

            list.Sort((left, right) => string.Compare(left.Name, right.Name, StringComparison.CurrentCultureIgnoreCase));
            return list;
        }

        /// <summary>
        /// The residents who could live in the world and do not yet, by name.
        /// </summary>
        public static List<string> Missing()
        {
            var names = new List<string>();
            if (Main.gameMenu) return names;

            foreach (var resident in residents)
            {
                if (resident.Group != Living || resident.Npc == NPCID.SantaClaus) continue;
                if (Find(resident.Npc) == null) names.Add(Lang.GetNPCNameValue(resident.Npc));
            }

            return names;
        }

        private static Terraria.NPC Find(int type)
        {
            for (var i = 0; i < Main.maxNPCs; i++)
            {
                var npc = Main.npc[i];
                if (npc != null && npc.active && npc.type == type) return npc;
            }

            return null;
        }

        private static Resident Of(int type)
        {
            foreach (var resident in residents)
                if (resident.Npc == type) return resident;

            return null;
        }

        protected override string Summary(GuideEntry entry)
        {
            if (Main.gameMenu) return entry.Group + ".";

            return entry.Group + (Find(entry.Id) != null ? ". Está no mundo agora." : ". Não está no mundo agora.");
        }

        protected override int PlaceDetails(GuideEntry entry, int x, int y, int width, bool draw)
        {
            var top = y;
            var resident = Of(entry.Id);
            if (resident == null) return 0;

            var here = Main.gameMenu ? null : Find(entry.Id);

            y += Block(x, y, width, draw, (left, at, room, now) =>
            {
                var start = at;
                at += Title("Como trazer", left, at, now);
                at += Text(resident.How, left, at, room, now);

                if (resident.Group == Living)
                    at += 6 + Small("Precisa de uma casa livre: paredes de fundo, porta, mesa, cadeira e uma luz.", left, at + 6,
                        room, now);

                return at - start;
            }) + BlockGap;

            var likes = Likes(entry.Id);

            if (likes.Count > 0)
            {
                y += Block(x, y, width, draw, (left, at, room, now) =>
                {
                    var start = at;
                    at += Title("Gostos", left, at, now);
                    foreach (var line in likes) at += Text(line, left, at, room, now) + 2;
                    return at - start;
                }) + BlockGap;
            }

            if (here != null && resident.Group == Living)
            {
                var mood = Mood(here);

                if (mood != null)
                {
                    y += Block(x, y, width, draw, (left, at, room, now) =>
                    {
                        var start = at;
                        at += Title("Agora", left, at, now);
                        at += Text(mood.Value.Key, left, at, room, now, Theme.Now.Soft);
                        if (mood.Value.Value.Length > 0) at += 6 + Small(mood.Value.Value, left, at + 6, room, now);
                        return at - start;
                    }) + BlockGap;
                }
            }

            var shop = Shop(entry.Id);

            if (shop.Count > 0)
            {
                y += Block(x, y, width, draw, (left, at, room, now) =>
                {
                    var start = at;
                    at += Title("Vende agora", left, at, now);
                    at += Small("Muda com a hora, a lua, os chefes vencidos e o bioma em que você está.", left, at, room, now);
                    at += 8 + ItemGrid(shop, left, at + 8, room, now);
                    return at - start;
                });
            }

            return y - top;
        }

        #region Likes

        private static object database;
        private static bool databaseRead;

        private static readonly string[] levels = { "Adora", "Gosta de", "Não gosta de", "Odeia" };

        private static int LevelIndex(int level)
        {
            if (level >= 100) return 0;
            if (level > 0) return 1;
            if (level > -100) return 2;

            return 3;
        }

        private static List<string> Likes(int type)
        {
            var lines = new List<string>();

            try
            {
                if (!databaseRead)
                {
                    databaseRead = true;
                    var field = typeof(Main).Assembly.GetType("Terraria.GameContent.ShopHelper")
                        .GetField("_database", BindingFlags.Instance | BindingFlags.NonPublic);
                    database = field == null || Main.ShopHelper == null ? null : field.GetValue(Main.ShopHelper);
                }

                if (database == null) return lines;

                var profile = database.GetType().GetMethod("GetByNPCID").Invoke(database, new object[] { type });
                var modifiers = profile == null ? null : Read(profile, "ShopModifiers") as IEnumerable;
                if (modifiers == null) return lines;

                var parts = new List<string>[levels.Length];
                for (var i = 0; i < parts.Length; i++) parts[i] = new List<string>();

                foreach (var trait in modifiers)
                {
                    if (trait == null) continue;

                    var npc = Read(trait, "NpcId");
                    if (npc != null)
                    {
                        parts[LevelIndex(Convert.ToInt32(Read(trait, "Level")))].Add(Lang.GetNPCNameValue((int) npc));
                        continue;
                    }

                    var biomes = trait as IEnumerable;
                    if (biomes == null) continue;

                    foreach (var preference in biomes)
                    {
                        var biome = Read(preference, "Biome");
                        var key = biome == null ? null : Read(biome, "NameKey") as string;
                        if (key == null) continue;

                        parts[LevelIndex(Convert.ToInt32(Read(preference, "Affection")))]
                            .Add(Language.GetTextValue("TownNPCMoodBiomes." + key));
                    }
                }

                for (var i = 0; i < parts.Length; i++)
                    if (parts[i].Count > 0) lines.Add(levels[i] + ": " + string.Join(", ", parts[i]) + ".");
            }
            catch (Exception)
            {
                // Whatever was read is still right.
            }

            return lines;
        }

        private static object Read(object from, string name)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

            var field = from.GetType().GetField(name, flags);
            if (field != null) return field.GetValue(from);

            var property = from.GetType().GetProperty(name, flags);
            return property == null ? null : property.GetValue(from, null);
        }

        #endregion

        #region Mood and shop, worked out now and then

        private static int moodOf = -1;
        private static uint moodAt;
        private static KeyValuePair<string, string>? mood;

        private static KeyValuePair<string, string>? Mood(Terraria.NPC npc)
        {
            if (moodOf == npc.type && Main.GameUpdateCount - moodAt < 60) return mood;

            moodOf = npc.type;
            moodAt = Main.GameUpdateCount;
            mood = null;

            try
            {
                var settings = Main.ShopHelper.GetShoppingSettings(Main.LocalPlayer, npc);
                var percent = (int) Math.Round(settings.PriceAdjustment * 100);

                var feeling = percent <= 90 ? "Muito feliz" : percent < 100 ? "Feliz" : percent == 100 ? "Normal" : percent < 110 ? "Chateado" : "Muito infeliz";
                var text = feeling + ": cobra " + percent + "% do preço normal.";

                mood = new KeyValuePair<string, string>(text, (settings.HappinessReport ?? "").Replace("\n", " ").Trim());
            }
            catch (Exception)
            {
                mood = null;
            }

            return mood;
        }

        private static int shopOf = -1;
        private static uint shopAt;
        private static List<int> shop = new List<int>();
        private static Dictionary<int, List<int>> shopIndexes;

        private static List<int> Shop(int type)
        {
            if (Main.gameMenu || Main.dedServ) return new List<int>();
            if (shopOf == type && Main.GameUpdateCount - shopAt < 120) return shop;

            shopOf = type;
            shopAt = Main.GameUpdateCount;
            shop = new List<int>();

            List<int> indexes;
            if (!ShopIndexes().TryGetValue(type, out indexes)) return shop;

            try
            {
                var chest = Chest.CreateShop();

                foreach (var index in indexes)
                {
                    chest.SetupShop(index);

                    foreach (var item in chest.item)
                        if (item != null && !item.IsAir && !shop.Contains(item.type)) shop.Add(item.type);
                }
            }
            catch (Exception)
            {
                // Whatever was found is still right.
            }

            return shop;
        }

        /// <summary>
        /// Which shop each resident opens, read from the buttons the game puts in their chat.
        /// </summary>
        private static Dictionary<int, List<int>> ShopIndexes()
        {
            if (shopIndexes != null) return shopIndexes;

            shopIndexes = new Dictionary<int, List<int>>();

            try
            {
                var interactions = typeof(Main).Assembly.GetType("Terraria.GameContent.NPCInteractions");
                var all = interactions == null ? null : interactions.GetField("All").GetValue(null) as IEnumerable;
                if (all == null) return shopIndexes;

                foreach (var interaction in all)
                {
                    if (interaction == null || interaction.GetType().Name != "OpenShop") continue;

                    var npc = Read(interaction, "_npcType");
                    var index = Read(interaction, "_shopIndex");
                    if (npc == null || index == null) continue;

                    List<int> list;
                    if (!shopIndexes.TryGetValue((int) npc, out list)) shopIndexes[(int) npc] = list = new List<int>();
                    list.Add((int) index);
                }
            }
            catch (Exception)
            {
                // Whatever was read is still right.
            }

            return shopIndexes;
        }

        #endregion
    }
}
