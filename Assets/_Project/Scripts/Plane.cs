using UnityEngine;

namespace Shmup {
    public abstract class Plane : MonoBehaviour {
        [SerializeField] int maxHealth;
        [Tooltip("If greater than 0, the plane dies after this many hits (ignores health).")]
        [SerializeField] int hitsToKill;
        int health;
        int hitsTaken;
        bool invulnerable;
        protected bool IsDead { get; private set; }

        protected virtual void Awake() => health = maxHealth;

        public void SetMaxHealth(int amount) => maxHealth = amount;

        /// <summary>Makes this plane die after a fixed number of hits.</summary>
        public void SetHitsToKill(int value) => hitsToKill = value;

        public void SetInvulnerable(bool value) => invulnerable = value;

        public void TakeDamage(int amount) {
            if (invulnerable || IsDead) return;
            if (this is Player) SoundManager.PlayHit();

            if (hitsToKill > 0) {
                hitsTaken++;
                if (hitsTaken >= hitsToKill) {
                    IsDead = true;
                    Die();
                }
                return;
            }

            health -= amount;
            if (health <= 0) {
                IsDead = true;
                Die();
            }
        }

        /// <summary>
        /// Impacto que consume varios "hits" a la vez. Se usa para los disparos
        /// potenciados del jefe final (cada proyectil quita 2 impactos).
        /// </summary>
        public void TakeHits(int hits) {
            if (invulnerable || IsDead) return;
            if (this is Player) SoundManager.PlayHit();

            int amount = Mathf.Max(1, hits);

            if (hitsToKill > 0) {
                hitsTaken += amount;
                if (hitsTaken >= hitsToKill) {
                    IsDead = true;
                    Die();
                }
                return;
            }

            health -= amount;
            if (health <= 0) {
                IsDead = true;
                Die();
            }
        }

        public void AddHealth(int amount) {
            if (hitsToKill > 0) {
                // Hit-based plane: convert the HP reward into healed hits.
                float hpPerHit = maxHealth > 0 ? maxHealth / (float)hitsToKill : 1f;
                int hitsHealed = Mathf.Max(1, Mathf.RoundToInt(amount / hpPerHit));
                hitsTaken = Mathf.Max(0, hitsTaken - hitsHealed);
                return;
            }

            health += amount;
            if (health > maxHealth) {
                health = maxHealth;
            }
        }

        /// <summary>Restores the plane to full health, used when the player spends a life.</summary>
        public void Revive() {
            health = maxHealth;
            hitsTaken = 0;
            IsDead = false;
        }

        public float GetHealthNormalized() {
            if (hitsToKill > 0) {
                return Mathf.Clamp01(1f - hitsTaken / (float)hitsToKill);
            }
            return maxHealth <= 0 ? 0f : health / (float) maxHealth;
        }

        protected abstract void Die();
    }
}
