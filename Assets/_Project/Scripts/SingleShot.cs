using UnityEngine;

namespace Shmup {
    [CreateAssetMenu(fileName = "SingleShot", menuName = "Shmup/WeaponStrategy/SingleShot")]
    public class SingleShot : WeaponStrategy {
        public override void Fire(Transform firePoint, LayerMask layer) {
            Vector3 direction = firePoint.forward;

            Projectile projectile = ShotFactory.Create(firePoint, direction, ShotLayers.PlayerShot,
                projectileSpeed, Damage, EffectLibrary.BulletSmall, 0.12f,
                EffectLibrary.ImpactSmall, 0.5f, new Color(1f, 0.72f, 0.28f, 0.7f));

            ShotFactory.SpawnMuzzle(EffectLibrary.MuzzleSmall, firePoint.position, direction, 0.2f);
            Destroy(projectile.gameObject, projectileLifetime);
        }
    }
}
