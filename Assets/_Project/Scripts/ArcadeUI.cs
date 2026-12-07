using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shmup {
    /// <summary>
    /// Arte arcade compartido por el HUD, el menú y la pantalla de GAME OVER.
    /// Los sprites viven en Resources/UI y las ventanas redondeadas se generan
    /// en tiempo de ejecución para que escalen sin pixelarse.
    /// </summary>
    public static class ArcadeUI {
        static readonly Dictionary<string, Sprite> RoundedCache = new Dictionary<string, Sprite>();

        /// <summary>Carga un sprite de Resources/UI (null si no existe).</summary>
        public static Sprite Load(string name) {
            Sprite sprite = Resources.Load<Sprite>("UI/" + name);
            if (sprite == null) {
                Debug.LogWarning("ArcadeUI: falta el sprite UI/" + name);
            }
            return sprite;
        }

        /// <summary>Crea una imagen con anclaje y tamaño en píxeles.</summary>
        public static Image CreateImage(Transform parent, string name, Sprite sprite, Vector2 size,
            Vector2 anchoredPosition, Vector2 anchor, Vector2 pivot) {
            GameObject go = new GameObject(name,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            Image image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Botón con el arte de la hoja arcade (sin texto encima).</summary>
        public static Button CreateArtButton(Transform parent, string name, string spriteName,
            Vector2 anchoredPosition, float width, Vector2 anchor, Vector2 pivot,
            UnityEngine.Events.UnityAction onClick) {
            Sprite sprite = Load(spriteName);
            if (sprite == null) return null;

            GameObject go = new GameObject(name,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;

            float aspect = sprite.rect.height / sprite.rect.width;
            rect.sizeDelta = new Vector2(width, width * aspect);

            Image image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = true;

            Button button = go.GetComponent<Button>();
            button.targetGraphic = image;

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.92f, 0.92f, 1f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.55f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            if (onClick != null) button.onClick.AddListener(onClick);
            return button;
        }

        /// <summary>
        /// Marco arcade de LIVES/SCORE con el valor dinamico escrito dentro de
        /// su ventana (el numero dibujado en el arte ya viene borrado).
        /// </summary>
        public static TextMeshProUGUI CreateStatBadge(Transform parent, string name, string spriteName,
            string value, float height, Vector2 anchoredPosition, Vector2 anchor, Vector2 pivot,
            float slotMinX, float slotMinY, float slotMaxX, float slotMaxY,
            TextAlignmentOptions alignment) {
            Sprite sprite = Load(spriteName);
            if (sprite == null) return null;

            GameObject go = new GameObject(name,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = pivot;
            rect.anchoredPosition = anchoredPosition;
            float width = height * (sprite.rect.width / sprite.rect.height);
            rect.sizeDelta = new Vector2(width, height);

            Image image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = false;

            GameObject slotGo = new GameObject("ValueSlot", typeof(RectTransform));
            slotGo.layer = go.layer;
            slotGo.transform.SetParent(go.transform, false);

            RectTransform slot = slotGo.GetComponent<RectTransform>();
            slot.anchorMin = new Vector2(slotMinX, slotMinY);
            slot.anchorMax = new Vector2(slotMaxX, slotMaxY);
            slot.offsetMin = Vector2.zero;
            slot.offsetMax = Vector2.zero;

            TextMeshProUGUI label = CreateLabel(slot, "Value", value, height * 0.44f,
                new Color(1f, 0.85f, 0.24f, 1f), true);
            label.alignment = alignment;
            label.outlineWidth = 0.2f;
            label.outlineColor = new Color(0.18f, 0.09f, 0f, 1f);
            return label;
        }

        /// <summary>Ventana redondeada con borde, lista para usar como marco.</summary>
        public static Sprite Rounded(Color fill, Color border) {
            string key = ColorUtility.ToHtmlStringRGBA(fill) + ColorUtility.ToHtmlStringRGBA(border);
            if (RoundedCache.TryGetValue(key, out Sprite cached)) return cached;

            const int size = 64;
            const float radius = 13f;
            const float borderWidth = 3f;

            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;

            float half = size * 0.5f;
            for (int y = 0; y < size; y++) {
                for (int x = 0; x < size; x++) {
                    float px = x + 0.5f - half;
                    float py = y + 0.5f - half;

                    float outer = RoundBoxDistance(px, py, half - 1f, radius);
                    float inner = RoundBoxDistance(px, py, half - 1f - borderWidth,
                        Mathf.Max(2f, radius - borderWidth));

                    float outerAlpha = Mathf.Clamp01(0.5f - outer);
                    float innerAlpha = Mathf.Clamp01(0.5f - inner);

                    Color color = Color.Lerp(border, fill, innerAlpha);
                    color.a = outerAlpha;
                    texture.SetPixel(x, y, color);
                }
            }

            texture.Apply();
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
                new Vector4(16f, 16f, 16f, 16f));
            RoundedCache[key] = sprite;
            return sprite;
        }

        /// <summary>Crea una imagen redondeada que se estira con bordes 9-slice.</summary>
        public static Image CreateRounded(Transform parent, string name, Color fill, Color border,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax) {
            GameObject go = new GameObject(name,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;

            Image image = go.GetComponent<Image>();
            image.sprite = Rounded(fill, border);
            image.type = Image.Type.Sliced;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Etiqueta TMP centrada, con la fuente por defecto del proyecto.</summary>
        public static TextMeshProUGUI CreateLabel(Transform parent, string name, string content,
            float fontSize, Color color, bool bold) {
            GameObject go = new GameObject(name,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) text.font = TMP_Settings.defaultFontAsset;
            text.text = content;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            if (bold) {
                text.fontStyle = FontStyles.Bold;
            }
            return text;
        }

        static float RoundBoxDistance(float x, float y, float halfSize, float radius) {
            float qx = Mathf.Abs(x) - (halfSize - radius);
            float qy = Mathf.Abs(y) - (halfSize - radius);
            float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
            float inside = Mathf.Min(Mathf.Max(qx, qy), 0f);
            return outside + inside - radius;
        }
    }
}
