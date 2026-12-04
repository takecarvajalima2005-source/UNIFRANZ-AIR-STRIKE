using System;
using UnityEngine;

namespace Shmup {
    public class Projectile : MonoBehaviour {
        [SerializeField] float speed;
        [SerializeField] int damage = 10;
        [SerializeField] GameObject muzzlePrefab;
        [SerializeField] GameObject hitPrefab;

        Transform parent;
        Rigidbody rb;

        public void SetSpeed(float speed) => this.speed = speed;
        public void SetDamage(int amount) => damage = amount;
        public void SetParent(Transform parent) => this.parent = parent;

        public Action Callback;
        public GameObject Shooter;

        [Header("Impact")]
        public Sprite[] impactFrames;
        public float impactScale = 0.55f;

        [Header("2D Hit Detection")]
        [Tooltip("True for shots fired by the player (they look for enemies in the XY plane).")]
        public bool isPlayerShot = true;
        public float hitRadius = 0.6f;

        [Tooltip("Impactos que quita al jugador. Los disparos del jefe final valen 2.")]
        public int hitPower = 1;

        [Tooltip("Cuántos de los 120 impactos del jefe suma este disparo (0 = no cuenta).")]
        public int bossHitValue = 1;

        bool consumed;
        Vector2 lastPosition;

        void Awake() => rb = GetComponent<Rigidbody>();

        void Start() {
            lastPosition = transform.position;

            // Los disparos del jefe final son más potentes: quitan 2 impactos.
            if (!isPlayerShot && hitPower <= 1 && Shooter != null) {
                bool belongsToBoss = Shooter.GetComponentInParent<Boss>() != null
                    || Shooter.GetComponentInChildren<Boss>() != null;
                if (belongsToBoss) {
                    hitPower = 2;
                }
            }

            if (muzzlePrefab != null) {
                var muzzleVFX = Instantiate(muzzlePrefab, transform.position, Quaternion.identity);
                muzzleVFX.transform.forward = gameObject.transform.forward;
                muzzleVFX.transform.SetParent(parent);
                
                DestroyParticleSystem(muzzleVFX);
                
            }
        }
        
        void Update() {
            transform.SetParent(null);
            Vector3 delta = transform.forward * (speed * Time.deltaTime);
            if (rb != null) {
                rb.MovePosition(rb.position + delta);
            } else {
                transform.position += delta;
            }

            Callback?.Invoke();

            Vector2 currentPosition = transform.position;
            if (!consumed) {
                Check2DHit(lastPosition, currentPosition);
            }
            lastPosition = currentPosition;
        }

        /// <summary>
        /// The scene is 2.5D (enemy splines and the player sit at different Z),
        /// so a pure physics hit can miss. This checks the swept XY segment and
        /// guarantees that a shot that visually touches a target damages it.
        /// </summary>
        void Check2DHit(Vector2 from, Vector2 to) {
            if (isPlayerShot) {
                for (int i = 0; i < Enemy.All.Count; i++) {
                    Enemy enemy = Enemy.All[i];
                    if (enemy == null) continue;

                    if (DistanceToSegment(enemy.transform.position, from, to) <= hitRadius) {
                        ApplyHit(enemy.gameObject, enemy.transform.position);
                        return;
                    }
                }

                Boss boss = GameManager.Instance != null ? GameManager.Instance.CurrentBoss : null;
                if (boss != null && boss.gameObject.activeInHierarchy) {
                    if (DistanceToSegment(boss.transform.position, from, to) <= boss.HitRadius) {
                        consumed = true;
                        // El impacto se dibuja donde toca de verdad (importante
                        // con jefes grandes como Godzilla), no en su centro.
                        Vector3 impactPoint = new Vector3(to.x, to.y, boss.transform.position.z);
                        SpawnImpact(impactPoint);
                        boss.TakeDamage(bossHitValue);
                        Destroy(gameObject);
                    }
                }
            } else {
                Player player = GameManager.Instance != null ? GameManager.Instance.Player : null;

                // Los disparos enemigos también pueden impactar a los drones
                // aliados. Si hay varios candidatos, daña al que esté primero
                // sobre la trayectoria del proyectil.
                AllyDrone ally = null;
                bool playerHit = false;
                float bestProgress = float.MaxValue;

                if (player != null && DistanceToSegment(player.transform.position, from, to) <= hitRadius) {
                    playerHit = true;
                    bestProgress = SegmentProgress(player.transform.position, from, to);
                }

                for (int i = 0; i < AllyDrone.All.Count; i++) {
                    AllyDrone candidate = AllyDrone.All[i];
                    if (candidate == null || !candidate.CanBeHit) continue;

                    if (DistanceToSegment(candidate.transform.position, from, to) <= hitRadius) {
                        float progress = SegmentProgress(candidate.transform.position, from, to);
                        if (progress < bestProgress) {
                            bestProgress = progress;
                            playerHit = false;
                            ally = candidate;
                        }
                    }
                }

                if (ally != null) {
                    consumed = true;
                    SpawnImpact(ally.transform.position);

                    bool wasAlive = !ally.IsDead;
                    ally.TakeDamage(damage);

                    // Regla del nivel 3: si Godzilla derriba un dron, suelta
                    // una letra UNIFRANZ.
                    if (wasAlive && ally.IsDead && IsShotFromBoss()) {
                        DropLetterAtDrone(ally.transform.position);
                    }

                    Destroy(gameObject);
                    return;
                }

                if (playerHit) {
                    ApplyPlayerHit(player, player.transform.position);
                }
            }
        }

