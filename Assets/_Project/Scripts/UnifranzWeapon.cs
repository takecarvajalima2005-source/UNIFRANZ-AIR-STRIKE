using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Runtime-configured player weapon. Each UNIFRANZ letter unlocks one
    /// variant by setting the bullet count, spread, damage, fire rate and the
    /// sprite effects used for the shot.
    /// </summary>
    public class UnifranzWeapon : WeaponStrategy {
        public int bullets = 1;
        public float spread = 0f;
        public bool homing = false;
        public int shotDamage = 10;
        public Color bulletColor = Color.white;

        [Header("Visuals")]
        public Sprite bulletSprite;
        public float bulletVisualScale = 0.12f;
        public Sprite muzzleSprite;
        public float muzzleScale = 0.2f;
        public Sprite[] impactFrames;
        public float impactScale = 0.5f;

        public override void Fire(Transform firePoint, LayerMask layer) {
            for (int i = 0; i < bullets; i++) {
                float angle = bullets > 1 ? spread * (i - (bullets - 1) * 0.5f) : 0f;
                SpawnBullet(firePoint, angle);
            }
        }

        void SpawnBullet(Transform firePoint, float angle) {
            Vector3 direction = Quaternion.AngleAxis(angle, Vector3.forward) * firePoint.forward;

            Projectile projectile = ShotFactory.Create(firePoint, direction, ShotLayers.PlayerShot,
                projectileSpeed, shotDamage, bulletSprite, bulletVisualScale, impactFrames, impactScale,
                new Color(bulletColor.r, bulletColor.g, bulletColor.b, 0.75f));

            ShotFactory.SpawnMuzzle(muzzleSprite, firePoint.position, direction, muzzleScale);

            if (homing) {
                Transform target = FindNearestTarget(projectile.transform.position);
                projectile.Callback = () => {
                    if (target == null || !target.gameObject.activeInHierarchy) {
                        target = FindNearestTarget(projectile.transform.position);
                    }
                    if (target == null) return;

                    Vector3 toTarget = target.position - projectile.transform.position;
                    toTarget.z = 0f;
                    if (toTarget.sqrMagnitude < 0.0001f) return;

                    Quaternion rotation = Quaternion.LookRotation(toTarget.normalized, Vector3.forward);
                    projectile.transform.rotation = Quaternion.Slerp(
                        projectile.transform.rotation, rotation, 9f * Time.deltaTime);
                };
            }

            Destroy(projectile.gameObject, projectileLifetime);
        }

        /// <summary>Busca el enemigo o jefe más cercano para los misiles R.</summary>
        static Transform FindNearestTarget(Vector3 position) {
            Transform best = null;
            float bestDistance = float.MaxValue;

            for (int i = 0; i < Enemy.All.Count; i++) {
                Enemy enemy = Enemy.All[i];
                if (enemy == null || !enemy.gameObject.activeInHierarchy) continue;

                float distance = (enemy.transform.position - position).sqrMagnitude;
                if (distance < bestDistance) {
                    bestDistance = distance;
                    best = enemy.transform;
                }
            }

            Boss boss = GameManager.Instance != null ? GameManager.Instance.CurrentBoss : null;
            if (boss != null && boss.gameObject.activeInHierarchy && !boss.IsDefeated) {
                float distance = (boss.transform.position - position).sqrMagnitude;
                if (distance < bestDistance) {
                    best = boss.transform;
                }
            }

            return best;
        }
    }
}
