using System.Collections;
using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Director del nivel 3 (El Alto). El nivel es SOLO Godzilla:
    ///
    ///  1. Al empezar tiembla la pantalla y suena el grito real de Godzilla.
    ///  2. Cuando el grito termina, Godzilla aparece y empieza a atacar.
    ///  3. No hay oleadas, aliens ni drones UNIFRANZ: solo el kaiju.
    /// </summary>
    public class Level3Director : MonoBehaviour {
        public static Level3Director Instance { get; private set; }

        [Header("Introducción")]
        [SerializeField] float introShakeMagnitude = 0.26f;
        [SerializeField] int introExplosions = 14;
        [Tooltip("Si el audio del grito no se encuentra, espera este tiempo.")]
        [SerializeField] float roarFallbackDuration = 2.5f;
        [SerializeField] float maxIntroWait = 14f;

        [Header("Godzilla")]
        [SerializeField] int godzillaHits = 120;

        Boss boss;
        GodzillaBoss godzilla;
        EnemySpawner[] spawners;
        GameManager gameManager;
        bool fightStarted;
        float explosionTimer;

        void Awake() {
            Instance = this;
        }

        void OnDestroy() {
            if (Instance == this) Instance = null;
            ClearLighting();
            ScreenShake.Stop();
            SoundManager.StopGodzillaVoice();
            SoundManager.StopGodzillaMusic();
        }

        void Start() {
            gameManager = GameManager.Instance;
            spawners = FindObjectsOfType<EnemySpawner>();
            boss = gameManager != null ? gameManager.CurrentBoss : null;

            SoundManager.PlayGodzillaMusic();
            DisableOtherAircraft();
            ConfigureGodzilla();
            StartCoroutine(IntroRoutine());
        }

        /// <summary>Nivel 3: nada de aviones enemigos, aliados ni carteles.</summary>
        void DisableOtherAircraft() {
            foreach (EnemySpawner spawner in spawners) {
                if (spawner != null) spawner.StopSpawning();
            }

            foreach (UnifranzPlaneSpawner banner in FindObjectsOfType<UnifranzPlaneSpawner>()) {
                if (banner != null) {
                    banner.enabled = false;
                    Destroy(banner); // also stops its spawn coroutine
                }
            }

            // Elimina cualquier enemigo que hubiera quedado en escena.
            foreach (Enemy enemy in FindObjectsOfType<Enemy>()) {
                if (enemy != null) Destroy(enemy.gameObject);
            }
        }

        void ConfigureGodzilla() {
            if (boss == null) return;

            boss.Stages?.Clear();

            var splineAnimate = boss.GetComponent<UnityEngine.Splines.SplineAnimate>();
            if (splineAnimate != null) splineAnimate.enabled = false;

            boss.SetMinionsEnabled(false);
            boss.SetInvulnerable(true);
            boss.SetHitsToKill(gameManager != null ? gameManager.GodzillaHitsToKill : godzillaHits);
            boss.SetHitRadius(2.8f);

            godzilla = boss.GetComponent<GodzillaBoss>();
            if (godzilla == null) {
                godzilla = boss.gameObject.AddComponent<GodzillaBoss>();
            }

            godzilla.Setup();
        }

        IEnumerator IntroRoutine() {
            // 1. Temblor + grito real de Godzilla.
            SoundManager.PlayGodzillaRoar();
            float roarLength = Mathf.Clamp(SoundManager.GodzillaRoarLength, 0.8f, maxIntroWait);
            if (roarLength <= 0.01f) roarLength = roarFallbackDuration;

            float elapsed = 0f;
            float shakeTimer = 0f;
            explosionTimer = 0f;

            while (elapsed < roarLength) {
                elapsed += Time.deltaTime;

                shakeTimer -= Time.deltaTime;
                if (shakeTimer <= 0f) {
                    shakeTimer = Random.Range(0.35f, 0.8f);
                    ScreenShake.Shake(0.32f, introShakeMagnitude * Random.Range(0.7f, 1.15f));
                }

                explosionTimer -= Time.deltaTime;
                if (introExplosions > 0 && explosionTimer <= 0f) {
                    explosionTimer = Random.Range(0.3f, 0.65f);
                    introExplosions--;
                    SpawnNeonBurst();
                }

                yield return null;
            }

            // 2. El grito terminó: aparece Godzilla y comienza el combate.
            SoundManager.StopGodzillaVoice();

            Vector3 labelPosition = Camera.main != null
                ? Camera.main.transform.position + Vector3.up * 2.4f
                : transform.position;
            FloatingText.Spawn(labelPosition, "¡GODZILLA!", new Color(1f, 0.25f, 0.3f));

            if (gameManager != null) {
                gameManager.ForceSpawnBoss();
            } else if (boss != null) {
                boss.gameObject.SetActive(true);
            }

            ScreenShake.Shake(0.7f, 0.35f);
            StartGodzillaFight();
            fightStarted = true;
        }

        void SpawnNeonBurst() {
            Camera cam = Camera.main;
            if (cam == null) return;

            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;
            Vector3 center = cam.transform.position;
            Vector3 position = new Vector3(
                center.x + Random.Range(-halfWidth * 0.9f, halfWidth * 0.9f),
                center.y + Random.Range(-halfHeight * 0.9f, halfHeight * 0.9f),
                0f);

            ExplosionLibrary.PlayNeonBurst(position, Random.Range(0.7f, 1.5f),
                Random.Range(0.45f, 0.8f), 146, Random.Range(1.4f, 2.1f));
        }

        void StartGodzillaFight() {
            if (boss == null) return;

            // Boss.Awake pudo ejecutarse al activarse: se reafirman los impactos.
            boss.SetHitsToKill(gameManager != null ? gameManager.GodzillaHitsToKill : godzillaHits);
            boss.SetMinionsEnabled(false);
            boss.SetInvulnerable(false);

            if (godzilla == null) {
                godzilla = boss.GetComponent<GodzillaBoss>();
            }

            if (godzilla != null) {
                godzilla.BeginFight();
            }
        }

        void Update() {
            if (fightStarted && (boss == null || boss.IsDefeated)) {
                ClearLighting();
                SoundManager.StopGodzillaMusic();
            }
        }

        void ClearLighting() {
            if (LevelLighting.Instance != null) {
                LevelLighting.Instance.SetGodzillaFlicker(false);
                LevelLighting.Instance.SetGodzillaDarkness(0f);
                LevelLighting.Instance.SetGodzillaDaylight(0f);
            }
        }
    }
}
