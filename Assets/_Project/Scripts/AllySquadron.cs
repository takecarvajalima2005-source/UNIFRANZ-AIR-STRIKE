using UnityEngine;
using UnityEngine.InputSystem;

namespace Shmup {
    /// <summary>
    /// Botón de "aliados": invoca drones UNIFRANZ que atacan al jefe final
    /// (avión grande o nave alienígena) y a los enemigos pequeños.
    ///
    /// - Con un jefe final en pantalla salen 4 drones.
    /// - Contra aviones/naves pequeñas salen 2 drones.
    /// - Solo hay 2 cargas por nivel.
    /// Se puede activar con el botón en pantalla, con Q/E o con el hombro
    /// izquierdo del mando.
    /// </summary>
    public class AllySquadron : MonoBehaviour {
        public static AllySquadron Instance { get; private set; }

        [Header("Cargas")]
        [Tooltip("Veces que se pueden invocar aliados en el nivel.")]
        [SerializeField] int maxCharges = 2;

        [Header("Formación")]
        [Tooltip("Distancia por debajo de la cámara donde aparecen los drones.")]
        [SerializeField] float entryDepth = 0.8f;

        static readonly Vector2[] TwoShipSlots = {
            new Vector2(-1.25f, 1.2f),
            new Vector2(1.25f, 1.2f)
        };

        static readonly Vector2[] FourShipSlots = {
            new Vector2(-2.6f, 0.9f),
            new Vector2(-0.95f, 1.75f),
            new Vector2(0.95f, 1.75f),
            new Vector2(2.6f, 0.9f)
        };

        // Nivel 2: alineación recta antes de dispersarse.
        static readonly Vector2[] TwoShipSlotsStraight = {
            new Vector2(-1.5f, 1.4f),
            new Vector2(1.5f, 1.4f)
        };

        static readonly Vector2[] FourShipSlotsStraight = {
            new Vector2(-3.15f, 1.5f),
            new Vector2(-1.05f, 1.5f),
            new Vector2(1.05f, 1.5f),
            new Vector2(3.15f, 1.5f)
        };

        Sprite[] idleSprites;
        Sprite[] fireSprites;
        Sprite orbSprite;
        Sprite boomSprite;
        int summonIndex;

        public int Charges { get; private set; }
        public int MaxCharges => maxCharges;

        /// <summary>Drones que saldrían si se invoca ahora (2 normales, 4 con jefe).</summary>
        public int NextSquadSize => BossOnScreen() ? 4 : 2;

        public bool CanSummon {
            get {
                if (Charges <= 0) return false;

                GameManager gameManager = GameManager.Instance;
                if (gameManager == null) return false;
                if (gameManager.IsGameWon) return false;
                if (gameManager.Player == null) return false;
                if (gameManager.Player.GetHealthNormalized() <= 0f) return false;

                return true;
            }
        }

        void Awake() {
            if (Instance != null && Instance != this) {
                Destroy(this);
                return;
            }

            Instance = this;
            Charges = Mathf.Max(0, maxCharges);

            idleSprites = new[] {
                LoadSprite("Allies/ally_drone_a"),
                LoadSprite("Allies/ally_drone_b")
            };
            fireSprites = new[] {
                LoadSprite("Allies/ally_drone_fire_a"),
                LoadSprite("Allies/ally_drone_fire_b")
            };

            for (int i = 0; i < idleSprites.Length; i++) {
                if (idleSprites[i] == null) idleSprites[i] = MakeFallbackDroneSprite();
                if (fireSprites[i] == null) fireSprites[i] = idleSprites[i];
            }

            orbSprite = LoadSprite("Allies/ally_orb");
            if (orbSprite == null) orbSprite = EffectLibrary.BulletMedium;

            boomSprite = LoadSprite("Allies/ally_boom");

            // El botón se construye en runtime, así no hay que tocar la escena.
            if (GetComponent<AllyHudButton>() == null) {
                gameObject.AddComponent<AllyHudButton>();
            }
        }

        void OnDestroy() {
            if (Instance == this) Instance = null;
        }

        void Update() {
            if (SummonPressed()) {
                TrySummon();
            }
        }

        static bool SummonPressed() {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.qKey.wasPressedThisFrame || keyboard.eKey.wasPressedThisFrame)) {
                return true;
            }

