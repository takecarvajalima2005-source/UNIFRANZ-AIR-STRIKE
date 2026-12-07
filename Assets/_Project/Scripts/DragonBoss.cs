using System.Collections;
using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Jefe final del nivel 3: dragón dorado de tres cabezas.
    /// - Vuela y se balancea por la parte alta de la pantalla.
    /// - No tiene aliados ni oleadas: solo él.
    /// - Ataca con rayos de sus cabezas; al cargar lanza SIEMPRE los 3 a la vez.
    /// - Cae con 150 impactos.
    /// </summary>
    public class DragonBoss : MonoBehaviour {
        [Header("Vuelo")]
        [Tooltip("Altura del sprite en unidades del mundo.")]
        [SerializeField] float bodyHeight = 4.1f;
        [Tooltip("Distancia desde el borde superior de la cámara.")]
        [SerializeField] float topMargin = 3.7f;
        [SerializeField] float horizontalRange = 2.7f;
        [SerializeField] float horizontalSpeed = 0.55f;
        [SerializeField] float bobAmplitude = 0.16f;
        [SerializeField] float flyInTime = 1.2f;

        [Header("Ataque")]
        [SerializeField] int hitsToKill = 150;
        [SerializeField] float firstAttackDelay = 2f;
        [SerializeField] float singleShotInterval = 2.4f;
        [SerializeField] float chargeTime = 1.15f;
        [SerializeField] float beamDuration = 0.9f;
        [SerializeField] float chargedInterval = 7.5f;
        [SerializeField] int beamDamage = 1;
        [Tooltip("Daño del súper rayo de las 3 cabezas a la vez.")]
        [SerializeField] int superBeamDamage = 3;
        [SerializeField] float beamHitCooldown = 0.45f;

        public static bool ActiveFight { get; private set; }

        [Header("Rayos")]
        [Tooltip("Ancho visual del rayo en unidades del mundo.")]
        [SerializeField] float beamWidth = 0.62f;
        [Tooltip("Tiempo que tarda el rayo en aparecer desde la boca.")]
        [SerializeField] float beamFadeIn = 0.08f;
        [Tooltip("Tiempo que tarda el rayo en apagarse.")]
        [SerializeField] float beamFadeOut = 0.16f;
        [Tooltip("Tiempo en extenderse hasta el borde inferior de la pantalla.")]
        [SerializeField] float beamGrowTime = 0.1f;
        [Tooltip("Ondulacion leve del ancho mientras dispara.")]
        [SerializeField] float beamWidthPulse = 0.06f;

        const int HeadCount = 3;

        // Punto de salida del rayo en cada cabeza, en fracciones del sprite
        // (x respecto al ancho, y respecto al alto). Medidos sobre
        // dragon_idle.png: las cabezas laterales no estan al mismo alto que la central.
        static readonly Vector2[] headAnchors = {
            new Vector2(-0.098f, -0.415f),
            new Vector2(0.000f, -0.490f),
            new Vector2(0.098f, -0.415f)
        };

        Boss boss;
        Camera cam;
        SpriteRenderer model;
        Sprite idleSprite;
        Sprite chargeSprite;
        Sprite raySprite;

        readonly SpriteRenderer[] beams = new SpriteRenderer[HeadCount];
        // 0 = apagado, 1 = disparando. Se interpola para que el rayo no aparezca de golpe.
        readonly float[] beamStrength = new float[HeadCount];
        readonly float[] beamTarget = new float[HeadCount];
        readonly float[] beamGrow = new float[HeadCount];
        readonly float[] beamLength = new float[HeadCount];
        readonly float[] beamHalfWidth = new float[HeadCount];

        float displayedWidth;
        float displayedHeight;
        float clock;
        float flyT;
        float nextBeamHit;
        int beamDamageNow = 1;
        float beamWidthNow = 1f;
        bool fighting;
        bool setupDone;
        Coroutine fightRoutine;

        public void Setup() {
            if (setupDone) return;
            setupDone = true;

            boss = GetComponent<Boss>();
            cam = Camera.main;

            idleSprite = Resources.Load<Sprite>("Enemies/Dragon/dragon_idle");
            chargeSprite = Resources.Load<Sprite>("Enemies/Dragon/dragon_charge");
            raySprite = Resources.Load<Sprite>("Enemies/Dragon/dragon_ray");

            if (idleSprite == null) {
                Debug.LogWarning("DragonBoss: falta Resources/Enemies/Dragon/dragon_idle.png");
                return;
            }

            // Apaga el modelo original del prefab (avión / kaiju).
            foreach (SpriteRenderer renderer in GetComponentsInChildren<SpriteRenderer>(true)) {
                renderer.enabled = false;
            }

            // La barra de vida del prefab quedaría encima del dragón: se oculta.
            foreach (Transform child in GetComponentsInChildren<Transform>(true)) {
                if (child.name == "BossHealthUI") {
                    child.gameObject.SetActive(false);
                }
            }

            GameObject modelObject = new GameObject("DragonModel");
            modelObject.transform.SetParent(transform, false);
            model = modelObject.AddComponent<SpriteRenderer>();
            model.sprite = idleSprite;
            model.sortingOrder = 90;
            model.color = Color.white;

            float spriteHeight = Mathf.Max(0.001f, idleSprite.bounds.size.y);
            float scale = bodyHeight / spriteHeight;
            model.transform.localScale = Vector3.one * scale;
            model.transform.localPosition = Vector3.zero;

            displayedHeight = spriteHeight * scale;
            displayedWidth = idleSprite.bounds.size.x * scale;

            for (int i = 0; i < HeadCount; i++) {
                GameObject beamObject = new GameObject("DragonBeam" + i);
                beamObject.transform.SetParent(transform, false);
                SpriteRenderer beam = beamObject.AddComponent<SpriteRenderer>();
                beam.sprite = raySprite;
                beam.sortingOrder = 88;
                beam.color = new Color(1f, 1f, 1f, 0f);
                beam.enabled = false;
                beams[i] = beam;
            }

            if (boss != null) {
                boss.SetMinionsEnabled(false);
                boss.SetHitsToKill(hitsToKill);
                boss.SetHitRadius(Mathf.Max(3f, displayedWidth * 0.5f));
                boss.SetInvulnerable(true);
            }
        }

        /// <summary>Coloca al dragón arriba y arranca la pelea (tras la intro).</summary>
        public void BeginFight() {
            if (!setupDone) Setup();
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            transform.position = new Vector3(cam.transform.position.x,
                cam.transform.position.y + cam.orthographicSize + 3f, 0f);

            if (boss != null) {
                boss.SetMinionsEnabled(false);
                boss.SetHitsToKill(hitsToKill);
                boss.SetInvulnerable(false);
            }

            fighting = true;
            ActiveFight = true;
            clock = 0f;
            flyT = 0f;
            if (fightRoutine != null) StopCoroutine(fightRoutine);
            fightRoutine = StartCoroutine(FightRoutine());
        }

        /// <summary>Detiene los rayos y el ataque (al morir o salir del nivel).</summary>
        public void StopFight() {
            fighting = false;
            ActiveFight = false;
            if (fightRoutine != null) {
                StopCoroutine(fightRoutine);
                fightRoutine = null;
            }
            HideAllBeams();
            if (model != null) {
                model.color = Color.white;
                if (idleSprite != null) model.sprite = idleSprite;
            }
        }

        IEnumerator FightRoutine() {
            yield return new WaitForSeconds(firstAttackDelay + flyInTime);
            int head = 0;

            while (fighting && boss != null && !boss.IsDefeated) {
                // Ataque 1: rayo de una sola cabeza (se turnan las 3).
                yield return FireHeads(new[] { head % HeadCount });
                head++;
                yield return new WaitForSeconds(singleShotInterval);

                // Ataque 2: súper rayo cargado, SIEMPRE las 3 cabezas a la vez.
                yield return ChargedAttack();
                yield return new WaitForSeconds(chargedInterval);
            }
        }

        IEnumerator FireHeads(int[] heads) {
            if (fighting == false) yield break;

            if (model != null) model.sprite = idleSprite;
            beamDamageNow = beamDamage;
            beamWidthNow = 1f;
            ActivateBeams(heads);
            yield return new WaitForSeconds(beamDuration);
            DeactivateAllBeams();
        }

        IEnumerator ChargedAttack() {
            if (model != null && chargeSprite != null) model.sprite = chargeSprite;

            float t = 0f;
            while (t < chargeTime) {
                t += Time.deltaTime;
                if (model != null) {
                    float pulse = Mathf.PingPong(t * 7f, 1f);
                    model.color = Color.Lerp(Color.white, new Color(1f, 0.78f, 0.35f), pulse);
                }
                yield return null;
            }

            if (model != null) {
                model.color = Color.white;
                model.sprite = idleSprite;
            }

            beamDamageNow = superBeamDamage;
            beamWidthNow = 1.45f;
            ActivateBeams(new[] { 0, 1, 2 });
            ScreenShake.Shake(0.35f, 0.16f);
            yield return new WaitForSeconds(beamDuration * 1.2f);
            DeactivateAllBeams();
        }

        void ActivateBeams(int[] heads) {
            // No se apagan de golpe: los rayos anteriores se desvanecen mientras
            // los nuevos aparecen, asi el cambio de cabeza se ve continuo.
            for (int i = 0; i < HeadCount; i++) beamTarget[i] = 0f;

            for (int i = 0; i < heads.Length; i++) {
                int index = heads[i];
                if (index < 0 || index >= HeadCount) continue;
                beamTarget[index] = 1f;
            }
        }

        void DeactivateAllBeams() {
            for (int i = 0; i < HeadCount; i++) beamTarget[i] = 0f;
        }

        /// <summary>Apaga los rayos al instante (muerte o salida del nivel).</summary>
        void HideAllBeams() {
            for (int i = 0; i < HeadCount; i++) {
                beamTarget[i] = 0f;
                beamStrength[i] = 0f;
                beamGrow[i] = 0f;
                beamLength[i] = 0f;
                beamHalfWidth[i] = 0f;

                if (beams[i] != null) {
                    beams[i].enabled = false;
                    beams[i].color = new Color(1f, 1f, 1f, 0f);
                }
            }
        }

        /// <summary>Aparicion y desvanecido suaves de cada rayo.</summary>
        void AnimateBeams(float deltaTime) {
            for (int i = 0; i < HeadCount; i++) {
                SpriteRenderer beam = beams[i];
                if (beam == null) continue;

                float fade = beamTarget[i] > 0f
                    ? Mathf.Max(0.001f, beamFadeIn)
                    : Mathf.Max(0.001f, beamFadeOut);

                beamStrength[i] = Mathf.MoveTowards(beamStrength[i], beamTarget[i], deltaTime / fade);
                beamGrow[i] = Mathf.MoveTowards(beamGrow[i], beamTarget[i], deltaTime / Mathf.Max(0.001f, beamGrowTime));

                bool visible = beamStrength[i] > 0.02f;
                beam.enabled = visible;

                if (!visible) {
                    beamLength[i] = 0f;
                    beamHalfWidth[i] = 0f;
                    continue;
                }

                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(beamStrength[i]));
                beam.color = new Color(1f, 1f, 1f, alpha);
            }
        }

        void UpdateBeamGeometry() {
            if (cam == null || raySprite == null) return;

            float bottom = cam.transform.position.y - cam.orthographicSize - 0.35f;
            float spriteWidth = Mathf.Max(0.01f, raySprite.bounds.size.x);
            float spriteHeight = Mathf.Max(0.01f, raySprite.bounds.size.y);

            for (int i = 0; i < HeadCount; i++) {
                SpriteRenderer beam = beams[i];
                if (beam == null) continue;

                beamLength[i] = 0f;
                beamHalfWidth[i] = 0f;

                if (!beam.enabled) continue;

                // Cada cabeza tiene su propia boca: antes todas compartian el
                // mismo punto y los rayos laterales salian fuera de la cabeza.
                Vector2 anchor = headAnchors[i];
                float headX = anchor.x * displayedWidth;
                float headY = anchor.y * displayedHeight;
                float fullLength = Mathf.Max(0.5f, transform.position.y + headY - bottom);

                float grow = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(beamGrow[i]));
                float length = fullLength * grow;

                if (length <= 0.01f) {
                    beam.enabled = false;
                    continue;
                }

                // Ondulacion muy leve: el rayo sigue naciendo en la boca.
                float pulse = 1f + Mathf.Sin(Time.time * 24f + i * 2.1f) * beamWidthPulse * grow;
                float width = beamWidth * beamWidthNow * pulse * Mathf.Lerp(0.85f, 1f, grow);

                beam.transform.localPosition = new Vector3(headX, headY - length * 0.5f, 0f);
                beam.transform.localScale = new Vector3(width / spriteWidth, length / spriteHeight, 1f);

                beamLength[i] = length;
                beamHalfWidth[i] = width * 0.5f;
            }
        }

        void LateUpdate() {
            if (!fighting || cam == null) return;

            clock += Time.deltaTime;
            flyT = Mathf.Min(flyT + Time.deltaTime, Mathf.Max(0.01f, flyInTime));
            float flyK = Mathf.SmoothStep(0f, 1f, flyT / Mathf.Max(0.01f, flyInTime));

            float topY = cam.transform.position.y + cam.orthographicSize - topMargin;
            float hoverY = topY + Mathf.Sin(clock * 1.7f) * bobAmplitude;
            float startY = cam.transform.position.y + cam.orthographicSize + 3f;
            float y = Mathf.Lerp(startY, hoverY, flyK);
            float x = cam.transform.position.x + Mathf.Sin(clock * horizontalSpeed) * horizontalRange;

            transform.position = new Vector3(x, y, 0f);
            AnimateBeams(Time.deltaTime);
            UpdateBeamGeometry();
            DamagePlayerFromBeams();
        }

        void DamagePlayerFromBeams() {
            if (Time.time < nextBeamHit || raySprite == null) return;

            Player player = GameManager.Instance != null ? GameManager.Instance.Player : null;
            if (player == null) return;

            Vector3 point = player.transform.position;
            for (int i = 0; i < HeadCount; i++) {
                SpriteRenderer beam = beams[i];
                if (beam == null || !beam.enabled || beamStrength[i] < 0.35f) continue;

                Vector3 center = beam.transform.position;
                float halfHeight = beamLength[i] * 0.5f;
                float halfWidth = beamHalfWidth[i] + 0.14f;
                if (Mathf.Abs(point.x - center.x) <= halfWidth &&
                    point.y <= center.y + halfHeight &&
                    point.y >= center.y - halfHeight) {
                    player.TakeDamage(beamDamageNow);
                    nextBeamHit = Time.time + beamHitCooldown;
                    return;
                }
            }
        }

        void OnDisable() {
            StopFight();
        }

        void OnDestroy() {
            StopFight();
        }
    }
}