        void ApplyPlayerHit(Player player, Vector3 position) {
            if (consumed || player == null) return;
            consumed = true;

            SpawnImpact(position);
            player.TakeHits(hitPower);
            Destroy(gameObject);
        }

        bool IsShotFromBoss() {
            if (isPlayerShot || Shooter == null) return false;
            return Shooter.GetComponentInParent<Boss>() != null
                || Shooter.GetComponentInChildren<Boss>() != null;
        }

        static void DropLetterAtDrone(Vector3 position) {
            if (Level3Director.Instance == null) return;
            if (UnifranzQuest.Instance != null) {
                UnifranzQuest.Instance.DropLetterAt(position);
            }
        }

        static float SegmentProgress(Vector3 point, Vector2 from, Vector2 to) {
            Vector2 p = point;
            Vector2 segment = to - from;
            float lengthSquared = segment.sqrMagnitude;
            if (lengthSquared < 0.0001f) return 0f;

            return Mathf.Clamp01(Vector2.Dot(p - from, segment) / lengthSquared);
        }

        static float DistanceToSegment(Vector3 point, Vector2 from, Vector2 to) {
            Vector2 p = point;
            Vector2 segment = to - from;
            float lengthSquared = segment.sqrMagnitude;
            if (lengthSquared < 0.0001f) {
                return Vector2.Distance(p, from);
            }

            float t = Mathf.Clamp01(Vector2.Dot(p - from, segment) / lengthSquared);
            return Vector2.Distance(p, from + segment * t);
        }

        void SpawnImpact(Vector3 position) {
            if (impactFrames == null || impactFrames.Length == 0) return;
            SpriteEffect.Spawn(impactFrames, position, impactScale, 0.28f, 0.07f, 130, 1.2f,
                ShotFactory.ZAngle(transform.forward));
        }

        void ApplyHit(GameObject target, Vector3 position) {
            if (consumed) return;
            consumed = true;

            SpawnImpact(position);

            Plane plane = target.GetComponent<Plane>();
            if (plane != null) {
                plane.TakeDamage(damage);
            }

            Destroy(gameObject);
        }

        void OnCollisionEnter(Collision collision) {
            if (consumed) return;
            if (Shooter != null && (collision.gameObject == Shooter || collision.transform.root == Shooter.transform)) {
                return; // ignore the shooter
            }

            Plane plane = collision.gameObject.GetComponent<Plane>();
            if (plane == null) plane = collision.transform.root.GetComponent<Plane>();

            Boss boss = collision.gameObject.GetComponent<Boss>();
            if (boss == null) boss = collision.transform.root.GetComponent<Boss>();

            AllyDrone ally = collision.gameObject.GetComponent<AllyDrone>();
            if (ally == null) ally = collision.transform.root.GetComponent<AllyDrone>();

            // Los disparos del jugador nunca dañan a sus propios aliados.
            if (ally != null && isPlayerShot) return;

            if (plane == null && boss == null && ally == null) {
                // Not a damageable target: let the shot keep flying.
                return;
            }

            consumed = true;
            Vector3 hitPoint = collision.contacts.Length > 0 ? collision.contacts[0].point : transform.position;

            if (impactFrames != null && impactFrames.Length > 0) {
                SpawnImpact(hitPoint);
            } else if (hitPrefab != null) {
                var hitVFX = Instantiate(hitPrefab, hitPoint, Quaternion.identity);
                DestroyParticleSystem(hitVFX);
            } else {
                // Impacto con sprites; nunca partículas cuadradas blancas.
                SpriteEffect.Spawn(EffectLibrary.ImpactSmall, hitPoint, 0.45f, 0.22f, 0.06f, 130, 1.15f, 0f);
            }

            if (plane != null) {
                if (plane is Player && !isPlayerShot) {
                    ((Player)plane).TakeHits(hitPower);
                } else {
                    plane.TakeDamage(damage);
                }
            }
            if (boss != null) {
                boss.TakeDamage(bossHitValue);
            }
            if (ally != null) {
                ally.TakeDamage(damage);
            }

            Destroy(gameObject);
        }
        
        void DestroyParticleSystem(GameObject vfx) {
            var ps = vfx.GetComponent<ParticleSystem>();
            if (ps == null) {
                ps = vfx.GetComponentInChildren<ParticleSystem>();
            }
            Destroy(vfx, ps.main.duration);
        }
    }
}