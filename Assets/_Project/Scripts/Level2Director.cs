using System.Collections.Generic;
using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Director del nivel 2 (Santa Cruz). Orquesta la secuencia pedida:
    ///
    ///   1. El jefe hace una pasada de presentación y lanza sus rayos.
    ///   2. Se retira y empiezan las oleadas de 45 aliens pequeños.
    ///   3. Al caer el número 45, el jefe vuelve y pelea con sus dos ataques
    ///      (doble rayo y abanico de disparos) hasta morir.
    ///
    /// El componente se añade desde GameManager cuando el nivel es 2.
    /// </summary>
    public class Level2Director : MonoBehaviour {
        [Header("Oleadas")]
        [Tooltip("Aliens pequeños que hay que destruir antes del jefe final.")]
        [SerializeField] int minionsToKill = 45;

        [Header("Presentación del jefe")]
        [Tooltip("Segundos que dura la pasada de introducción.")]
        [SerializeField] float introDuration = 3.2f;
        [Tooltip("Altura de la pasada, como fracción de la altura de la cámara.")]
        [SerializeField] float introHeight = 0.40f;
        [Tooltip("Segundos finales en los que el jefe se retira hacia arriba.")]
        [SerializeField] float exitDuration = 0.8f;
        [Tooltip("Unidades que sube el jefe al retirarse.")]
        [SerializeField] float exitRise = 7f;

        [Header("Sprites (opcional)")]
        [Tooltip("Si se deja vacío se carga Resources/Enemies/alien_boss.")]
        [SerializeField] Sprite alienBossSprite;
        [Tooltip("Si se deja vacío se usan todas las variantes Resources/Enemies/alien_minion_*.")]
        [SerializeField] Sprite alienMinionSprite;

        [Header("Tamaño visual")]
        [Tooltip("Ancho en unidades del sprite del jefe.")]
        [SerializeField] float bossWidth = 4.4f;
        [Tooltip("Ancho en unidades de cada alien pequeño.")]
        [SerializeField] float minionWidth = 0.85f;
        [Tooltip("Altura del jefe durante el combate, como fracción de la cámara.")]
        [SerializeField] float finalHeight = 0.40f;

        Boss boss;
        AlienBossWeapons weapons;
        EnemySpawner[] spawners;
        Sprite[] minionPool;
        bool introDone;
        bool finalStarted;

        public static Level2Director Instance { get; private set; }

        void Awake() {
            Instance = this;
        }

        void OnDestroy() {
            if (Instance == this) Instance = null;
        }

        /// <summary>Pinta el sprite de alien a un enemigo recién creado.</summary>
        public static void DecorateMinion(GameObject minion) {
            if (Instance != null && minion != null) {
                Instance.ApplyMinion(minion);
            }
        }

        void Start() {
            StartCoroutine(IntroRoutine());
        }

        IEnumerator<object> IntroRoutine() {
            boss = GameManager.Instance != null ? GameManager.Instance.CurrentBoss : null;
            spawners = FindObjectsOfType<EnemySpawner>();

            // 1. Se detienen las oleadas mientras el jefe se presenta.
            foreach (EnemySpawner spawner in spawners) {
                if (spawner != null) spawner.StopSpawning();
            }

            if (boss != null) {
                ApplyBossSprite();

                // El nivel 2 no usa las etapas del prefab original.
                if (boss.Stages != null) boss.Stages.Clear();

                // Se coloca arriba y al centro para que la pasada se vea,
                // sin depender del spline de la escena.
                var splineAnimate = boss.GetComponent<UnityEngine.Splines.SplineAnimate>();
                if (splineAnimate != null) splineAnimate.enabled = false;

                boss.SetMinionsEnabled(false);
                boss.SetInvulnerable(true);
                boss.gameObject.SetActive(true);

                weapons = boss.GetComponent<AlienBossWeapons>();
                if (weapons == null) {
                    weapons = boss.gameObject.AddComponent<AlienBossWeapons>();
                }
                weapons.BeginIntroVolley();

                // El jefe acompaña el avance de la cámara y se queda arriba.
                // Ya no se retira: permanece en pantalla hasta que lo destruyan.
                float height = Camera.main != null ? Camera.main.orthographicSize : 5f;
                float stayTime = Mathf.Max(0.1f, introDuration - exitDuration);
                float elapsed = 0f;

                while (elapsed < stayTime) {
                    elapsed += Time.deltaTime;

                    Vector3 position = boss.transform.position;
                    if (Camera.main != null) {
                        position.x = Camera.main.transform.position.x;
                        position.y = Camera.main.transform.position.y + height * introHeight;
                    }
                    boss.transform.position = position;
                    yield return null;
                }

                // Se queda visible durante la oleada de aliens, pero invulnerable
                // y sin atacar hasta que llegue la fase final.
                weapons.StopAttacking();
                boss.SetInvulnerable(true);
            }

            // 2. Empiezan los 45 aliens.
            foreach (EnemySpawner spawner in spawners) {
                if (spawner != null) spawner.ResumeSpawning(minionsToKill);
            }

            introDone = true;
        }

        void Update() {
            if (!introDone) return;

            if (!finalStarted) {
                if (GameManager.Instance == null || !GameManager.Instance.BossSpawned) return;

                // 3. El jefe final vuelve con el bucle de ataques.
                finalStarted = true;

                if (boss != null) {
                    boss.SetMinionsEnabled(false);
                    boss.SetInvulnerable(false);
                }

                if (weapons != null) {
                    weapons.BeginFinalPhase();
                }
            }

            // El fondo y la cámara siguen avanzando: el jefe mantiene su
            // posición arriba para que la pelea se vea completa.
            KeepBossOnScreen();
        }

        void KeepBossOnScreen() {
            if (boss == null || !boss.gameObject.activeInHierarchy) return;
            if (Camera.main == null) return;

            Vector3 position = boss.transform.position;
            position.y = Camera.main.transform.position.y + Camera.main.orthographicSize * finalHeight;
            boss.transform.position = position;
        }

        void ApplyMinion(GameObject minion) {
            if (minion == null) return;

            // Los 45 aliados caen de un solo disparo y disparan mini rayos.
            foreach (Enemy enemy in minion.GetComponentsInChildren<Enemy>(true)) {
                enemy.SetHitsToKill(1);
            }

            // El arma de seguimiento del prefab se sustituye por el mini rayo
            // para que el ataque del nivel 2 sea el pedido.
            foreach (EnemyWeapon weapon in minion.GetComponentsInChildren<EnemyWeapon>(true)) {
                weapon.enabled = false;
            }

            // El avión original tiene un Animator que cambia el sprite del
            // modelo. Se apaga para que no vuelva a pintar el avión encima
            // de la nave alien.
            foreach (Animator animator in minion.GetComponentsInChildren<Animator>(true)) {
                animator.enabled = false;
            }

            if (minion.GetComponent<MinionRayWeapon>() == null) {
                minion.AddComponent<MinionRayWeapon>();
            }

            Transform model = minion.transform.Find("Model");
            if (model == null) model = minion.transform;
            ApplySprite(model, PickMinionSprite(), minionWidth, 180f);
        }

        void ApplyBossSprite() {
            Sprite sprite = alienBossSprite;
            if (sprite == null) sprite = Resources.Load<Sprite>("Enemies/alien_boss");
            if (sprite == null) return;

            Transform model = boss.transform.Find("double-trouble");
            if (model == null) {
                SpriteRenderer renderer = boss.GetComponentInChildren<SpriteRenderer>();
                if (renderer != null) model = renderer.transform;
            }

            // El modelo original está girado 180°; el sprite alien ya mira
            // hacia abajo, así que se endereza al aplicarlo.
            ApplySprite(model, sprite, bossWidth, 0f);
        }

        Sprite PickMinionSprite() {
            if (alienMinionSprite != null) return alienMinionSprite;

            if (minionPool == null) {
                List<Sprite> found = new List<Sprite>();
                Sprite[] all = Resources.LoadAll<Sprite>("Enemies");
                foreach (Sprite sprite in all) {
                    if (sprite != null && sprite.name.StartsWith("alien_minion")) {
                        found.Add(sprite);
                    }
                }
                minionPool = found.ToArray();
            }

            if (minionPool.Length == 0) return null;
            return minionPool[Random.Range(0, minionPool.Length)];
        }

        /// <summary>Pone el sprite del alien y ajusta su tamaño visual.</summary>
        void ApplySprite(Transform model, Sprite sprite, float targetWidth, float localZRotation) {
            if (model == null || sprite == null) return;

            SpriteRenderer renderer = model.GetComponent<SpriteRenderer>();
            if (renderer == null) renderer = model.GetComponentInChildren<SpriteRenderer>(true);
            if (renderer == null) return;

            renderer.sprite = sprite;
            model.localRotation = Quaternion.Euler(0f, 0f, localZRotation);

            if (targetWidth > 0.01f) {
                float spriteWidth = sprite.bounds.size.x;
                if (spriteWidth > 0.001f) {
                    model.localScale = Vector3.one * (targetWidth / spriteWidth);
                }
            }
        }

        /// <summary>Aliens pequeños: aplica el sprite a cada enemigo que aparece.</summary>
        public void RegisterMinion(GameObject minion) {
            ApplyMinion(minion);
        }
    }
}
