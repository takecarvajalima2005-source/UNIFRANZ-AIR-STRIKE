using UnityEngine;

namespace Shmup {
    /// <summary>Creates the sprite-based projectiles shared by every weapon.</summary>
    public static class ShotFactory {
        static Material trailMaterial;

        static Material TrailMaterial {
            get {
                if (trailMaterial == null) {
                    trailMaterial = new Material(Shader.Find("Sprites/Default"));
                }
                return trailMaterial;
            }
        }

        public static Projectile Create(Transform firePoint, Vector3 direction, int layer,
            float speed, int damage, Sprite bulletSprite, float visualScale,
            Sprite[] impactFrames, float impactScale, Color trailColor) {

            if (bulletSprite == null) {
                bulletSprite = Sprite.Create(Texture2D.whiteTexture,
                    new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            }

            GameObject projectile = new GameObject("Shot");

            // Align the shot with the plane it must hit: enemies fly at Z=1 and
            // the player sits at Z=0. The hitbox is also deep enough to cover
            // the other plane (the UNIFRANZ banner plane sits at Z=0).
            bool fromPlayer = layer == ShotLayers.PlayerShot;
            float depth = fromPlayer ? 1f : 0f;
            projectile.transform.position = new Vector3(firePoint.position.x, firePoint.position.y, depth);
            projectile.transform.rotation = Quaternion.LookRotation(direction, Vector3.forward);
            projectile.transform.SetParent(firePoint, true);

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(projectile.transform, false);
            // The fire-streak art points to the left, so this rotation puts the
            // bright head forward along the shot direction.
            visual.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            visual.transform.localScale = Vector3.one * visualScale;

            SpriteRenderer spriteRenderer = visual.AddComponent<SpriteRenderer>();
            spriteRenderer.sprite = bulletSprite;
            spriteRenderer.sortingOrder = 96;

            TrailRenderer trail = projectile.AddComponent<TrailRenderer>();
            trail.time = 0.16f;
            trail.startWidth = 0.06f;
            trail.endWidth = 0f;
            trail.sharedMaterial = TrailMaterial;
            trail.startColor = trailColor;
            trail.endColor = new Color(trailColor.r, trailColor.g, trailColor.b, 0f);
            trail.sortingOrder = 95;

            projectile.layer = layer;
            ShotSetup.ConfigureHitbox(projectile);

            Rigidbody rb = projectile.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            Projectile projectileComponent = projectile.AddComponent<Projectile>();
            projectileComponent.SetSpeed(speed);
            projectileComponent.SetDamage(damage);
            projectileComponent.Shooter = firePoint.root.gameObject;
            projectileComponent.impactFrames = impactFrames;
            projectileComponent.impactScale = impactScale;
            projectileComponent.isPlayerShot = fromPlayer;
            return projectileComponent;
        }

        public static float ZAngle(Vector3 direction) {
            return Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        }

        public static void SpawnMuzzle(Sprite muzzleSprite, Vector3 position, Vector3 direction, float scale) {
            if (muzzleSprite == null) return;

            SpriteEffect.Spawn(new[] { muzzleSprite }, position, scale, 0.1f, 0.1f, 140, 1.35f, ZAngle(direction));
        }
    }
}
