using UnityEngine;
using UnityEngine.InputSystem;

namespace Shmup {
    /// <summary>
    /// Habilidades extra del jugador para el mando:
    ///  - Rayo vertical potente (botón Y / R).
    ///  - Turbo con tiempo limitado (botón B / Shift).
    /// Los aliados y la pausa se manejan en AllySquadron y GameControlsHUD.
    /// </summary>
    public class PlayerAbilities : MonoBehaviour {
        [Header("Rayo")]
        [SerializeField] float rayCooldown = 5f;
        [SerializeField] float rayDuration = 0.7f;
        [SerializeField] float rayWidth = 0.95f;
        [SerializeField] float rayTickInterval = 0.1f;
        [SerializeField] int rayDamage = 3;
        [SerializeField] float rayBossTickInterval = 0.2f;

        [Header("Turbo")]
        [SerializeField] float boostMultiplier = 1.85f;
        [SerializeField] float boostDuration = 3f;
        [SerializeField] float boostCooldown = 8f;

        PlayerController controller;
        Camera cam;
        SpriteRenderer rayRenderer;
        Sprite raySprite;
        float rayLength;

        bool rayActive;
        float rayTimer;
        float rayCooldownTimer;
        float rayTickTimer;
        float rayBossTimer;

        bool boosting;
        float boostTimer;
        float boostCooldownTimer;

        public bool RayReady => rayCooldownTimer <= 0f;
        public bool BoostReady => boostCooldownTimer <= 0f;

        void Awake() {
            controller = GetComponent<PlayerController>();
            cam = Camera.main;
            raySprite = Resources.Load<Sprite>("Enemies/Dragon/dragon_ray");
        }

        void Update() {
            if (cam == null) cam = Camera.main;

            UpdateTimers();
            HandleInput();
            UpdateRayVisual();
        }

        void UpdateTimers() {
            float dt = Time.deltaTime;

            if (rayCooldownTimer > 0f) rayCooldownTimer = Mathf.Max(0f, rayCooldownTimer - dt);
            if (boostCooldownTimer > 0f) boostCooldownTimer = Mathf.Max(0f, boostCooldownTimer - dt);

            if (rayActive) {
                rayTimer -= dt;
                if (rayTimer <= 0f) {
                    EndRay();
                } else {
                    rayTickTimer -= dt;
                    if (rayTickTimer <= 0f) {
                        rayTickTimer = rayTickInterval;
                        DamageEnemies();
                    }

                    rayBossTimer -= dt;
                    if (rayBossTimer <= 0f) {
                        rayBossTimer = rayBossTickInterval;
                        DamageBoss();
                    }
                }
            }

            if (boosting) {
                boostTimer -= dt;
                if (boostTimer <= 0f) EndBoost();
            }
        }

        void HandleInput() {
            Gamepad pad = Gamepad.current;
            Keyboard keyboard = Keyboard.current;

            bool rayPressed = (pad != null && pad.buttonNorth.wasPressedThisFrame)
                || (keyboard != null && keyboard.rKey.wasPressedThisFrame);

            bool boostPressed = (pad != null && pad.buttonEast.wasPressedThisFrame)
                || (keyboard != null && (keyboard.leftShiftKey.wasPressedThisFrame
                    || keyboard.rightShiftKey.wasPressedThisFrame));

            if (rayPressed) TryRay();
            if (boostPressed) TryBoost();
        }

        public void TryRay() {
            if (!RayReady || rayActive) return;

            rayCooldownTimer = rayCooldown;
            rayTimer = rayDuration;
            rayTickTimer = 0f;
            rayBossTimer = 0f;
            rayActive = true;

            EnsureRayRenderer();
            if (rayRenderer != null) {
                rayRenderer.enabled = true;
                rayRenderer.color = new Color(0.75f, 0.95f, 1f, 0.95f);
            }

            SoundManager.PlayBeam();
            ScreenShake.Shake(0.3f, 0.07f);
            FloatingText.Spawn(transform.position + Vector3.up * 1.3f, "¡RAYO!",
                new Color(0.65f, 0.92f, 1f));
            SpriteEffect.Spawn(new[] { EffectLibrary.MuzzleBig },
                transform.position + Vector3.up * 0.45f, 0.6f, 0.2f, 0.05f, 131, 1.5f,
                Random.Range(0f, 360f));
        }

        public void TryBoost() {
            if (!BoostReady || boosting) return;

            boostCooldownTimer = boostCooldown;
            boostTimer = boostDuration;
            boosting = true;

            if (controller != null) controller.SpeedMultiplier = boostMultiplier;
            SoundManager.PlayPowerup();
            FloatingText.Spawn(transform.position + Vector3.up * 1.3f, "¡TURBO!",
                new Color(1f, 0.88f, 0.3f));
        }

        void EndRay() {
            rayActive = false;
            rayTimer = 0f;
            if (rayRenderer != null) rayRenderer.enabled = false;
        }

        void EndBoost() {
            boosting = false;
            boostTimer = 0f;
            if (controller != null) controller.SpeedMultiplier = 1f;
        }

        void EnsureRayRenderer() {
            if (rayRenderer != null || raySprite == null) return;

            GameObject go = new GameObject("PlayerRay");
            go.transform.SetParent(null, false);
            rayRenderer = go.AddComponent<SpriteRenderer>();
            rayRenderer.sprite = raySprite;
            rayRenderer.sortingOrder = 96;
            rayRenderer.enabled = false;
        }

        void UpdateRayVisual() {
            if (!rayActive || rayRenderer == null || cam == null) return;
            if (raySprite == null) {
                EndRay();
                return;
            }

            float top = cam.transform.position.y + cam.orthographicSize + 0.6f;
            float startY = transform.position.y + 0.35f;
            rayLength = Mathf.Max(1f, top - startY);

            float spriteWidth = Mathf.Max(0.01f, raySprite.bounds.size.x);
            float spriteHeight = Mathf.Max(0.01f, raySprite.bounds.size.y);

            rayRenderer.transform.position =
                new Vector3(transform.position.x, startY + rayLength * 0.5f, 0f);
            rayRenderer.transform.localScale =
                new Vector3(rayWidth / spriteWidth, rayLength / spriteHeight, 1f);
        }

        void DamageEnemies() {
            float halfWidth = rayWidth * 0.5f + 0.3f;
            Vector3 origin = transform.position;

            for (int i = Enemy.All.Count - 1; i >= 0; i--) {
                Enemy enemy = Enemy.All[i];
                if (enemy == null) continue;

                Vector3 position = enemy.transform.position;
                if (position.y < origin.y - 0.2f) continue;
                if (Mathf.Abs(position.x - origin.x) > halfWidth) continue;

                enemy.TakeDamage(rayDamage);
            }
        }

        void DamageBoss() {
            Boss boss = GameManager.Instance != null ? GameManager.Instance.CurrentBoss : null;
            if (boss == null || !boss.gameObject.activeInHierarchy || boss.IsDefeated) return;

            float halfWidth = rayWidth * 0.5f + 0.3f;
            Vector3 position = boss.transform.position;
            if (position.y < transform.position.y - 0.2f) return;
            if (Mathf.Abs(position.x - transform.position.x) > halfWidth) return;

            boss.TakeDamage(1);
        }

        void OnDisable() {
            EndRay();
            EndBoost();
            if (rayRenderer != null) Destroy(rayRenderer.gameObject);
            rayRenderer = null;
        }
    }
}
