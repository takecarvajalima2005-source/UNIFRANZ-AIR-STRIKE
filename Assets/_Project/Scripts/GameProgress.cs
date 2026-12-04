namespace Shmup {
    /// <summary>Small holder that survives the scene reload between levels.</summary>
    public static class GameProgress {
        /// <summary>Level that should load next; 0 means a fresh run from level 1.</summary>
        public static int PendingNextLevel;

        public static int Lives = 3;
        public static int Score = 0;

        public static void Reset() {
            PendingNextLevel = 0;
            Lives = 3;
            Score = 0;
        }
    }
}
