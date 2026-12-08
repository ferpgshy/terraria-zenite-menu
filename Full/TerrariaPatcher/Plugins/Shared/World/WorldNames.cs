using System;

namespace TranscendPlugins.Shared.World
{
    /// <summary>
    /// Short world names in Portuguese, a place and what it is like, in place of the game's long random ones.
    /// </summary>
    public static class WorldNames
    {
        /// <summary>
        /// Places, and whether they are feminine, so the word after them agrees.
        /// </summary>
        private static readonly string[] Places =
        {
            "Vale", "Reino", "Bosque", "Abismo", "Pico", "Recanto", "Ermo", "Planalto", "Cume", "Brejo", "Oásis",
            "Atol", "Cânion", "Pântano", "Deserto", "Monte", "Refúgio", "Domínio", "Horizonte", "Litoral",
            "Ilha", "Terra", "Costa", "Fenda", "Gruta", "Cratera", "Savana", "Tundra", "Floresta", "Colina",
            "Planície", "Enseada", "Clareira", "Fronteira", "Caverna", "Baía", "Serra", "Várzea"
        };

        private const int FirstFeminine = 20;

        private static readonly string[][] Kinds =
        {
            new[] { "Sereno", "Serena" }, new[] { "Dourado", "Dourada" }, new[] { "Esquecido", "Esquecida" },
            new[] { "Perdido", "Perdida" }, new[] { "Eterno", "Eterna" }, new[] { "Selvagem", "Selvagem" },
            new[] { "Sombrio", "Sombria" }, new[] { "Brilhante", "Brilhante" }, new[] { "Gelado", "Gelada" },
            new[] { "Ardente", "Ardente" }, new[] { "Antigo", "Antiga" }, new[] { "Oculto", "Oculta" },
            new[] { "Celeste", "Celeste" }, new[] { "Rubro", "Rubra" }, new[] { "Verdejante", "Verdejante" },
            new[] { "Silencioso", "Silenciosa" }, new[] { "Encantado", "Encantada" }, new[] { "Profundo", "Profunda" },
            new[] { "Distante", "Distante" }, new[] { "Lunar", "Lunar" }, new[] { "Solar", "Solar" },
            new[] { "Estrelado", "Estrelada" }, new[] { "Nebuloso", "Nebulosa" }, new[] { "Tranquilo", "Tranquila" },
            new[] { "Bravo", "Brava" }, new[] { "Místico", "Mística" }, new[] { "Radiante", "Radiante" },
            new[] { "Feroz", "Feroz" }, new[] { "Fértil", "Fértil" }, new[] { "Sagrado", "Sagrada" },
            new[] { "Proibido", "Proibida" }, new[] { "Infinito", "Infinita" }, new[] { "Errante", "Errante" },
            new[] { "Cristalino", "Cristalina" }, new[] { "Ancestral", "Ancestral" }, new[] { "Sem Fim", "Sem Fim" }
        };

        /// <summary>
        /// Now and then a single name, as a world can have.
        /// </summary>
        private static readonly string[] Single =
        {
            "Zênite", "Aurora", "Nimbus", "Eldora", "Astra", "Valhalla", "Avalon", "Arcádia", "Pangeia", "Atlântida",
            "Orion", "Lumen", "Solstício", "Equinócio", "Primavera"
        };

        private static readonly Random random = new Random();

        public static string Next()
        {
            lock (random)
            {
                if (random.Next(8) == 0) return Single[random.Next(Single.Length)];

                var place = random.Next(Places.Length);
                var kind = Kinds[random.Next(Kinds.Length)];
                return Places[place] + " " + kind[place >= FirstFeminine ? 1 : 0];
            }
        }
    }
}
