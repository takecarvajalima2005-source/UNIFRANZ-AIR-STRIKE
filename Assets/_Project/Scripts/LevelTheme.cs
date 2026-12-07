using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Per-level presentation: which background to load and how the level is
    /// named. Add new levels here as the campaign grows (1..9).
    /// </summary>
    public static class LevelTheme {
        public const int MaxLevel = 9;

        /// <summary>How many levels actually exist right now (raise as you add them).</summary>
        public const int AvailableLevels = 9;

        /// <summary>
        /// Niveles que se muestran y se juegan en la campaña, en el orden de la
        /// presentación. Los que solo eran mapa (Potosí, Tarija y Beni) quedan
        /// ocultos hasta tener contenido. Santa Cruz (Godzilla) va tercero.
        /// </summary>
        public static readonly int[] CampaignLevels = { 1, 2, 7, 4, 3, 9 };

        public static bool IsPlayable(int level) {
            for (int i = 0; i < CampaignLevels.Length; i++) {
                if (CampaignLevels[i] == level) return true;
            }
            return false;
        }

        /// <summary>Siguiente nivel jugable (0 si ya no hay más).</summary>
        public static int NextPlayable(int level) {
            for (int i = 0; i < CampaignLevels.Length - 1; i++) {
                if (CampaignLevels[i] == level) return CampaignLevels[i + 1];
            }
            return 0;
        }

        /// <summary>
        /// Número que ve el jugador (1..6). Los niveles ocultos ya no dejan
        /// huecos: Santa Cruz se muestra como 5 y Pando como 6.
        /// </summary>
        public static int DisplayNumber(int level) {
            for (int i = 0; i < CampaignLevels.Length; i++) {
                if (CampaignLevels[i] == level) return i + 1;
            }
            return level;
        }

        /// <summary>Resource name (inside a Resources folder) of the level background.</summary>
        public static string Background(int level) {
            switch (level) {
                case 1: return "ChuquisacaBackground";
                case 2: return "LaPazBackground";
                case 3: return "CochabambaBackground";
                case 4: return "OruroBackground";
                case 5: return "PotosiBackground";
                case 6: return "TarijaBackground";
                case 7: return "SantaCruzBackground";
                case 8: return "BeniBackground";
                case 9: return "PandoBackground";
                default: return "ForestBackground";
            }
        }

        /// <summary>Human readable map name shown in the HUD / results.</summary>
        public static string DisplayName(int level) {
            switch (level) {
                case 1: return "CHUQUISACA";
                case 2: return "LA PAZ";
                case 3: return "COCHABAMBA";
                case 4: return "ORURO";
                case 5: return "POTOSÍ";
                case 6: return "TARIJA";
                case 7: return "SANTA CRUZ";
                case 8: return "BENI";
                case 9: return "PANDO";
                default: return "NIVEL " + level;
            }
        }

        /// <summary>Time-of-day phase: 0 = day, 1 = afternoon, 2 = night.</summary>
        public static int Phase(int level) {
            // Orden de departamentos: cada mapa tiene su ambiente.
            switch (level) {
                case 1: return 2; // Chuquisaca, noche
                case 2: return 2; // La Paz, noche
                case 3: return 2; // Cochabamba, noche
                case 4: return 2; // Oruro, noche
                case 5: return 2; // Potosí, noche
                case 6: return 2; // Tarija, noche
                case 7: return 2; // Santa Cruz, noche
                case 8: return 0; // Beni, día
                case 9: return 2; // Pando, noche
                default: return 0;
            }
        }

        public static string TimeOfDay(int level) {
            switch (Phase(level)) {
                case 1: return "TARDE";
                case 2: return "NOCHE";
                default: return "DÍA";
            }
        }

        /// <summary>Loads a background sprite, falling back to a plain texture import.</summary>
        public static Sprite LoadBackground(string resourceName) {
            if (string.IsNullOrEmpty(resourceName)) return null;

            Sprite sprite = Resources.Load<Sprite>(resourceName);
            if (sprite != null) return sprite;

            Texture2D texture = Resources.Load<Texture2D>(resourceName);
            if (texture == null) return null;

            return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
