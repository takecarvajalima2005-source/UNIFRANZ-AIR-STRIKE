using UnityEngine;

namespace Shmup {
    [CreateAssetMenu(fileName = "TripleShot", menuName = "Shmup/WeaponStrategy/TripleShot")]
    public class TripleShot : WeaponStrategy {
        [SerializeField] float spreadAngle = 15f;
        
        public override void Fire(Transform firePoint, LayerMask layer) {
            bool fromPlayer = firePoint.root.CompareTag("Player");
            int shotLayer = fromPlayer ? ShotLayers.PlayerShot : ShotLayers.EnemyShot;

            for (int i = 0; i < 3; i++) {
                var projectile = Instantiate(projectilePrefab, firePoint.position, firePoint.rotation);
                projectile.transform.SetParent(firePoint);
                projectile.transform.Rotate(0f, spreadAngle * (i - 1), 0f);
                projectile.layer = shotLayer;
                ShotSetup.ConfigureHitbox(projectile);

                var projectileComponent = projectile.GetComponent<Projectile>();
                projectileComponent.SetSpeed(projectileSpeed);
                projectileComponent.SetDamage(Damage);

                Destroy(projectile, projectileLifetime);
            }
        }
    }
}
