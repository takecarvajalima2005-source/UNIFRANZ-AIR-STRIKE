using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Shmup {
    /// <summary>
    /// Spawns the UNIFRANZ banner plane every so often. The plane flies across
    /// the arena in front of the camera and leaves on the other side.
    /// </summary>
    public class UnifranzPlaneSpawner : MonoBehaviour {
        [SerializeField] GameObject planePrefab;
        [SerializeField] float firstDelay = 8f;
        [SerializeField] float minInterval = 16f;
        [SerializeField] float maxInterval = 26f;

        Camera cam;
        UnifranzPlane activePlane;

        void Start() {
            cam = Camera.main;
            StartCoroutine(SpawnLoop());
        }

        IEnumerator SpawnLoop() {
            yield return new WaitForSeconds(firstDelay);

            while (true) {
                if (cam == null) cam = Camera.main;
                if (cam != null && activePlane == null) {
                    SpawnPlane();
                }
                yield return new WaitForSeconds(Random.Range(minInterval, maxInterval));
            }
        }

        void SpawnPlane() {
            int direction = Random.value < 0.5f ? -1 : 1;
            float halfWidth = cam.orthographicSize * cam.aspect;
            float x = cam.transform.position.x - direction * (halfWidth + 1.5f);
            float y = cam.transform.position.y + Random.Range(-0.6f, 1.6f);

            GameObject instance = Instantiate(planePrefab, new Vector3(x, y, 0f), Quaternion.identity);
            activePlane = instance.GetComponent<UnifranzPlane>();
            if (activePlane != null) {
                activePlane.Initialize(direction);
            }
        }
    }
}
