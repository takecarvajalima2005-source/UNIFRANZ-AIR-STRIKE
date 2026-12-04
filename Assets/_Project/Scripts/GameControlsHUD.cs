using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Shmup {
    /// <summary>
    /// Botones táctiles de PAUSA, PLAY y activar/desactivar el sonido de disparo.
    /// Se crean en runtime sobre el Canvas del HUD.
    /// </summary>
    public class GameControlsHUD : MonoBehaviour {
        static readonly Color PanelColor = new Color(0.05f, 0.06f, 0.09f, 0.86f);
        static readonly Color PauseColor = new Color(0.80f, 0.12f, 0.16f, 1f);
        static readonly Color PlayColor = new Color(0.12f, 0.55f, 0.24f, 1f);
        static readonly Color ShotColor = new Color(0.18f, 0.32f, 0.55f, 1f);

        Button pauseButton;
        Button playButton;
        Button shotButton;
        TextMeshProUGUI shotLabel;
        bool paused;
        bool built;

        void Start() => Build();

        void OnDestroy() {
            if (paused) {
                Time.timeScale = 1f;
                AudioListener.pause = false;
            }
        }

        void Build() {
            Canvas canvas = FindHudCanvas();
            if (canvas == null) return;

            if (canvas.GetComponent<GraphicRaycaster>() == null && canvas.renderMode != RenderMode.WorldSpace) {
                canvas.gameObject.AddComponent<GraphicRaycaster>();
            }

            GameObject root = new GameObject("GameControlsHUD",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            root.layer = LayerMask.NameToLayer("UI");
            root.transform.SetParent(canvas.transform, false);

            RectTransform rootRect = (RectTransform)root.transform;
            rootRect.anchorMin = new Vector2(1f, 1f);
            rootRect.anchorMax = new Vector2(1f, 1f);
            rootRect.pivot = new Vector2(1f, 1f);
            rootRect.anchoredPosition = new Vector2(-22f, -22f);
            rootRect.sizeDelta = new Vector2(190f, 166f);

            Image rootImage = root.GetComponent<Image>();
            rootImage.sprite = WhiteSprite();
            rootImage.color = PanelColor;
            rootImage.raycastTarget = true;

            pauseButton = CreateControlButton(root.transform, "PauseButton", "PAUSA  ||", PauseColor,
                new Vector2(0f, -8f), PauseGame);
            playButton = CreateControlButton(root.transform, "PlayButton", "PLAY  >", PlayColor,
                new Vector2(0f, -58f), ResumeGame);
            shotButton = CreateControlButton(root.transform, "ShotSoundButton", "DISPARO: ON", ShotColor,
                new Vector2(0f, -108f), ToggleShotSound);

            shotLabel = shotButton.GetComponentInChildren<TextMeshProUGUI>();
            built = true;
        }

        Button CreateControlButton(Transform parent, string name, string label, Color color,
            Vector2 position, UnityEngine.Events.UnityAction action) {
            GameObject go = new GameObject(name,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(174f, 44f);

            Image image = go.GetComponent<Image>();
            image.sprite = WhiteSprite();
            image.color = color;
            image.raycastTarget = true;

            Button button = go.GetComponent<Button>();
            button.targetGraphic = image;

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.85f, 0.85f);
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.55f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(action);

            TextMeshProUGUI text = CreateLabel(go.transform, label);
            text.fontStyle = FontStyles.Bold;
            return button;
        }

        TextMeshProUGUI CreateLabel(Transform parent, string content) {
            GameObject go = new GameObject("Label",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(6f, 2f);
            rect.offsetMax = new Vector2(-6f, -2f);

            TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) {
                text.font = TMP_Settings.defaultFontAsset;
            }
            text.text = content;
            text.fontSize = 19f;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        void Update() {
            if (!built) return;

            bool resultsVisible = FindAnyObjectByType<GameResults>() != null;
            GameManager manager = GameManager.Instance;
            bool gameEnded = manager != null && (manager.IsGameWon || manager.IsGameOver());
            bool pausedNow = paused || Time.timeScale <= 0.0001f;

            pauseButton.interactable = !resultsVisible && !gameEnded && !pausedNow;
            playButton.interactable = !resultsVisible && !gameEnded && pausedNow;

            if (shotLabel != null) {
                shotLabel.text = "DISPARO: " + (SoundManager.ShootSoundEnabled ? "ON" : "OFF");
            }
        }

        void PauseGame() {
            if (paused || FindAnyObjectByType<GameResults>() != null) return;
            if (GameManager.Instance != null && (GameManager.Instance.IsGameWon || GameManager.Instance.IsGameOver())) return;

            paused = true;
            Time.timeScale = 0f;
            AudioListener.pause = true;
        }

        void ResumeGame() {
            if (FindAnyObjectByType<GameResults>() != null) return;
            paused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        void ToggleShotSound() {
            bool enabled = SoundManager.ToggleShootSound();
            if (enabled) SoundManager.PlayShoot();
        }

        static Canvas FindHudCanvas() {
            Canvas[] canvases = FindObjectsOfType<Canvas>();
            Canvas fallback = null;

            for (int i = 0; i < canvases.Length; i++) {
                Canvas canvas = canvases[i];
                if (canvas == null || !canvas.isActiveAndEnabled) continue;
                if (canvas.renderMode == RenderMode.WorldSpace) continue;
                if (canvas.renderMode == RenderMode.ScreenSpaceOverlay) return canvas;
                if (fallback == null) fallback = canvas;
            }

            return fallback;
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
