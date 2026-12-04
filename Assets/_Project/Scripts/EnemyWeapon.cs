using UnityEngine;

namespace Shmup {
    public class EnemyWeapon : Weapon {
        float fireTimer;

        void Update() {
            fireTimer += Time.deltaTime;

            if (weaponStrategy == null || firePoint == null) return;

            // Aim at the player so the shots actually threaten them.
            Player player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player != null) {
                Vector3 direction = player.transform.position - firePoint.position;
                direction.z = 0f;
                if (direction.sqrMagnitude > 0.0001f) {
                    firePoint.rotation = Quaternion.LookRotation(direction.normalized, Vector3.forward);
                }
            }

            if (fireTimer >= weaponStrategy.FireRate) {
                weaponStrategy.Fire(firePoint, layer);
                fireTimer = 0f;
            }
        }
    }
}
