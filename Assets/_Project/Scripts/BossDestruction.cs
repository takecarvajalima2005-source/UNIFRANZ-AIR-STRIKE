using System.Collections;
using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Cadena de explosiones que se reproduce sobre el jefe final al morir.
    /// Usa la animación de 16 fases de la hoja de explosiones: primero tapa el
    /// avión con el fogonazo y después reparte restos y humo por toda la nave.
    /// </summary>
    public class BossDestruction : MonoBehaviour {
        public static void Play(Vector3 center, Vector2 size, int explosions, float duration) {
            GameObject go = new GameObject("BossDestruction");
            go.transform.position = center;

            BossDestruction destruction = go.AddComponent<BossDestruction>();
            destruction.StartCoroutine(destruction.Run(center, size, explosions, duration));
        }

        IEnumerator Run(Vector3 center, Vector2 size, int explosions, float duration) {
            int total = Mathf.Max(1, explosions);
            float step = Mathf.Max(0.04f, duration / total);

            // La explosión principal cubre toda la silueta del jefe.
            float mainScale = Mathf.Clamp(Mathf.Max(size.x, size.y) * 0.55f, 1.5f, 3.2f);
            ExplosionLibrary.PlayShipExplosion(center, mainScale, 1.9f, 151, 1.45f);
            SoundManager.PlayExplosion();

            for (int i = 0; i < total; i++) {
                Vector3 offset = new Vector3(
                    Random.Range(-size.x * 0.55f, size.x * 0.55f),
                    Random.Range(-size.y * 0.55f, size.y * 0.55f),
                    0f);

                float scale = Random.Range(0.7f, 1.5f);
                ExplosionLibrary.PlayBurst(center + offset, scale, Random.Range(0.8f, 1.1f), 141, 1.4f);

                if (i % 3 == 0) SoundManager.PlayExplosion();

                yield return new WaitForSeconds(step);
            }

            // Remate final con la secuencia completa.
            ExplosionLibrary.PlayShipExplosion(center, mainScale * 1.15f, 1.4f, 152, 1.5f);
            SoundManager.PlayExplosion();

            Destroy(gameObject, 1.5f);
        }
    }
}
