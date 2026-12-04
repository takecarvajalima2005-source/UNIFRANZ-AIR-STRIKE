using System.Collections.Generic;
using UnityEngine;

namespace Shmup {
    /// <summary>Hand-picked sprites from the explosion sheet for each kind of shot.</summary>
    public static class EffectLibrary {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        static Sprite[] impactSmall;
        static Sprite[] impactMedium;
        static Sprite[] impactBig;
        static Sprite[] death;

        // Bullet trails (fire streaks from the sheet).
        public static Sprite BulletSmall => Get("fx_r1c1");
        public static Sprite BulletMedium => Get("fx_r3c2");
        public static Sprite BulletHeavy => Get("fx_r4c2");
        public static Sprite BulletLong => Get("fx_r2c1");
        public static Sprite BulletSpark => Get("fx_r5c1");

        // Muzzle flashes (starbursts).
        public static Sprite MuzzleSmall => Get("fx_r3c1");
        public static Sprite MuzzleBig => Get("fx_r4c1");

        // Impacts.
        public static Sprite[] ImpactSmall => impactSmall ??= new[] { Get("fx_r1c3"), Get("fx_r1c5") };
        public static Sprite[] ImpactMedium => impactMedium ??= new[] { Get("fx_r2c3"), Get("fx_r2c4") };
        public static Sprite[] ImpactBig => impactBig ??= new[] { Get("fx_r4c3"), Get("fx_r4c4"), Get("fx_r4c5") };

        // Enemy destruction.
        public static Sprite[] Death => death ??= new[] { Get("fx_r4c4"), Get("fx_r4c5") };

        static Sprite Get(string name) {
            if (cache.TryGetValue(name, out Sprite sprite) && sprite != null) {
                return sprite;
            }

            sprite = Resources.Load<Sprite>("Effects/" + name);
            if (sprite == null) {
                sprite = Sprite.Create(Texture2D.whiteTexture,
                    new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            }
            cache[name] = sprite;
            return sprite;
        }
    }
}
