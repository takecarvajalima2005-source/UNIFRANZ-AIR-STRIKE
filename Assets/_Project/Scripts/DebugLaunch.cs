using System;

namespace Shmup {
    /// <summary>
    /// Atajos de prueba por línea de comandos (-level, -boss, -showboss).
    ///
    /// Solo se aplican a la PRIMERA partida del proceso. Así, cuando el
    /// jugador pulsa "VOLVER AL LOBBY", el menú ya no vuelve a arrancar el
    /// nivel 3 automáticamente.
    /// </summary>
    public static class DebugLaunch {
        static bool firstLevel = true;

        public static bool IsFirstLevel => firstLevel;

        public static int ForcedLevel {
            get {
                if (!firstLevel) return 0;

                string[] args = Environment.GetCommandLineArgs();
                for (int i = 0; i < args.Length - 1; i++) {
                    if (args[i] == "-level" && int.TryParse(args[i + 1], out int level)) {
                        return level;
                    }
                }
                return 0;
            }
        }

        public static bool HasFlag(string flag) {
            if (!firstLevel) return false;

            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length; i++) {
                if (args[i] == flag) return true;
            }
            return false;
        }

        /// <summary>Se llama al cargar el primer nivel; los atajos ya no repiten.</summary>
        public static void MarkFirstLevelUsed() {
            firstLevel = false;
        }
    }
}
