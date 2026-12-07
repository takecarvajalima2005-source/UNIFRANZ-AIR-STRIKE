using System.Collections;
using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Director del nivel 9 (Pando), que antes era solo un mapa sin jefe.
    ///
    ///  1. Aparece la nave madre alienígena con su aviso y temblor de pantalla.
    ///  2. Suelta a sus 12 cazas aliados (caen de un disparo y también atacan).
    ///  3. La nave se retira cuando termina de soltar a su escolta.
    ///  4. Al destruir todos los cazas, la nave vuelve como jefe final: aguanta
    ///     160 disparos y ataca con ráfagas seguidas y dos orbes potentes.
    /// </summary>
    public class Level9Director : MonoBehaviour {
        public static Level9Director Instance { get; private set; }

        [Header("Jefe")]
        [Tooltip("Disparos que necesita la nave madre para caer como jefe final.")]
        [SerializeField] int mothershipHits = 160;
        [Tooltip("Pausa antes de que aparezca la nave (deja arrancar la escena).")]
        [SerializeField] float introDelay = 1.4f;

        Boss boss;
        AlienMothershipBoss mothership;
        GameManager gameManager;
        bool fightStarted;
        bool finalStarted;
        bool fastTest;

        public bool FinalStarted => finalStarted;

        /// <summary>Atajo de pruebas (-fastalien): destruye la escolta para llegar al jefe final.</summary>
        public void EnableFastTest() => fastTest = true;

        void Awake() {
            Instance = this;
        }

        void OnDestroy() {
            if (Instance == this) Instance = null;
            ScreenShake.Stop();
        }

        void Start() {
            gameManager = GameManager.Instance;
            boss = gameManager != null ? gameManager.CurrentBoss : null;

            DisableOtherAircraft();
            ConfigureMothership();
            StartCoroutine(IntroRoutine());
        }

        /// <summary>Nivel 9: solo la nave madre y sus cazas, sin oleadas ni carteles.</summary>
        void DisableOtherAircraft() {
            foreach (EnemySpawner spawner in FindObjectsOfType<EnemySpawner>()) {
                if (spawner != null) spawner.StopSpawning();
            }

            foreach (UnifranzPlaneSpawner banner in FindObjectsOfType<UnifranzPlaneSpawner>()) {
                if (banner != null) {
                    banner.enabled = false;
                    Destroy(banner); // también detiene su corrutina de aparición
                }
            }

            foreach (Enemy enemy in FindObjectsOfType<Enemy>()) {
                if (enemy != null) Destroy(enemy.gameObject);
            }
        }

        void ConfigureMothership() {
            if (boss == null) return;

            boss.Stages?.Clear();

            var splineAnimate = boss.GetComponent<UnityEngine.Splines.SplineAnimate>();
            if (splineAnimate != null) splineAnimate.enabled = false;

            boss.SetMinionsEnabled(false);
            boss.SetInvulnerable(true);

            mothership = boss.GetComponent<AlienMothershipBoss>();
            if (mothership == null) {
                mothership = boss.gameObject.AddComponent<AlienMothershipBoss>();
            }

            mothership.Setup();
        }

        IEnumerator IntroRoutine() {
            fightStarted = true;

            // Se espera un momento para que UnifranzQuest termine de ocultar
            // el jefe al arrancar la escena.
            yield return new WaitForSeconds(introDelay);

            // Activa el objeto del jefe y marca la pelea en GameManager.
            if (gameManager != null) {
                gameManager.ForceSpawnBoss();
            } else if (boss != null) {
                boss.gameObject.SetActive(true);
            }

            if (boss != null) {
                // Boss.Awake fuerza 60 impactos al activarse: se reafirman los 160.
                boss.SetHitsToKill(mothershipHits);
                boss.SetMinionsEnabled(false);
                boss.SetInvulnerable(true);
            }

            FloatingText.Spawn(AnnouncePosition(2.6f), "¡NAVE MADRE ALIEN!", new Color(0.8f, 0.4f, 1f));
            SoundManager.PlayBoss();
            ScreenShake.Shake(0.8f, 0.25f);

            if (mothership == null) yield break;

            // 1. Baja a la pantalla.
            yield return mothership.EnterScreen();

            // 2. Suelta a sus cazas.
            FloatingText.Spawn(AnnouncePosition(1.9f),
                $"¡DESTRUYE A SUS {mothership.FightersReleased} CAZAS!", new Color(1f, 0.45f, 0.7f));
            yield return mothership.ReleaseFighters();

            // 3. Se retira después de soltar a toda su escolta.
            yield return new WaitForSeconds(0.7f);
            yield return mothership.Retreat();

            FloatingText.Spawn(AnnouncePosition(2.2f), "¡LA NAVE MADRE SE RETIRA!",
                new Color(0.8f, 0.7f, 1f));

            // Atajo de pruebas: con -fastalien no hay que cazar a la escolta.
            if (fastTest) {
                foreach (AlienFighter fighter in FindObjectsOfType<AlienFighter>()) {
                    if (fighter != null) Destroy(fighter.gameObject);
                }
            }

            // 4. Vuelve cuando no queda ningún caza.
            while (mothership != null && mothership.FightersAlive > 0) {
                yield return new WaitForSeconds(0.25f);
            }

            FloatingText.Spawn(AnnouncePosition(2.6f), "¡LA NAVE MADRE REGRESA!",
                new Color(1f, 0.3f, 0.5f));
            ScreenShake.Shake(0.5f, 0.18f);

            yield return mothership.ReturnAsFinalBoss();
            mothership.BeginFinalPhase();
            finalStarted = true;
        }

        static Vector3 AnnouncePosition(float up) {
            Camera cam = Camera.main;
            return cam != null ? cam.transform.position + Vector3.up * up : Vector3.up * up;
        }

        void Update() {
            if (fightStarted && (boss == null || boss.IsDefeated)) {
                fightStarted = false;
                ScreenShake.Stop();
            }
        }
    }
}
