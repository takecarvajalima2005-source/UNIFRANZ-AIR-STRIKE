using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Projectiles live in a 2.5D scene: enemy splines sit at a different Z than
    /// the player. A normal sphere collider misses because of that depth offset,
    /// so bullets get a hitbox stretched along Z.
    /// </summary>
    public static class ShotSetup {
        public static void ConfigureHitbox(GameObject shot) {
            foreach (Collider collider in shot.GetComponents<Collider>()) {
                collider.enabled = false;
                Object.Destroy(collider);
            }

            Vector3 scale = shot.transform.lossyScale;
            float sx = Mathf.Max(0.0001f, Mathf.Abs(scale.x));
            float sy = Mathf.Max(0.0001f, Mathf.Abs(scale.y));
            float sz = Mathf.Max(0.0001f, Mathf.Abs(scale.z));

            // Shots face along their flight direction, so their local Y axis
            // points at the camera (world Z). Stretch that axis to ignore the
            // depth difference between the player and the enemy splines.
            BoxCollider box = shot.AddComponent<BoxCollider>();
            box.size = new Vector3(0.18f / sx, 3f / sy, 0.18f / sz);
        }
    }
}
