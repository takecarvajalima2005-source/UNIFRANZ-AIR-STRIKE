using System.Collections.Generic;
using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Dron aliado UNIFRANZ. Lo invoca <see cref="AllySquadron"/> al pulsar
    /// el botón de aliados.
    ///
    /// Comportamiento:
    ///  1. Entra desde abajo y se alinea en formación de V.
    ///  2. Tras una breve pausa se dispersa solo.
    ///  3. Vuela hacia el jefe (avión grande / nave alienígena) o al enemigo
    ///     más cercano y le dispara orbes de plasma.
    ///  4. Aguanta exactamente 3 impactos enemigos.
    /// </summary>
    public class AllyDrone : MonoBehaviour {
        /// <summary>Todos los drones vivos, usados por los proyectiles enemigos.</summary>
        public static readonly List<AllyDrone> All = new List<AllyDrone>();

        [Header("Supervivencia")]
        [Tooltip("Impactos enemigos que aguanta el dron.")]
        [SerializeField] int hitsToDie = 3;

        [Header("Vuelo")]
        [SerializeField] float moveSpeed = 9f;
        [Tooltip("Distancia a la que orbita su objetivo.")]
        [SerializeField] float engageDistance = 3.1f;
        [Tooltip("Pausa en formación antes de dispersarse.")]
        [SerializeField] float holdTime = 0.7f;
        [SerializeField] float orbitSpeed = 42f;

        [Header("Ataque")]
        [SerializeField] float fireInterval = 0.7f;
        [SerializeField] float shotSpeed = 12f;
        [SerializeField] int shotDamage = 10;
        [SerializeField] float fireRange = 14f;

        enum Phase { Entering, Holding, Dispersed }

        Phase phase;
        SpriteRenderer model;
        Sprite idleSprite;
        Sprite fireSprite;
        Sprite orbSprite;
        Sprite boomSprite;

        Vector3 formationSlot;
        Vector3 roamOffset;
        Transform target;
        Transform player;
        int index;
        int hitsTaken;
        bool dead;
        bool invulnerable = true;
        float phaseTimer;
        float fireTimer;
        float retargetTimer;
        float flashTimer;
        float muzzleTimer;
        float orbitAngle;
        float orbitDirection = 1f;
        int bossShotCounter;

        /// <summary>Los disparos enemigos pueden dañarlo una vez terminó la formación.</summary>
        public bool CanBeHit => !dead && !invulnerable;

        /// <summary>True cuando el dron ya fue derribado.</summary>
        public bool IsDead => dead;

        public int HitsRemaining => Mathf.Max(0, hitsToDie - hitsTaken);

        public void Initialize(int droneIndex, Vector3 slot, Sprite idle, Sprite firing, Sprite orb, Sprite boom) {
            index = droneIndex;
            formationSlot = slot;
            idleSprite = idle;
            fireSprite = firing;
            orbSprite = orb;
            boomSprite = boom;

            transform.position = new Vector3(transform.position.x, transform.position.y, 0f);
            orbitAngle = (index * 90f + Random.Range(-25f, 25f)) * Mathf.Deg2Rad;
            orbitDirection = (index % 2 == 0) ? 1f : -1f;

            BuildVisuals();
        }

        void BuildVisuals() {
            GameObject modelGo = new GameObject("Model");
            modelGo.transform.SetParent(transform, false);
            model = modelGo.AddComponent<SpriteRenderer>();
            model.sortingOrder = 93;
            ShowIdleSprite();
        }

        void ShowIdleSprite() {
            if (model == null || idleSprite == null) return;
            model.sprite = idleSprite;
            FitSprite(idleSprite, 1.05f);
        }

        void ShowFireSprite() {
            if (model == null) return;
            if (fireSprite == null) {
                ShowIdleSprite();
                return;
            }

            model.sprite = fireSprite;
            FitSprite(fireSprite, 1.3f);
        }

        void FitSprite(Sprite sprite, float targetWidth) {
            float spriteWidth = sprite.bounds.size.x;
            if (spriteWidth > 0.001f) {
                model.transform.localScale = Vector3.one * (targetWidth / spriteWidth);
            }
        }

        void OnEnable() {
            if (!All.Contains(this)) All.Add(this);
        }

        void OnDisable() {
            All.Remove(this);
        }

        void Start() {
            GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
            if (playerObject != null) player = playerObject.transform;
        }

        void Update() {
            if (dead) return;

            float dt = Time.deltaTime;

            if (flashTimer > 0f) {
                flashTimer -= dt;
            }
            if (muzzleTimer > 0f) {
                muzzleTimer -= dt;
                if (muzzleTimer <= 0f) ShowIdleSprite();
            }
            if (model != null) {
                model.color = flashTimer > 0f ? new Color(1f, 0.35f, 0.3f) : Color.white;
            }

            phaseTimer += dt;
            switch (phase) {
                case Phase.Entering:
                    UpdateEntering(dt);
                    break;
                case Phase.Holding:
                    UpdateHolding();
                    break;
                case Phase.Dispersed:
                    UpdateCombat(dt);
                    break;
            }

            ClampIfInsideView();
        }

        void ClampIfInsideView() {
            // Durante la entrada viene desde debajo de la cámara: no lo
            // teletransportes al borde hasta que termine la formación.
            if (phase == Phase.Entering) return;
            ClampToCamera();
        }

        void UpdateEntering(float dt) {
            transform.position = Vector3.MoveTowards(transform.position, formationSlot, moveSpeed * dt);

            if ((transform.position - formationSlot).sqrMagnitude <= 0.02f || phaseTimer >= 2.5f) {
                phase = Phase.Holding;
                phaseTimer = 0f;
            }
        }

        void UpdateHolding() {
            if (phaseTimer < holdTime) return;

            phase = Phase.Dispersed;
            phaseTimer = 0f;
            invulnerable = false;

            float angle = Random.Range(0f, Mathf.PI * 2f);
            roamOffset = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * Random.Range(2.2f, 3.4f);
            retargetTimer = 0f;
        }

        void UpdateCombat(float dt) {
            retargetTimer -= dt;
            if (retargetTimer <= 0f || !IsTargetValid(target)) {
                retargetTimer = 0.5f;
                target = FindTarget();
            }

            MoveInCombat(dt);

            if (target == null) return;
            fireTimer += dt;
            if (fireTimer >= fireInterval) {
                fireTimer = 0f;
                Fire();
            }
        }

        void MoveInCombat(float dt) {
            Vector3 desiredPoint;

            if (target != null) {
                Vector3 toTarget = target.position - transform.position;
                toTarget.z = 0f;
                float distance = toTarget.magnitude;

                orbitAngle += orbitSpeed * Mathf.Deg2Rad * orbitDirection * dt;

                // Si está lejos vuela directo; si está cerca orbita al objetivo.
                if (distance > engageDistance + 1.2f) {
                    desiredPoint = target.position;
                } else {
                    Vector3 offset = new Vector3(Mathf.Cos(orbitAngle), Mathf.Sin(orbitAngle), 0f) * engageDistance;
                    // Contra jefes se queda por debajo para no salirse de la pantalla.
                    if (IsBossTarget()) offset.y = -Mathf.Abs(offset.y) - 0.6f;
                    desiredPoint = target.position + offset;
                }
            } else {
                Vector3 anchor = player != null ? player.position : transform.position;
                desiredPoint = anchor + roamOffset;
            }

            transform.position = Vector3.MoveTowards(transform.position, desiredPoint, moveSpeed * dt);
        }

        bool IsBossTarget() {
            if (target == null) return false;
            Boss boss = GameManager.Instance != null ? GameManager.Instance.CurrentBoss : null;
            return boss != null && target == boss.transform;
        }

        Transform FindTarget() {
            Boss boss = GameManager.Instance != null ? GameManager.Instance.CurrentBoss : null;
            if (boss != null && boss.gameObject.activeInHierarchy && !boss.IsInvulnerable && !boss.IsDefeated) {
                return boss.transform;
            }

            Enemy best = null;
            float bestDistance = fireRange * fireRange;

            for (int i = 0; i < Enemy.All.Count; i++) {
                Enemy enemy = Enemy.All[i];
                if (enemy == null || enemy is UnifranzPlane) continue;
                if (!enemy.gameObject.activeInHierarchy || enemy.GetHealthNormalized() <= 0f) continue;

                Vector3 delta = enemy.transform.position - transform.position;
                delta.z = 0f;
                float distance = delta.sqrMagnitude;
                if (distance < bestDistance) {
                    bestDistance = distance;
                    best = enemy;
                }
            }

            return best != null ? best.transform : null;
        }

        static bool IsTargetValid(Transform candidate) {
            return candidate != null && candidate.gameObject.activeInHierarchy;
        }

        void Fire() {
            if (target == null) return;

            Vector3 direction = target.position - transform.position;
            direction.z = 0f;
            if (direction.sqrMagnitude < 0.0001f) {
                direction = Vector3.up;
            } else {
                direction.Normalize();
            }

            Projectile projectile = ShotFactory.Create(transform, direction, ShotLayers.PlayerShot, shotSpeed,
                shotDamage, orbSprite, 0.34f, EffectLibrary.ImpactMedium, 0.4f,
                new Color(1f, 0.32f, 0.42f, 0.8f));

            // Los drones ayudan, pero el jefe debe caer principalmente por el
            // jugador: solo 1 de cada 3 orbes cuenta para los 120 impactos.
            projectile.bossHitValue = (bossShotCounter++ % 3 == 0) ? 1 : 0;

            Destroy(projectile.gameObject, 2f);

            ShotFactory.SpawnMuzzle(EffectLibrary.MuzzleSmall,
                transform.position + direction * 0.42f, direction, 0.22f);

            muzzleTimer = 0.09f;
            ShowFireSprite();
        }

        void ClampToCamera() {
            Camera cam = Camera.main;
            if (cam == null) return;

            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;
            Vector3 center = cam.transform.position;

            Vector3 position = transform.position;
            float minX = center.x - halfWidth + 0.7f;
            float maxX = center.x + halfWidth - 0.7f;
            float minY = center.y - halfHeight + 0.7f;
            float maxY = center.y + halfHeight - 0.9f;

            // Si la cámara es más estrecha que los márgenes, usa el centro.
            if (minX > maxX) position.x = center.x;
            else position.x = Mathf.Clamp(position.x, minX, maxX);

            if (minY > maxY) position.y = center.y;
            else position.y = Mathf.Clamp(position.y, minY, maxY);

            position.z = 0f;
            transform.position = position;
        }

        /// <summary>Recibe el impacto de un disparo enemigo.</summary>
        public void TakeDamage(int amount) {
            if (!CanBeHit) return;
            // Durante la pelea del dragón (nivel 3) los aliados no mueren:
            // el dragón solo debe dañar al jugador.
            if (DragonBoss.ActiveFight) return;

            hitsTaken++;
            flashTimer = 0.12f;

            if (hitsTaken >= hitsToDie) {
                Die();
            } else {
                SoundManager.PlayHit();
            }
        }

        /// <summary>Godzilla derriba al dron (contacto o rayo).</summary>
        public void KillByBoss() {
            if (dead) return;
            // El dragón del nivel 3 nunca derriba a los aliados.
            if (DragonBoss.ActiveFight) return;
            Die();
        }

        void Die() {
            if (dead) return;
            dead = true;

            SoundManager.PlayExplosion();

            // Explosión neón morada (hoja de Godzilla) para todos los drones.
            ExplosionLibrary.PlayNeonBurst(transform.position, 1.25f, 0.6f, 148, 1.9f);

            if (boomSprite != null) {
                SpriteEffect.Spawn(new[] { boomSprite }, transform.position, 1.15f, 0.38f, 0.08f,
                    135, 1.45f, Random.Range(0f, 360f));
            }

            ScreenShake.Shake(0.22f, 0.045f);

            Destroy(gameObject);
        }

        /// <summary>Dron aliado vivo más cercano (lo usan los rayos enemigos).</summary>
        public static AllyDrone FindClosest(Vector3 position, float maxDistance) {
            AllyDrone best = null;
            float bestDistance = maxDistance * maxDistance;

            for (int i = 0; i < All.Count; i++) {
                AllyDrone drone = All[i];
                if (drone == null || !drone.CanBeHit) continue;

                Vector3 delta = drone.transform.position - position;
                delta.z = 0f;
                float distance = delta.sqrMagnitude;
                if (distance < bestDistance) {
                    bestDistance = distance;
                    best = drone;
                }
            }

            return best;
        }
    }
}
