using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Per-level presentation: which background to load and how the level is
    /// named. Add new levels here as the campaign grows (1..9).
    /// </summary>
    public static class LevelTheme {
        public const int MaxLevel = 9;

        /// <summary>How many levels actually exist right now (raise as you add them).</summary>
        public const int AvailableLevels = 6;

        /// <summary>Resource name (inside a Resources folder) of the level background.</summary>
        public static string Background(int level) {
            switch (level) {
                case 2: return "SantaCruzBackground";
                case 3: return "ElAltoBackground";
                case 4: return "LaPazBackground";
                case 5: return "TarijaBackground";
                case 6: return "MeadowBackground";
                case 7: return "ForestBackground";
                case 8: return "ForestBackground";
                case 9: return "ForestBackground";
                default: return "ForestBackground";
            }
        }

        /// <summary>Human readable map name shown in the HUD / results.</summary>
        public static string DisplayName(int level) {
            switch (level) {
                case 1: return "BOSQUE";
                case 2: return "SANTA CRUZ";
                case 3: return "EL ALTO";
                case 4: return "LA PAZ";
                case 5: return "TARIJA";
                case 6: return "PRADERA";
                default: return "NIVEL " + level;
            }
        }

        /// <summary>Time-of-day phase: 0 = day, 1 = afternoon, 2 = night.</summary>
        public static int Phase(int level) {
            // Niveles 2, 4 y 5: Santa Cruz, La Paz navideña y Tarija de noche.
            if (level == 2 || level == 4 || level == 5) return 2;
            // Nivel 6: pradera de día.
            if (level == 6) return 0;
            return Mathf.Clamp((level - 1) % 3, 0, 2);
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
