using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shmup {
    /// <summary>Pantalla de GAME OVER con dos botones: volver a jugar o salir.</summary>
    public class GameOverScreen : MonoBehaviour {
        public static void Show() {
            if (Object.FindFirstObjectByType<GameOverScreen>() != null) return;

            Canvas canvas = FindSceneCanvas();
            if (canvas == null) return;

            if (canvas.GetComponent<GraphicRaycaster>() == null && canvas.renderMode != RenderMode.WorldSpace) {
                canvas.gameObject.AddComponent<GraphicRaycaster>();
            }

            GameObject panel = new GameObject("GameOverScreen",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(GameOverScreen));
            panel.transform.SetParent(canvas.transform, false);

            RectTransform rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image background = panel.GetComponent<Image>();
            background.color = new Color(0.02f, 0.01f, 0.03f, 0.86f);
            background.raycastTarget = true;

            CreateText(panel.transform, "Title", "GAME OVER", 76f, new Color(1f, 0.22f, 0.2f),
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -150f), new Vector2(1200f, 110f), true);

            GameManager manager = GameManager.Instance;
            int score = manager != null ? manager.GetScore() : 0;
            CreateText(panel.transform, "Score", "SCORE: " + score, 36f, Color.white,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 20f), new Vector2(900f, 60f), false);

            CreateButton(panel.transform, "Retry", "VOLVER A JUGAR", new Vector2(-190f, 0f),
                new Color(0.12f, 0.55f, 0.24f, 1f));
            CreateButton(panel.transform, "Exit", "SALIR", new Vector2(190f, 0f),
                new Color(0.72f, 0.12f, 0.16f, 1f));

            Time.timeScale = 0f;
            AudioListener.pause = false;
        }

        static void CreateButton(Transform parent, string name, string label, Vector2 position, Color color) {
            GameObject go = new GameObject(name,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(position.x, 170f);
            rect.sizeDelta = new Vector2(360f, 74f);

            Image image = go.GetComponent<Image>();
            image.sprite = WhiteSprite();
            image.color = color;
            image.raycastTarget = true;

            Button button = go.GetComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.86f, 0.86f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            if (name == "Retry") {
                button.onClick.AddListener(() => {
                    if (GameManager.Instance != null) GameManager.Instance.RetryAfterGameOver();
                });
            } else {
                button.onClick.AddListener(() => {
                    if (GameManager.Instance != null) GameManager.Instance.ReturnToLobby();
                });
            }

            CreateText(go.transform, "Label", label, 24f, Color.white,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero, true);
        }

        static TextMeshProUGUI CreateText(Transform parent, string name, string content, float size,
            Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position,
            Vector2 delta, bool bold) {
            GameObject go = new GameObject(name,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = delta;

            TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) text.font = TMP_Settings.defaultFontAsset;
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            if (bold) {
                text.fontStyle = FontStyles.Bold;
                text.outlineWidth = 0.16f;
                text.outlineColor = new Color(0.25f, 0.02f, 0.02f, 1f);
            }
            return text;
        }

        static Canvas FindSceneCanvas() {
            PlayerHUD hud = Object.FindFirstObjectByType<PlayerHUD>();
            if (hud != null) {
                Canvas hudCanvas = hud.GetComponentInParent<Canvas>();
                if (hudCanvas != null) return hudCanvas;
            }
            return Object.FindFirstObjectByType<Canvas>();
        }

        static Sprite whiteSprite;

        static Sprite WhiteSprite() {
            if (whiteSprite == null) {
                whiteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f),
                    new Vector2(0.5f, 0.5f), 1f);
            }
            return whiteSprite;
        }
    }
}
