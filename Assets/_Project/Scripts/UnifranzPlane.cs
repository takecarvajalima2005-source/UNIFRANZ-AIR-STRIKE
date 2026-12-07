using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Bonus plane towing the UNIFRANZ banner. It crosses the arena without
    /// shooting; shooting it down gives the player fuel and an extra life.
    /// Touching it repairs the player's plane and tops up the fuel tank.
    /// </summary>
    public class UnifranzPlane : Enemy {
        [Header("Flight")]
        [SerializeField] float speed = 3.5f;
        [SerializeField] float bobAmplitude = 0.15f;
        [SerializeField] float bobFrequency = 1.7f;
        [SerializeField] float offscreenMargin = 2f;

        [Header("Banner")]
        [SerializeField] SpriteRenderer planeRenderer;
        [SerializeField] SpriteRenderer bannerRenderer;
        [SerializeField] Transform banner;
        [SerializeField] Transform bannerAttach;
        [SerializeField] LineRenderer rope;
        [SerializeField] float bannerDistance = 1.55f;
        [SerializeField] float bannerHalfLength = 0.636f;
        [SerializeField] float bannerSwing = 7f;

        [Header("Reward")]
        [SerializeField] int extraLives = 1;
        [Tooltip("Fuel given to the player when the plane is destroyed.")]
        [SerializeField] int fuelOnDestroy = 25;

        [Header("Touch reward")]
        [Tooltip("Health the player gains when touching the plane.")]
        [SerializeField] int healthOnTouch = 30;
        [Tooltip("Fuel the player gains when touching the plane.")]
        [SerializeField] int fuelOnTouch = 15;
        [Tooltip("Destroy the plane after the player touches it.")]
        [SerializeField] bool destroyOnTouch = false;

        Camera cam;
        int direction = -1;
        float baseY;
        float elapsed;
        bool touched;

        protected override void Awake() {
            base.Awake();
            // La avioneta de UNIFRANZ suelta bastante gasolina al caer.
            SetFuelReward(fuelOnDestroy);
        }

        /// <summary>-1 flies to the left (nose first), +1 flies to the right.</summary>
        public void Initialize(int travelDirection) {
            direction = travelDirection >= 0 ? 1 : -1;
            ApplyDirection();
        }

        void Start() {
            cam = Camera.main;
            baseY = cam != null ? transform.position.y - cam.transform.position.y : transform.position.y;
            ApplyDirection();
        }

        void Update() {
            if (cam == null) cam = Camera.main;
            elapsed += Time.deltaTime;

            float x = transform.position.x + direction * speed * Time.deltaTime;
            float y = (cam != null ? cam.transform.position.y : 0f) + baseY
                      + Mathf.Sin(elapsed * bobFrequency) * bobAmplitude;
            transform.position = new Vector3(x, y, transform.position.z);

            if (banner != null) {
                banner.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(elapsed * 1.1f + 0.6f) * bannerSwing);
            }

            if (cam != null) {
                float halfWidth = cam.orthographicSize * cam.aspect;
                if (Mathf.Abs(x - cam.transform.position.x) > halfWidth + offscreenMargin) {
                    Destroy(gameObject);
                }
            }
        }

        void LateUpdate() {
            if (rope == null || bannerAttach == null) return;

            Vector3 tail = transform.position + Vector3.right * (-direction * 0.42f);
            Vector3 tip = bannerAttach.position;
            rope.SetPosition(0, tail);
            rope.SetPosition(1, Vector3.Lerp(tail, tip, 0.5f) + Vector3.down * 0.06f);
            rope.SetPosition(2, tip);
        }

        void ApplyDirection() {
            if (planeRenderer != null) {
                // The source art faces left, so only mirror when flying right.
                planeRenderer.flipX = direction > 0;
            }
            if (banner != null) {
                Vector3 p = banner.localPosition;
                p.x = -direction * bannerDistance;
                p.y = -0.03f;
                banner.localPosition = p;
            }
            if (bannerAttach != null) {
                Vector3 p = bannerAttach.localPosition;
                p.x = direction * bannerHalfLength;
                bannerAttach.localPosition = p;
            }
        }

        void OnCollisionEnter(Collision other) {
            if (touched) return;

            Player player = other.gameObject.GetComponent<Player>();
            if (player == null) player = other.gameObject.GetComponentInParent<Player>();
            if (player == null) return;

            touched = true;
            player.AddHealth(healthOnTouch);
            player.AddFuel(fuelOnTouch);
            FloatingText.Spawn(transform.position + Vector3.up * 0.55f,
                "+" + healthOnTouch + " HP  +" + fuelOnTouch + " FUEL", new Color(0.4f, 1f, 0.6f));

            if (destroyOnTouch) {
                Destroy(gameObject);
            }
        }

        protected override void Die() {
            if (GameManager.Instance != null) {
                GameManager.Instance.AddLife(extraLives);
            }
            FloatingText.Spawn(transform.position + Vector3.up * 0.55f, $"+{extraLives} LIFE", new Color(0.45f, 1f, 0.45f));
            base.Die();
        }
    }
}
