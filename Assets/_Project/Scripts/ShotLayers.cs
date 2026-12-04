using UnityEngine;

namespace Shmup {
    /// <summary>Layer indices used by the projectiles, with safe fallbacks.</summary>
    public static class ShotLayers {
        public static int PlayerShot => Resolve("PlayerShot", 7);
        public static int EnemyShot => Resolve("EnemyShot", 6);

        static int Resolve(string layerName, int fallback) {
            int layer = LayerMask.NameToLayer(layerName);
            return layer >= 0 ? layer : fallback;
        }
    }
}
