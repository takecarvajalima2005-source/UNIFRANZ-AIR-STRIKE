using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Caza alienígena que sale de la nave madre en el nivel 9 (Pando).
    /// Es un aliado del jefe: cae de un solo disparo, persigue al jugador
    /// y dispara sus propios rayos, así que también puede matarlo.
    /// </summary>
    public class AlienFighter : MonoBehaviour {
        [Header("Vuelo")]
        [Tooltip("Velocidad con la que busca su posición sobre el jugador.")]
        [SerializeField] float speed = 3.1f;
        [Tooltip("Altura a la que se queda volando por encima del jugador.")]
        [SerializeField] float hoverHeight = 3.2f;
        [SerializeField] float swayAmplitude = 0.7f;
        [SerializeField] float swaySpeed = 1.6f;

        [Header("Ataque")]
        [Tooltip("Segundos entre disparos.")]
        [SerializeField] float fireInterval = 2.1f;
        [SerializeField] float firstShotDelay = 1.1f;
        [SerializeField] float shotSpeed = 6.8f;
        [SerializeField] float shotScale = 0.5f;
        [SerializeField] int shotHitPower = 1;
        [SerializeField] Color shotColor = new Color(0.85f, 0.35f, 1f);

        SpriteRenderer model;
        Transform player;
        Sprite shotSprite;
        float fireTimer;
        float phase;
        float baseOffsetX;
        bool initialized;

        /// <summary>Pinta el caza y lo deja listo para pelear.</summary>
        public void Initialize(Sprite sprite, float targetWidth, Sprite projectileSprite,
            float laneOffset = 0f, float heightOffset = 0f) {
            shotSprite = projectileSprite;
            hoverHeight += heightOffset;

            GameObject modelObject = new GameObject("Model");
            modelObject.transform.SetParent(transform, false);
            model = modelObject.AddComponent<SpriteRenderer>();
            model.sprite = sprite;
            model.sortingOrder = 89;

            if (sprite != null && sprite.bounds.size.x > 0.001f) {
                modelObject.transform.localScale = Vector3.one * (targetWidth / sprite.bounds.size.x);
            }

            // La hoja de sprites trae el caza apuntando hacia arriba.
            modelObject.transform.localRotation = Quaternion.Euler(0f, 0f, 180f);

            // Un solo impacto lo destruye.
            Enemy enemy = gameObject.AddComponent<Enemy>();
            enemy.SetHitsToKill(1);

            player = GameManager.Instance != null && GameManager.Instance.Player != null
                ? GameManager.Instance.Player.transform
                : null;

            fireTimer = Random.Range(firstShotDelay * 0.4f, firstShotDelay + fireInterval * 0.3f);
            phase = Random.Range(0f, Mathf.PI * 2f);
            baseOffsetX = laneOffset;
            initialized = true;
        }

        void Update() {
            if (!initialized) return;

            if (player == null && GameManager.Instance != null && GameManager.Instance.Player != null) {
                player = GameManager.Instance.Player.transform;
            }

            Vector3 target;
            if (player != null) {
                target = player.position + new Vector3(
                    baseOffsetX + Mathf.Sin(Time.time * swaySpeed + phase) * swayAmplitude,
                    hoverHeight,
                    0f);
            } else {
                target = transform.position + Vector3.down * 3f;
            }

            // No se sale de la pantalla: se queda dentro del combate.
            Camera cam = Camera.main;
            if (cam != null) {
                float halfWidth = cam.orthographicSize * cam.aspect - 0.7f;
                float top = cam.transform.position.y + cam.orthographicSize - 1.1f;
                target.x = Mathf.Clamp(target.x,
                    cam.transform.position.x - halfWidth,
                    cam.transform.position.x + halfWidth);
                target.y = Mathf.Min(target.y, top);
            }

            transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);

            if (player != null && model != null) {
                model.flipX = player.position.x < transform.position.x;
            }

            fireTimer -= Time.deltaTime;
            if (fireTimer <= 0f) {
                fireTimer = fireInterval * Random.Range(0.85f, 1.2f);
                Fire();
            }
        }

        void Fire() {
            if (shotSprite == null) return;

            Vector3 direction = Vector3.down;
            if (player != null) {
                direction = player.position - transform.position;
                direction.z = 0f;
                if (direction.sqrMagnitude < 0.0001f) {
                    direction = Vector3.down;
                } else {
                    direction.Normalize();
                }
            }

            direction = Quaternion.Euler(0f, 0f, Random.Range(-6f, 6f)) * direction;
            Vector3 origin = transform.position + direction * 0.35f;

            SpriteEffect.Spawn(new[] { EffectLibrary.MuzzleSmall }, origin, 0.34f, 0.12f, 0.05f,
                132, 1.35f, ShotFactory.ZAngle(direction));

            Projectile projectile = ShotFactory.Create(transform, direction, ShotLayers.EnemyShot,
                shotSpeed, 1, shotSprite, shotScale, EffectLibrary.ImpactSmall, 0.35f, shotColor);

            if (projectile != null) {
                projectile.hitPower = shotHitPower;
                Destroy(projectile.gameObject, 4.5f);
            }

            SoundManager.PlayShoot();
        }
    }
}
