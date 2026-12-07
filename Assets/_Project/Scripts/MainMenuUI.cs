using Eflatun.SceneReference;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Utilities;

namespace Shmup {
    public class MainMenuUI : MonoBehaviour {
        [SerializeField] SceneReference startingLevel;
        [SerializeField] Button playButton;
        [SerializeField] Button quitButton;

        bool started;

        void Awake() {
            // Clear any paused state left over from a previous run.
            Time.timeScale = 1f;

            if (playButton != null) playButton.onClick.AddListener(Play);
            if (quitButton != null) quitButton.onClick.AddListener(Quit);
        }

        void Start() {
            // Atajo de pruebas: el juego arranca directo en el nivel pedido,
            // pero SOLO la primera vez. Al volver al lobby se muestra el menú.
            int forcedLevel = DebugLaunch.ForcedLevel;
            if (forcedLevel > 0) {
                StartAtLevel(forcedLevel);
                return;
            }

            BuildCoverMenu();
        }

        void Update() {
            if (started) return;

            // Mando: A empieza, X abre niveles, B sale.
            Gamepad pad = Gamepad.current;
            if (pad != null) {
                if (levelPanel != null && levelPanel.activeSelf) {
                    if (pad.buttonEast.wasPressedThisFrame) {
                        CloseLevelPanel();
                        return;
                    }
                } else {
                    if (pad.buttonSouth.wasPressedThisFrame) { Play(); return; }
                    if (pad.buttonWest.wasPressedThisFrame) { OpenLevelPanel(); return; }
                    if (pad.buttonEast.wasPressedThisFrame) { Quit(); return; }
                }
            }

            // While the level picker is open its buttons handle the input.
            if (levelPanel != null && levelPanel.activeSelf) return;

            // Keyboard fallback (works even if the UI event system misbehaves).
            if (Keyboard.current != null) {
                // Debug: press 2..9 to jump straight to that level.
                if (Keyboard.current.digit2Key.wasPressedThisFrame) { StartAtLevel(2); return; }
                if (Keyboard.current.digit3Key.wasPressedThisFrame) { StartAtLevel(3); return; }
                if (Keyboard.current.digit4Key.wasPressedThisFrame) { StartAtLevel(4); return; }
                if (Keyboard.current.digit5Key.wasPressedThisFrame) { StartAtLevel(5); return; }
                if (Keyboard.current.enterKey.wasPressedThisFrame
                    || Keyboard.current.spaceKey.wasPressedThisFrame
                    || Keyboard.current.nKey.wasPressedThisFrame) {
                    Play();
                    return;
                }
                if (Keyboard.current.escapeKey.wasPressedThisFrame) {
                    Quit();
                    return;
                }
            }

            // Mouse fallback on top of the normal Button.onClick.
            if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) {
                Vector2 screenPos = Mouse.current.position.ReadValue();
                if (RectContains(playButton, screenPos) || RectContains(CurrentPlayButton, screenPos)) {
                    Play();
                    return;
                }
                if (RectContains(quitButton, screenPos) || RectContains(CurrentQuitButton, screenPos)) {
                    Quit();
                    return;
                }
            }
        }

        Button CurrentPlayButton => newPlayButton != null ? newPlayButton : playButton;
        Button CurrentQuitButton => newQuitButton != null ? newQuitButton : quitButton;

        Button newPlayButton;
        Button newQuitButton;
        GameObject levelPanel;

        static bool RectContains(Button button, Vector2 screenPos) {
            if (button == null) return false;
            var rect = button.GetComponent<RectTransform>();
            return rect != null && RectTransformUtility.RectangleContainsScreenPoint(rect, screenPos, null);
        }

        void Play() {
            if (started) return;
            started = true;
            SoundManager.PlayClick();
            Loader.Load(startingLevel);
        }

        void StartAtLevel(int level) {
            if (started) return;
            started = true;
            SoundManager.PlayClick();
            GameProgress.Reset();
            GameProgress.PendingNextLevel = Mathf.Clamp(level, 1, LevelTheme.MaxLevel);
            Loader.Load(startingLevel);
        }

        void Quit() {
            if (started) return;
            started = true;
            SoundManager.PlayClick();
            Helpers.QuitGame();
        }

