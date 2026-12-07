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
        [SerializeField] float beamHitCooldown = 0.32f;

        public static bool ActiveFight { get; private set; }

        [Header("Rayos")]
        [Tooltip("Ancho visual del rayo en unidades del mundo.")]
        [SerializeField] float beamWidth = 0.72f;
        [Tooltip("Tiempo que tarda el rayo en aparecer desde la boca.")]
        [SerializeField] float beamFadeIn = 0.08f;
        [Tooltip("Tiempo que tarda el rayo en apagarse.")]
        [SerializeField] float beamFadeOut = 0.16f;
        [Tooltip("Tiempo en extenderse hasta el borde inferior de la pantalla.")]
        [SerializeField] float beamGrowTime = 0.1f;
        [Tooltip("Ondulacion leve del ancho mientras dispara.")]
        [SerializeField] float beamWidthPulse = 0.06f;

        [Header("Efectos")]
        [Tooltip("Tiempo de carga del rayo de una sola cabeza.")]
        [SerializeField] float singleChargeTime = 0.42f;
        [Tooltip("Cada cuanto aparece el impacto del rayo en el suelo.")]
        [SerializeField] float impactInterval = 0.13f;
        [Tooltip("Tamaño del orbe de carga en cada cabeza.")]
        [SerializeField] float orbSize = 1.1f;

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
        readonly SpriteRenderer[] orbs = new SpriteRenderer[HeadCount];
        Sprite orbSprite;
        float orbBaseScale = 1f;
        float nextImpactTime;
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

            // Orbes de carga dorados en cada boca (como el brillo de Godzilla).
            orbSprite = EffectLibrary.MuzzleBig;
            if (orbSprite != null) {
                orbBaseScale = 1f / Mathf.Max(0.001f, orbSprite.bounds.size.x);
            }

            for (int i = 0; i < HeadCount; i++) {
                GameObject orbObject = new GameObject("DragonChargeOrb" + i);
                orbObject.transform.SetParent(transform, false);
                SpriteRenderer orb = orbObject.AddComponent<SpriteRenderer>();
                orb.sprite = orbSprite;
                orb.sortingOrder = 97;
                orb.color = new Color(1f, 0.7f, 0.2f, 0.9f);
                orb.enabled = false;
                orbs[i] = orb;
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
            SoundManager.StopDragonRoar();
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
                yield return SingleAttack(head % HeadCount);
                head++;
                yield return new WaitForSeconds(singleShotInterval);

                // Ataque 2: súper rayo cargado, SIEMPRE las 3 cabezas a la vez.
                yield return ChargedAttack();
                yield return new WaitForSeconds(chargedInterval);
            }
        }

        IEnumerator SingleAttack(int head) {
            if (!fighting) yield break;

            int[] heads = { head };
            if (model != null) {
                model.sprite = idleSprite;
                model.transform.localPosition = Vector3.zero;
            }

            SetOrbs(true, heads);
            float t = 0f;
            while (t < singleChargeTime && fighting) {
                t += Time.deltaTime;
                ShowOrbs(Mathf.Clamp01(t / singleChargeTime), heads);
                if (model != null) {
                    model.transform.localPosition = new Vector3(Mathf.Sin(t * 42f) * 0.03f, 0f, 0f);
                }
                yield return null;
            }

            SetOrbs(false, heads);
            if (model != null) model.transform.localPosition = Vector3.zero;
            if (!fighting) yield break;

            SoundManager.PlayDragonRoar();
            SoundManager.PlayBeam();
            ScreenShake.Shake(0.45f, 0.09f);
            SpawnHeadBurst(head);

            beamDamageNow = beamDamage;
            beamWidthNow = 1f;
            ActivateBeams(heads);
            yield return new WaitForSeconds(beamDuration);
            DeactivateAllBeams();
        }

        IEnumerator ChargedAttack() {
            if (model != null && chargeSprite != null) model.sprite = chargeSprite;

            int[] heads = { 0, 1, 2 };
            SetOrbs(true, heads);

            float t = 0f;
            float shakeStep = 0f;
            while (t < chargeTime && fighting) {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / chargeTime);
                ShowOrbs(k, heads);

                if (model != null) {
                    float pulse = Mathf.PingPong(t * 6f, 1f);
                    model.color = Color.Lerp(Color.white, new Color(1f, 0.8f, 0.4f), pulse);
                    model.transform.localPosition = new Vector3(
                        Mathf.Sin(Time.time * 47f) * 0.05f,
                        Mathf.Cos(Time.time * 39f) * 0.03f, 0f);
                }

                shakeStep -= Time.deltaTime;
                if (shakeStep <= 0f) {
                    shakeStep = 0.12f;
                    ScreenShake.Shake(0.12f, 0.04f + 0.09f * k);
                }

                yield return null;
            }

            SetOrbs(false, heads);
            if (model != null) {
                model.color = Color.white;
                model.transform.localPosition = Vector3.zero;
                model.sprite = idleSprite;
            }
            if (!fighting) yield break;

            SoundManager.PlayDragonRoar();
            SoundManager.PlayBeam();
            ScreenShake.Shake(1.2f, 0.26f);
            for (int i = 0; i < HeadCount; i++) SpawnHeadBurst(i);

            beamDamageNow = superBeamDamage;
            beamWidthNow = 1.45f;
            ActivateBeams(heads);
            yield return new WaitForSeconds(beamDuration * 1.2f);
            DeactivateAllBeams();
        }

        void SetOrbs(bool on, int[] heads) {
            for (int i = 0; i < HeadCount; i++) {
                bool active = false;
                if (on) {
                    for (int h = 0; h < heads.Length; h++) {
                        if (heads[h] == i) { active = true; break; }
                    }
                }
                if (orbs[i] != null) orbs[i].enabled = active;
            }
        }

        void ShowOrbs(float t, int[] heads) {
            for (int i = 0; i < heads.Length; i++) {
                int index = heads[i];
                if (index < 0 || index >= HeadCount || orbs[index] == null) continue;

                Vector2 anchor = headAnchors[index];
                orbs[index].transform.localPosition =
                    new Vector3(anchor.x * displayedWidth, anchor.y * displayedHeight, 0f);

                float grow = Mathf.Lerp(0.25f, 1f, t * t);
                orbs[index].transform.localScale = Vector3.one * (orbBaseScale * orbSize * grow);
                orbs[index].color = Color.Lerp(new Color(1f, 0.55f, 0.12f, 0.85f), Color.white, t);
            }
        }

        void SpawnHeadBurst(int index) {
            if (index < 0 || index >= HeadCount) return;
            Vector2 anchor = headAnchors[index];
            Vector3 position = transform.position +
                new Vector3(anchor.x * displayedWidth, anchor.y * displayedHeight, 0f);
            SpriteEffect.Spawn(EffectLibrary.ImpactBig, position, 0.6f, 0.26f, 0.05f, 131,
                1.6f, Random.Range(0f, 360f));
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
            SpawnBeamImpacts();
            DamagePlayerFromBeams();
        }

        /// <summary>Chispas/explosiones donde los rayos tocan el suelo.</summary>
        void SpawnBeamImpacts() {
            if (Time.time < nextImpactTime || cam == null) return;

            bool any = false;
            for (int i = 0; i < HeadCount; i++) {
                SpriteRenderer beam = beams[i];
                if (beam == null || !beam.enabled) continue;
                if (beamStrength[i] < 0.4f || beamLength[i] < 0.6f) continue;

                Vector3 basePosition = beam.transform.position + Vector3.down * (beamLength[i] * 0.5f);
                basePosition.y = Mathf.Max(basePosition.y,
                    cam.transform.position.y - cam.orthographicSize + 0.2f);

                SpriteEffect.Spawn(EffectLibrary.ImpactBig, basePosition, 0.8f, 0.32f, 0.06f, 132,
                    1.5f, Random.Range(0f, 360f));
                any = true;
            }

            if (any) nextImpactTime = Time.time + impactInterval;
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
                    ScreenShake.Shake(0.22f, 0.07f);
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
