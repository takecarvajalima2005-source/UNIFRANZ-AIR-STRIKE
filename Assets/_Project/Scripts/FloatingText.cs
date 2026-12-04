using UnityEngine;

namespace Shmup {
    /// <summary>Tiny floating world-space label, used for the +1 LIFE reward.</summary>
    public class FloatingText : MonoBehaviour {
        const float Lifetime = 1.3f;

        TextMesh textMesh;
        float timer;

        public static void Spawn(Vector3 position, string message, Color color) {
            GameObject go = new GameObject("FloatingText");
            go.transform.position = position;

            TextMesh mesh = go.AddComponent<TextMesh>();
            mesh.text = message;
            mesh.fontSize = 64;
            mesh.characterSize = 0.035f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) {
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            if (font != null) {
                mesh.font = font;
                MeshRenderer renderer = go.GetComponent<MeshRenderer>();
                if (renderer != null) {
                    renderer.sharedMaterial = font.material;
                    renderer.sortingOrder = 200;
                }
            }

            FloatingText floating = go.AddComponent<FloatingText>();
            floating.textMesh = mesh;
        }

        void Update() {
            timer += Time.deltaTime;
            transform.position += Vector3.up * (0.8f * Time.deltaTime);

            if (textMesh != null) {
                Color color = textMesh.color;
                color.a = Mathf.Clamp01(1f - timer / Lifetime);
                textMesh.color = color;
            }

            if (timer >= Lifetime) {
                Destroy(gameObject);
            }
        }
    }
}
