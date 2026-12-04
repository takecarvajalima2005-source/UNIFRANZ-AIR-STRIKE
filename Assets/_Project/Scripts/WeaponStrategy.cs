using UnityEngine;

namespace Shmup {
    public abstract class WeaponStrategy : ScriptableObject {
        [SerializeField] int damage = 10;
        [SerializeField] float fireRate = 0.5f;
        [SerializeField] protected float projectileSpeed = 5f;
        [SerializeField] protected float projectileLifetime = 1.5f;
        [SerializeField] protected GameObject projectilePrefab;
        
        public int Damage => damage;
        public float FireRate => fireRate;

        /// <summary>Runtime tuning used by weapons created from the UNIFRANZ letters.</summary>
        public void Configure(float newFireRate, float newProjectileSpeed, float newProjectileLifetime) {
            fireRate = newFireRate;
            projectileSpeed = newProjectileSpeed;
            projectileLifetime = newProjectileLifetime;
        }

        public virtual void Initialize() {
            // no-op
        }

        public abstract void Fire(Transform firePoint, LayerMask layer);
    }
}
