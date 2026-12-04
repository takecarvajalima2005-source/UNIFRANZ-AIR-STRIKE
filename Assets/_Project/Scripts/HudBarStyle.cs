using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shmup {
    /// <summary>
    /// UNIFRANZ HUD: health (heart) and fuel (jerry can) bars built from the
    /// supplied pixel-art sheets. The art is cropped at runtime with RawImage
    /// uvRects, so the fill is continuous (no 20% steps) and nothing has to be
    /// sliced by hand in the editor.
    /// </summary>
    public class HudBarStyle : MonoBehaviour {
        // Logical size of the source sheets. The importer may rescale the
        // textures (NPOT -> power of two), so UVs must use these values and
        // never texture.width / texture.height.
        static readonly Vector2 FuelSource = new Vector2(1536f, 1024f);
        static readonly Vector2 HeartSource = new Vector2(1600f, 800f);

        // Crops measured on the source sheets (top-left origin, pixels).
        static readonly Rect FuelBarPixels = new Rect(218f, 78f, 524f, 139f);
        static readonly Rect FuelIconPixels = new Rect(62f, 39f, 159f, 181f);
        static readonly Rect HeartBarPixels = new Rect(132f, 36f, 375f, 107f);
        static readonly Rect HeartIconPixels = new Rect(28f, 50f, 106f, 93f);

        // Empty (0%) variants, used as the visible track behind the fill.
        static readonly Rect FuelBarEmptyPixels = new Rect(218f, 866f, 524f, 139f);
        static readonly Rect HeartBarEmptyPixels = new Rect(132f, 659f, 375f, 107f);

        Transform hudRoot;
        BarView health;
        BarView fuel;
        float shownHealth = 1f;
        float shownFuel = 1f;
        bool ready;

        sealed class BarView {
            public RawImage fill;
            public RectTransform fillRect;
            public Rect uv;
            public float width;
            public TextMeshProUGUI value;
        }

        void Start() {
            PlayerHUD hud = Object.FindFirstObjectByType<PlayerHUD>();
            if (hud == null) {
                Debug.LogWarning("HudBarStyle: PlayerHUD not found.");
                return;
            }

            hudRoot = hud.transform;

            Texture2D fuelSheet = Resources.Load<Texture2D>("HUD/hud_fuel");
            Texture2D heartSheet = Resources.Load<Texture2D>("HUD/hud_heart");
            if (fuelSheet == null || heartSheet == null) {
                Debug.LogWarning("HudBarStyle: HUD sheets missing in Resources/HUD.");
                return;
            }

            fuelSheet.wrapMode = TextureWrapMode.Clamp;
            heartSheet.wrapMode = TextureWrapMode.Clamp;

            Canvas canvas = hud.GetComponentInParent<Canvas>();
            Debug.Log("HudBarStyle: heart " + heartSheet.width + "x" + heartSheet.height
                + " fuel " + fuelSheet.width + "x" + fuelSheet.height
                + " screen " + Screen.width + "x" + Screen.height
                + " canvasScale " + (canvas != null ? canvas.scaleFactor : -1f)
                + " heartBarUV " + ToUv(HeartSource, HeartBarPixels)
                + " heartIconUV " + ToUv(HeartSource, HeartIconPixels));

            HideOld("healthBackground");
            HideOld("health");
            HideOld("fuelBackground");
            HideOld("fuel");
            HideOld("healthText");
            HideOld("fuelText");

            RectTransform panel = CreatePanel(hudRoot);

            // Heart row (top) / jerry can row (bottom).
            health = CreateBar(panel, heartSheet, HeartSource, HeartBarPixels, HeartBarEmptyPixels,
                HeartIconPixels, 40f, 15f, -30f, 62f, -10f, 264f);
            fuel = CreateBar(panel, fuelSheet, FuelSource, FuelBarPixels, FuelBarEmptyPixels,
                FuelIconPixels, 38f, 15f, -105f, 62f, -92f, 264f);

            ready = health != null && fuel != null;
            if (ready) {
                Apply(health, 1f);
                Apply(fuel, 1f);
            }
        }

        void Update() {
            if (!ready) return;

            GameManager manager = GameManager.Instance;
            if (manager == null || manager.Player == null) return;

            float healthValue = Mathf.Clamp01(manager.Player.GetHealthNormalized());
            float fuelValue = Mathf.Clamp01(manager.Player.GetFuelNormalized());

            shownHealth = Mathf.MoveTowards(shownHealth, healthValue, 7f * Time.unscaledDeltaTime);
            shownFuel = Mathf.MoveTowards(shownFuel, fuelValue, 7f * Time.unscaledDeltaTime);

            Apply(health, shownHealth);
            Apply(fuel, shownFuel);

            if (health.value != null) health.value.text = Mathf.CeilToInt(healthValue * 100f) + "%";
            if (fuel.value != null) fuel.value.text = Mathf.CeilToInt(fuelValue * 100f) + "%";
        }

        void HideOld(string childName) {
            if (hudRoot == null) return;
            Transform child = hudRoot.Find(childName);
            if (child != null) child.gameObject.SetActive(false);
        }

        RectTransform CreatePanel(Transform parent) {
            GameObject go = new GameObject("BarPanel", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.transform.SetAsFirstSibling();

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(14f, -12f);
            rect.sizeDelta = new Vector2(340f, 172f);

            Image image = go.GetComponent<Image>();
            image.sprite = Rounded(340, 172, 18,
                new Color(0f, 0f, 0f, 0.86f),
                new Color(0.74f, 0.12f, 0.10f, 1f), 3);
            image.type = Image.Type.Simple;
            image.raycastTarget = false;
            return rect;
        }

        BarView CreateBar(RectTransform panel, Texture2D texture, Vector2 source,
            Rect barPixels, Rect emptyPixels, Rect iconPixels,
            float iconWidth, float iconLeft, float iconTop, float barLeft, float barTop, float barWidth) {
            float barHeight = barWidth * (barPixels.height / barPixels.width);
            Rect uv = ToUv(source, barPixels);

            // Container for the bar (base + fill + percentage).
            GameObject barGo = new GameObject("Bar", typeof(RectTransform));
            barGo.transform.SetParent(panel, false);

            RectTransform barRect = barGo.GetComponent<RectTransform>();
            barRect.anchorMin = new Vector2(0f, 1f);
            barRect.anchorMax = new Vector2(0f, 1f);
            barRect.pivot = new Vector2(0f, 1f);
            barRect.anchoredPosition = new Vector2(barLeft, barTop);
            barRect.sizeDelta = new Vector2(barWidth, barHeight);

            // Empty track: the 0% frame of the same sheet, so the metal border
            // stays visible behind whatever is not filled yet.
            RawImage baseLayer = CreateRaw(barRect);
            baseLayer.texture = texture;
            baseLayer.uvRect = ToUv(source, emptyPixels);
            baseLayer.color = Color.white;

            BarView view = new BarView();
            view.uv = uv;
            view.width = barWidth;

            view.fill = CreateRaw(barRect);
            view.fill.texture = texture;
            view.fill.uvRect = uv;
            view.fill.color = Color.white;

            RectTransform fillRect = view.fill.rectTransform;
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(0f, 1f);
            fillRect.pivot = new Vector2(0f, 0.5f);
            fillRect.anchoredPosition = Vector2.zero;
            fillRect.sizeDelta = new Vector2(barWidth, 0f);
            view.fillRect = fillRect;

            view.value = CreateValue(barRect);

            // Icon on the left.
            GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(RawImage));
            iconGo.transform.SetParent(panel, false);

            RectTransform iconRect = iconGo.GetComponent<RectTransform>();
            iconRect.anchorMin = new Vector2(0f, 1f);
            iconRect.anchorMax = new Vector2(0f, 1f);
            iconRect.pivot = new Vector2(0f, 1f);
            iconRect.anchoredPosition = new Vector2(iconLeft, iconTop);
            iconRect.sizeDelta = new Vector2(iconWidth, iconWidth * (iconPixels.height / iconPixels.width));

            RawImage icon = iconGo.GetComponent<RawImage>();
            icon.texture = texture;
            icon.uvRect = ToUv(source, iconPixels);
            icon.color = Color.white;
            icon.raycastTarget = false;

            return view;
        }

        static RawImage CreateRaw(RectTransform parent) {
            GameObject go = new GameObject("Layer", typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            RawImage raw = go.GetComponent<RawImage>();
            raw.raycastTarget = false;
            return raw;
        }

        TextMeshProUGUI CreateValue(RectTransform parent) {
            GameObject go = new GameObject("Value", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(1f, 0.5f);
            rect.anchoredPosition = new Vector2(-12f, 0f);
            rect.sizeDelta = new Vector2(86f, 36f);

            TextMeshProUGUI label = go.GetComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) label.font = TMP_Settings.defaultFontAsset;
            label.text = "100%";
            label.fontSize = 21f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Right;
            label.color = new Color(1f, 1f, 1f, 0.95f);
            label.raycastTarget = false;
            return label;
        }

        static void Apply(BarView bar, float amount) {
            if (bar == null) return;

            amount = Mathf.Clamp01(amount);
            bar.fillRect.sizeDelta = new Vector2(bar.width * amount, 0f);
            bar.fill.uvRect = new Rect(bar.uv.x, bar.uv.y, bar.uv.width * amount, bar.uv.height);
        }

        static Rect ToUv(Vector2 source, Rect pixels) {
            float w = source.x;
            float h = source.y;
            return new Rect(
                pixels.x / w,
                1f - (pixels.y + pixels.height) / h,
                pixels.width / w,
                pixels.height / h);
        }

        static Sprite Rounded(int width, int height, int radius, Color fill, Color border, int borderWidth) {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;

            float halfW = width * 0.5f;
            float halfH = height * 0.5f;

            for (int y = 0; y < height; y++) {
                for (int x = 0; x < width; x++) {
                    float px = x + 0.5f - halfW;
                    float py = y + 0.5f - halfH;

                    float qx = Mathf.Abs(px) - (halfW - radius);
                    float qy = Mathf.Abs(py) - (halfH - radius);

                    float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
                    float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
                    float distance = outside + inside - radius;

                    Color color = (borderWidth > 0 && distance > -borderWidth) ? border : fill;
                    color.a *= Mathf.Clamp01(0.5f - distance);
                    texture.SetPixel(x, y, color);
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
