using System.Collections;
using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Papá Noel, jefe final del nivel 4. Ataca con regalos y llama a sus
    /// aliados: duendes y drones con forma de regalo.
    /// </summary>
    [RequireComponent(typeof(Boss))]
    public class SantaBoss : MonoBehaviour {
        public static SantaBoss Instance { get; private set; }

        [Header("Tamaño")]
        [SerializeField] float bodyHeight = 6.5f;
        [SerializeField] float heightFraction = 0.40f;

        [Header("Paseo")]
        [SerializeField] float patrolSpeed = 2.0f;
        [SerializeField] float patrolDuration = 3.0f;

        [Header("Regalos")]
        [SerializeField] float giftSpeed = 5.3f;
        [SerializeField] int giftDamage = 1;
        [SerializeField] float giftScale = 0.42f;

        [Header("Aliados")]
        [SerializeField] int elvesPerSummon = 2;
        [SerializeField] int dronesPerSummon = 3;

        Boss boss;
        Camera cam;
        SpriteRenderer model;
        Sprite bodySprite;
        Sprite elfSprite;
        Sprite elfSpriteB;
        Sprite droneSprite;
        Sprite droneSpriteB;
        Sprite giftGold;
        Sprite giftRed;
        Sprite giftBlue;
        Sprite giftAura;
        Sprite starSprite;
        Sprite boomSmall;
        Sprite boomMid;
        Sprite boomBig;

        bool setupDone;
        bool fighting;
        float displayedHeight;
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
        }

        public void Setup() {
            if (setupDone) return;
            setupDone = true;

            cam = Camera.main;
            if (boss == null) boss = GetComponent<Boss>();

            bodySprite = Load("santa_body");
            elfSprite = Load("elf_a");
            elfSpriteB = Load("elf_b");
            droneSprite = Load("drone_a");
            droneSpriteB = Load("drone_b");
            giftGold = Load("gift_gold");
            giftRed = Load("gift_red");
            giftBlue = Load("gift_blue");
            giftAura = Load("gift_aura");
            starSprite = Load("star");
            boomSmall = Load("boom_small");
            boomMid = Load("boom_mid");
            boomBig = Load("boom_big");

            if (bodySprite == null) {
                Debug.LogWarning("SantaBoss: falta Resources/Enemies/Santa/santa_body.png");
                return;
            }

            Transform original = transform.Find("double-trouble");
            if (original != null) {
                foreach (SpriteRenderer renderer in original.GetComponentsInChildren<SpriteRenderer>(true)) {
                    renderer.enabled = false;
                }
            }

            // Apaga las armas del avión original: Santa usa solo regalos.
            foreach (EnemyWeapon weapon in GetComponentsInChildren<EnemyWeapon>(true)) {
                weapon.enabled = false;
            }

            GameObject modelObject = new GameObject("SantaModel");
            modelObject.transform.SetParent(transform, false);
            model = modelObject.AddComponent<SpriteRenderer>();
            model.sprite = bodySprite;
            model.sortingOrder = 90;

            float spriteHeight = Mathf.Max(0.001f, bodySprite.bounds.size.y);
            float scale = bodyHeight / spriteHeight;
            model.transform.localScale = Vector3.one * scale;
            displayedHeight = spriteHeight * scale;

            boss.SetHitRadius(2.4f);
        }

        static Sprite Load(string name) {
            return Resources.Load<Sprite>("Enemies/Santa/" + name);
        }

        float TargetY {
            get {
                if (cam == null) cam = Camera.main;
                if (cam == null) return transform.position.y;
                return cam.transform.position.y + cam.orthographicSize * heightFraction;
            }
        }

        public void BeginFight() {
            Setup();
            if (fighting) return;

            fighting = true;
            boss.SetMinionsEnabled(false);
            boss.SetInvulnerable(false);

            if (model != null) model.enabled = true;
            if (cam == null) cam = Camera.main;
            if (cam != null) {
                transform.position = new Vector3(cam.transform.position.x, TargetY, transform.position.z);
            }

            ScreenShake.Shake(0.8f, 0.20f);

            Vector3 announce = transform.position + Vector3.up * 2.2f;
            FloatingText.Spawn(announce, "¡PAPÁ NOEL!", new Color(1f, 0.35f, 0.3f));

            if (attackRoutine != null) StopCoroutine(attackRoutine);
            attackRoutine = StartCoroutine(AttackLoop());
        }

        IEnumerator AttackLoop() {
            yield return new WaitForSeconds(0.9f);

            while (fighting && boss != null && !boss.IsDefeated) {
                yield return Patrol(patrolDuration);
                if (!fighting) yield break;

                attackIndex++;
                int attack = attackIndex % 3;

                if (attack == 1) {
                    yield return GiftVolley();
                } else if (attack == 2) {
                    yield return SummonElves();
                } else {
                    yield return SummonGiftDrones();
                }

                yield return new WaitForSeconds(0.8f);
            }
        }

        IEnumerator Patrol(float duration) {
            float direction = Random.value < 0.5f ? -1f : 1f;
            float elapsed = 0f;
            walkPhase = 0f;

            while (elapsed < duration && fighting) {
                elapsed += Time.deltaTime;
                if (cam == null) cam = Camera.main;
                if (cam == null) yield break;

                float halfWidth = cam.orthographicSize * cam.aspect;
                float limit = Mathf.Max(0.5f, halfWidth - 2.6f);
                float minX = cam.transform.position.x - limit;
                float maxX = cam.transform.position.x + limit;

                Vector3 position = transform.position;
                position.x = Mathf.Clamp(position.x + direction * patrolSpeed * Time.deltaTime, minX, maxX);
                if (position.x <= minX + 0.01f) direction = 1f;
                if (position.x >= maxX - 0.01f) direction = -1f;
                position.y = TargetY;
                transform.position = position;

                if (model != null) {
                    walkPhase += Time.deltaTime * 4.5f;
                    float bob = Mathf.Abs(Mathf.Sin(walkPhase)) * 0.08f;
                    model.transform.localPosition = new Vector3(0f, bob, 0f);
                    model.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(walkPhase) * 2f);
                    model.flipX = direction < 0f;
                }

                yield return null;
            }

            if (model != null) {
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
            }
        }

        IEnumerator GiftVolley() {
            if (model != null) model.transform.localPosition = Vector3.zero;

            int bursts = 2;
            for (int burst = 0; burst < bursts && fighting; burst++) {
                const int gifts = 7;
                for (int i = 0; i < gifts; i++) {
                    float angle = -52f + (104f / (gifts - 1)) * i;
                    Vector3 direction = Quaternion.Euler(0f, 0f, angle) * Vector3.down;
                    SpawnGift(direction, burst % 2 == 0 ? giftGold : giftRed, giftScale);
                }

                if (starSprite != null) {
                    Vector3 position = transform.position + Vector3.down * (displayedHeight * 0.28f);
                    SpriteEffect.Spawn(new[] { starSprite }, position, 1.1f, 0.28f, 0.07f, 132, 1.4f, 0f);
                }

                SoundManager.PlayShoot();
                ScreenShake.Shake(0.25f, 0.08f);
                yield return new WaitForSeconds(0.45f);
            }

            yield return new WaitForSeconds(0.5f);
        }

        IEnumerator SummonElves() {
            if (starSprite != null) {
                SpriteEffect.Spawn(new[] { starSprite }, transform.position, 1.3f, 0.32f, 0.08f, 134, 1.5f, 0f);
            }

            for (int i = 0; i < elvesPerSummon; i++) {
                float offset = (i - (elvesPerSummon - 1) * 0.5f) * 1.2f;
                SpawnMinion(SantaMinion.Kind.Elf, transform.position + new Vector3(offset, -1.1f, 0f),
                    i % 2 == 0 ? elfSprite : elfSpriteB);
            }

            SoundManager.PlayPowerup();
            ScreenShake.Shake(0.3f, 0.08f);
            yield return new WaitForSeconds(0.9f);
        }

        IEnumerator SummonGiftDrones() {
            if (starSprite != null) {
                SpriteEffect.Spawn(new[] { starSprite }, transform.position, 1.4f, 0.35f, 0.08f, 134, 1.5f, 0f);
            }

            for (int i = 0; i < dronesPerSummon; i++) {
                float offset = (i - (dronesPerSummon - 1) * 0.5f) * 1.0f;
                SpawnMinion(SantaMinion.Kind.GiftDrone, transform.position + new Vector3(offset, -0.9f, 0f),
                    i % 2 == 0 ? droneSprite : droneSpriteB);
            }

            SoundManager.PlayPowerup();
            ScreenShake.Shake(0.3f, 0.08f);
            yield return new WaitForSeconds(0.9f);
        }

        void SpawnMinion(SantaMinion.Kind kind, Vector3 position, Sprite sprite) {
            GameObject go = new GameObject(kind == SantaMinion.Kind.Elf ? "Elf" : "GiftDrone");
            go.transform.position = position;

            SantaMinion minion = go.AddComponent<SantaMinion>();
            minion.Initialize(kind, sprite, giftRed, starSprite, boomSmall);
        }

        void SpawnGift(Vector3 direction, Sprite giftSprite, float scale) {
            if (giftSprite == null) return;

            Vector3 origin = transform.position + Vector3.down * (displayedHeight * 0.28f);
            Projectile projectile = ShotFactory.Create(transform, direction.normalized,
                ShotLayers.EnemyShot, giftSpeed, giftDamage, giftSprite, scale,
                EffectLibrary.ImpactMedium, 0.45f, new Color(1f, 0.45f, 0.25f, 0.85f));

            if (projectile != null) {
                projectile.transform.position = origin;
                projectile.hitPower = 1;
                Destroy(projectile.gameObject, 5f);
            }
        }
    }
}
