using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Shmup {
    /// <summary>Pantalla de GAME OVER con arte arcade y dos botones: volver a jugar o salir.</summary>
    public class GameOverScreen : MonoBehaviour {
        const float StatsHeight = 78f;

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
            background.color = new Color(0.02f, 0.01f, 0.03f, 0.88f);
            background.raycastTarget = true;

            GameManager manager = GameManager.Instance;
            int score = manager != null ? manager.GetScore() : 0;
            int lives = manager != null ? manager.Lives : 0;

            // Marcadores arcade en la parte de arriba.
            ArcadeUI.CreateStatBadge(panel.transform, "LivesBadge", "ui_hud_lives", lives.ToString(),
                StatsHeight, new Vector2(-172f, -22f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                0.79f, 0.22f, 0.94f, 0.80f, TextAlignmentOptions.Center);

            ArcadeUI.CreateStatBadge(panel.transform, "ScoreBadge", "ui_hud_score", score.ToString(),
                StatsHeight, new Vector2(176f, -22f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                0.61f, 0.22f, 0.94f, 0.80f, TextAlignmentOptions.MidlineRight);

            Sprite titleSprite = ArcadeUI.Load("ui_title_gameover");
            if (titleSprite != null) {
                ArcadeUI.CreateImage(panel.transform, "Title", titleSprite, new Vector2(560f, 230f),
                    new Vector2(0f, -150f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            } else {
                CreateText(panel.transform, "Title", "GAME OVER", 76f, new Color(1f, 0.22f, 0.2f),
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -150f), new Vector2(1200f, 110f), true);
            }

            if (manager != null) {
                TextMeshProUGUI levelName = CreateText(panel.transform, "LevelName",
                    "NIVEL " + LevelTheme.DisplayNumber(manager.Level) + " · " + LevelTheme.DisplayName(manager.Level),
                    34f, new Color(1f, 0.86f, 0.32f),
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -404f), new Vector2(1000f, 54f), true);
                levelName.outlineColor = new Color(0.16f, 0.08f, 0f, 1f);
            }

            BuildButtons(panel.transform);

            Time.timeScale = 0f;
            AudioListener.pause = false;
        }

        static void BuildButtons(Transform parent) {
            if (ArcadeUI.CreateArtButton(parent, "Retry", "ui_btn_retry", new Vector2(-173f, 132f),
                    340f, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Retry) != null) {
                ArcadeUI.CreateArtButton(parent, "Exit", "ui_btn_exit", new Vector2(175f, 132f),
                    322f, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Exit);
                return;
            }

            CreateButton(parent, "Retry", "VOLVER A JUGAR", new Vector2(-190f, 0f),
                new Color(0.12f, 0.55f, 0.24f, 1f), Retry);
            CreateButton(parent, "Exit", "SALIR", new Vector2(190f, 0f),
                new Color(0.72f, 0.12f, 0.16f, 1f), Exit);
        }

        static void Retry() {
            if (GameManager.Instance != null) GameManager.Instance.RetryAfterGameOver();
        }

        /// <summary>Con el mando: A reintenta y B sale.</summary>
        void Update() {
            Gamepad pad = Gamepad.current;
            Keyboard keyboard = Keyboard.current;

            bool retry = (pad != null && pad.buttonSouth.wasPressedThisFrame)
                || (keyboard != null && (keyboard.enterKey.wasPressedThisFrame
                    || keyboard.spaceKey.wasPressedThisFrame));
            bool quit = (pad != null && pad.buttonEast.wasPressedThisFrame)
                || (keyboard != null && keyboard.escapeKey.wasPressedThisFrame);

            if (retry) Retry();
            else if (quit) Exit();
        }

        static void Exit() {
            // SALIR cierra el juego, igual que el botón del menú principal.
            Time.timeScale = 1f;
            AudioListener.pause = false;
            GameSave.Clear();
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }

        static void CreateButton(Transform parent, string name, string label, Vector2 position,
            Color color, UnityEngine.Events.UnityAction action) {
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
            button.onClick.AddListener(action);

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
