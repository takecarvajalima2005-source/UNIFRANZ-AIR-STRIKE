using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shmup {
    /// <summary>
    /// Level mood: level 1 is day, level 2 is night (Santa Cruz) and the rest
    /// keep the day/afternoon/night rotation. It drives the sky color and a
    /// full-screen tint behind the HUD.
    /// </summary>
    public class LevelLighting : MonoBehaviour {
        public static LevelLighting Instance { get; private set; }

        static readonly Color[] Tints = {
            new Color(1f, 1f, 1f, 0f),          // day
            new Color(1f, 0.55f, 0.2f, 0.16f),  // afternoon
            new Color(0.08f, 0.12f, 0.4f, 0.44f) // night
        };

        DayNightCycle cycle;
        Image tint;
        Image bossShade;
        Image bossFlash;
        Color targetTint;
        int level = 1;
        TextMeshProUGUI levelLabel;

        // Nivel 3: Godzilla oscurece el cielo al cargar y lo enciende al atacar.
        float targetDarkness;
        float daylight;
        float flashLevel;
        bool godzillaFlicker;

        void Awake() {
            Instance = this;
        }

        void Start() {
            cycle = Object.FindFirstObjectByType<DayNightCycle>();
            BuildTint();
            BuildLevelLabel();

            int currentLevel = GameManager.Instance != null ? GameManager.Instance.Level : 1;
            SetLevel(currentLevel, currentLevel > 1);
        }

        public void SetLevel(int newLevel) {
            if (newLevel == level) return;
            SetLevel(newLevel, true);
        }

        void SetLevel(int newLevel, bool announce) {
            level = Mathf.Clamp(newLevel, 1, LevelTheme.MaxLevel);
            int phase = LevelTheme.Phase(level);
            targetTint = Tints[phase];

            string label = "NIVEL " + LevelTheme.DisplayNumber(level) + " · " + LevelTheme.DisplayName(level);

            if (cycle != null) {
                cycle.SetTimeOfDay(phase);
            }

            if (levelLabel != null) {
                levelLabel.text = label;
            }

            if (announce) {
                Vector3 position = Camera.main != null ? Camera.main.transform.position : transform.position;
                FloatingText.Spawn(new Vector3(position.x, position.y + 2f, 0f),
                    label, new Color(1f, 0.9f, 0.6f));
            }
        }

        void BuildTint() {
            Canvas canvas = GetHudCanvas();
            if (canvas == null) return;

            GameObject go = new GameObject("DayNightTint", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvas.transform, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            tint = go.GetComponent<Image>();
            tint.color = Tints[0];
            tint.raycastTarget = false;
            go.transform.SetSiblingIndex(0);

            bossShade = MakeOverlay(canvas, "GodzillaDarkness", new Color(0f, 0f, 0f, 0f));
            bossShade.transform.SetSiblingIndex(1);

            bossFlash = MakeOverlay(canvas, "GodzillaFlash", new Color(1f, 1f, 1f, 0f));
            bossFlash.transform.SetAsLastSibling();
        }

        static Image MakeOverlay(Canvas canvas, string name, Color color) {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvas.transform, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Godzilla carga: 0 = noche normal, 1 = casi oscuro del todo.</summary>
        public void SetGodzillaDarkness(float amount) {
            targetDarkness = Mathf.Clamp01(amount);
        }

        /// <summary>El rayo de Godzilla ilumina la escena y "termina la noche".</summary>
        public void SetGodzillaDaylight(float amount) {
            daylight = Mathf.Clamp01(amount);
        }

        /// <summary>Fogonazo blanco al disparar el rayo.</summary>
        public void FlashGodzillaAttack(float strength = 1f) {
            flashLevel = Mathf.Max(flashLevel, Mathf.Clamp01(strength));
        }

        /// <summary>Parpadeo oscuro durante la carga y el super rayo de Godzilla.</summary>
        public void SetGodzillaFlicker(bool value) {
            godzillaFlicker = value;
        }

        Canvas GetHudCanvas() {
            PlayerHUD hud = Object.FindFirstObjectByType<PlayerHUD>();
            if (hud != null) {
                Canvas hudCanvas = hud.GetComponentInParent<Canvas>();
                if (hudCanvas != null) return hudCanvas;
            }
            return Object.FindFirstObjectByType<Canvas>();
        }

        void BuildLevelLabel() {
            Canvas canvas = GetHudCanvas();
            if (canvas == null) return;

            GameObject go = new GameObject("LevelLabel", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(canvas.transform, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = new Vector2(0f, -14f);
            rect.sizeDelta = new Vector2(900f, 60f);

            levelLabel = go.GetComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) {
                levelLabel.font = TMP_Settings.defaultFontAsset;
            }
            levelLabel.fontSize = 32f;
            levelLabel.color = new Color(1f, 0.9f, 0.55f);
            levelLabel.alignment = TextAlignmentOptions.Center;
            levelLabel.raycastTarget = false;
            levelLabel.outlineWidth = 0.15f;
            levelLabel.outlineColor = new Color(0.1f, 0.05f, 0f, 1f);
        }

        void Update() {
            float dt = Time.unscaledDeltaTime;

            if (tint != null) {
                Color lit = Color.Lerp(targetTint, new Color(1f, 1f, 1f, 0f), daylight);
                tint.color = Color.Lerp(tint.color, lit, dt * 1.8f);
            }

            if (bossShade != null) {
                Color shade = bossShade.color;
                if (godzillaFlicker) {
                    // Parpadeo oscuro rápido mientras carga/lanza el super rayo.
                    float pulse = 0.35f + 0.5f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 11f));
                    shade.a = Mathf.MoveTowards(shade.a, pulse, dt * 14f);
                } else {
                    shade.a = Mathf.MoveTowards(shade.a, targetDarkness * 0.82f, dt * 1.4f);
                }
                bossShade.color = shade;
            }

            flashLevel = Mathf.MoveTowards(flashLevel, 0f, dt * 2.6f);
            if (bossFlash != null) {
                Color flash = bossFlash.color;
                flash.a = Mathf.MoveTowards(flash.a, flashLevel * 0.92f, dt * 7f);
                bossFlash.color = flash;
            }
        }
    }
}
