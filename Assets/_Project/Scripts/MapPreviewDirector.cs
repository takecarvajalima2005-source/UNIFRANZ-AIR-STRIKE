using UnityEngine;
using UnityEngine.InputSystem;

namespace Shmup {
    /// <summary>
    /// Niveles 5 y 6: por ahora son solo mapas de prueba, sin enemigos ni jefe.
    /// El jugador puede volar para revisar el escenario. Pulsa L para volver al lobby.
    /// </summary>
    public class MapPreviewDirector : MonoBehaviour {
        void Start() {
            GameManager manager = GameManager.Instance;

            foreach (EnemySpawner spawner in FindObjectsOfType<EnemySpawner>()) {
                if (spawner != null) spawner.StopSpawning();
            }

            foreach (UnifranzPlaneSpawner banner in FindObjectsOfType<UnifranzPlaneSpawner>()) {
                if (banner != null) {
                    banner.enabled = false;
                    Destroy(banner); // also stops its spawn coroutine
                }
            }

            foreach (Enemy enemy in FindObjectsOfType<Enemy>()) {
                if (enemy != null) Destroy(enemy.gameObject);
            }

            if (manager != null) {
                if (manager.CurrentBoss != null) {
                    manager.CurrentBoss.gameObject.SetActive(false);
                }

                if (manager.Player != null) {
                    manager.Player.SetFuelDrainEnabled(false);
                    manager.Player.SetInvulnerable(true);
                }
            }

            Vector3 position = Camera.main != null
                ? Camera.main.transform.position + Vector3.up * 2f
                : transform.position;
            FloatingText.Spawn(position, "MAPA EN CONSTRUCCIÓN · SIN ENEMIGOS", new Color(0.75f, 0.9f, 1f));
        }

        void Update() {
            if (Keyboard.current != null && Keyboard.current.lKey.wasPressedThisFrame) {
                if (GameManager.Instance != null) {
                    GameManager.Instance.ReturnToLobby();
                }
            }
        }
    }
}
