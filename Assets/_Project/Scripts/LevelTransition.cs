using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Shmup {
    /// <summary>
    /// Full-screen fade used when moving between levels (2 and 3).
    /// It lives on its own overlay canvas so it survives scene reloads.
    /// </summary>
    public class LevelTransition : MonoBehaviour {
        public static LevelTransition Instance { get; private set; }

        Image fade;
        Coroutine running;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap() {
            if (Instance != null) return;
            var go = new GameObject("LevelTransition");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<LevelTransition>();
        }

        void Awake() {
            if (Instance != null && Instance != this) {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            UnityEngine.Object.DontDestroyOnLoad(gameObject);
            BuildOverlay();
        }

        void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
        void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        void Start() => PlayFadeIn(0.6f);

        void OnSceneLoaded(Scene scene, LoadSceneMode mode) => PlayFadeIn(0.6f);

        void BuildOverlay() {
            var canvasGo = new GameObject("TransitionCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;

            var imgGo = new GameObject("Fade", typeof(RectTransform), typeof(Image));
            imgGo.transform.SetParent(canvasGo.transform, false);
            var rect = imgGo.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            fade = imgGo.GetComponent<Image>();
            fade.color = new Color(0f, 0f, 0f, 0f);
            fade.raycastTarget = false;
        }

        public void PlayFadeIn(float duration) {
            if (fade == null) return;
            if (running != null) StopCoroutine(running);
            running = StartCoroutine(FadeRoutine(1f, 0f, duration, null));
        }

        public void FadeOutThen(Action onComplete, float duration = 0.4f) {
            if (fade == null) {
                onComplete?.Invoke();
                return;
            }
            if (running != null) StopCoroutine(running);
            running = StartCoroutine(FadeRoutine(fade.color.a, 1f, duration, onComplete));
        }

        IEnumerator FadeRoutine(float from, float to, float duration, Action onComplete) {
            if (fade == null) yield break;
            var color = fade.color;
            color.a = from;
            fade.color = color;

            float elapsed = 0f;
            while (elapsed < duration) {
                elapsed += Time.unscaledDeltaTime;
                color.a = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
                fade.color = color;
                yield return null;
            }

            color.a = to;
            fade.color = color;
            running = null;
            onComplete?.Invoke();
        }
    }
}
