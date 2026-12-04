using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Carga las 16 fases de la explosión de avión y las reproduce con
    /// <see cref="SpriteEffect"/>. Las fases están en formato de filas:
    /// 00-03 fogonazo, 04-07 fuego/humo, 08-11 restos y 12-15 humo.
    /// </summary>
    public static class ExplosionLibrary {
        static Sprite[] shipExplosion;
        static Sprite[] burst;
        static Sprite[] neonExplosion;

        /// <summary>Secuencia completa de 16 fases.</summary>
        public static Sprite[] ShipExplosion {
            get {
                if (shipExplosion == null) {
                    shipExplosion = new Sprite[16];
                    for (int i = 0; i < shipExplosion.Length; i++) {
                        shipExplosion[i] = Resources.Load<Sprite>("Explosions/exp_" + i.ToString("00"));
                    }
                }
                return shipExplosion;
            }
        }

        /// <summary>Primeras 8 fases (fogonazo y bola de fuego) para explosiones secundarias.</summary>
        public static Sprite[] Burst {
            get {
                if (burst == null) {
                    Sprite[] all = ShipExplosion;
                    burst = new Sprite[8];
                    for (int i = 0; i < burst.Length; i++) {
                        burst[i] = all[i];
                    }
                }
                return burst;
            }
        }

        public static void PlayShipExplosion(Vector3 position, float scale, float duration,
            int sortingOrder = 150, float endScaleMultiplier = 1.4f) {
            Play(ShipExplosion, position, scale, duration, sortingOrder, endScaleMultiplier);
        }

        public static void PlayBurst(Vector3 position, float scale, float duration,
            int sortingOrder = 141, float endScaleMultiplier = 1.35f) {
            Play(Burst, position, scale, duration, sortingOrder, endScaleMultiplier);
        }

        // ---------- Efectos neón de la hoja de Godzilla ----------

        public static Sprite NeonRing => Load("fx_neon_ring");
        public static Sprite NeonImpact => Load("fx_neon_impact");
        public static Sprite NeonSmoke => Load("fx_neon_smoke");

        /// <summary>Secuencia morada: anillo, fogonazo y humo.</summary>
        public static Sprite[] NeonExplosion {
            get {
                if (neonExplosion == null) {
                    neonExplosion = new[] {
                        Load("fx_neon_ring"),
                        Load("fx_neon_burst"),
                        Load("fx_neon_burst"),
                        Load("fx_neon_smoke"),
                        Load("fx_neon_smoke")
                    };
                }
                return neonExplosion;
            }
        }

        public static void PlayNeonBurst(Vector3 position, float scale, float duration,
            int sortingOrder = 148, float endScaleMultiplier = 1.65f) {
            Play(NeonExplosion, position, scale, duration, sortingOrder, endScaleMultiplier);
        }

        static Sprite Load(string name) {
            return Resources.Load<Sprite>("Enemies/Godzilla/" + name);
        }

        static void Play(Sprite[] frames, Vector3 position, float scale, float duration,
            int sortingOrder, float endScaleMultiplier) {
            if (frames == null || frames.Length == 0 || frames[0] == null) return;

            float frameTime = Mathf.Max(0.01f, duration / frames.Length);
            SpriteEffect.Spawn(frames, position, Mathf.Max(0.1f, scale), Mathf.Max(0.05f, duration),
                frameTime, sortingOrder, endScaleMultiplier, 0f);
        }
    }
}