            // Botón X del mando (el LB queda para la pausa).
            Gamepad gamepad = Gamepad.current;
            return gamepad != null && gamepad.buttonWest.wasPressedThisFrame;
        }

        /// <summary>Suma cargas extra (el nivel 3 regala apoyo aéreo).</summary>
        public void AddCharges(int amount) {
            Charges = Mathf.Clamp(Charges + Mathf.Max(0, amount), 0, 99);
        }

        /// <summary>
        /// Hace llegar drones sin gastar cargas (intro del nivel 3 y refuerzos
        /// automáticos durante la pelea con Godzilla).
        /// </summary>
        public bool SpawnFreeSquad(int count) {
            if (count <= 0) return false;
            if (GameManager.Instance != null && GameManager.Instance.IsGameWon) return false;

            SpawnSquad(count);
            SoundManager.PlayPowerup();
            return true;
        }

        /// <summary>Intenta invocar el escuadrón. Devuelve false si no quedan cargas.</summary>
        public bool TrySummon() {
            if (!CanSummon) {
                if (Charges <= 0 && GameManager.Instance != null && GameManager.Instance.Player != null) {
                    FloatingText.Spawn(GameManager.Instance.Player.transform.position + Vector3.up * 1.4f,
                        "SIN ALIADOS", new Color(1f, 0.4f, 0.35f));
                }
                return false;
            }

            Charges--;

            bool bossFight = BossOnScreen();
            int count = bossFight ? 4 : 2;
            SpawnSquad(count);

            SoundManager.PlayPowerup();

            if (GameManager.Instance != null && GameManager.Instance.Player != null) {
                Vector3 position = GameManager.Instance.Player.transform.position + Vector3.up * 1.6f;
                FloatingText.Spawn(position, bossFight ? "¡ESCUADRÓN x4!" : "¡ALIADOS x2!",
                    new Color(1f, 0.45f, 0.55f));
            }

            return true;
        }

        bool BossOnScreen() {
            GameManager gameManager = GameManager.Instance;
            if (gameManager == null || !gameManager.BossSpawned) return false;

            Boss boss = gameManager.CurrentBoss;
            return boss != null && boss.gameObject.activeInHierarchy && !boss.IsDefeated;
        }

        void SpawnSquad(int count) {
            Transform player = GameManager.Instance != null && GameManager.Instance.Player != null
                ? GameManager.Instance.Player.transform
                : transform;

            bool level2 = GameManager.Instance != null && GameManager.Instance.Level == 2;
            Vector2[] slots;
            if (count >= 4) {
                slots = level2 ? FourShipSlotsStraight : FourShipSlots;
            } else {
                slots = level2 ? TwoShipSlotsStraight : TwoShipSlots;
            }
            Camera cam = Camera.main;
            float halfHeight = cam != null ? cam.orthographicSize : 5f;
            float spawnY = cam != null
                ? cam.transform.position.y - halfHeight - entryDepth
                : player.position.y - 5f - entryDepth;

            for (int i = 0; i < count && i < slots.Length; i++) {
                Vector3 slot = player.position + new Vector3(slots[i].x, slots[i].y, 0f);
                slot = ClampToView(slot, cam);

                Vector3 spawnPosition = new Vector3(slot.x, spawnY, 0f);

                GameObject droneObject = new GameObject("AllyDrone");
                droneObject.transform.position = spawnPosition;

                AllyDrone drone = droneObject.AddComponent<AllyDrone>();
                int variant = (summonIndex + i) % idleSprites.Length;
                drone.Initialize(summonIndex + i, slot, idleSprites[variant], fireSprites[variant],
                    orbSprite, boomSprite);
            }

            summonIndex += count;
        }

        static Vector3 ClampToView(Vector3 position, Camera cam) {
            if (cam == null) return new Vector3(position.x, position.y, 0f);

            float halfHeight = cam.orthographicSize;
            float halfWidth = halfHeight * cam.aspect;
            Vector3 center = cam.transform.position;

            float minX = center.x - halfWidth + 0.9f;
            float maxX = center.x + halfWidth - 0.9f;
            float minY = center.y - halfHeight + 1.1f;
            float maxY = center.y + halfHeight - 1.1f;

            if (minX <= maxX) position.x = Mathf.Clamp(position.x, minX, maxX);
            else position.x = center.x;

            if (minY <= maxY) position.y = Mathf.Clamp(position.y, minY, maxY);
            else position.y = center.y;

            position.z = 0f;
            return position;
        }

        static Sprite LoadSprite(string path) {
            Sprite sprite = Resources.Load<Sprite>(path);
            return sprite;
        }

        static Sprite MakeFallbackDroneSprite() {
            const int size = 32;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32 clear = new Color32(0, 0, 0, 0);
            Color32 body = new Color32(235, 240, 255, 255);
            Color32 accent = new Color32(230, 30, 45, 255);

            for (int y = 0; y < size; y++) {
                for (int x = 0; x < size; x++) {
                    int dx = Mathf.Abs(x - size / 2);
                    int dy = Mathf.Abs(y - size / 2);
                    texture.SetPixel(x, y, dx + dy < 12 ? body : clear);
                }
            }

            texture.SetPixel(size / 2, size / 2, accent);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;

            return Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
