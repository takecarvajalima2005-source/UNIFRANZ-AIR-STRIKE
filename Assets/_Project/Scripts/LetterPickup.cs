using UnityEngine;

namespace Shmup {
    /// <summary>A UNIFRANZ letter dropped by an enemy. Fly into it to collect it.</summary>
    public class LetterPickup : MonoBehaviour {
        [SerializeField] float fallSpeed = 0.75f;
        [SerializeField] float lifetime = 13f;

        int index;
        SpriteRenderer spriteRenderer;
        float timer;

        public void Initialize(int letterIndex) {
            index = letterIndex;
        }

        void Start() {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        void Update() {
            timer += Time.deltaTime;

            float y = transform.position.y - fallSpeed * Time.deltaTime;
            transform.position = new Vector3(transform.position.x, y, 0f);

            if (spriteRenderer != null) {
                Color color = spriteRenderer.color;
                color.a = Mathf.Clamp01(1f - (timer - lifetime + 3f) / 3f);
                spriteRenderer.color = color;
            }

            if (timer >= lifetime) {
                Destroy(gameObject);
            }
        }

        void OnTriggerEnter(Collider other) {
            if (!other.CompareTag("Player")) return;

            if (UnifranzQuest.Instance != null) {
                UnifranzQuest.Instance.CollectLetter(index);
            }
            SoundManager.PlayPowerup();
            Destroy(gameObject);
        }
    }
}
