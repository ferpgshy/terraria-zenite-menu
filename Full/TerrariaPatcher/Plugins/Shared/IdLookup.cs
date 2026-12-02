using System;
using System.Collections.Generic;
using System.Reflection;

namespace TranscendPlugins.Shared
{
    /// <summary>
    /// The named ids a content id class such as <c>ItemID</c> or <c>NPCID</c> declares, for looking an id up by name
    /// and for searching by part of a name. Ids with no constant of their own, such as the negative item net ids, are
    /// not listed, so this is only ever used to resolve a name — never to decide whether an id is valid.
    /// </summary>
    public class IdLookup
    {
        private readonly Dictionary<string, int> idsByName = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly List<KeyValuePair<int, string>> names = new List<KeyValuePair<int, string>>();

        private readonly Type idClass;

        public IdLookup(Type idClass)
        {
            this.idClass = idClass;

            foreach (var field in idClass.GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (field.FieldType != typeof(int) && field.FieldType != typeof(short)) continue;
                if (idsByName.ContainsKey(field.Name)) continue;

                var id = Convert.ToInt32(field.GetValue(null));

                idsByName.Add(field.Name, id);
                names.Add(new KeyValuePair<int, string>(id, field.Name));
            }
        }

        public bool TryGetId(string name, out int id)
        {
            if (idsByName.TryGetValue(name, out id)) return true;

            // Otherwise by the name the game shows, with or without its accents.
            var wanted = UI.PtBr.Fold(name);

            foreach (var entry in UI.IdDomain.For(idClass).Entries)
            {
                if (UI.PtBr.Fold(entry.Display) != wanted) continue;

                id = entry.Id;
                return true;
            }

            return false;
        }

        /// <summary>
        /// Reads "name [count]" from a command, where the name may be more than one word long.
        /// </summary>
        public static bool TryReadNameAndCount(string[] args, out string name, out int count)
        {
            var words = args.Length;
            count = 1;

            int last;
            if (args.Length > 1 && int.TryParse(args[args.Length - 1], out last))
            {
                count = last;
                words--;
            }

            name = string.Join(" ", args, 0, words).Trim();

            return name.Length > 0 && count > 0;
        }

        /// <summary>
        /// Everything whose name in the game or in its code contains <paramref name="text"/>, as <c>Name (id)</c>.
        /// </summary>
        public List<string> Search(string text)
        {
            var matches = new List<string>();

            var wanted = UI.PtBr.Fold(text);
            var domain = UI.IdDomain.For(idClass);

            foreach (var entry in names)
            {
                var known = domain.Find(entry.Key.ToString());
                var name = known == null ? entry.Value : known.Display;

                if (UI.PtBr.Fold(name + " " + entry.Value).IndexOf(wanted, StringComparison.Ordinal) >= 0)
                    matches.Add(name + " (" + entry.Key + ")");
            }

            return matches;
        }

        /// <summary>
        /// Prints the matches for a search, capped so that a short query cannot flood the chat.
        /// </summary>
        public static void Report(List<string> matches, string what)
        {
            const int limit = 20;

            if (matches.Count == 0)
            {
                Terraria.Main.NewText("Nada encontrado em " + what + ". Tente só uma parte do nome.");
                return;
            }

            if (matches.Count > limit)
            {
                Terraria.Main.NewText("Achei " + matches.Count + " resultados em " + what + ". Mostrando os primeiros " + limit + ":");
                matches = matches.GetRange(0, limit);
            }

            Terraria.Main.NewText(string.Join(", ", matches.ToArray()));
        }
    }
}
