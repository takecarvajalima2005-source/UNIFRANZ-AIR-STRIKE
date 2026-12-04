using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shmup {
    /// <summary>
    /// Small "timeline" (level 1 -> 2 -> 3) drawn at the top of the screen.
    /// Completed levels are green, the current one is gold, future ones are grey.
    /// Lives on its own overlay canvas so it survives the scene reloads between levels.
    /// </summary>
    public class LevelTimelineUI : MonoBehaviour {
        static readonly Color Completed = new Color(0.35f, 0.85f, 0.45f);
        static readonly Color Current = new Color(1f, 0.82f, 0.2f);
        static readonly Color Future = new Color(0.55f, 0.55f, 0.6f);
        static readonly Color Connector = new Color(1f, 1f, 1f, 0.35f);

        const int LevelCount = 3;

        Canvas canvas;
        Image[] nodes;
        TextMeshProUGUI[] labels;
        Image[] connectors;
        int lastLevel = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap() {
            if (Object.FindFirstObjectByType<LevelTimelineUI>() != null) return;
            var go = new GameObject("LevelTimelineUI");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<LevelTimelineUI>();
        }

        void Awake() => Build();

        void Build() {
            var canvasGo = new GameObject("TimelineCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            float spacing = 150f;
            float startX = -spacing * (LevelCount - 1) * 0.5f;

            nodes = new Image[LevelCount];
            labels = new TextMeshProUGUI[LevelCount];
            connectors = new Image[LevelCount - 1];

            for (int i = 0; i < LevelCount; i++) {
                float x = startX + i * spacing;
                nodes[i] = MakeNode(x, out labels[i]);
                labels[i].text = (i + 1).ToString();

                if (i < LevelCount - 1) {
                    connectors[i] = MakeConnector(x + spacing * 0.5f);
                }
            }

            Refresh(true);
        }

        Image MakeNode(float x, out TextMeshProUGUI label) {
            var go = new GameObject("LevelNode" + x, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvas.transform, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, -120f);
            rect.sizeDelta = new Vector2(54f, 54f);

            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            img.sprite = GetCircleSprite();

            var textGo = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            textGo.transform.SetParent(go.transform, false);
            var textRect = textGo.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero;
            textRect.offsetMax = Vector2.zero;

            label = textGo.GetComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) {
                label.font = TMP_Settings.defaultFontAsset;
            }
            label.fontSize = 26f;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.raycastTarget = false;

            return img;
        }

        Image MakeConnector(float x) {
            var go = new GameObject("Connector", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvas.transform, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x, -120f);
            rect.sizeDelta = new Vector2(96f, 6f);

            var img = go.GetComponent<Image>();
            img.color = Connector;
            img.raycastTarget = false;
            return img;
        }

        static Sprite s_Circle;

        static Sprite GetCircleSprite() {
            if (s_Circle != null) return s_Circle;

            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float radius = size * 0.5f - 1f;
            for (int y = 0; y < size; y++) {
                for (int x = 0; x < size; x++) {
                    float dist = Vector2.Distance(new Vector2(x, y), center);
                    float alpha = Mathf.Clamp01(radius - dist);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            s_Circle = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
            return s_Circle;
        }

        void Update() => Refresh(false);

        void Refresh(bool force) {
            if (GameManager.Instance == null) {
                SetVisible(false);
                return;
            }

            int level = Mathf.Clamp(GameManager.Instance.Level, 1, LevelCount);
            if (!force && level == lastLevel) {
                SetVisible(true);
                return;
            }
            lastLevel = level;
            SetVisible(true);

            for (int i = 0; i < LevelCount; i++) {
                int nodeLevel = i + 1;
                if (nodeLevel < level) {
                    nodes[i].color = Completed;
                    labels[i].color = Color.white;
                } else if (nodeLevel == level) {
                    nodes[i].color = Current;
                    labels[i].color = new Color(0.15f, 0.08f, 0f);
                } else {
                    nodes[i].color = Future;
                    labels[i].color = new Color(0.9f, 0.9f, 0.9f, 0.7f);
                }
            }

            for (int i = 0; i < connectors.Length; i++) {
                connectors[i].color = (i + 1 < level) ? Completed : Connector;
            }
        }

        void SetVisible(bool visible) {
            if (canvas != null && canvas.gameObject.activeSelf != visible) {
                canvas.gameObject.SetActive(visible);
            }
        }
    }
}
