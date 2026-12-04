using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Infinite vertical background made of two copies of the level map sprite
    /// (forest for level 1, Santa Cruz for level 2). The copies scroll down (the
    /// player flies up) and wrap above each other when they leave the view.
    /// </summary>
    public class VerticalBackgroundScroller : MonoBehaviour {
        [Header("Scroll")]
        [Tooltip("World units per second that the forest moves down.")]
        [SerializeField] float scrollSpeed = 1.5f;

        [Header("Layout")]
        [Tooltip("Slight extra width so the forest always covers the screen edges.")]
        [SerializeField] float widthMargin = 1.02f;
        [SerializeField] string spriteResource = "ForestBackground";

        Camera cam;
        Transform root;
        SpriteRenderer[] copies;
        float copyHeight;
        float spacing;
        float halfView;

        void Start() {
            cam = Camera.main;
            if (cam == null) {
                Debug.LogWarning("VerticalBackgroundScroller: no Main Camera found.");
                return;
            }

            int level = GameManager.Instance != null ? GameManager.Instance.Level : 1;
            string resourceName = LevelTheme.Background(level);

            Sprite sprite = LevelTheme.LoadBackground(resourceName);
            if (sprite == null) {
                // Fall back to the forest so a missing level art never breaks the run.
                sprite = LevelTheme.LoadBackground(spriteResource);
            }
            if (sprite == null) {
                Debug.LogWarning("VerticalBackgroundScroller: missing Resources/" + resourceName);
                return;
            }

            float viewWidth = cam.orthographicSize * 2f * cam.aspect;
            float spriteWidth = sprite.bounds.size.x;
            float spriteHeight = sprite.bounds.size.y;
            if (spriteWidth <= 0.001f || spriteHeight <= 0.001f) {
                Debug.LogWarning("VerticalBackgroundScroller: sprite has no size.");
                return;
            }

            float scale = (viewWidth / spriteWidth) * Mathf.Max(1f, widthMargin);
            copyHeight = spriteHeight * scale;
            halfView = cam.orthographicSize;
            spacing = copyHeight;

            Debug.Log(string.Format(
                "Level background ({8}): sprite {0:F2}x{1:F2}, camera ortho {2}, aspect {3:F2}, scale {4:F2}, copyHeight {5:F2}, screen {6}x{7}",
                spriteWidth, spriteHeight, cam.orthographicSize, cam.aspect, scale, copyHeight,
                Screen.width, Screen.height, resourceName));

            root = new GameObject("InfiniteForest").transform;
            root.SetParent(transform, false);
            root.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);

            copies = new SpriteRenderer[2];
            for (int i = 0; i < copies.Length; i++) {
                GameObject go = new GameObject("ForestCopy" + (i + 1));
                go.transform.SetParent(root, false);
                go.transform.localScale = Vector3.one * scale;

                SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sortingOrder = -100 + i;
                copies[i] = renderer;
            }

            copies[0].transform.localPosition = Vector3.zero;
            copies[1].transform.localPosition = new Vector3(0f, spacing, 0f);

            // Only hide the old battlefield once the new forest is created.
            GameObject oldBackground = GameObject.Find("Background");
            if (oldBackground != null) {
                oldBackground.SetActive(false);
            }
        }

        void LateUpdate() {
            if (cam == null || copies == null) return;

            // Follow the camera so the two copies always cover the view, even
            // while the camera keeps moving upwards.
            root.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);

            float delta = scrollSpeed * Time.deltaTime;
            float viewBottom = -halfView;

            for (int i = 0; i < copies.Length; i++) {
                Vector3 position = copies[i].transform.localPosition;
                position.y -= delta;
                copies[i].transform.localPosition = position;

                // When a copy is completely below the view, move it above the other.
                if (position.y + copyHeight * 0.5f < viewBottom) {
                    position.y += spacing * 2f;
                    copies[i].transform.localPosition = position;
                }
            }
        }
    }
}
