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

        bool useHealthFrames => healthFrames != null && healthFrames.Length > 0;
        bool useFuelFrames => fuelFrames != null && fuelFrames.Length > 0;

        TextMeshProUGUI healthText;
        TextMeshProUGUI fuelText;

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

            ready = healthBar != null && fuelBar != null;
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

            if (scoreText != null) scoreText.text = "PUNTOS: " + gm.GetScore();
            if (livesText != null) livesText.text = "VIDAS: " + gm.Lives;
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
