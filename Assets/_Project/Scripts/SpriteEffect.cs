using UnityEngine;

namespace Shmup {
    /// <summary>Short animated sprite effect used for impacts, muzzle flashes and explosions.</summary>
    public class SpriteEffect : MonoBehaviour {
        SpriteRenderer spriteRenderer;
        Sprite[] frames;
        float frameTime;
        float lifetime;
        float timer;
        float startScale;
        float endScale;

        public static SpriteEffect Spawn(Sprite[] frames, Vector3 position, float scale, float lifetime,
            float frameTime = 0.07f, int sortingOrder = 130, float endScaleMultiplier = 1.15f, float zRotation = 0f) {
            if (frames == null || frames.Length == 0) return null;

            GameObject go = new GameObject("SpriteEffect");
            go.transform.position = position;
            go.transform.rotation = Quaternion.Euler(0f, 0f, zRotation);
            go.transform.localScale = Vector3.one * scale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = frames[0];
            sr.sortingOrder = sortingOrder;

            SpriteEffect effect = go.AddComponent<SpriteEffect>();
            effect.spriteRenderer = sr;
            effect.frames = frames;
            effect.frameTime = Mathf.Max(0.01f, frameTime);
            effect.lifetime = Mathf.Max(0.02f, lifetime);
            effect.startScale = scale;
            effect.endScale = scale * endScaleMultiplier;
            return effect;
        }

        void Update() {
            timer += Time.deltaTime;
            if (timer >= lifetime) {
                Destroy(gameObject);
                return;
            }

            int index = Mathf.Min(frames.Length - 1, Mathf.FloorToInt(timer / frameTime));
            spriteRenderer.sprite = frames[index];

            float t = timer / lifetime;
            transform.localScale = Vector3.one * Mathf.Lerp(startScale, endScale, t);

            Color color = spriteRenderer.color;
            color.a = 1f - t;
            spriteRenderer.color = color;
        }
    }
}