        void BuildCoverMenu() {
            Canvas canvas = null;

            // The menu's own Canvas. Never a DontDestroyOnLoad overlay canvas
            // (timeline / transition), which would keep the cover forever.
            GameObject canvasObject = GameObject.Find("Canvas");
            if (canvasObject != null) {
                canvas = canvasObject.GetComponent<Canvas>();
            }

            if (canvas == null) {
                Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
                foreach (Canvas candidate in canvases) {
                    if (candidate.gameObject.scene == gameObject.scene) {
                        canvas = candidate;
                        break;
                    }
                }
            }

            if (canvas == null) return;

            Sprite cover = Resources.Load<Sprite>("MenuCover");
            Sprite playSprite = Resources.Load<Sprite>("MenuPlay");
            // El botón de salir del menú conserva el arte de siempre (QUIT).
            Sprite quitSprite = Resources.Load<Sprite>("MenuQuit");
            if (quitSprite == null) quitSprite = Resources.Load<Sprite>("UI/ui_btn_exit");
            if (cover == null || playSprite == null || quitSprite == null) {
                Debug.LogWarning("MainMenu: missing cover/button sprites in Resources.");
                return;
            }

            Transform canvasTransform = canvas.transform;
            for (int i = canvasTransform.childCount - 1; i >= 0; i--) {
                Transform child = canvasTransform.GetChild(i);
                if (child.GetComponent<MainMenuUI>() == null) {
                    child.gameObject.SetActive(false);
                }
            }

            GameObject oldBackground = GameObject.Find("background");
            if (oldBackground != null) {
                oldBackground.SetActive(false);
            }

            if (canvas.GetComponent<GraphicRaycaster>() == null) {
                canvas.gameObject.AddComponent<GraphicRaycaster>();
            }

            float ui = Mathf.Clamp(Screen.height / 900f, 0.6f, 2f);

            GameObject coverGo = new GameObject("MenuCover", typeof(RectTransform), typeof(Image));
            coverGo.transform.SetParent(canvasTransform, false);

            RectTransform coverRect = coverGo.GetComponent<RectTransform>();
            coverRect.anchorMin = Vector2.zero;
            coverRect.anchorMax = Vector2.one;
            coverRect.offsetMin = Vector2.zero;
            coverRect.offsetMax = Vector2.zero;

            Image coverImage = coverGo.GetComponent<Image>();
            coverImage.sprite = cover;
            coverImage.preserveAspect = false;
            coverImage.raycastTarget = true;

            newPlayButton = CreateButton(canvasTransform, "PlayButton", playSprite, Play,
                new Vector2(0f, 300f * ui), 430f * ui);
            newQuitButton = CreateButton(canvasTransform, "QuitButton", quitSprite, Quit,
                new Vector2(0f, 150f * ui), 340f * ui);

            // Level picker button + hidden panel.
            CreateMenuButton(canvasTransform, "NIVELES", new Vector2(0f, 50f * ui), OpenLevelPanel,
                new Color(0.2f, 0.45f, 0.8f, 1f), ui);
            BuildLevelPanel(canvasTransform, ui);
        }

        void OpenLevelPanel() {
            if (levelPanel != null) levelPanel.SetActive(true);
        }

        void CloseLevelPanel() {
            if (levelPanel != null) levelPanel.SetActive(false);
        }

