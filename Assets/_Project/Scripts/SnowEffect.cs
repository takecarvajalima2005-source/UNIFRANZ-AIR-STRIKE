using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Nieve animada + nubes suaves para el nivel 4 (La Paz navideña).
    /// Usa sprites generados en runtime para que no aparezcan partículas
    /// cuadradas blancas y para controlar el tamaño de los copos.
    /// </summary>
    public class SnowEffect : MonoBehaviour {
        [Header("Nieve")]
        [SerializeField] int snowflakeCount = 150;
        [SerializeField] float minFallSpeed = 1.1f;
        [SerializeField] float maxFallSpeed = 3.0f;

        [Header("Nubes")]
        [SerializeField] int cloudCount = 7;
        [SerializeField] float cloudMinSpeed = 0.10f;
        [SerializeField] float cloudMaxSpeed = 0.35f;

        Camera cam;
        Transform root;
        Snowflake[] flakes;
        Cloud[] clouds;
        Sprite[] flakeSprites;
        Sprite cloudSprite;

        float halfWidth;
        float halfHeight;

        class Snowflake {
            public Transform transform;
            public SpriteRenderer renderer;
            public float fallSpeed;
            public float drift;
            public float driftFrequency;
            public float phase;
            public float rotationSpeed;
            public float alpha;
        }

        class Cloud {
            public Transform transform;
            public SpriteRenderer renderer;
            public float speed;
            public float width;
            public float alpha;
        }

        void Start() {
            cam = Camera.main;
            if (cam == null) return;

            halfWidth = cam.orthographicSize * cam.aspect + 1.2f;
            halfHeight = cam.orthographicSize + 1.2f;

            root = new GameObject("SnowRoot").transform;
            root.SetParent(transform, false);

            BuildSprites();
            BuildClouds();
            BuildFlakes();
        }

        void LateUpdate() {
            if (cam == null) return;

            root.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
            UpdateFlakes();
            UpdateClouds();
        }

        void BuildSprites() {
            flakeSprites = new[] {
                MakeDot(24),
                MakeFlake(40, 6, true),
                MakeFlake(44, 6, false),
                MakeDot(16)
            };
            cloudSprite = MakeCloud(160, 90);
        }

        void BuildFlakes() {
            flakes = new Snowflake[snowflakeCount];

            for (int i = 0; i < flakes.Length; i++) {
                GameObject go = new GameObject("Snowflake" + i);
                go.transform.SetParent(root, false);

                SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
                bool big = Random.value < 0.28f;
                renderer.sprite = big ? flakeSprites[Random.Range(1, 3)] : flakeSprites[Random.Range(0, 4)];
                renderer.sortingOrder = Random.Range(78, 83);
                renderer.color = new Color(1f, 1f, 1f, Random.Range(0.75f, 1f));

                float scale = big ? Random.Range(0.22f, 0.34f) : Random.Range(0.10f, 0.20f);
                go.transform.localScale = Vector3.one * scale;

                Snowflake flake = new Snowflake();
                flake.transform = go.transform;
                flake.renderer = renderer;
                flake.fallSpeed = Random.Range(minFallSpeed, maxFallSpeed);
                flake.drift = Random.Range(0.18f, 0.55f);
                flake.driftFrequency = Random.Range(0.6f, 1.8f);
                flake.phase = Random.Range(0f, Mathf.PI * 2f);
                flake.rotationSpeed = Random.Range(-18f, 18f);
                flake.alpha = renderer.color.a;
                flakes[i] = flake;

                Respawn(flake, true);
            }
        }

        void UpdateFlakes() {
            float dt = Time.deltaTime;

            for (int i = 0; i < flakes.Length; i++) {
                Snowflake flake = flakes[i];
                Vector3 p = flake.transform.localPosition;

                p.y -= flake.fallSpeed * dt;
                p.x += Mathf.Sin(Time.time * flake.driftFrequency + flake.phase) * flake.drift * dt;

                if (p.y < -halfHeight || p.x < -halfWidth - 1f || p.x > halfWidth + 1f) {
                    Respawn(flake, false);
                    continue;
                }

                flake.transform.localPosition = p;
                flake.transform.Rotate(0f, 0f, flake.rotationSpeed * dt);
            }
        }

        void Respawn(Snowflake flake, bool anywhere) {
            float y = anywhere ? Random.Range(-halfHeight, halfHeight) : halfHeight + Random.Range(0.2f, 1.5f);
            flake.transform.localPosition = new Vector3(Random.Range(-halfWidth, halfWidth), y, 0f);
        }

        void BuildClouds() {
            clouds = new Cloud[cloudCount];

            for (int i = 0; i < clouds.Length; i++) {
                GameObject go = new GameObject("SnowCloud" + i);
                go.transform.SetParent(root, false);

                SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = cloudSprite;
                renderer.sortingOrder = 72;
                renderer.color = new Color(0.85f, 0.90f, 1f, Random.Range(0.18f, 0.30f));

                float scale = Random.Range(3.2f, 6.0f);
                go.transform.localScale = new Vector3(scale, scale * Random.Range(0.55f, 0.8f), 1f);

                Cloud cloud = new Cloud();
                cloud.transform = go.transform;
                cloud.renderer = renderer;
                cloud.speed = Random.Range(cloudMinSpeed, cloudMaxSpeed) * (Random.value < 0.5f ? -1f : 1f);
                cloud.width = 1.6f * scale;
                cloud.alpha = renderer.color.a;

                cloud.transform.localPosition = new Vector3(
                    Random.Range(-halfWidth, halfWidth),
                    Random.Range(0.4f, halfHeight),
                    0f);

                clouds[i] = cloud;
            }
        }

        void UpdateClouds() {
            float dt = Time.deltaTime;

            for (int i = 0; i < clouds.Length; i++) {
                Cloud cloud = clouds[i];
                Vector3 p = cloud.transform.localPosition;
                p.x += cloud.speed * dt;

                if (cloud.speed > 0f && p.x > halfWidth + cloud.width) {
                    p.x = -halfWidth - cloud.width;
                    p.y = Random.Range(0.4f, halfHeight);
                } else if (cloud.speed < 0f && p.x < -halfWidth - cloud.width) {
                    p.x = halfWidth + cloud.width;
                    p.y = Random.Range(0.4f, halfHeight);
                }

                cloud.transform.localPosition = p;
            }
        }

        // ---------- generación de sprites ----------

        static Sprite MakeDot(int size) {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            float radius = size * 0.5f;

            for (int y = 0; y < size; y++) {
                for (int x = 0; x < size; x++) {
                    float dx = x + 0.5f - radius;
                    float dy = y + 0.5f - radius;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy) / radius;
                    float alpha = Mathf.Clamp01(1f - distance);
                    alpha = alpha * alpha;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            return Finish(texture, pixels, size);
        }

        static Sprite MakeFlake(int size, int arms, bool branches) {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[size * size];
            Color32 clear = new Color32(255, 255, 255, 0);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;

            float center = (size - 1) * 0.5f;
            float radius = size * 0.43f;

            for (int arm = 0; arm < arms; arm++) {
                float angle = (Mathf.PI * 2f / arms) * arm;
                DrawLine(pixels, size, center, center, angle, radius, 1);

                if (branches) {
                    float branchStart = radius * 0.55f;
                    float bx = center + Mathf.Cos(angle) * branchStart;
                    float by = center + Mathf.Sin(angle) * branchStart;
                    DrawLine(pixels, size, bx, by, angle + 0.55f, radius * 0.30f, 1);
                    DrawLine(pixels, size, bx, by, angle - 0.55f, radius * 0.30f, 1);
                }
            }

            // Centro un poco más brillante.
            SetPixelSafe(pixels, size, Mathf.RoundToInt(center), Mathf.RoundToInt(center), 255);

            return Finish(texture, pixels, size);
        }

        static void DrawLine(Color32[] pixels, int size, float x0, float y0, float angle, float length, int thickness) {
            int steps = Mathf.CeilToInt(length * 2f);
            for (int i = 0; i <= steps; i++) {
                float t = i / (float)steps;
                int x = Mathf.RoundToInt(x0 + Mathf.Cos(angle) * length * t);
                int y = Mathf.RoundToInt(y0 + Mathf.Sin(angle) * length * t);
                for (int ox = -thickness; ox <= thickness; ox++) {
                    for (int oy = -thickness; oy <= thickness; oy++) {
                        SetPixelSafe(pixels, size, x + ox, y + oy, 255);
                    }
                }
            }
        }

        static void SetPixelSafe(Color32[] pixels, int size, int x, int y, byte alpha) {
            if (x < 0 || y < 0 || x >= size || y >= size) return;
            int index = y * size + x;
            if (pixels[index].a < alpha) pixels[index] = new Color32(255, 255, 255, alpha);
        }

        static Sprite MakeCloud(int width, int height) {
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color32[] pixels = new Color32[width * height];
            Vector2[] blobs = {
                new Vector2(0.28f, 0.46f), new Vector2(0.46f, 0.60f),
                new Vector2(0.62f, 0.43f), new Vector2(0.78f, 0.52f),
                new Vector2(0.38f, 0.70f), new Vector2(0.58f, 0.74f)
            };

            for (int y = 0; y < height; y++) {
                for (int x = 0; x < width; x++) {
                    float nx = x / (float)width;
                    float ny = y / (float)height;
                    float alpha = 0f;

                    for (int i = 0; i < blobs.Length; i++) {
                        float dx = (nx - blobs[i].x) / 0.22f;
                        float dy = (ny - blobs[i].y) / 0.26f;
                        alpha += Mathf.Exp(-(dx * dx + dy * dy) * 1.7f);
                    }

                    alpha = Mathf.Clamp01(alpha * 0.55f);
                    pixels[y * width + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            return Finish(texture, pixels, width);
        }

        static Sprite Finish(Texture2D texture, Color32[] pixels, int size) {
            texture.SetPixels32(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            return Sprite.Create(texture, new Rect(0f, 0f, size, texture.height),
                new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
