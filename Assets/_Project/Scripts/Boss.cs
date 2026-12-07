using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Shmup {
    public class Boss : MonoBehaviour {
        [SerializeField] float maxHealth = 100f;
        [SerializeField] GameObject explosionPrefab;
        [Tooltip("Player shots needed to destroy the boss.")]
        [SerializeField] int hitsToKill = 60;
        [Tooltip("Puntos que da cada impacto al jefe.")]
        [SerializeField] int scorePerHit = 25;
        [Tooltip("Puntos extra al destruir al jefe.")]
        [SerializeField] int scoreOnDefeat = 3000;
        float health;
        int hitsTaken;
        bool defeated;
        bool initialized;
        
        Collider bossCollider;

        /// <summary>Radio (en unidades) con el que las balas detectan al jefe.</summary>
        public float HitRadius { get; private set; } = 1.7f;

        public List<BossStage> Stages;
        int currentStage = 0;
        bool invulnerable;
        bool minionsEnabled = true;

        [Header("Minions")]
        [SerializeField] int minionsPerBurst = 3;
        [SerializeField] float minionSpawnInterval = 4f;
        [SerializeField] float minionHorizontalSpread = 1.2f;
        [SerializeField] float retreatStep = 1.5f;

        EnemySpawner enemySpawner;
        float minionTimer;

        public event Action OnHealthChanged;

        void Awake() {
            bossCollider = GetComponent<Collider>();

            // Requisito del juego: los jefes finales de ambos niveles caen
            // exactamente con 60 impactos.
            hitsToKill = 60;
        }

        void Start() {
            health = maxHealth;
            initialized = true;
            bossCollider.enabled = true;
            enemySpawner = FindObjectOfType<EnemySpawner>();

            if (Stages != null && Stages.Count > 0) {
                foreach (var system in Stages.SelectMany(stage => stage.enemySystems)) {
                    system.OnSystemDestroyed.AddListener(CheckStageComplete);
                }

                InitializeStage();
            }
        }

        void Update() {
            // A defeated boss must never keep releasing minions.
            if (defeated || enemySpawner == null || !minionsEnabled) return;

            minionTimer += Time.deltaTime;
            if (minionTimer >= minionSpawnInterval) {
                minionTimer = 0f;
                SpawnMinions();
                RetreatUp();
            }
        }

        void SpawnMinions() {
            for (int i = 0; i < minionsPerBurst; i++) {
                float offset = (i - (minionsPerBurst - 1) * 0.5f) * minionHorizontalSpread;
                Vector3 spawnPos = transform.position + new Vector3(offset, -0.8f, 0f);
                enemySpawner.SpawnEnemyAt(spawnPos);
            }
        }

        void RetreatUp() {
            // Stop following the boss spline so the retreat sticks
            var splineAnimate = GetComponent<UnityEngine.Splines.SplineAnimate>();
            if (splineAnimate != null && splineAnimate.enabled) {
                splineAnimate.Pause();
            }
            transform.position += Vector3.up * retreatStep;
        }
        
        // Full health until Start runs, so a hidden boss is never "already dead".
        public float GetHealthNormalized() {
            if (!initialized) return 1f;
            return Mathf.Clamp01(1f - hitsTaken / (float)hitsToKill);
        }

        public void TakeDamage(int amount) {
            if (defeated || invulnerable) return;

            // Fixed hit count so the boss always takes the same number of shots,
            // regardless of which weapon the player is carrying. Algunos
            // disparos aliados suman 0 para que no puedan matar al jefe solos.
            int hits = Mathf.Max(0, amount);
            if (hits == 0) return;

            hitsTaken += hits;
            if (scorePerHit > 0 && GameManager.Instance != null) {
                GameManager.Instance.AddScore(scorePerHit * hits);
            }
            OnHealthChanged?.Invoke();
            if (hitsTaken >= hitsToKill) {
                defeated = true;
                BossDefeated();
            }
        }

        /// <summary>Bloquea el daño (usado en la pasada de presentación).</summary>
        public void SetInvulnerable(bool value) => invulnerable = value;

        /// <summary>Ajusta los impactos que aguanta el jefe (Godzilla: 120).</summary>
        public void SetHitsToKill(int value) {
            hitsToKill = Mathf.Max(1, value);
            hitsTaken = 0;
        }

        /// <summary>Agranda el área donde las balas detectan al jefe.</summary>
        public void SetHitRadius(float value) => HitRadius = Mathf.Max(0.3f, value);

        /// <summary>True mientras el jefe no puede recibir daño (pasada de intro).</summary>
        public bool IsInvulnerable => invulnerable;

        /// <summary>True cuando el jefe ya fue destruido.</summary>
        public bool IsDefeated => defeated;

        /// <summary>Activa o desactiva la salida de minions del jefe.</summary>
        public void SetMinionsEnabled(bool value) => minionsEnabled = value;

        void CheckStageComplete() {
            if (Stages[currentStage].IsStageComplete()) {
                AdvanceToNextStage();
            }
        }

        void AdvanceToNextStage() {
            currentStage++;
            bossCollider.enabled = true;

            if (currentStage < Stages.Count) {
                InitializeStage();
            }
        }

        void InitializeStage() {
            Stages[currentStage].InitializeStage();
            bossCollider.enabled = true;
        }

        // Boss damage is handled by the projectile's 2D hit detection so each
        // shot counts exactly once (60 shots to kill). Physics collisions are
        // intentionally ignored here to avoid double counting a single shot.
        void OnCollisionEnter(Collision other) { }

        void BossDefeated() {
            Debug.Log("Boss defeated!");

            // Guarantee the results screen even if something else happens the
            // same frame (the player dying, a delayed health read, etc.).
            if (GameManager.Instance != null) {
                if (scoreOnDefeat > 0) GameManager.Instance.AddScore(scoreOnDefeat);
                GameManager.Instance.OnBossDefeated();
            }

            bossCollider.enabled = false;

            AlienBossWeapons weapons = GetComponent<AlienBossWeapons>();
            if (weapons != null) weapons.StopAttacking();

            if (explosionPrefab != null) {
                Instantiate(explosionPrefab, transform.position, Quaternion.identity);
            }

            // Cadena de explosiones de destrucción sobre todo el tamaño del jefe.
            SpriteRenderer bossModel = GetComponentInChildren<SpriteRenderer>();
            Vector2 size = bossModel != null
                ? new Vector2(bossModel.bounds.size.x, bossModel.bounds.size.y)
                : new Vector2(4f, 3f);

            BossDestruction.Play(transform.position, size, 18, 2.35f);

            // Explosión neón morada sobre la silueta (Godzilla / nave alien).
            ExplosionLibrary.PlayNeonBurst(transform.position, Mathf.Max(1.6f, size.x * 0.55f), 1.5f, 149, 2.1f);
            ScreenShake.Shake(1.4f, 0.32f);

            // Remove the boss so it cannot keep moving or spawning minions.
            Destroy(gameObject);
        }
    }
}