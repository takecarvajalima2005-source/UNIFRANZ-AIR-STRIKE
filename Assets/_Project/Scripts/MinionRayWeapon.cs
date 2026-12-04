using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Mini rayo que dispara cada aliado del jefe final (nivel 2).
    /// Apunta al jugador y cada impacto cuenta como un disparo recibido.
    /// </summary>
    public class MinionRayWeapon : MonoBehaviour {
        [Header("Cadencia")]
        [Tooltip("Segundos entre mini rayos.")]
        [SerializeField] float fireInterval = 2.8f;
        [Tooltip("Retardo inicial máximo para que no disparen todos a la vez.")]
        [SerializeField] float firstShotDelay = 1.4f;

        [Header("Rayo")]
        [SerializeField] float raySpeed = 7f;
        [SerializeField] int damage = 1;
        [SerializeField] float visualScale = 0.55f;
        [SerializeField] Color rayColor = new Color(1f, 0.22f, 0.45f);

        Sprite raySprite;
        Sprite beamSprite;
        float timer;
        float delay;

        void Awake() {
            raySprite = Resources.Load<Sprite>("Enemies/alien_shot");
            beamSprite = Resources.Load<Sprite>("Allies/ally_beam");
            delay = Random.Range(0f, firstShotDelay);
        }

        void Update() {
            delay -= Time.deltaTime;
            if (delay > 0f) return;

            timer += Time.deltaTime;
            if (timer < fireInterval) return;
            timer -= fireInterval;
            Fire();
        }

        void Fire() {
            Player player = GameManager.Instance != null ? GameManager.Instance.Player : null;

            // Los aliens pequeños prefieren al dron aliado más cercano; si no
            // hay ninguno, atacan al jugador.
            Transform target = null;
            AllyDrone ally = AllyDrone.FindClosest(transform.position, 9f);
            if (ally != null) target = ally.transform;
            else if (player != null) target = player.transform;

            Vector3 direction = Vector3.down;
            if (target != null) {
                direction = target.position - transform.position;
                direction.z = 0f;
                if (direction.sqrMagnitude < 0.0001f) {
                    direction = Vector3.down;
                } else {
                    direction.Normalize();
                }
            }

            SpawnBeamFlash(direction);

            ShotFactory.Create(transform, direction, ShotLayers.EnemyShot, raySpeed, damage,
                raySprite, visualScale, null, 0f, rayColor);
        }

        /// <summary>Destello del rayo largo de la hoja de sprites.</summary>
        void SpawnBeamFlash(Vector3 direction) {
            if (beamSprite == null) return;

            float zRotation = Mathf.Atan2(-direction.x, direction.y) * Mathf.Rad2Deg;
            Vector3 center = transform.position + direction * 1.45f;
            SpriteEffect.Spawn(new[] { beamSprite }, center, 0.8f, 0.16f, 0.16f, 128, 1f, zRotation);
        }
    }
}
