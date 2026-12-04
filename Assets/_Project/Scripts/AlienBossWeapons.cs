using System.Collections;
using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Ataques del jefe alien del nivel 2. Se añade en tiempo de ejecución al
    /// objeto del jefe para no tocar el prefab original.
    ///
    /// Dos patrones que se alternan:
    ///  - Doble rayo: dos rayos seguidos, con una pausa corta entre ellos.
    ///  - Disparo disperso: abanico de proyectiles.
    /// </summary>
    [RequireComponent(typeof(Boss))]
    public class AlienBossWeapons : MonoBehaviour {
        [Header("Doble rayo")]
        [Tooltip("Cantidad de rayos por ráfaga.")]
        [SerializeField] int raysPerBurst = 2;
        [Tooltip("Pausa entre un rayo y el siguiente.")]
        [SerializeField] float pauseBetweenRays = 0.45f;
        [SerializeField] float raySpeed = 10f;

        [Header("Disparo disperso")]
        [Tooltip("Cantidad de proyectiles del abanico.")]
        [SerializeField] int spreadCount = 9;
        [Tooltip("Apertura total del abanico en grados.")]
        [SerializeField] float spreadAngle = 55f;
        [SerializeField] float spreadSpeed = 6.5f;

        [Header("Cadencia")]
        [Tooltip("Pausa entre ataques.")]
        [SerializeField] float attackInterval = 2.8f;
        [SerializeField] float introDelay = 0.8f;

        [Header("Proyectil")]
        [SerializeField] int damage = 1;
        [SerializeField] float visualScale = 1f;
        [SerializeField] Color rayColor = new Color(1f, 0.25f, 0.35f);
        [SerializeField] Color spreadColor = new Color(1f, 0.55f, 0.15f);

        Sprite projectileSprite;
        Boss boss;
        Transform leftGun;
        Transform rightGun;
        float timer;
        bool attacking;
        bool alternate;
        bool bursting;
        Coroutine burstRoutine;

        /// <summary>Un solo ataque de presentación y se detiene.</summary>
        public void BeginIntroVolley() {
            attacking = true;
            bursting = false;
            timer = attackInterval - introDelay;
        }

        /// <summary>Empieza el bucle de ataques del jefe final.</summary>
        public void BeginFinalPhase() {
            attacking = true;
            bursting = false;
            timer = 0f;
        }

        public void StopAttacking() {
            attacking = false;
            bursting = false;

            if (burstRoutine != null) {
                StopCoroutine(burstRoutine);
                burstRoutine = null;
            }
        }

        void Awake() {
            boss = GetComponent<Boss>();
            projectileSprite = Resources.Load<Sprite>("Enemies/alien_shot");

            leftGun = CreateGun("GunL", new Vector3(-0.55f, -0.35f, 0f));
            rightGun = CreateGun("GunR", new Vector3(0.55f, -0.35f, 0f));
        }

        Transform CreateGun(string gunName, Vector3 localPosition) {
            Transform existing = transform.Find(gunName);
            if (existing != null) return existing;

            GameObject gun = new GameObject(gunName);
            gun.transform.SetParent(transform, false);
            gun.transform.localPosition = localPosition;
            return gun.transform;
        }

        void Update() {
            if (!attacking || boss == null) return;

            timer += Time.deltaTime;
            if (bursting || timer < attackInterval) return;

            timer = 0f;
            alternate = !alternate;

            if (alternate) {
                burstRoutine = StartCoroutine(RayBurst());
            } else {
                FireSpread();
            }
        }

        /// <summary>Dos rayos seguidos, con una pausa entre ellos.</summary>
        IEnumerator RayBurst() {
            bursting = true;

            for (int i = 0; i < raysPerBurst; i++) {
                if (!attacking) break;

                Transform gun = (i % 2 == 0) ? leftGun : rightGun;
                Spawn(gun, Vector3.down, raySpeed, rayColor);
                SoundManager.PlayShoot();

                if (i < raysPerBurst - 1) {
                    yield return new WaitForSeconds(pauseBetweenRays);
                }
            }

            bursting = false;
            burstRoutine = null;
        }

        void FireSpread() {
            float middle = (spreadCount - 1) * 0.5f;

            for (int i = 0; i < spreadCount; i++) {
                float step = spreadCount > 1 ? spreadAngle / (spreadCount - 1) : 0f;
                float angle = -spreadAngle * 0.5f + step * i;
                Vector3 direction = Quaternion.Euler(0f, 0f, angle) * Vector3.down;
                Transform gun = (i < middle) ? leftGun : rightGun;
                Spawn(gun, direction, spreadSpeed, spreadColor);
            }

            SoundManager.PlayShoot();
        }

        void Spawn(Transform firePoint, Vector3 direction, float speed, Color color) {
            Projectile projectile = ShotFactory.Create(firePoint, direction.normalized, ShotLayers.EnemyShot,
                speed, damage, projectileSprite, visualScale, null, 0f, color);

            if (projectile != null) {
                // Los disparos del jefe final quitan 2 impactos al jugador.
                projectile.hitPower = 2;
            }
        }
    }
}
