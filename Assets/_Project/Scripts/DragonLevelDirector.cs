using System.Collections;
using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Director del nivel 3 (Cochabamba): el nivel es SOLO el dragón de tres
    /// cabezas. Sin oleadas, sin aliados y sin otros enemigos.
    /// </summary>
    public class DragonLevelDirector : MonoBehaviour {
        [Header("Jefe")]
        [Tooltip("Impactos que aguanta el dragón.")]
        [SerializeField] int dragonHits = 150;
        [SerializeField] float introDelay = 1.6f;

        Boss boss;
        DragonBoss dragon;
        GameManager gameManager;
        bool fightStarted;

        void Start() {
            gameManager = GameManager.Instance;
            boss = gameManager != null ? gameManager.CurrentBoss : null;

            DisableOtherAircraft();
            ConfigureDragon();
            StartCoroutine(IntroRoutine());
        }

        void DisableOtherAircraft() {
            foreach (EnemySpawner spawner in FindObjectsOfType<EnemySpawner>()) {
                if (spawner != null) spawner.StopSpawning();
            }

            foreach (UnifranzPlaneSpawner banner in FindObjectsOfType<UnifranzPlaneSpawner>()) {
                if (banner != null) {
                    banner.enabled = false;
                    Destroy(banner);
                }
            }

            foreach (Enemy enemy in FindObjectsOfType<Enemy>()) {
                if (enemy != null) Destroy(enemy.gameObject);
            }
        }

        void ConfigureDragon() {
            if (boss == null) return;

            boss.Stages?.Clear();

            var splineAnimate = boss.GetComponent<UnityEngine.Splines.SplineAnimate>();
            if (splineAnimate != null) splineAnimate.enabled = false;

            boss.SetMinionsEnabled(false);
            boss.SetInvulnerable(true);
            boss.SetHitsToKill(dragonHits);

            dragon = boss.GetComponent<DragonBoss>();
            if (dragon == null) {
                dragon = boss.gameObject.AddComponent<DragonBoss>();
            }
            dragon.Setup();
        }

        IEnumerator IntroRoutine() {
            yield return new WaitForSeconds(introDelay);

            Camera cam = Camera.main;
            if (cam != null) {
                FloatingText.Spawn(cam.transform.position + Vector3.up * 2.6f,
                    "¡DRAGÓN DE 3 CABEZAS!", new Color(1f, 0.84f, 0.22f));
            }
            ScreenShake.Shake(0.7f, 0.28f);

            if (gameManager != null) {
                gameManager.ForceSpawnBoss();
            } else if (boss != null) {
                boss.gameObject.SetActive(true);
            }

            // Boss.Awake pudo reiniciar los impactos al activarse: se reafirman.
            if (boss != null) {
                boss.SetHitsToKill(dragonHits);
                boss.SetMinionsEnabled(false);
            }

            if (dragon == null && boss != null) {
                dragon = boss.GetComponent<DragonBoss>();
            }

            if (dragon != null) {
                dragon.BeginFight();
            }

            fightStarted = true;
        }

        void Update() {
            if (fightStarted && (boss == null || boss.IsDefeated)) {
                fightStarted = false;
                if (dragon != null) dragon.StopFight();
            }
        }

        void OnDestroy() {
            ScreenShake.Stop();
        }
    }
}
