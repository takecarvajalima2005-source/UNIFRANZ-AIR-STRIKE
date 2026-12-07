using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Shmup {
    /// <summary>
    /// Menú del juego: un botón de 3 líneas arriba a la derecha. Al pulsarlo
    /// se despliegan PAUSA, REANUDAR, DISPARO y SALIR. Salir pregunta si se
    /// quiere guardar el progreso antes de volver al menú.
    /// </summary>
    public class GameControlsHUD : MonoBehaviour {
        static readonly Color PanelColor = new Color(0.05f, 0.06f, 0.09f, 0.90f);
        static readonly Color PauseColor = new Color(0.80f, 0.12f, 0.16f, 1f);
        static readonly Color PlayColor = new Color(0.12f, 0.55f, 0.24f, 1f);
        static readonly Color ShotColor = new Color(0.18f, 0.32f, 0.55f, 1f);
        static readonly Color ExitColor = new Color(0.45f, 0.18f, 0.18f, 1f);
        static readonly Color SaveColor = new Color(0.16f, 0.52f, 0.30f, 1f);
        static readonly Color CancelColor = new Color(0.20f, 0.28f, 0.42f, 1f);

        GameObject hamburger;
        GameObject menuPanel;
        GameObject exitDialog;
        Button pauseButton;
        Button playButton;
        Button shotButton;
        TextMeshProUGUI shotLabel;
        bool paused;
        bool menuOpen;
        bool dialogOpen;
        bool built;

        void Start() => Build();

        void OnDestroy() {
            if (paused || dialogOpen) {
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

            BuildHamburger(canvas.transform);
            BuildMenu(canvas.transform);
            BuildExitDialog(canvas.transform);

            built = true;
        }

        void BuildHamburger(Transform canvas) {
            hamburger = new GameObject("GameMenuButton",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            hamburger.layer = LayerMask.NameToLayer("UI");
            hamburger.transform.SetParent(canvas, false);

            RectTransform rect = hamburger.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-20f, -20f);
            rect.sizeDelta = new Vector2(58f, 58f);

            Image image = hamburger.GetComponent<Image>();
            image.sprite = WhiteSprite();
            image.color = PanelColor;
            image.raycastTarget = true;

            Button button = hamburger.GetComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.85f, 0.85f);
            colors.pressedColor = new Color(0.7f, 0.7f, 0.7f);
            colors.selectedColor = Color.white;
            button.colors = colors;
            button.onClick.AddListener(ToggleMenu);

            // Tres líneas del menú hamburguesa.
            for (int i = 0; i < 3; i++) {
                Image line = CreateImage("Line" + i, hamburger.transform, WhiteSprite(), Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(0f, 14f - i * 14f), new Vector2(30f, 4f));
                line.raycastTarget = false;
            }
        }

        void BuildMenu(Transform canvas) {
            menuPanel = new GameObject("GameMenuPanel",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            menuPanel.layer = LayerMask.NameToLayer("UI");
            menuPanel.transform.SetParent(canvas, false);

            RectTransform rect = menuPanel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(1f, 1f);
            rect.anchorMax = new Vector2(1f, 1f);
            rect.pivot = new Vector2(1f, 1f);
            rect.anchoredPosition = new Vector2(-20f, -88f);
            rect.sizeDelta = new Vector2(220f, 244f);

            Image image = menuPanel.GetComponent<Image>();
            image.sprite = ArcadeUI.Rounded(new Color(0.04f, 0.05f, 0.08f, 1f),
                new Color(0.62f, 0.14f, 0.16f, 1f));
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            image.raycastTarget = true;

            pauseButton = CreateMenuButton(menuPanel.transform, "PauseButton", "PAUSA", PauseColor,
                new Vector2(0f, -10f), PauseGame);
            playButton = CreateMenuButton(menuPanel.transform, "PlayButton", "REANUDAR", PlayColor,
                new Vector2(0f, -68f), ResumeGame);
            shotButton = CreateMenuButton(menuPanel.transform, "ShotSoundButton", "DISPARO: ACTIVO", ShotColor,
                new Vector2(0f, -126f), ToggleShotSound);
            CreateMenuButton(menuPanel.transform, "ExitButton", "SALIR", ExitColor,
                new Vector2(0f, -184f), OpenExitDialog);

            shotLabel = shotButton.GetComponentInChildren<TextMeshProUGUI>();
            menuPanel.SetActive(false);
        }

        Button CreateMenuButton(Transform parent, string name, string label, Color color,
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
            rect.sizeDelta = new Vector2(200f, 46f);

            Image image = go.GetComponent<Image>();
            image.sprite = ArcadeUI.Rounded(color * 0.78f, Color.Lerp(color, Color.white, 0.35f));
            image.type = Image.Type.Sliced;
            image.color = Color.white;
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

            TextMeshProUGUI text = CreateLabel(go.transform, label, 19f);
            text.fontStyle = FontStyles.Bold;
            return button;
        }

        void BuildExitDialog(Transform canvas) {
            exitDialog = new GameObject("ExitDialog",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            exitDialog.layer = LayerMask.NameToLayer("UI");
            exitDialog.transform.SetParent(canvas, false);

            RectTransform overlay = exitDialog.GetComponent<RectTransform>();
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.offsetMin = Vector2.zero;
            overlay.offsetMax = Vector2.zero;

            Image overlayImage = exitDialog.GetComponent<Image>();
            overlayImage.sprite = WhiteSprite();
            overlayImage.color = new Color(0f, 0f, 0f, 0.72f);
            overlayImage.raycastTarget = true;

            GameObject panel = new GameObject("Panel",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            panel.layer = LayerMask.NameToLayer("UI");
            panel.transform.SetParent(exitDialog.transform, false);

            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.sizeDelta = new Vector2(680f, 320f);

            Image panelImage = panel.GetComponent<Image>();
            panelImage.sprite = WhiteSprite();
            panelImage.color = new Color(0.04f, 0.05f, 0.08f, 0.98f);
            panelImage.raycastTarget = true;

            CreateText(panel.transform, "Title", "GUARDAR PROGRESO", 34f, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -42f), new Vector2(600f, 48f)).fontStyle = FontStyles.Bold;

            CreateText(panel.transform, "Message", "¿Quieres guardar antes de salir?", 24f,
                new Color(0.8f, 0.9f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 30f), new Vector2(620f, 40f));

            CreateDialogButton(panel.transform, "SaveExit", "GUARDAR Y SALIR", SaveColor,
                new Vector2(-225f, 40f), () => ExitAndSave(true));
            CreateDialogButton(panel.transform, "ExitNoSave", "SALIR SIN GUARDAR", ExitColor,
                new Vector2(0f, 40f), () => ExitAndSave(false));
            CreateDialogButton(panel.transform, "Cancel", "CANCELAR", CancelColor,
                new Vector2(225f, 40f), CancelExitDialog);

            exitDialog.SetActive(false);
        }

        void CreateDialogButton(Transform parent, string name, string label, Color color,
            Vector2 position, UnityEngine.Events.UnityAction action) {
            GameObject go = new GameObject(name,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(205f, 58f);

            Image image = go.GetComponent<Image>();
            image.sprite = ArcadeUI.Rounded(color * 0.78f, Color.Lerp(color, Color.white, 0.35f));
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            image.raycastTarget = true;

            Button button = go.GetComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.88f, 0.88f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(action);

            TextMeshProUGUI text = CreateLabel(go.transform, label, 16f);
            text.fontStyle = FontStyles.Bold;
        }

        void Update() {
            if (!built) return;

            bool resultsVisible = FindAnyObjectByType<GameResults>() != null;
            GameManager manager = GameManager.Instance;
            bool gameEnded = manager != null && (manager.IsGameWon || manager.IsGameOver());

            hamburger.SetActive(!resultsVisible && !gameEnded);

            if (resultsVisible || gameEnded) {
                if (menuOpen) {
                    menuOpen = false;
                    menuPanel.SetActive(false);
                }
                if (dialogOpen) {
                    dialogOpen = false;
                    exitDialog.SetActive(false);
                }
                return;
            }

            HandlePauseInput();

            bool pausedNow = paused || Time.timeScale <= 0.0001f;
            pauseButton.interactable = !pausedNow;
            playButton.interactable = pausedNow;

            if (shotLabel != null) {
                shotLabel.text = "DISPARO: " + (SoundManager.ShootSoundEnabled ? "ACTIVO" : "INACTIVO");
            }
        }

        void ToggleMenu() {
            if (dialogOpen) return;
            menuOpen = !menuOpen;
            menuPanel.SetActive(menuOpen);
        }

        /// <summary>Pausa y reanudar con el mando (LB/RB, Start/Select) o el teclado.</summary>
        void HandlePauseInput() {
            Gamepad pad = Gamepad.current;
            Keyboard keyboard = Keyboard.current;

            bool pausePressed = (pad != null &&
                    (pad.leftShoulder.wasPressedThisFrame || pad.startButton.wasPressedThisFrame))
                || (keyboard != null && keyboard.pKey.wasPressedThisFrame);

            bool playPressed = (pad != null &&
                    (pad.rightShoulder.wasPressedThisFrame || pad.selectButton.wasPressedThisFrame))
                || (keyboard != null && keyboard.enterKey.wasPressedThisFrame);

            if (pausePressed) PauseGame();
            if (playPressed) ResumeGame();
        }

        void PauseGame() {
            if (paused) return;
            paused = true;
            Time.timeScale = 0f;
            AudioListener.pause = true;
        }

        void ResumeGame() {
            paused = false;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        void ToggleShotSound() {
            bool enabled = SoundManager.ToggleShootSound();
            if (enabled) SoundManager.PlayShoot();
        }

        void OpenExitDialog() {
            menuOpen = false;
            menuPanel.SetActive(false);
            dialogOpen = true;
            exitDialog.SetActive(true);

            if (!paused) {
                Time.timeScale = 0f;
                AudioListener.pause = true;
            }
        }

        void CancelExitDialog() {
            dialogOpen = false;
            exitDialog.SetActive(false);

            if (!paused) {
                Time.timeScale = 1f;
                AudioListener.pause = false;
            }
        }

        void ExitAndSave(bool saveProgress) {
            dialogOpen = false;
            paused = false;
            exitDialog.SetActive(false);
            Time.timeScale = 1f;
            AudioListener.pause = false;

            if (GameManager.Instance != null) {
                GameManager.Instance.ExitToMainMenu(saveProgress);
            }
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

        TextMeshProUGUI CreateLabel(Transform parent, string content, float fontSize) {
            GameObject go = new GameObject("Label",
                typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(4f, 2f);
            rect.offsetMax = new Vector2(-4f, -2f);

            TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) text.font = TMP_Settings.defaultFontAsset;
            text.text = content;
            text.fontSize = fontSize;
            text.color = Color.white;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        static TextMeshProUGUI CreateText(Transform parent, string name, string content, float fontSize,
            Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size) {
            GameObject go = new GameObject(name,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) text.font = TMP_Settings.defaultFontAsset;
            text.text = content;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        static Image CreateImage(string name, Transform parent, Sprite sprite, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size) {
            GameObject go = new GameObject(name,
                typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = LayerMask.NameToLayer("UI");
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Image image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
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
