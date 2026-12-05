using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Nivel 4 (La Paz navideña): prepara a Papá Noel como jefe final y lo
    /// activa cuando el jugador completa la oleada.
    /// </summary>
    public class Level4Director : MonoBehaviour {
        public static Level4Director Instance { get; private set; }

        [SerializeField] int santaHits = 100;

        Boss boss;
        SantaBoss santa;
        GameManager gameManager;
        bool fightStarted;

        void Awake() {
            Instance = this;
        }

        void OnDestroy() {
            if (Instance == this) Instance = null;
        }

        void Start() {
            gameManager = GameManager.Instance;
            boss = gameManager != null ? gameManager.CurrentBoss : null;
            ConfigureSanta();
        }

        void ConfigureSanta() {
            if (boss == null) return;

            boss.Stages?.Clear();

            var splineAnimate = boss.GetComponent<UnityEngine.Splines.SplineAnimate>();
            if (splineAnimate != null) splineAnimate.enabled = false;

            boss.SetMinionsEnabled(false);
            boss.SetInvulnerable(true);
            boss.SetHitsToKill(santaHits);
            boss.SetHitRadius(2.4f);

            santa = boss.GetComponent<SantaBoss>();
            if (santa == null) {
                santa = boss.gameObject.AddComponent<SantaBoss>();
            }

            santa.Setup();
        }

        void Update() {
            if (fightStarted || gameManager == null || !gameManager.BossSpawned) return;

            fightStarted = true;

            if (boss != null) {
                // Boss.Awake pudo haber reiniciado los impactos al activarse.
                boss.SetHitsToKill(santaHits);
                boss.SetMinionsEnabled(false);
                boss.SetInvulnerable(false);
            }

            if (santa == null && boss != null) {
                santa = boss.GetComponent<SantaBoss>();
            }

            if (santa != null) {
                santa.BeginFight();
            }
        }
    }
}
