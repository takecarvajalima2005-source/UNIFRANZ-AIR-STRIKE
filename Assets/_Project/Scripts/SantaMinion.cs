using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Aliado de Papá Noel: un duende o un dron con forma de regalo.
    /// Se mueve, dispara regalos y puede ser derribado por el jugador.
    /// </summary>
    public class SantaMinion : MonoBehaviour {
        public enum Kind { Elf, GiftDrone }

        Kind kind;
        SpriteRenderer renderer;
        Sprite giftSprite;
        Sprite starSprite;
        Sprite boomSprite;
        Transform player;
        float speed;
        float fireInterval;
        float fireTimer;
        float phase;
        float baseX;
        float hoverY;
        bool initialized;

        public void Initialize(Kind minionKind, Sprite sprite, Sprite gift, Sprite star, Sprite boom) {
            kind = minionKind;
            giftSprite = gift;
            starSprite = star;
            boomSprite = boom;

            GameObject model = new GameObject("Model");
            model.transform.SetParent(transform, false);
            renderer = model.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 89;

            float targetWidth = kind == Kind.Elf ? 0.75f : 0.95f;
            if (sprite != null && sprite.bounds.size.x > 0.001f) {
                model.transform.localScale = Vector3.one * (targetWidth / sprite.bounds.size.x);
            }

            Enemy enemy = gameObject.AddComponent<Enemy>();
            enemy.SetHitsToKill(kind == Kind.Elf ? 1 : 3);

            player = GameManager.Instance != null && GameManager.Instance.Player != null
                ? GameManager.Instance.Player.transform
                : null;

            speed = kind == Kind.Elf ? 2.4f : 1.7f;
            fireInterval = kind == Kind.Elf ? 2.4f : 1.9f;
            fireTimer = Random.Range(0.5f, fireInterval);
            phase = Random.Range(0f, Mathf.PI * 2f);
            baseX = transform.position.x;
            hoverY = player != null ? player.position.y + 2.2f : transform.position.y - 2f;
            initialized = true;
        }

        void Update() {
            if (!initialized) return;

            float dt = Time.deltaTime;

            if (player == null && GameManager.Instance != null && GameManager.Instance.Player != null) {
                player = GameManager.Instance.Player.transform;
            }

            Vector3 position = transform.position;

            if (kind == Kind.Elf) {
                Vector3 direction = Vector3.down;
                if (player != null) {
                    direction = player.position - position;
                    direction.z = 0f;
                    direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.down;
                }
                position += direction * (speed * dt);
                position.x += Mathf.Sin(Time.time * 2.5f + phase) * 0.5f * dt;
            } else {
                if (position.y > hoverY) {
                    position.y -= speed * dt;
                } else {
                    position.y = hoverY;
                    position.x = baseX + Mathf.Sin(Time.time * 1.7f + phase) * 1.4f;
                }
            }

            transform.position = position;
            if (renderer != null) {
                renderer.flipX = player != null && player.position.x < transform.position.x;
            }

            fireTimer -= dt;
            if (fireTimer <= 0f) {
                fireTimer = fireInterval;
                FireGift();
            }
        }

        void FireGift() {
            if (giftSprite == null) return;

            Vector3 direction = Vector3.down;
            if (player != null) {
                direction = player.position - transform.position;
                direction.z = 0f;
                direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.down;
            }

            Projectile projectile = ShotFactory.Create(transform, direction, ShotLayers.EnemyShot,
                4.6f, 1, giftSprite, 0.32f, EffectLibrary.ImpactMedium, 0.4f,
                new Color(1f, 0.45f, 0.3f, 0.8f));

            if (projectile != null) {
                projectile.hitPower = 1;
                Destroy(projectile.gameObject, 4f);
            }

            if (starSprite != null) {
                SpriteEffect.Spawn(new[] { starSprite }, transform.position, 0.45f, 0.16f, 0.05f, 131, 1.2f, 0f);
            }
        }
    }
}
