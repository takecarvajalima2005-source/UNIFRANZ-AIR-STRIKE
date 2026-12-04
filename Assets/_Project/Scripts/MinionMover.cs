using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Simple movement for small aircraft spawned by the boss.
    /// Chases the player when one exists, otherwise drifts downward.
    /// </summary>
    public class MinionMover : MonoBehaviour {
        public float speed = 3f;

        Transform player;

        void Start() {
            var p = GameObject.FindGameObjectWithTag("Player");
            if (p != null) player = p.transform;
        }

        void Update() {
            Vector3 dir;
            if (player != null) {
                dir = player.position - transform.position;
                dir.z = 0f;
                dir = dir.normalized;
            } else {
                dir = Vector3.down;
            }
            transform.position += dir * (speed * Time.deltaTime);
        }
    }
}
