using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Sacudida de cámara reutilizable. Se añade sola a la cámara principal y
    /// se ejecuta después del desplazamiento normal (CameraController y el
    /// fondo infinito) para que el temblor no se acumule con el avance.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public class ScreenShake : MonoBehaviour {
        public static void Shake(float duration, float magnitude) {
            Camera cam = Camera.main;
            if (cam == null || duration <= 0f || magnitude <= 0f) return;

            ScreenShake shake = cam.GetComponent<ScreenShake>();
            if (shake == null) {
                shake = cam.gameObject.AddComponent<ScreenShake>();
            }

            shake.Add(duration, magnitude);
        }

        /// <summary>Detiene cualquier temblor en curso (cambio de nivel).</summary>
        public static void Stop() {
            Camera cam = Camera.main;
            if (cam == null) return;
            ScreenShake shake = cam.GetComponent<ScreenShake>();
            if (shake != null) shake.Clear();
        }

        float timer;
        float duration;
        float magnitude;
        float seed;
        Vector3 lastOffset;

        void Awake() {
            seed = Random.value * 100f;
        }

        void Add(float time, float strength) {
            duration = Mathf.Max(duration, time);
            timer = Mathf.Max(timer, time);
            magnitude = Mathf.Max(magnitude, strength);
        }

        void Clear() {
            if (lastOffset != Vector3.zero) {
                transform.position -= lastOffset;
                lastOffset = Vector3.zero;
            }
            timer = 0f;
            duration = 0f;
            magnitude = 0f;
        }

        void LateUpdate() {
            // Quita el temblor del frame anterior sin tocar el avance real.
            if (lastOffset != Vector3.zero) {
                transform.position -= lastOffset;
                lastOffset = Vector3.zero;
            }

            if (timer <= 0f) return;

            timer -= Time.unscaledDeltaTime;
            if (timer <= 0f) return;

            float fade = Mathf.Clamp01(timer / Mathf.Max(0.01f, duration));
            float amplitude = magnitude * fade * fade;

            float time = Time.unscaledTime;
            float x = (Mathf.PerlinNoise(seed, time * 42f) - 0.5f) * 2f;
            float y = (Mathf.PerlinNoise(seed + 11.3f, time * 39f) - 0.5f) * 2f;

            Vector3 offset = new Vector3(x, y, 0f) * amplitude;
            transform.position += offset;
            lastOffset = offset;
        }
    }
}
