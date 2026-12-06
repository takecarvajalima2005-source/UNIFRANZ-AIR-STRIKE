using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Shmup {
    /// <summary>
    /// End-of-run results screen: star rating, score, the "papa" trophy for a
    /// perfect win and buttons to retry or go back to the lobby.
    /// </summary>
    public class GameResults : MonoBehaviour {
        static readonly Color Gold = new Color(1f, 0.82f, 0.2f);

        Button retryButton;
        Button lobbyButton;
        Button nextButton;
        TextMeshProUGUI countdownText;
        float autoTimer;
        bool loading;

        // Safety net: the results panel must never survive a level change, even
        // if it ends up parented to a persistent overlay canvas.
        void OnEnable() => UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
        void OnDisable() => UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;

        void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode) {
            Destroy(gameObject);
        }

        public static void Show() {
            if (Object.FindFirstObjectByType<GameResults>() != null) return;

            Canvas canvas = FindSceneCanvas();
            if (canvas == null) return;

            GameManager manager = GameManager.Instance;
            int lives = manager != null ? manager.Lives : 0;
            int score = manager != null ? manager.GetScore() : 0;

            int stars;
            if (lives >= 2) {
                stars = 3;
            } else if (lives >= 1) {
                stars = 2;
            } else {
                stars = 1;
            }

            int letters = LettersCollected();
            int totalLetters = TotalLetters();
            stars = ApplyLetterPenalty(stars);

            if (canvas.GetComponent<GraphicRaycaster>() == null) {
                canvas.gameObject.AddComponent<GraphicRaycaster>();
            }

            float ui = Mathf.Clamp(Screen.height / 830f, 0.7f, 1.8f);

            GameObject panel = new GameObject("GameResults", typeof(RectTransform), typeof(Image), typeof(GameResults));
            panel.transform.SetParent(canvas.transform, false);

            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;

            Image background = panel.GetComponent<Image>();
            background.color = new Color(0.012f, 0.025f, 0.055f, 0.95f);
            background.raycastTarget = true;

            GameResults results = panel.GetComponent<GameResults>();

            // Banner de victoria dibujado (VICTORIA + trofeo + alas).
            Sprite victorySprite = Resources.Load<Sprite>("Results/results_victory");
            if (victorySprite != null) {
                Image banner = CreateTopImage(panel.transform, "VictoryBanner", victorySprite,
                    new Vector2(1000f * ui, 241f * ui), new Vector2(0f, -8f * ui));
                banner.preserveAspect = true;
            } else {
                TextMeshProUGUI title = CreateText(panel.transform, "Title",
                    stars == 3 ? "¡VICTORIA PERFECTA!" : stars == 2 ? "¡VICTORIA!" : "¡POR LOS PELOS!",
                    56f * ui, Gold,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -40f * ui), new Vector2(1400f, 100f * ui));
                title.outlineWidth = 0.16f;
                title.outlineColor = new Color(0.25f, 0.1f, 0f, 1f);
            }

            // Cinta PERFECTA solo cuando se logran las 3 estrellas.
            if (stars >= 3) {
                Sprite perfectaSprite = Resources.Load<Sprite>("Results/results_perfecta");
                if (perfectaSprite != null) {
                    Image perfecta = CreateTopImage(panel.transform, "PerfectaRibbon", perfectaSprite,
                        new Vector2(700f * ui, 90f * ui), new Vector2(0f, -225f * ui));
                    perfecta.preserveAspect = true;
                }
            } else {
                TextMeshProUGUI subtitle = CreateText(panel.transform, "Subtitle",
                    stars == 2 ? "¡VICTORIA!" : "¡POR LOS PELOS!", 36f * ui, Gold,
                    new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                    new Vector2(0f, -258f * ui), new Vector2(900f, 55f * ui));
                subtitle.outlineWidth = 0.14f;
                subtitle.outlineColor = new Color(0.25f, 0.1f, 0f, 1f);
            }

            Image starsImage = CreateTopImage(panel.transform, "Stars",
                Resources.Load<Sprite>("Results/stars" + stars),
                new Vector2(430f * ui, 130f * ui), new Vector2(0f, -325f * ui));
            starsImage.preserveAspect = true;

            BuildScoreFrame(panel.transform, score, ui, -335f, -116f);
            BuildLivesFrame(panel.transform, lives, ui, 335f, -116f);

            CreateText(panel.transform, "Letters",
                "LETRAS UNIFRANZ: " + letters + "/" + totalLetters, 24f * ui,
                new Color(0.62f, 0.9f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -211f * ui), new Vector2(900f, 34f * ui));

            if (stars >= 3) {
                Sprite potatoSprite = Resources.Load<Sprite>("Results/potato");
                if (potatoSprite != null) {
                    Image potato = CreateTopRightImage(panel.transform, "TrophyPotato", potatoSprite,
                        new Vector2(105f * ui, 115f * ui), new Vector2(-38f * ui, -18f * ui));
                    potato.preserveAspect = true;

                    TextMeshProUGUI trophyLabel = CreateText(panel.transform, "TrophyLabel", "LA PAPA",
                        20f * ui, Gold,
                        new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                        new Vector2(-38f * ui, -138f * ui), new Vector2(190f, 30f * ui));
                    trophyLabel.alignment = TextAlignmentOptions.Right;
                }
            }

            results.retryButton = CreateArtButton(panel.transform, "Retry", "Results/results_btn_retry",
                new Vector2(-335f * ui, 24f * ui), new Vector2(470f * ui, 146f * ui), results.OnRetry);
            results.lobbyButton = CreateArtButton(panel.transform, "Lobby", "Results/results_btn_lobby",
                new Vector2(335f * ui, 24f * ui), new Vector2(466f * ui, 145f * ui), results.OnLobby);

            Time.timeScale = 0f;
        }

        public static void ShowLevelComplete(int nextLevel) {
            if (Object.FindFirstObjectByType<GameResults>() != null) return;

            Canvas canvas = FindSceneCanvas();
            if (canvas == null) return;

            GameManager manager = GameManager.Instance;
            int lives = manager != null ? manager.Lives : 0;
            int score = manager != null ? manager.GetScore() : 0;
            int letters = LettersCollected();
            int totalLetters = TotalLetters();

            int stars = lives >= 2 ? 3 : lives >= 1 ? 2 : 1;
            stars = ApplyLetterPenalty(stars);

            if (canvas.GetComponent<GraphicRaycaster>() == null) {
                canvas.gameObject.AddComponent<GraphicRaycaster>();
            }

            float ui = Mathf.Clamp(Screen.height / 830f, 0.7f, 1.8f);

            GameObject panel = new GameObject("LevelComplete", typeof(RectTransform), typeof(Image), typeof(GameResults));
            panel.transform.SetParent(canvas.transform, false);

            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = Vector2.zero;
            panelRect.offsetMax = Vector2.zero;

            Image background = panel.GetComponent<Image>();
            background.color = new Color(0.012f, 0.025f, 0.055f, 0.95f);
            background.raycastTarget = true;

            GameResults results = panel.GetComponent<GameResults>();

            TextMeshProUGUI title = CreateText(panel.transform, "Title",
                "NIVEL " + (nextLevel - 1) + " COMPLETADO", 54f * ui, Gold,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -40f * ui), new Vector2(1400f, 90f * ui));
            title.outlineWidth = 0.16f;
            title.outlineColor = new Color(0.25f, 0.1f, 0f, 1f);

            CreateText(panel.transform, "Next", "SIGUIENTE: NIVEL " + nextLevel + " · " + LevelTheme.DisplayName(nextLevel),
                30f * ui, Color.white,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -118f * ui), new Vector2(1200f, 50f * ui));

            Image starsImage = CreateTopImage(panel.transform, "Stars",
                Resources.Load<Sprite>("Results/stars" + stars),
                new Vector2(430f * ui, 125f * ui), new Vector2(0f, -190f * ui));
            starsImage.preserveAspect = true;

            BuildScoreFrame(panel.transform, score, ui, -335f, -25f);
            BuildLivesFrame(panel.transform, lives, ui, 335f, -25f);

            CreateText(panel.transform, "Letters",
                "LETRAS UNIFRANZ: " + letters + "/" + totalLetters, 23f * ui,
                new Color(0.62f, 0.9f, 1f),
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -110f * ui), new Vector2(900f, 34f * ui));

            results.nextButton = CreateButton(panel.transform, "NextLevel", "SIGUIENTE NIVEL",
                new Vector2(0f, 100f * ui), new Color(0.9f, 0.5f, 0.1f, 1f), results.OnNext, ui);

            results.countdownText = CreateText(panel.transform, "Countdown", "SIGUIENDO EN 3...",
                20f * ui, new Color(0.8f, 0.9f, 0.8f),
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, 44f * ui), new Vector2(800f, 40f * ui));

            Time.timeScale = 0f;
        }

        static int LettersCollected() {
            return UnifranzQuest.Instance != null
                ? UnifranzQuest.Instance.CollectedCount
                : UnifranzQuest.LetterLabels.Length;
        }

        static int TotalLetters() {
            return UnifranzQuest.LetterLabels.Length;
        }

        /// <summary>Sin todas las letras UNIFRANZ se pierde una estrella (mínimo 1).</summary>
        static int ApplyLetterPenalty(int stars) {
            return LettersCollected() >= TotalLetters() ? stars : Mathf.Max(1, stars - 1);
        }

        /// <summary>
        /// Returns the Canvas that belongs to the active scene, skipping the
        /// persistent overlay canvases (level transition / timeline). Results
        /// must live on the scene canvas so they disappear when the level reloads.
        /// </summary>
        static Canvas FindSceneCanvas() {
            // The HUD lives on the level's own canvas, so prefer that one. This
            // skips the persistent transition / timeline overlay canvases.
            PlayerHUD hud = Object.FindFirstObjectByType<PlayerHUD>();
            if (hud != null) {
                Canvas hudCanvas = hud.GetComponentInParent<Canvas>();
                if (hudCanvas != null) return hudCanvas;
            }

            var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);

            foreach (Canvas candidate in canvases) {
                if (candidate != null && candidate.gameObject.scene == active) {
                    return candidate;
                }
            }

            return canvases.Length > 0 ? canvases[0] : null;
        }

        static Image CreateImage(Transform parent, string name, Sprite sprite, Vector2 size, Vector2 position) {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Image image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        static TextMeshProUGUI CreateText(Transform parent, string name, string content, float fontSize,
            Color color, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size) {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) {
                text.font = TMP_Settings.defaultFontAsset;
            }
            text.text = content;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            return text;
        }

        static Button CreateButton(Transform parent, string name, string label, Vector2 position,
            Color color, UnityEngine.Events.UnityAction action, float ui) {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(320f * ui, 62f * ui);

            Image image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = true;

            Button button = go.GetComponent<Button>();
            button.targetGraphic = image;

            ColorBlock colors = button.colors;
            colors.normalColor = color;
            colors.highlightedColor = Color.Lerp(color, Color.white, 0.28f);
            colors.pressedColor = Color.Lerp(color, Color.black, 0.28f);
            colors.selectedColor = color;
            colors.disabledColor = new Color(0.35f, 0.35f, 0.35f, 0.6f);
            colors.colorMultiplier = 1f;
            button.colors = colors;
            button.onClick.AddListener(action);

            TextMeshProUGUI text = CreateText(go.transform, "Label", label, 23f * ui, Color.white,
                Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            text.fontStyle = FontStyles.Bold;
            text.raycastTarget = false;

            return button;
        }

        static Image CreateTopImage(Transform parent, string name, Sprite sprite, Vector2 size, Vector2 position) {
            return CreateImageAnchored(parent, name, sprite,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), position, size);
        }

        static Image CreateTopRightImage(Transform parent, string name, Sprite sprite, Vector2 size, Vector2 position) {
            return CreateImageAnchored(parent, name, sprite,
                new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), position, size);
        }

        static Image CreateImageAnchored(Transform parent, string name, Sprite sprite,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size) {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = pivot;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Image image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>Marco de SCORE con el número real encima.</summary>
        static void BuildScoreFrame(Transform parent, int score, float ui, float x, float y) {
            Sprite frameSprite = Resources.Load<Sprite>("Results/results_score_frame");
            if (frameSprite == null) {
                CreateText(parent, "Score", "PUNTUACIÓN: " + score, 32f * ui, Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(x * ui, y * ui), new Vector2(900f, 50f * ui));
                return;
            }

            Image frame = CreateImage(parent, "ScoreFrame", frameSprite,
                new Vector2(620f * ui, 122f * ui), new Vector2(x * ui, y * ui));
            frame.preserveAspect = true;

            AddFrameLabel(frame.transform, "ScoreLabel", "PUNTOS", ui,
                new Vector2(0.05f, 0.20f), new Vector2(0.49f, 0.80f));

            TextMeshProUGUI value = CreateText(frame.transform, "ScoreValue", score.ToString(),
                34f * ui, Color.white,
                new Vector2(0.50f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f),
                Vector2.zero, Vector2.zero);
            value.alignment = TextAlignmentOptions.Center;
            value.fontStyle = FontStyles.Bold;
            value.outlineWidth = 0.12f;
            value.outlineColor = new Color(0f, 0.12f, 0.25f, 1f);
        }

        /// <summary>Marco de LIVES con corazones dinámicos según las vidas.</summary>
        static void BuildLivesFrame(Transform parent, int lives, float ui, float x, float y) {
            Sprite frameSprite = Resources.Load<Sprite>("Results/results_lives_frame");
            if (frameSprite == null) {
                CreateText(parent, "Lives", "VIDAS: " + lives, 32f * ui, Color.white,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                    new Vector2(x * ui, y * ui), new Vector2(900f, 50f * ui));
                return;
            }

            Image frame = CreateImage(parent, "LivesFrame", frameSprite,
                new Vector2(540f * ui, 125f * ui), new Vector2(x * ui, y * ui));
            frame.preserveAspect = true;

            AddFrameLabel(frame.transform, "LivesLabel", "VIDAS", ui,
                new Vector2(0.05f, 0.20f), new Vector2(0.40f, 0.80f));

            // Tapa los corazones dibujados en el marco para poner los reales.
            GameObject cover = new GameObject("HeartsArea", typeof(RectTransform), typeof(Image));
            cover.transform.SetParent(frame.transform, false);
            RectTransform coverRect = cover.GetComponent<RectTransform>();
            coverRect.anchorMin = new Vector2(0.43f, 0.17f);
            coverRect.anchorMax = new Vector2(0.97f, 0.83f);
            coverRect.offsetMin = Vector2.zero;
            coverRect.offsetMax = Vector2.zero;

            Image coverImage = cover.GetComponent<Image>();
            coverImage.color = new Color(0.01f, 0.06f, 0.15f, 1f);
            coverImage.raycastTarget = false;

            Sprite heart = Resources.Load<Sprite>("Results/results_heart");
            int shown = Mathf.Clamp(lives, 0, 3);

            for (int i = 0; i < shown && heart != null; i++) {
                GameObject heartObject = new GameObject("Heart" + i, typeof(RectTransform), typeof(Image));
                heartObject.transform.SetParent(cover.transform, false);
                RectTransform heartRect = heartObject.GetComponent<RectTransform>();
                heartRect.anchorMin = new Vector2(0.10f + i * 0.26f, 0.5f);
                heartRect.anchorMax = heartRect.anchorMin;
                heartRect.pivot = new Vector2(0.5f, 0.5f);
                heartRect.anchoredPosition = Vector2.zero;
                heartRect.sizeDelta = new Vector2(36f * ui, 36f * ui);

                Image heartImage = heartObject.GetComponent<Image>();
                heartImage.sprite = heart;
                heartImage.preserveAspect = true;
                heartImage.raycastTarget = false;
            }

            if (lives <= 0 || lives > 3) {
                TextMeshProUGUI value = CreateText(cover.transform, "LivesValue", "x" + lives,
                    22f * ui, lives <= 0 ? new Color(1f, 0.4f, 0.4f) : Color.white,
                    new Vector2(lives <= 0 ? 0f : 0.76f, 0f), Vector2.one,
                    new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
                value.alignment = lives <= 0 ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
            }
        }

        /// <summary>Pone una etiqueta en español sobre el texto inglés del marco.</summary>
        static void AddFrameLabel(Transform frame, string name, string text, float ui,
            Vector2 anchorMin, Vector2 anchorMax) {
            GameObject cover = new GameObject(name + "BG", typeof(RectTransform), typeof(Image));
            cover.transform.SetParent(frame, false);
            RectTransform coverRect = cover.GetComponent<RectTransform>();
            coverRect.anchorMin = anchorMin;
            coverRect.anchorMax = anchorMax;
            coverRect.offsetMin = Vector2.zero;
            coverRect.offsetMax = Vector2.zero;

            Image coverImage = cover.GetComponent<Image>();
            coverImage.color = new Color(0.01f, 0.06f, 0.15f, 1f);
            coverImage.raycastTarget = false;

            TextMeshProUGUI label = CreateText(frame, name, text, 24f * ui, Color.white,
                anchorMin, anchorMax, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            label.fontStyle = FontStyles.Bold;
            label.outlineWidth = 0.12f;
            label.outlineColor = new Color(0f, 0.12f, 0.25f, 1f);
        }

        static Button CreateArtButton(Transform parent, string name, string spritePath,
            Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action) {
            Sprite sprite = Resources.Load<Sprite>(spritePath);
            if (sprite == null) {
                float fallbackUi = Mathf.Clamp(Screen.height / 830f, 0.7f, 1.8f);
                string label = name == "Retry" ? "VOLVER A INTENTAR" : "VOLVER AL LOBBY";
                return CreateButton(parent, name, label, position, new Color(0.8f, 0.1f, 0.1f, 1f), action, fallbackUi);
            }

            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            Image image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = true;
            image.raycastTarget = true;

            Button button = go.GetComponent<Button>();
            button.targetGraphic = image;

            ColorBlock colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1f, 0.86f, 0.86f);
            colors.pressedColor = new Color(0.72f, 0.72f, 0.72f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.6f);
            colors.colorMultiplier = 1f;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(action);

            return button;
        }

        void Update() {
            if (loading) return;

            if (nextButton != null) {
                autoTimer += Time.unscaledDeltaTime;
                int remaining = Mathf.Max(0, Mathf.CeilToInt(3f - autoTimer));
                if (countdownText != null) {
                    countdownText.text = "SIGUIENDO EN " + remaining + "...";
                }

                if (autoTimer >= 3f) {
                    OnNext();
                    return;
                }

                if (Keyboard.current != null
                    && (Keyboard.current.enterKey.wasPressedThisFrame
                        || Keyboard.current.spaceKey.wasPressedThisFrame
                        || Keyboard.current.nKey.wasPressedThisFrame)) {
                    OnNext();
                }
                return;
            }

            if (Keyboard.current != null) {
                if (Keyboard.current.rKey.wasPressedThisFrame) {
                    OnRetry();
                } else if (Keyboard.current.lKey.wasPressedThisFrame) {
                    OnLobby();
                }
            }
        }

        void OnNext() {
            if (loading) return;
            loading = true;
            if (nextButton != null) nextButton.interactable = false;

            // Never leave the next scene paused; this also makes the reload
            // independent of the fade coroutine.
            Time.timeScale = 1f;

            if (GameManager.Instance != null) {
                GameManager.Instance.ContinueToNextLevel();
                return;
            }

            // Fallback so the player is never stuck if the manager is missing.
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            UnityEngine.SceneManagement.SceneManager.LoadScene(scene.name);
        }

        void OnRetry() {
            if (loading) return;
            loading = true;
            if (retryButton != null) retryButton.interactable = false;
            if (lobbyButton != null) lobbyButton.interactable = false;

            Time.timeScale = 1f;
            if (GameManager.Instance != null) {
                GameManager.Instance.RetryLevel();
            }
        }

        void OnLobby() {
            if (loading) return;
            loading = true;
            if (retryButton != null) retryButton.interactable = false;
            if (lobbyButton != null) lobbyButton.interactable = false;

            Time.timeScale = 1f;
            if (GameManager.Instance != null) {
                GameManager.Instance.ReturnToLobby();
            }
        }
    }
}
