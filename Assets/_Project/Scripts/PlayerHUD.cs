using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shmup {
    /// <summary>
    /// Polished health and fuel bars: smooth fill, colour that shifts as the
    /// value drops, a pulse when it gets dangerously low and a percentage label.
    /// </summary>
    public class PlayerHUD : MonoBehaviour {
        [SerializeField] Image healthBar;
        [SerializeField] Image fuelBar;
        [SerializeField] TextMeshProUGUI scoreText;
        [SerializeField] TextMeshProUGUI livesText;

        [Header("Health colours")]
        [SerializeField] Color healthFull = new Color(0.20f, 0.90f, 0.55f);
        [SerializeField] Color healthMid = new Color(1.00f, 0.80f, 0.20f);
        [SerializeField] Color healthLow = new Color(0.95f, 0.18f, 0.15f);

        [Header("Fuel colours")]
        [SerializeField] Color fuelFull = new Color(1.00f, 0.60f, 0.20f);
        [SerializeField] Color fuelMid = new Color(1.00f, 0.35f, 0.12f);
        [SerializeField] Color fuelLow = new Color(0.90f, 0.10f, 0.08f);

        [Header("Feel")]
        [SerializeField] float smoothSpeed = 7f;
        [SerializeField] float lowThreshold = 0.3f;
        [SerializeField] float pulseSpeed = 9f;
        [SerializeField] float pulseAmount = 0.06f;

        [Header("Optional art frames (order: empty -> full)")]
        [Tooltip("If you slice the health sprite sheet, drop the frames here and the bar uses the art instead of a plain fill.")]
        [SerializeField] Sprite[] healthFrames;
        [SerializeField] Sprite[] fuelFrames;

        [Header("Arcade badges")]
        [Tooltip("Dibuja los marcos SCORE / LIVES del arte arcade con los valores reales.")]
        [SerializeField] bool useArcadeBadges = true;

        bool useHealthFrames => healthFrames != null && healthFrames.Length > 0;
        bool useFuelFrames => fuelFrames != null && fuelFrames.Length > 0;

        TextMeshProUGUI healthText;
        TextMeshProUGUI fuelText;

        bool arcadeScore;
        bool arcadeLives;

        float shownHealth = 1f;
        float shownFuel = 1f;
        Vector3 healthBaseScale = Vector3.one;
        Vector3 fuelBaseScale = Vector3.one;
        bool ready;

        void Awake() {
            healthText = FindLabel("healthText");
            fuelText = FindLabel("fuelText");

            if (healthBar != null) healthBaseScale = healthBar.transform.localScale;
            if (fuelBar != null) fuelBaseScale = fuelBar.transform.localScale;

            if (scoreText != null) {
                scoreText.fontStyle = FontStyles.Bold;
                scoreText.outlineWidth = 0.16f;
                scoreText.outlineColor = new Color(0f, 0.05f, 0.15f, 1f);
            }

            if (livesText != null) {
                livesText.fontStyle = FontStyles.Bold;
                livesText.outlineWidth = 0.16f;
                livesText.outlineColor = new Color(0.25f, 0.02f, 0.02f, 1f);
            }

            if (useArcadeBadges) BuildBadges();

            ready = healthBar != null && fuelBar != null;
        }

        /// <summary>
        /// Coloca los marcos arcade de SCORE y LIVES debajo del menú hamburguesa y
        /// mueve los números reales dentro de su ventana, tapando los del dibujo.
        /// </summary>
        void BuildBadges() {
            arcadeScore = BuildBadge(scoreText, "ui_hud_score", new Vector2(-24f, -96f),
                0.615f, 0.22f, 0.94f, 0.80f, TextAlignmentOptions.MidlineRight);

            arcadeLives = BuildBadge(livesText, "ui_hud_lives", new Vector2(-24f, -174f),
                0.785f, 0.22f, 0.94f, 0.80f, TextAlignmentOptions.Center);
        }

        bool BuildBadge(TextMeshProUGUI label, string spriteName, Vector2 position,
            float slotMinX, float slotMinY, float slotMaxX, float slotMaxY,
            TextAlignmentOptions alignment) {
            if (label == null) return false;

            Sprite art = ArcadeUI.Load(spriteName);
            if (art == null) return false;

            Transform parent = label.transform.parent;
            int siblingIndex = label.transform.GetSiblingIndex();

            GameObject badgeGo = new GameObject(label.name + "Badge",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            badgeGo.layer = label.gameObject.layer;
            badgeGo.transform.SetParent(parent, false);
            badgeGo.transform.SetSiblingIndex(siblingIndex);

            const float height = 64f;
            float width = height * (art.rect.width / art.rect.height);

            RectTransform rect = badgeGo.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(width, height);

            Image image = badgeGo.GetComponent<Image>();
            image.sprite = art;
            image.preserveAspect = true;
            image.raycastTarget = false;

            GameObject slotGo = new GameObject("ValueSlot", typeof(RectTransform));
            slotGo.layer = badgeGo.layer;
            slotGo.transform.SetParent(badgeGo.transform, false);

            RectTransform slot = slotGo.GetComponent<RectTransform>();
            slot.anchorMin = new Vector2(slotMinX, slotMinY);
            slot.anchorMax = new Vector2(slotMaxX, slotMaxY);
            slot.offsetMin = Vector2.zero;
            slot.offsetMax = Vector2.zero;

            label.transform.SetParent(slot, false);
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.offsetMin = new Vector2(3f, 0f);
            labelRect.offsetMax = new Vector2(-3f, 0f);

            if (TMP_Settings.defaultFontAsset != null) label.font = TMP_Settings.defaultFontAsset;
            label.enableAutoSizing = false;
            label.fontSize = height * 0.42f;
            label.alignment = alignment;
            label.color = new Color(1f, 0.85f, 0.24f, 1f);
            label.fontStyle = FontStyles.Bold;
            label.outlineWidth = 0.18f;
            label.outlineColor = new Color(0.18f, 0.09f, 0f, 1f);
            label.text = "0";
            return true;
        }

        static TextMeshProUGUI FindLabel(string name) {
            GameObject go = GameObject.Find(name);
            return go != null ? go.GetComponent<TextMeshProUGUI>() : null;
        }

        void Update() {
            GameManager gm = GameManager.Instance;
            if (!ready || gm == null || gm.Player == null) return;

            float health = Mathf.Clamp01(gm.Player.GetHealthNormalized());
            float fuel = Mathf.Clamp01(gm.Player.GetFuelNormalized());

            shownHealth = Mathf.MoveTowards(shownHealth, health, smoothSpeed * Time.unscaledDeltaTime);
            shownFuel = Mathf.MoveTowards(shownFuel, fuel, smoothSpeed * Time.unscaledDeltaTime);

            if (useHealthFrames) {
                healthBar.sprite = healthFrames[FrameIndex(health, healthFrames.Length)];
                healthBar.type = Image.Type.Simple;
                healthBar.fillAmount = 1f;
                healthBar.color = Color.white;
            } else {
                healthBar.type = Image.Type.Filled;
                healthBar.fillMethod = Image.FillMethod.Horizontal;
                healthBar.fillAmount = shownHealth;
                healthBar.color = Evaluate(health, healthLow, healthMid, healthFull);
            }

            if (useFuelFrames) {
                fuelBar.sprite = fuelFrames[FrameIndex(fuel, fuelFrames.Length)];
                fuelBar.type = Image.Type.Simple;
                fuelBar.fillAmount = 1f;
                fuelBar.color = Color.white;
            } else {
                fuelBar.type = Image.Type.Filled;
                fuelBar.fillMethod = Image.FillMethod.Horizontal;
                fuelBar.fillAmount = shownFuel;
                fuelBar.color = Evaluate(fuel, fuelLow, fuelMid, fuelFull);
            }

            ApplyPulse(healthBar, healthBaseScale, health);
            ApplyPulse(fuelBar, fuelBaseScale, fuel);

            if (healthText != null) healthText.text = Mathf.CeilToInt(health * 100f) + "%";
            if (fuelText != null) fuelText.text = Mathf.CeilToInt(fuel * 100f) + "%";

            if (scoreText != null) {
                scoreText.text = arcadeScore ? gm.GetScore().ToString() : "SCORE: " + gm.GetScore();
            }
            if (livesText != null) {
                livesText.text = arcadeLives ? gm.Lives.ToString() : "LIVES: " + gm.Lives;
            }
        }

        static int FrameIndex(float value, int count) {
            // Frames are ordered empty -> full.
            return Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp01(value) * (count - 1)), 0, count - 1);
        }

        static Color Evaluate(float value, Color low, Color mid, Color high) {
            if (value <= 0.5f) {
                return Color.Lerp(low, mid, value / 0.5f);
            }
            return Color.Lerp(mid, high, (value - 0.5f) / 0.5f);
        }

        void ApplyPulse(Image bar, Vector3 baseScale, float value) {
            if (bar == null) return;

            if (value <= lowThreshold && value > 0.001f) {
                float pulse = 1f + Mathf.Abs(Mathf.Sin(Time.unscaledTime * pulseSpeed)) * pulseAmount;
                bar.transform.localScale = new Vector3(baseScale.x * pulse, baseScale.y * pulse, baseScale.z);
            } else {
                bar.transform.localScale = baseScale;
            }
        }
    }
}