        void BuildLevelPanel(Transform parent, float ui) {
            levelPanel = new GameObject("LevelSelect", typeof(RectTransform), typeof(Image));
            levelPanel.transform.SetParent(parent, false);

            RectTransform rect = levelPanel.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            Image background = levelPanel.GetComponent<Image>();
            background.color = new Color(0.02f, 0.04f, 0.07f, 0.94f);
            background.raycastTarget = true;

            TextMeshProUGUI title = null;
            Sprite titleSprite = ArcadeUI.Load("ui_title_level");
            if (titleSprite != null) {
                float titleWidth = 380f * ui;
                ArcadeUI.CreateImage(levelPanel.transform, "LevelTitle", titleSprite,
                    new Vector2(titleWidth, titleWidth * (titleSprite.rect.height / titleSprite.rect.width)),
                    new Vector2(0f, -30f * ui), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            } else {
                title = CreateTmpLabel(levelPanel.transform, "SELECCIONA NIVEL", 56f * ui, Color.white);
                RectTransform titleRect = title.rectTransform;
                titleRect.anchorMin = titleRect.anchorMax = new Vector2(0.5f, 1f);
                titleRect.pivot = new Vector2(0.5f, 1f);
                titleRect.anchoredPosition = new Vector2(0f, -90f * ui);
                titleRect.sizeDelta = new Vector2(1200f, 90f * ui);
            }

            const int columns = 3;
            float gap = 250f * ui;
            int[] levels = LevelTheme.CampaignLevels;
            for (int i = 0; i < levels.Length; i++) {
                int level = levels[i];
                int row = i / columns;
                int col = i % columns;
                float x = (col - (columns - 1) * 0.5f) * 220f * ui;
                float y = (0.5f - row) * gap - 10f * ui;
                CreateLevelButton(levelPanel.transform, level, new Vector2(x, y), 190f * ui, ui);
            }

            if (ArcadeUI.CreateArtButton(levelPanel.transform, "BackButton", "ui_btn_back",
                    new Vector2(0f, 58f * ui), 260f * ui, new Vector2(0.5f, 0f),
                    new Vector2(0.5f, 0.5f), CloseLevelPanel) == null) {
                CreateMenuButton(levelPanel.transform, "VOLVER", new Vector2(0f, 70f * ui),
                    CloseLevelPanel, new Color(0.5f, 0.2f, 0.2f, 1f), ui);
            }

            levelPanel.SetActive(false);
        }

        void CreateLevelButton(Transform parent, int level, Vector2 position, float size, float ui) {
            bool unlocked = level <= LevelTheme.AvailableLevels;

            GameObject go = new GameObject("Level" + level, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(size, size * 0.75f);

            Image image = go.GetComponent<Image>();
            image.sprite = ArcadeUI.Rounded(
                unlocked ? new Color(0.07f, 0.11f, 0.23f, 1f) : new Color(0.08f, 0.09f, 0.12f, 1f),
                unlocked ? new Color(1f, 0.72f, 0.15f, 1f) : new Color(0.34f, 0.36f, 0.42f, 1f));
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            image.raycastTarget = true;

            Button button = go.GetComponent<Button>();
            button.targetGraphic = image;
            button.interactable = unlocked;
            if (unlocked) {
                int captured = level;
                button.onClick.AddListener(() => StartAtLevel(captured));
            }

            string label = unlocked
                ? "NIVEL " + LevelTheme.DisplayNumber(level) + "\n" + LevelTheme.DisplayName(level)
                : "NIVEL " + LevelTheme.DisplayNumber(level) + "\nPRÓXIMAMENTE";
            TextMeshProUGUI text = CreateTmpLabel(go.transform, label, 26f * ui,
                unlocked ? Color.white : new Color(0.6f, 0.6f, 0.65f));
            text.fontStyle = FontStyles.Bold;
        }

        Button CreateMenuButton(Transform parent, string label, Vector2 position,
            UnityEngine.Events.UnityAction action, Color color, float ui) {
            GameObject go = new GameObject(label + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(330f * ui, 64f * ui);

            Image image = go.GetComponent<Image>();
            image.sprite = ArcadeUI.Rounded(color * 0.55f, new Color(1f, 0.72f, 0.15f, 1f));
            image.type = Image.Type.Sliced;
            image.color = Color.white;
            image.raycastTarget = true;

            Button button = go.GetComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(action);

            TextMeshProUGUI text = CreateTmpLabel(go.transform, label, 24f * ui, Color.white);
            text.fontStyle = FontStyles.Bold;
            return button;
        }

        TextMeshProUGUI CreateTmpLabel(Transform parent, string content, float size, Color color) {
            GameObject go = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) {
                text.font = TMP_Settings.defaultFontAsset;
            }
            text.text = content;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        Button CreateButton(Transform parent, string name, Sprite sprite,
            UnityEngine.Events.UnityAction action, Vector2 position, float width) {
            if (sprite == null) return null;

            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;

            float height = width * (sprite.bounds.size.y / sprite.bounds.size.x);
            rect.sizeDelta = new Vector2(width, height);

            Image image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = true;

            Button button = go.GetComponent<Button>();
            button.targetGraphic = image;

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.92f, 0.92f, 0.92f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            colors.colorMultiplier = 1f;
            button.colors = colors;

            button.onClick.AddListener(action);
            return button;
        }
    }
}
