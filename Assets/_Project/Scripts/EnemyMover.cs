using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Simple straight-line mover for enemies that are not following a spline
    /// (for example the small planes released by the boss).
    /// </summary>
    public class EnemyMover : MonoBehaviour {
        [SerializeField] float lifetime = 15f;

        Vector3 direction = Vector3.down;
        float speed = 3f;
        float timer;

        public void Initialize(Vector3 moveDirection, float moveSpeed) {
            direction = moveDirection.normalized;
            speed = moveSpeed;
        }

        void Update() {
            transform.position += direction * (speed * Time.deltaTime);

            timer += Time.deltaTime;
            if (timer >= lifetime) {
                Destroy(gameObject);
            }
        }
    }
}
