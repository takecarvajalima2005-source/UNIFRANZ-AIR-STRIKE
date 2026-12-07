using System.Collections;
using UnityEngine;

namespace Shmup {
    public class Player : Plane {
        [SerializeField] float maxFuel;
        [SerializeField] float fuelConsumptionRate;

        [Header("Respawn")]
        [Tooltip("Seconds of blinking invulnerability after spending a life.")]
        [SerializeField] float respawnInvulnerability = 2f;

        float fuel;
        bool fuelDrainEnabled = true;

        [Header("Survivability")]
        [Tooltip("Enemy shots the player can take before dying.")]
        [SerializeField] int hitsToDie = 25;

        [Header("Death sequence")]
        [Tooltip("Segundos que dura la explosión antes de reaparecer o de GAME OVER.")]
        [SerializeField] float deathExplosionTime = 1.45f;
        [SerializeField] float finalDeathExtraTime = 0.75f;

        bool deathSequencePlaying;

        /// <summary>Mientras dura la explosión de muerte no se muestra GAME OVER.</summary>
        public bool IsDeathSequencePlaying => deathSequencePlaying;

        protected override void Awake() {
            base.Awake();
            SetHitsToKill(hitsToDie);
        }

        void Start() => fuel = maxFuel;

        /// <summary>Ajusta cuántos impactos aguanta el jugador (nivel 2: 15).</summary>
        public void SetHitsToDie(int value) {
            hitsToDie = Mathf.Max(1, value);
            SetHitsToKill(hitsToDie);
        }

        public float GetFuelNormalized() => fuel / maxFuel;

        /// <summary>Permite volar sin gastar combustible mientras se revisa un mapa.</summary>
        public void SetFuelDrainEnabled(bool value) => fuelDrainEnabled = value;

        void Update() {
            if (fuelDrainEnabled) {
                fuel -= fuelConsumptionRate * Time.deltaTime;
            }

            // Quedarse sin combustible también cuesta una vida.
            if (!deathSequencePlaying && fuelDrainEnabled && fuel <= 0f) {
                Die();
            }
        }

        public void AddFuel(float amount) {
            fuel += amount;
            if (fuel > maxFuel) {
                fuel = maxFuel;
            }
        }

        protected override void Die() {
            if (!deathSequencePlaying) {
                StartCoroutine(DeathSequence());
            }
        }

        /// <summary>
        /// Explosión de 16 fases, el avión desaparece y solo después se
        /// reaparece (si quedan vidas) o se muestra GAME OVER.
        /// </summary>
        IEnumerator DeathSequence() {
            deathSequencePlaying = true;

            bool hasExtraLife = GameManager.Instance != null && GameManager.Instance.ConsumeLife();

            if (GameManager.Instance != null) {
                FloatingText.Spawn(transform.position + Vector3.up * 1.8f, "-1 VIDA",
                    new Color(1f, 0.38f, 0.32f));
            }

            SetControlsEnabled(false);
            SetVisualsActive(false);
            PlayDeathExplosion();

            yield return new WaitForSeconds(deathExplosionTime);

            if (hasExtraLife) {
                Revive();
                fuel = maxFuel;
                SetVisualsActive(true);
                SetControlsEnabled(true);
                StartCoroutine(RespawnFlash());
            } else {
                // El avión queda destruido; se deja terminar el humo antes
                // de que GameManager muestre la pantalla de GAME OVER.
                yield return new WaitForSeconds(finalDeathExtraTime);
            }

            deathSequencePlaying = false;
        }

        void PlayDeathExplosion() {
            SoundManager.PlayExplosion();
            ExplosionLibrary.PlayShipExplosion(transform.position, 1.35f, 1.75f, 150, 1.55f);

            // Cadena de fuego alrededor del avión: el mismo efecto en todos los niveles.
            for (int i = 0; i < 4; i++) {
                Vector3 offset = new Vector3(Random.Range(-1f, 1f), Random.Range(-0.5f, 0.9f), 0f);
                ExplosionLibrary.PlayBurst(transform.position + offset,
                    Random.Range(0.55f, 0.95f), 0.85f, 149, 1.4f);
            }

            // Explosión neón grande, como los efectos del nivel de Godzilla.
            ExplosionLibrary.PlayNeonBurst(transform.position, 1.5f, 0.85f, 151, 1.9f);

            ScreenShake.Shake(0.9f, 0.24f);
        }

        void SetControlsEnabled(bool value) {
            PlayerController controller = GetComponent<PlayerController>();
            if (controller != null) controller.enabled = value;
        }

        void SetVisualsActive(bool value) {
            Transform model = transform.Find("Model");
            if (model != null) model.gameObject.SetActive(value);

            Transform shadow = transform.Find("shadow");
            if (shadow != null) shadow.gameObject.SetActive(value);
        }

        IEnumerator RespawnFlash() {
            Transform modelTransform = transform.Find("Model");
            SpriteRenderer model = modelTransform != null
                ? modelTransform.GetComponent<SpriteRenderer>()
                : GetComponentInChildren<SpriteRenderer>();
            SetInvulnerable(true);

            float timer = 0f;
            while (timer < respawnInvulnerability) {
                timer += Time.deltaTime;
                if (model != null) {
                    model.enabled = Mathf.Repeat(timer, 0.14f) > 0.07f;
                }
                yield return null;
            }

            if (model != null) {
                model.enabled = true;
            }
            SetInvulnerable(false);
        }
    }
}
