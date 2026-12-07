using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace Shmup {
    public class Enemy : Plane {
        [SerializeField] GameObject explosionPrefab;

        /// <summary>Every living enemy, used by the projectiles for reliable 2D hit detection.</summary>
        public static readonly List<Enemy> All = new List<Enemy>();

        [Header("Reward")]
        [Tooltip("Fuel given to the player when this enemy is destroyed.")]
        [SerializeField] int fuelPerKill = 5;
        [SerializeField] int scorePerKill = 100;

        /// <summary>Ajusta la gasolina que suelta este enemigo al caer.</summary>
        public void SetFuelReward(int amount) => fuelPerKill = Mathf.Max(0, amount);

        protected override void Die() {
            SoundManager.PlayExplosion();

            if (GameManager.Instance != null) {
                GameManager.Instance.AddScore(scorePerKill);

                if (GameManager.Instance.Player != null) {
                    GameManager.Instance.Player.AddFuel(fuelPerKill);
                    FloatingText.Spawn(transform.position + Vector3.up * 0.18f,
                        $"+{fuelPerKill} FUEL", new Color(1f, 0.75f, 0.25f));
                }

                // Count regular enemies toward the boss unlock (the UNIFRANZ
                // bonus plane is not a regular wave enemy).
                if (!(this is UnifranzPlane)) {
                    GameManager.Instance.RegisterEnemyKill();
                }
            }

            if (UnifranzQuest.Instance != null) {
                UnifranzQuest.Instance.OnEnemyKilled(transform.position);
            }

            try {
                // Explosión de 16 fases (avión destruido, restos y humo).
                ExplosionLibrary.PlayShipExplosion(transform.position, 0.62f, 1.15f, 136, 1.25f);

                if (explosionPrefab != null) {
                    Instantiate(explosionPrefab, transform.position, Quaternion.identity);
                }
            } catch (System.Exception exception) {
                Debug.LogWarning("Death VFX failed: " + exception.Message);
            }

            OnSystemDestroyed?.Invoke();
            Destroy(gameObject);
        }

        public UnityEvent OnSystemDestroyed;

        void OnEnable() {
            if (!All.Contains(this)) {
                All.Add(this);
            }
        }

        void OnDisable() {
            All.Remove(this);
        }
    }
}
