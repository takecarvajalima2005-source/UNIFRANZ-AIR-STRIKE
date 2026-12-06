using UnityEngine;

namespace Shmup {
    /// <summary>Guarda el progreso de la partida en PlayerPrefs.</summary>
    public static class GameSave {
        const string KeyHasSave = "unifranz_has_save";
        const string KeyLevel = "unifranz_level";
        const string KeyLives = "unifranz_lives";
        const string KeyScore = "unifranz_score";

        public static bool HasSave {
            get { return PlayerPrefs.GetInt(KeyHasSave, 0) == 1; }
        }

        public static void Save(int level, int lives, int score) {
            PlayerPrefs.SetInt(KeyHasSave, 1);
            PlayerPrefs.SetInt(KeyLevel, Mathf.Clamp(level, 1, LevelTheme.MaxLevel));
            PlayerPrefs.SetInt(KeyLives, Mathf.Max(0, lives));
            PlayerPrefs.SetInt(KeyScore, Mathf.Max(0, score));
            PlayerPrefs.Save();
        }

        public static bool TryLoad(out int level, out int lives, out int score) {
            level = PlayerPrefs.GetInt(KeyLevel, 1);
            lives = PlayerPrefs.GetInt(KeyLives, 3);
            score = PlayerPrefs.GetInt(KeyScore, 0);
            return HasSave;
        }

        public static void Clear() {
            PlayerPrefs.DeleteKey(KeyHasSave);
            PlayerPrefs.DeleteKey(KeyLevel);
            PlayerPrefs.DeleteKey(KeyLives);
            PlayerPrefs.DeleteKey(KeyScore);
            PlayerPrefs.Save();
        }
    }
}
