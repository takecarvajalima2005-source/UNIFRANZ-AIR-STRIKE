using System.Collections;
using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Godzilla, jefe final del nivel 3 (El Alto).
    ///
    /// - Es mucho más grande que el avión del jugador.
    /// - Patrulla de derecha a izquierda y cada paso hace temblar la pantalla.
    /// - Ataca con un rayo atómico cargado (oscurece la ciudad, se coloca en el
    ///   centro y al disparar ilumina todo y "termina la noche"), con un abanico
    ///   de proyectiles neón y con una onda expansiva.
    /// - Si derriba un dron UNIFRANZ, el dron suelta una letra.
    /// - Cae exactamente con 120 impactos (lo configura Level3Director).
    /// </summary>
    [RequireComponent(typeof(Boss))]
    public class GodzillaBoss : MonoBehaviour {
        public static GodzillaBoss Instance { get; private set; }

        [Header("Tamaño")]
        [Tooltip("Ancho en unidades del cuerpo. Mucho mayor que el avión (≈1.2).")]
        [SerializeField] float bodyWidth = 5.6f;
        [Tooltip("Altura objetivo del sprite animado, en unidades del mundo.")]
        [SerializeField] float bodyHeight = 7.4f;
        [Tooltip("Altura del centro sobre la cámara como fracción del alto visible.")]
        [SerializeField] float heightFraction = 0.62f;

        [Header("Paseo")]
        [SerializeField] float patrolSpeed = 2.1f;
        [SerializeField] float patrolDuration = 4.4f;

        [Header("Rayo atómico")]
        [SerializeField] float chargeTime = 2.7f;
        [SerializeField] float beamTime = 1.55f;
        [SerializeField] float beamHalfWidth = 0.92f;
        [SerializeField] int beamHitPower = 1;

        [Header("Abanico / onda")]
        [SerializeField] float spreadSpeed = 5.4f;
        [SerializeField] float stompSpeed = 4.4f;
        [SerializeField] int shotDamage = 1;

        Boss boss;
        Camera cam;
        SpriteRenderer model;
        SpriteRenderer beamRenderer;
        SpriteRenderer chargeOrb;

        Sprite bodySprite;
        Sprite charge1Sprite;
        Sprite charge2Sprite;
        Sprite beamSprite;
        Sprite shotSprite;
        Sprite chargeOrbSprite;

        Sprite[] idleFrames;
        Sprite[] walkFrames;
        Sprite[] tailWhipFrames;
        Sprite[] currentFrames;
        int currentFrameIndex;
        float animTimer;
        float animFps = 8f;
        bool animLoop;
        float baseModelScale = 1f;
        float chargePoseTimer;
        bool chargePoseAlt;

        bool setupDone;
        bool fighting;
        bool beamActive;
        float displayedHeight;
        float mouthOffsetY;
        float orbBaseScale = 1f;
        float beamTick;
        float contactTick;
        float shakeStep;
        float walkPhase;
        int attackIndex;
        Coroutine attackRoutine;

        public bool IsFighting => fighting;

        void Awake() {
            Instance = this;
            boss = GetComponent<Boss>();
            cam = Camera.main;
        }

        void OnDestroy() {
            if (Instance == this) Instance = null;
            EndSuperFx();
        }

        // ---------- preparación ----------

        /// <summary>
        /// Deja el prefab listo (sprite, tamaño y rayo) aunque el jefe todavía
        /// esté desactivado. Level3Director lo llama al empezar el nivel.
        /// </summary>
        public void Setup() {
            if (setupDone) return;
            setupDone = true;

            cam = Camera.main;
            if (boss == null) boss = GetComponent<Boss>();

            bodySprite = Load("godzilla_body");
            charge1Sprite = Load("godzilla_charge1");
            charge2Sprite = Load("godzilla_charge2");
            beamSprite = Load("godzilla_beam");
            shotSprite = Load("fx_neon_impact");
            chargeOrbSprite = Load("fx_neon_burst");

            idleFrames = LoadAnimation("idle", 6);
            walkFrames = LoadAnimation("walk", 8);
            tailWhipFrames = LoadAnimation("tailwhip", 7);

            if (bodySprite == null && (idleFrames == null || idleFrames[0] == null)) {
                Debug.LogWarning("GodzillaBoss: falta Resources/Enemies/Godzilla/godzilla_body.png");
                return;
            }

            // Apaga el modelo original del prefab (avión "double trouble").
            Transform original = transform.Find("double-trouble");
            if (original != null) {
                foreach (SpriteRenderer renderer in original.GetComponentsInChildren<SpriteRenderer>(true)) {
                    renderer.enabled = false;
                }
            }

            GameObject modelObject = new GameObject("GodzillaModel");
            modelObject.transform.SetParent(transform, false);
            model = modelObject.AddComponent<SpriteRenderer>();
            model.sprite = ReferenceSprite;
            model.sortingOrder = 90;
            model.color = Color.white;

            FitBody();
            PlayAnimation(idleFrames, 6f, true);

            // Orbe de carga en la boca (la cabeza del sprite está abajo).
            GameObject orbObject = new GameObject("ChargeOrb");
            orbObject.transform.SetParent(transform, false);
            chargeOrb = orbObject.AddComponent<SpriteRenderer>();
            chargeOrb.sprite = chargeOrbSprite;
            chargeOrb.sortingOrder = 97;
            chargeOrb.enabled = false;

            if (chargeOrbSprite != null) {
                float orbWidth = chargeOrbSprite.bounds.size.x;
                if (orbWidth > 0.001f) orbBaseScale = 1.0f / orbWidth;
            }

            // Columna del rayo atómico.
            GameObject beamObject = new GameObject("AtomicBeam");
            beamObject.transform.SetParent(transform, false);
            beamRenderer = beamObject.AddComponent<SpriteRenderer>();
            beamRenderer.sprite = beamSprite;
            beamRenderer.sortingOrder = 93;
            beamRenderer.enabled = false;

            boss.SetHitRadius(Mathf.Max(2.5f, bodyWidth * 0.5f + 0.25f));
        }

        static Sprite Load(string name) {
            return Resources.Load<Sprite>("Enemies/Godzilla/" + name);
        }

        static Sprite[] LoadAnimation(string name, int count) {
            Sprite[] frames = new Sprite[count];
            for (int i = 0; i < count; i++) {
                frames[i] = Resources.Load<Sprite>("Enemies/Godzilla/Anim/" + name + "_" + i.ToString("00"));
            }
            return frames;
        }

        Sprite ReferenceSprite {
            get {
                if (idleFrames != null && idleFrames.Length > 0 && idleFrames[0] != null) {
                    return idleFrames[0];
                }
                return bodySprite;
            }
        }

        void FitBody() {
            if (model == null) return;

            Sprite reference = ReferenceSprite;
            if (reference == null) return;

            float spriteHeight = Mathf.Max(0.001f, reference.bounds.size.y);
            float scale = bodyHeight / spriteHeight;
            model.transform.localScale = Vector3.one * scale;
            model.transform.localPosition = Vector3.zero;

            displayedHeight = spriteHeight * scale;
            mouthOffsetY = -displayedHeight * 0.5f + displayedHeight * 0.10f;
        }

        float TargetY {
            get {
                if (cam == null) cam = Camera.main;
                if (cam == null) return transform.position.y;
                return cam.transform.position.y + cam.orthographicSize * heightFraction;
            }
        }

        // ---------- pelea ----------

        /// <summary>Empieza el combate (lo llama Level3Director al aparecer).</summary>
        public void BeginFight() {
            Setup();
            if (fighting) return;

            fighting = true;
            boss.SetMinionsEnabled(false);
            boss.SetInvulnerable(false);

            if (model != null) {
                PlayAnimation(idleFrames, 6f, true);
                model.enabled = true;
            }

            if (cam == null) cam = Camera.main;
            if (cam != null) {
                transform.position = new Vector3(cam.transform.position.x, TargetY, transform.position.z);
            }

            // El grito ya se reprodujo en la introducción del nivel 3.
            ScreenShake.Shake(1.1f, 0.26f);

            Vector3 announce = transform.position + Vector3.up * 2f;
            FloatingText.Spawn(announce, "¡GODZILLA!", new Color(0.95f, 0.2f, 0.45f));

            if (attackRoutine != null) StopCoroutine(attackRoutine);
            attackRoutine = StartCoroutine(AttackLoop());
        }

        IEnumerator AttackLoop() {
            yield return new WaitForSeconds(0.8f);

            while (fighting && boss != null && !boss.IsDefeated) {
                yield return Patrol(patrolDuration);
                if (!fighting) yield break;

                attackIndex++;

                // El rayo atómico siempre cae al centro y es el ataque más
                // frecuente; se alterna con el abanico neón y la onda.
                if (attackIndex % 2 == 1) {
                    yield return AtomicRay();
                } else if (attackIndex % 4 == 2) {
                    yield return SpreadAttack();
                } else {
                    yield return StompAttack();
                }

                yield return new WaitForSeconds(0.75f);
            }
        }

        IEnumerator Patrol(float duration) {
            PlayAnimation(walkFrames, 9f, true);

            float direction = Random.value < 0.5f ? -1f : 1f;
            float elapsed = 0f;
            shakeStep = 0f;
            walkPhase = 0f;

            while (elapsed < duration && fighting) {
                elapsed += Time.deltaTime;
                if (cam == null) cam = Camera.main;
                if (cam == null) yield break;

                Vector3 position = transform.position;
                float halfWidth = cam.orthographicSize * cam.aspect;
                float limit = Mathf.Max(0.5f, halfWidth - bodyWidth * 0.48f);
                float minX = cam.transform.position.x - limit;
                float maxX = cam.transform.position.x + limit;

                position.x = Mathf.Clamp(position.x + direction * patrolSpeed * Time.deltaTime, minX, maxX);
                if (position.x <= minX + 0.01f) direction = 1f;
                if (position.x >= maxX - 0.01f) direction = -1f;

                position.y = TargetY;
                transform.position = position;

                if (model != null) {
                    model.flipX = direction < 0f;

                    // Caminar: sube/baja y se balancea como un kaiju pesado.
                    walkPhase += Time.deltaTime * 5f;
                    float bob = Mathf.Abs(Mathf.Sin(walkPhase)) * 0.11f;
                    model.transform.localPosition = new Vector3(
                        Mathf.Sin(walkPhase * 0.5f) * 0.07f, bob, 0f);
                    model.transform.localRotation = Quaternion.Euler(0f, 0f,
                        Mathf.Sin(walkPhase) * 2.4f);
                }

                // Cada paso de Godzilla hace temblar todo.
                shakeStep -= Time.deltaTime;
                if (shakeStep <= 0f) {
                    shakeStep = 0.22f;
                    ScreenShake.Shake(0.2f, 0.06f);
                }

                yield return null;
            }

            if (model != null) {
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
            }
        }

        // ---------- rayo atómico ----------

        IEnumerator AtomicRay() {
            if (model != null) {
                PlayAnimation(new[] { charge1Sprite, charge2Sprite }, 4f, true);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
            }

            float elapsed = 0f;
            shakeStep = 0f;
            walkPhase = 0f;

            // Carga: se va al centro y la ciudad se oscurece poco a poco.
            while (elapsed < chargeTime && fighting) {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / chargeTime);

                if (cam == null) cam = Camera.main;
                if (cam != null) {
                    Vector3 position = transform.position;
                    position.x = Mathf.MoveTowards(position.x, cam.transform.position.x,
                        Time.deltaTime * 4.5f);
                    position.y = TargetY;
                    transform.position = position;
                }

                if (model != null) {
                    // Tiembla y se balancea mientras acumula energía.
                    walkPhase += Time.deltaTime * 9f;
                    model.transform.localPosition = new Vector3(
                        Mathf.Sin(walkPhase) * 0.045f,
                        Mathf.Abs(Mathf.Sin(walkPhase)) * 0.035f,
                        0f);
                    model.transform.localRotation = Quaternion.Euler(0f, 0f,
                        Mathf.Sin(walkPhase * 0.7f) * 1.6f);
                }

                if (chargeOrb != null) {
                    chargeOrb.enabled = true;
                    chargeOrb.transform.localPosition = new Vector3(0f, mouthOffsetY, 0f);
                    chargeOrb.transform.localScale = Vector3.one * (orbBaseScale * Mathf.Lerp(0.12f, 2.4f, t * t));
                    chargeOrb.color = Color.Lerp(new Color(1f, 0.35f, 1f, 0.8f), Color.white, t);
                }

                if (LevelLighting.Instance != null) {
                    LevelLighting.Instance.SetGodzillaDarkness(t);
                }

                shakeStep -= Time.deltaTime;
                if (shakeStep <= 0f) {
                    shakeStep = Mathf.Lerp(0.26f, 0.06f, t);
                    ScreenShake.Shake(0.16f, Mathf.Lerp(0.03f, 0.13f, t));
                }

                yield return null;
            }

            if (!fighting) {
                ShowBeam(false);
                EndSuperFx();
                yield break;
            }

            // "Se va al centro sí o sí" justo antes de disparar.
            if (cam != null) {
                transform.position = new Vector3(cam.transform.position.x, TargetY, transform.position.z);
            }

            if (chargeOrb != null) chargeOrb.enabled = false;
            if (model != null) {
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
            }

            // AUDIO DEL SUPER RAYO + PARPADEO OSCURO hasta que termina el ataque.
            SoundManager.PlayBeam();
            if (LevelLighting.Instance != null) {
                LevelLighting.Instance.SetGodzillaFlicker(true);
                LevelLighting.Instance.SetGodzillaDarkness(0f);
                LevelLighting.Instance.FlashGodzillaAttack(0.35f);
            }
            ScreenShake.Shake(1.5f, 0.32f);

            ShowBeam(true);
            beamActive = true;
            beamTick = 0f;

            float beamElapsed = 0f;
            while (beamElapsed < beamTime && fighting) {
                beamElapsed += Time.deltaTime;

                if (cam != null) {
                    Vector3 position = transform.position;
                    position.x = Mathf.MoveTowards(position.x, cam.transform.position.x,
                        Time.deltaTime * 9f);
                    position.y = TargetY;
                    transform.position = position;
                }

                if (model != null) {
                    walkPhase += Time.deltaTime * 26f;
                    model.transform.localPosition = new Vector3(Mathf.Sin(walkPhase) * 0.03f, 0f, 0f);
                }

                UpdateBeamTransform();
                AnimateBeam();
                DamageBeam(Time.deltaTime);

                yield return null;
            }

            ShowBeam(false);
            beamActive = false;
            EndSuperFx();

            if (LevelLighting.Instance != null) {
                LevelLighting.Instance.FlashGodzillaAttack(0.3f);
            }

            if (model != null) {
                PlayAnimation(idleFrames, 6f, true);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
            }
            yield return new WaitForSeconds(0.9f);
        }

        /// <summary>Termina audio + oscuridad del super rayo en el mismo instante.</summary>
        void EndSuperFx() {
            SoundManager.StopGodzillaVoice();

            if (LevelLighting.Instance != null) {
                LevelLighting.Instance.SetGodzillaFlicker(false);
                LevelLighting.Instance.SetGodzillaDarkness(0f);
                LevelLighting.Instance.SetGodzillaDaylight(0f);
            }
        }

        // ---------- animación de sprites ----------

        void PlayAnimation(Sprite[] frames, float fps, bool loop) {
            if (frames == null || frames.Length == 0 || frames[0] == null) return;

            currentFrames = frames;
            currentFrameIndex = 0;
            animTimer = 0f;
            animFps = Mathf.Max(1f, fps);
            animLoop = loop;

            ApplySprite(frames[0]);
        }

        /// <summary>
        /// Aplica el sprite manteniendo SIEMPRE la misma altura visual. Así
        /// las poses de carga o cola no agrandan a Godzilla.
        /// </summary>
        void ApplySprite(Sprite sprite) {
            if (model == null || sprite == null) return;

            model.sprite = sprite;

            float spriteHeight = sprite.bounds.size.y;
            if (spriteHeight > 0.001f) {
                float scale = bodyHeight / spriteHeight;
                model.transform.localScale = new Vector3(scale, scale, 1f);
            }
        }

        void StopAnimation() {
            currentFrames = null;
        }

        void UpdateAnimation() {
            if (model == null || currentFrames == null || currentFrames.Length == 0) return;

            float frameTime = 1f / Mathf.Max(1f, animFps);
            animTimer += Time.deltaTime;

            while (animTimer >= frameTime) {
                animTimer -= frameTime;
                if (currentFrameIndex < currentFrames.Length - 1) {
                    currentFrameIndex++;
                } else if (animLoop) {
                    currentFrameIndex = 0;
                } else {
                    break;
                }
            }

            Sprite frame = currentFrames[Mathf.Clamp(currentFrameIndex, 0, currentFrames.Length - 1)];
            if (frame != null) ApplySprite(frame);
        }

        void ShowBeam(bool visible) {
            if (beamRenderer != null) beamRenderer.enabled = visible;
        }

        void UpdateBeamTransform() {
            if (beamRenderer == null || beamSprite == null) return;
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            float mouthY = transform.position.y + mouthOffsetY;
            float bottom = cam.transform.position.y - cam.orthographicSize - 0.8f;
            float height = Mathf.Max(2f, mouthY - bottom);

            float spriteWidth = Mathf.Max(0.001f, beamSprite.bounds.size.x);
            float spriteHeight = Mathf.Max(0.001f, beamSprite.bounds.size.y);

            beamRenderer.transform.localPosition =
                new Vector3(0f, mouthOffsetY - height * 0.5f, 0f);
            beamRenderer.transform.localScale =
                new Vector3(1.9f / spriteWidth, height / spriteHeight, 1f);
        }

        void AnimateBeam() {
            if (beamRenderer == null) return;

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 34f);
            beamRenderer.color = Color.Lerp(
                new Color(1f, 1f, 1f, 1f),
                new Color(1f, 0.45f, 1f, 0.9f),
                pulse);

            // Brillo extra: el rayo late de ancho mientras dispara.
            Vector3 scale = beamRenderer.transform.localScale;
            float widthScale = scale.x * Mathf.Lerp(0.92f, 1.12f, pulse);
            beamRenderer.transform.localScale = new Vector3(widthScale, scale.y, 1f);
        }

        void DamageBeam(float dt) {
            beamTick -= dt;
            if (beamTick > 0f) return;
            beamTick = 0.11f;

            float half = beamHalfWidth;
            Vector3 center = transform.position;

            Player player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player != null && player.GetHealthNormalized() > 0f) {
                Vector3 playerPosition = player.transform.position;
                if (Mathf.Abs(playerPosition.x - center.x) <= half
                    && playerPosition.y < center.y + mouthOffsetY) {
                    player.TakeHits(beamHitPower);
                    ScreenShake.Shake(0.22f, 0.07f);
                }
            }

            // Godzilla derriba drones con el rayo: cada dron suelta una letra.
            for (int i = AllyDrone.All.Count - 1; i >= 0; i--) {
                AllyDrone drone = AllyDrone.All[i];
                if (drone == null || drone.IsDead) continue;

                Vector3 dronePosition = drone.transform.position;
                if (Mathf.Abs(dronePosition.x - center.x) <= half + 0.18f
                    && dronePosition.y < center.y + mouthOffsetY) {
                    UnifranzQuest quest = UnifranzQuest.Instance;
                    Vector3 dropPosition = dronePosition;
                    drone.KillByBoss();
                    if (quest != null) quest.DropLetterAt(dropPosition);
                }
            }
        }

        // ---------- abanico neón ----------

        IEnumerator SpreadAttack() {
            PlayAnimation(new[] { charge1Sprite, charge2Sprite }, 5f, true);
            yield return new WaitForSeconds(0.42f);

            if (!fighting) yield break;
            PlayAnimation(idleFrames, 6f, true);

            int bursts = 2;
            for (int burst = 0; burst < bursts && fighting; burst++) {
                const int shots = 11;

                for (int i = 0; i < shots; i++) {
                    float angle = -58f + (116f / (shots - 1)) * i;
                    Vector3 direction = Quaternion.Euler(0f, 0f, angle) * Vector3.down;
                    SpawnShot(direction, spreadSpeed, new Color(0.85f, 0.32f, 1f));
                }

                SoundManager.PlayShoot();
                ScreenShake.Shake(0.24f, 0.06f);
                yield return new WaitForSeconds(0.42f);
            }

            yield return new WaitForSeconds(0.55f);
        }

        // ---------- onda expansiva ----------

        IEnumerator StompAttack() {
            PlayAnimation(new[] { charge1Sprite, charge2Sprite }, 4f, true);
            yield return new WaitForSeconds(0.35f);

            if (!fighting) yield break;
            PlayAnimation(tailWhipFrames, 12f, false);

            SoundManager.PlayGodzillaRoar();
            ScreenShake.Shake(0.85f, 0.34f);

            // Onda neón en los pies del jefe.
            if (cam != null) {
                Vector3 feet = transform.position + Vector3.down * (displayedHeight * 0.28f);
                SpriteEffect.Spawn(new[] { ExplosionLibrary.NeonRing }, feet, 2.2f, 0.55f,
                    0.08f, 147, 2.3f, Random.Range(0f, 360f));
            }

            const int shots = 20;
            for (int i = 0; i < shots; i++) {
                float angle = (360f / shots) * i;
                Vector3 direction = Quaternion.Euler(0f, 0f, angle) * Vector3.down;
                SpawnShot(direction, stompSpeed, new Color(1f, 0.4f, 0.75f));
            }

            yield return new WaitForSeconds(1.1f);
            PlayAnimation(idleFrames, 6f, true);
        }

        void SpawnShot(Vector3 direction, float speed, Color color) {
            if (shotSprite == null) return;

            Vector3 origin = new Vector3(
                transform.position.x,
                transform.position.y + mouthOffsetY,
                transform.position.z);

            Projectile projectile = ShotFactory.Create(transform, direction.normalized,
                ShotLayers.EnemyShot, speed, shotDamage, shotSprite, 0.3f,
                EffectLibrary.ImpactMedium, 0.45f, color);

            if (projectile != null) {
                projectile.hitPower = 2;
                projectile.transform.position = origin;
                Destroy(projectile.gameObject, 6f);
            }
        }

        // ---------- contacto directo ----------

        void Update() {
            UpdateAnimation();

            if (!fighting) return;

            contactTick -= Time.deltaTime;
            if (contactTick > 0f) return;
            contactTick = 0.45f;

            float radius = bodyWidth * 0.42f;

            Player player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player != null && player.GetHealthNormalized() > 0f) {
                Vector3 delta = player.transform.position - transform.position;
                delta.z = 0f;
                if (delta.magnitude <= radius) {
                    player.TakeHits(1);
                    ScreenShake.Shake(0.3f, 0.08f);
                }
            }

            for (int i = AllyDrone.All.Count - 1; i >= 0; i--) {
                AllyDrone drone = AllyDrone.All[i];
                if (drone == null || drone.IsDead) continue;

                Vector3 delta = drone.transform.position - transform.position;
                delta.z = 0f;
                if (delta.magnitude <= radius) {
                    UnifranzQuest quest = UnifranzQuest.Instance;
                    Vector3 dropPosition = drone.transform.position;
                    drone.KillByBoss();
                    if (quest != null) quest.DropLetterAt(dropPosition);
                }
            }
        }

        // ---------- apoyo externo ----------

        /// <summary>True si el rayo está activo (lo usa el director para temblar).</summary>
        public bool BeamActive => beamActive;
    }
}
