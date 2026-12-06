using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Shmup {
    /// <summary>
    /// UNIFRANZ letter collection: enemies randomly drop the letters U-N-I-F-R-A-N-Z,
    /// every letter unlocks a different weapon and collecting the full word
    /// summons the final boss.
    /// </summary>
    public class UnifranzQuest : MonoBehaviour {
        public static UnifranzQuest Instance { get; private set; }

        public static readonly string[] LetterLabels = { "U", "N", "I", "F", "R", "A", "N", "Z" };
        static readonly string[] SpriteNames = { "01_U", "02_N", "03_I", "04_F", "05_R", "06_A", "07_N", "08_Z" };

        [Header("Letter Drops")]
        [Tooltip("Chance that a destroyed enemy drops a letter.")]
        [SerializeField] float dropChance = 0.5f;
        [Tooltip("After this many kills without a drop, the next kill is guaranteed to drop one.")]
        [SerializeField] int pityKills = 7;

        Sprite[] letterSprites;
        Image[] hudIcons;
        readonly bool[] collected = new bool[LetterLabels.Length];
        readonly bool[] dropped = new bool[LetterLabels.Length];
        int collectedCount;
        int killsSinceDrop;
        GameObject boss;
        Player player;
        Camera gameCamera;
        bool bossSummoned;

        public bool AllCollected => collectedCount >= LetterLabels.Length;
        public int CollectedCount => collectedCount;
        public int TotalLetters => LetterLabels.Length;

        bool AllLettersDropped {
            get {
                for (int i = 0; i < dropped.Length; i++) {
                    if (!dropped[i]) return false;
                }
                return true;
            }
        }

        void Awake() {
            Instance = this;
            LoadSprites();
            player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            gameCamera = Camera.main;
        }

        IEnumerator Start() {
            player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            gameCamera = Camera.main;
            BuildHud();

            boss = GameObject.FindGameObjectWithTag("Boss");
            // Wait one frame so Boss.Start has initialised its health; otherwise
            // the GameManager would think the boss is already defeated.
            yield return null;
            if (boss != null) {
                boss.SetActive(false);
            }
        }

        public void OnEnemyKilled(Vector3 position) {
            if (AllCollected || AllLettersDropped) return;

            killsSinceDrop++;
            bool guaranteed = killsSinceDrop >= pityKills;
            if (!guaranteed && Random.value > dropChance) return;

            int index = RandomUndroppedLetter();
            if (index < 0) return;

            killsSinceDrop = 0;
            dropped[index] = true; // cada letra aparece una sola vez
            SpawnLetter(index, position);
        }

        /// <summary>
        /// Suelta una letra garantizada en una posición (Godzilla derribó un
        /// dron aliado). Respeta la regla de una sola aparición por letra.
        /// </summary>
        public void DropLetterAt(Vector3 position) {
            if (AllCollected || AllLettersDropped) return;

            int index = RandomUndroppedLetter();
            if (index < 0) return;

            killsSinceDrop = 0;
            dropped[index] = true;
            SpawnLetter(index, position);

            FloatingText.Spawn(position + Vector3.up * 0.2f,
                "¡LETRA " + LetterLabels[index] + "!", new Color(0.8f, 0.7f, 1f));
        }

        public void CollectLetter(int index) {
            if (index < 0 || index >= collected.Length || collected[index]) return;

            collected[index] = true;
            collectedCount++;

            if (hudIcons != null && index < hudIcons.Length && hudIcons[index] != null) {
                hudIcons[index].color = Color.white;
            }

            EquipWeapon(index);

            if (player != null) {
                FloatingText.Spawn(player.transform.position + Vector3.up * 0.6f,
                    "LETRA " + LetterLabels[index], new Color(1f, 0.85f, 0.2f));
            }

            // The final boss is now unlocked by kills (see GameManager), not by
            // collecting every letter. Letters only unlock weapons.
        }

        int RandomUndroppedLetter() {
            int[] missing = new int[LetterLabels.Length];
            int count = 0;
            for (int i = 0; i < dropped.Length; i++) {
                if (!dropped[i]) {
                    missing[count++] = i;
                }
            }
            if (count == 0) return -1;
            return missing[Random.Range(0, count)];
        }

        void SpawnLetter(int index, Vector3 position) {
            GameObject go = new GameObject("Letter_" + LetterLabels[index]);
            go.layer = 8; // Item

            // Keep the drop inside the player's reachable horizontal band.
            float x = Mathf.Clamp(position.x, -8f, 8f);
            go.transform.position = new Vector3(x, position.y, 0f);

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = letterSprites[index];
            renderer.sortingOrder = 90;

            BoxCollider box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(0.6f, 0.6f, 2f);

            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            LetterPickup pickup = go.AddComponent<LetterPickup>();
            pickup.Initialize(index);
        }

        void EquipWeapon(int index) {
            if (player == null) return;

            PlayerWeapon playerWeapon = player.GetComponent<PlayerWeapon>();
            if (playerWeapon == null) return;

            UnifranzWeapon weapon = ScriptableObject.CreateInstance<UnifranzWeapon>();
            ConfigureWeapon(weapon, index);
            playerWeapon.SetWeaponStrategy(weapon);
        }

        void ConfigureWeapon(UnifranzWeapon weapon, int index) {
            weapon.bullets = 1;
            weapon.spread = 0f;
            weapon.homing = false;
            weapon.bulletSprite = EffectLibrary.BulletSmall;
            weapon.bulletVisualScale = 0.12f;
            weapon.muzzleSprite = EffectLibrary.MuzzleSmall;
            weapon.muzzleScale = 0.2f;
            weapon.impactFrames = EffectLibrary.ImpactSmall;
            weapon.impactScale = 0.5f;

            switch (index) {
                case 0: // U
                    weapon.shotDamage = 10;
                    weapon.bulletColor = new Color(1f, 0.95f, 0.6f);
                    weapon.Configure(0.32f, 9f, 2.2f);
                    break;
                case 1: // N
                    weapon.bullets = 3;
                    weapon.spread = 12f;
                    weapon.shotDamage = 8;
                    weapon.bulletColor = new Color(0.6f, 0.9f, 1f);
                    weapon.bulletSprite = EffectLibrary.BulletMedium;
                    weapon.bulletVisualScale = 0.13f;
                    weapon.impactFrames = EffectLibrary.ImpactMedium;
                    weapon.impactScale = 0.5f;
                    weapon.Configure(0.38f, 8.5f, 2.2f);
                    break;
                case 2: // I
                    weapon.shotDamage = 7;
                    weapon.bulletColor = new Color(0.45f, 1f, 0.9f);
                    weapon.bulletVisualScale = 0.1f;
                    weapon.muzzleScale = 0.16f;
                    weapon.impactScale = 0.38f;
                    weapon.Configure(0.12f, 11f, 2.2f);
                    break;
                case 3: // F
                    weapon.shotDamage = 28;
                    weapon.bulletColor = new Color(1f, 0.55f, 0.15f);
                    weapon.bulletSprite = EffectLibrary.BulletHeavy;
                    weapon.bulletVisualScale = 0.18f;
                    weapon.muzzleSprite = EffectLibrary.MuzzleBig;
                    weapon.muzzleScale = 0.3f;
                    weapon.impactFrames = EffectLibrary.ImpactBig;
                    weapon.impactScale = 0.95f;
                    weapon.Configure(0.7f, 7f, 2.5f);
                    break;
                case 4: // R: misiles teledirigidos mejorados
                    weapon.bullets = 2;
                    weapon.spread = 7f;
                    weapon.homing = true;
                    weapon.shotDamage = 20;
                    weapon.bulletColor = new Color(1f, 0.45f, 0.15f);
                    weapon.bulletSprite = EffectLibrary.BulletHeavy;
                    weapon.bulletVisualScale = 0.20f;
                    weapon.muzzleSprite = EffectLibrary.MuzzleBig;
                    weapon.muzzleScale = 0.30f;
                    weapon.impactFrames = EffectLibrary.ImpactBig;
                    weapon.impactScale = 0.90f;
                    weapon.Configure(0.50f, 11f, 3f);
                    break;
                case 5: // A
                    weapon.bullets = 5;
                    weapon.spread = 16f;
                    weapon.shotDamage = 7;
                    weapon.bulletColor = new Color(1f, 0.85f, 0.3f);
                    weapon.bulletSprite = EffectLibrary.BulletSpark;
                    weapon.impactScale = 0.45f;
                    weapon.Configure(0.6f, 8f, 2f);
                    break;
                case 6: // N
                    weapon.bullets = 2;
                    weapon.spread = 3.5f;
                    weapon.shotDamage = 9;
                    weapon.bulletColor = new Color(0.9f, 0.8f, 1f);
                    weapon.bulletSprite = EffectLibrary.BulletMedium;
                    weapon.bulletVisualScale = 0.14f;
                    weapon.impactFrames = EffectLibrary.ImpactMedium;
                    weapon.impactScale = 0.55f;
                    weapon.Configure(0.22f, 10f, 2.4f);
                    break;
                default: // Z
                    weapon.bullets = 3;
                    weapon.spread = 8f;
                    weapon.homing = true;
                    weapon.shotDamage = 9;
                    weapon.bulletColor = new Color(0.9f, 0.5f, 1f);
                    weapon.bulletSprite = EffectLibrary.BulletMedium;
                    weapon.bulletVisualScale = 0.13f;
                    weapon.impactFrames = EffectLibrary.ImpactMedium;
                    weapon.impactScale = 0.6f;
                    weapon.Configure(0.16f, 10f, 2.4f);
                    break;
            }
        }

        void SummonBoss() {
            if (bossSummoned) return;
            bossSummoned = true;

            if (boss != null) {
                // The boss keeps its authored spline path, so it arrives exactly
                // like the original encounter, only now gated behind the letters.
                boss.SetActive(true);
            }

            Vector3 textPosition = gameCamera != null ? gameCamera.transform.position : transform.position;
            FloatingText.Spawn(new Vector3(textPosition.x, textPosition.y + 3f, 0f),
                "UNIFRANZ BOSS!", new Color(1f, 0.25f, 0.2f));
        }

        void LoadSprites() {
            letterSprites = new Sprite[LetterLabels.Length];
            for (int i = 0; i < letterSprites.Length; i++) {
                string path = "UnifranzLetters/" + SpriteNames[i];

                letterSprites[i] = Resources.Load<Sprite>(path);

                // Safety net: if the texture was imported as a plain Texture,
                // build the sprite at runtime instead of showing nothing.
                if (letterSprites[i] == null) {
                    Texture2D texture = Resources.Load<Texture2D>(path);
                    if (texture != null) {
                        letterSprites[i] = Sprite.Create(texture,
                            new Rect(0f, 0f, texture.width, texture.height),
                            new Vector2(0.5f, 0.5f), 300f);
                    }
                }

                if (letterSprites[i] == null) {
                    letterSprites[i] = Sprite.Create(Texture2D.whiteTexture,
                        new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
                }
            }
        }

        void BuildHud() {
            PlayerHUD hud = Object.FindFirstObjectByType<PlayerHUD>();
            if (hud == null) return;

            hudIcons = new Image[LetterLabels.Length];
            for (int i = 0; i < LetterLabels.Length; i++) {
                GameObject icon = new GameObject("UnifranzLetter_" + i, typeof(RectTransform), typeof(Image));
                icon.transform.SetParent(hud.transform, false);

                RectTransform rect = icon.GetComponent<RectTransform>();
                rect.anchorMin = new Vector2(0.5f, 0f);
                rect.anchorMax = new Vector2(0.5f, 0f);
                rect.pivot = new Vector2(0.5f, 0f);
                rect.anchoredPosition = new Vector2((i - (LetterLabels.Length - 1) * 0.5f) * 46f, 24f);
                rect.sizeDelta = new Vector2(42f, 42f);

                Image image = icon.GetComponent<Image>();
                image.sprite = letterSprites[i];
                image.preserveAspect = true;
                image.raycastTarget = false;
                image.color = new Color(1f, 1f, 1f, 0.22f);
                hudIcons[i] = image;
            }
        }
    }
}
