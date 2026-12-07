using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Shmup {
    /// <summary>
    /// Nave madre alienígena, jefe final del nivel 9 (Pando).
    ///
    /// Secuencia:
    ///  1. Baja de la parte superior de la pantalla.
    ///  2. Suelta a sus cazas aliados (mueren de un disparo y también atacan).
    ///  3. Se retira cuando ya soltó a toda su escolta.
    ///  4. Vuelve como jefe final cuando el jugador destruye todos los cazas:
    ///     ataca con ráfagas seguidas y con dos orbes potentes por descarga.
    ///
    /// El jefe aguanta 160 impactos en esta fase (lo configura Level9Director).
    /// La avioneta UNIFRANZ sigue cruzando el nivel para dar gasolina y vida.
    /// </summary>
    [RequireComponent(typeof(Boss))]
    public class AlienMothershipBoss : MonoBehaviour {
        public static AlienMothershipBoss Instance { get; private set; }

        [Header("Tamaño")]
        [Tooltip("Ancho en unidades del sprite de la nave madre.")]
        [SerializeField] float bodyWidth = 4.8f;
        [Tooltip("Altura de combate, como fracción de la altura de la cámara.")]
        [SerializeField] float heightFraction = 0.40f;

        [Header("Aparición")]
        [SerializeField] float enterDuration = 1.5f;
        [Tooltip("Unidades por encima de la pantalla desde donde entra.")]
        [SerializeField] float entranceOffset = 6f;

        [Header("Cazas aliados")]
        [Tooltip("Cazas que salen de la nave madre antes de retirarse.")]
        [SerializeField] int fightersToRelease = 12;
        [SerializeField] int fightersPerBurst = 4;
        [SerializeField] float fighterWidth = 0.82f;

        [Header("Retirada")]
        [SerializeField] float retreatDistance = 20f;
        [SerializeField] float retreatDuration = 1.3f;

        [Header("Ataque: ráfaga seguida")]
        [SerializeField] int rapidBursts = 2;
        [SerializeField] int rapidShots = 5;
        [SerializeField] float rapidInterval = 0.16f;
        [SerializeField] float rapidSpeed = 9f;
        [SerializeField] float rapidSpread = 14f;
        [SerializeField] float rapidScale = 0.55f;

        [Header("Ataque: orbes potentes")]
        [Tooltip("Orbes que dispara a la vez (los dos disparos raros y potentes).")]
        [SerializeField] int orbsPerVolley = 2;
        [SerializeField] float orbSpeed = 4.2f;
        [SerializeField] float orbScale = 2.4f;
        [Tooltip("Impactos que quita cada orbe al jugador.")]
        [SerializeField] int orbHitPower = 4;

        [Header("Cadencia")]
        [SerializeField] float attackInterval = 2.2f;
        [SerializeField] float introDelay = 1.1f;
        [SerializeField] Color rapidColor = new Color(1f, 0.3f, 0.75f);
        [SerializeField] Color orbColor = new Color(0.72f, 0.25f, 1f);

        Boss boss;
        Camera cam;
        SpriteRenderer model;
        Sprite bossSprite;
        Sprite shotSprite;
        Sprite[] fighterPool;
        Transform leftGun;
        Transform rightGun;
        readonly List<AlienFighter> fighters = new List<AlienFighter>();

        bool setupDone;
        bool anchored;
        bool patrolling;
        bool finalPhase;
        bool fighting;
        float patrolPhase;
        int attackIndex;
        Coroutine attackRoutine;

        /// <summary>Cazas aliados que siguen vivos.</summary>
        public int FightersAlive {
            get {
                for (int i = fighters.Count - 1; i >= 0; i--) {
                    if (fighters[i] == null) fighters.RemoveAt(i);
                }
                return fighters.Count;
            }
        }

        /// <summary>Total de cazas que suelta la nave madre.</summary>
        public int FightersReleased => fightersToRelease;

        void Awake() {
            Instance = this;
            boss = GetComponent<Boss>();
            cam = Camera.main;
        }

        void OnDestroy() {
            if (Instance == this) Instance = null;
        }

        /// <summary>Prepara el sprite, las armas y los cazas. No activa el jefe.</summary>
        public void Setup() {
            if (setupDone) return;
            setupDone = true;

            if (boss == null) boss = GetComponent<Boss>();
            cam = Camera.main;

            bossSprite = Resources.Load<Sprite>("Enemies/alien_boss");
            shotSprite = Resources.Load<Sprite>("Enemies/alien_shot");
            fighterPool = LoadFighterSprites();

            if (bossSprite == null) {
                Debug.LogWarning("AlienMothershipBoss: falta Resources/Enemies/alien_boss.png");
                return;
            }

            // Se apaga el avión original del prefab (modelo, animador y armas).
            Transform original = transform.Find("double-trouble");
            if (original != null) {
                foreach (Renderer renderer in original.GetComponentsInChildren<Renderer>(true)) {
                    renderer.enabled = false;
                }
                foreach (Animator animator in original.GetComponentsInChildren<Animator>(true)) {
                    animator.enabled = false;
                }
            } else {
                foreach (SpriteRenderer renderer in GetComponentsInChildren<SpriteRenderer>(true)) {
                    renderer.enabled = false;
                }
            }

            foreach (EnemyWeapon weapon in GetComponentsInChildren<EnemyWeapon>(true)) {
                weapon.enabled = false;
            }

            GameObject modelObject = new GameObject("AlienMothershipModel");
            modelObject.transform.SetParent(transform, false);
            model = modelObject.AddComponent<SpriteRenderer>();
            model.sprite = bossSprite;
            model.sortingOrder = 90;

            float spriteWidth = Mathf.Max(0.001f, bossSprite.bounds.size.x);
            modelObject.transform.localScale = Vector3.one * (bodyWidth / spriteWidth);

            leftGun = CreateGun("AlienGunL", new Vector3(-bodyWidth * 0.22f, -bodyWidth * 0.16f, 0f));
            rightGun = CreateGun("AlienGunR", new Vector3(bodyWidth * 0.22f, -bodyWidth * 0.16f, 0f));

            if (boss != null) boss.SetHitRadius(Mathf.Max(2.2f, bodyWidth * 0.55f));
        }

        static Sprite[] LoadFighterSprites() {
            List<Sprite> found = new List<Sprite>();
            Sprite[] all = Resources.LoadAll<Sprite>("Enemies");
            foreach (Sprite sprite in all) {
                if (sprite != null && sprite.name.StartsWith("alien_minion")) {
                    found.Add(sprite);
                }
            }
            return found.ToArray();
        }

        Transform CreateGun(string gunName, Vector3 localPosition) {
            Transform existing = transform.Find(gunName);
            if (existing != null) return existing;

            GameObject gun = new GameObject(gunName);
            gun.transform.SetParent(transform, false);
            gun.transform.localPosition = localPosition;
            return gun.transform;
        }

        /// <summary>Baja desde arriba hasta su posición de combate.</summary>
        public IEnumerator EnterScreen() {
            Setup();
            StopAttacking();

            if (cam == null) cam = Camera.main;
            float z = transform.position.z;

            anchored = false;
            if (model != null) model.enabled = true;

            Vector3 start = new Vector3(
                cam != null ? cam.transform.position.x : transform.position.x,
                (cam != null ? cam.transform.position.y + cam.orthographicSize : transform.position.y) + entranceOffset,
                z);
            transform.position = start;

            float elapsed = 0f;
            while (elapsed < enterDuration) {
                elapsed += Time.deltaTime;
                float smooth = Mathf.SmoothStep(0f, 1f, elapsed / enterDuration);
                transform.position = Vector3.Lerp(start, CombatPosition(), smooth);
                yield return null;
            }

            transform.position = CombatPosition();
            anchored = true;
        }

        /// <summary>Suelta a los cazas aliados desde debajo de la nave.</summary>
        public IEnumerator ReleaseFighters() {
            Setup();

            int perBurst = Mathf.Max(1, fightersPerBurst);
            for (int i = 0; i < fightersToRelease; i++) {
                if (boss != null && boss.IsDefeated) yield break;

                SpawnFighter(i);

                bool endOfBurst = (i + 1) % perBurst == 0;
                yield return new WaitForSeconds(endOfBurst ? 0.34f : 0.14f);
            }
        }

        void SpawnFighter(int index) {
            if (fighterPool == null || fighterPool.Length == 0) return;

            // Se reparten a lo ancho de la pantalla para no amontonarse.
            float span = Mathf.Max(2f, bodyWidth * 1.8f);
            float laneOffset = (index - (fightersToRelease - 1) * 0.5f)
                * (span / Mathf.Max(1, fightersToRelease - 1));
            float spawnOffset = Mathf.Clamp(laneOffset, -bodyWidth * 0.42f, bodyWidth * 0.42f);
            float heightOffset = Random.Range(-0.5f, 0.9f);

            Vector3 position = transform.position
                + new Vector3(spawnOffset, -bodyWidth * 0.22f, 0f);

            GameObject go = new GameObject("AlienFighter");
            go.transform.position = position;

            AlienFighter fighter = go.AddComponent<AlienFighter>();
            fighter.Initialize(fighterPool[Random.Range(0, fighterPool.Length)], fighterWidth,
                shotSprite, laneOffset, heightOffset);
            fighters.Add(fighter);

            ExplosionLibrary.PlayNeonBurst(position, 0.4f, 0.32f, 147, 1.35f);
            SoundManager.PlayPowerup();
        }

        /// <summary>La nave se va hacia arriba después de soltar a su escolta.</summary>
        public IEnumerator Retreat() {
            StopAttacking();
            finalPhase = false;
            patrolling = false;

            if (boss != null) boss.SetInvulnerable(true);
            anchored = false;

            Vector3 start = transform.position;
            Vector3 end = start + Vector3.up * retreatDistance;

            float elapsed = 0f;
            while (elapsed < retreatDuration) {
                elapsed += Time.deltaTime;
                float smooth = Mathf.SmoothStep(0f, 1f, elapsed / retreatDuration);
                transform.position = Vector3.Lerp(start, end, smooth);
                yield return null;
            }

            if (model != null) model.enabled = false;
            gameObject.SetActive(false);
        }

        /// <summary>Vuelve como jefe final y queda vulnerable a los 160 disparos.</summary>
        public IEnumerator ReturnAsFinalBoss() {
            Setup();
            StopAttacking();

            if (boss == null) yield break;
            if (cam == null) cam = Camera.main;

            gameObject.SetActive(true);
            if (model != null) model.enabled = true;

            finalPhase = true;
            anchored = false;
            if (boss != null) boss.SetInvulnerable(true);

            float z = transform.position.z;
            Vector3 start = new Vector3(
                cam != null ? cam.transform.position.x : transform.position.x,
                (cam != null ? cam.transform.position.y + cam.orthographicSize : transform.position.y) + entranceOffset,
                z);
            transform.position = start;

            float elapsed = 0f;
            while (elapsed < enterDuration) {
                elapsed += Time.deltaTime;
                float smooth = Mathf.SmoothStep(0f, 1f, elapsed / enterDuration);
                transform.position = Vector3.Lerp(start, CombatPosition(), smooth);
                yield return null;
            }

            transform.position = CombatPosition();
            anchored = true;

            if (boss != null) boss.SetInvulnerable(false);

            SoundManager.PlayBoss();
            ScreenShake.Shake(0.7f, 0.22f);
        }

        /// <summary>Empieza el bucle de ataques de la fase final.</summary>
        public void BeginFinalPhase() {
            if (boss == null) return;

            finalPhase = true;
            patrolling = true;
            patrolPhase = 0f;
            fighting = true;

            if (attackRoutine != null) StopCoroutine(attackRoutine);
            attackRoutine = StartCoroutine(AttackLoop());
        }

        public void StopAttacking() {
            fighting = false;
            if (attackRoutine != null) {
                StopCoroutine(attackRoutine);
                attackRoutine = null;
            }
        }

        IEnumerator AttackLoop() {
            yield return new WaitForSeconds(introDelay);

            while (fighting && boss != null && !boss.IsDefeated) {
                attackIndex++;

                // Los orbes potentes son el ataque raro: cada tercera descarga.
                if (attackIndex % 3 == 0) {
                    yield return ChargedOrbVolley();
                } else {
                    yield return RapidBurst();
                }

                yield return new WaitForSeconds(attackInterval);
            }

            fighting = false;
        }

        /// <summary>Dos orbes grandes y lentos que quitan mucha vida.</summary>
        IEnumerator ChargedOrbVolley() {
            Transform[] guns = { leftGun, rightGun };

            for (int i = 0; i < orbsPerVolley; i++) {
                Transform gun = guns[i % guns.Length];
                if (gun == null) continue;

                // Anillo de carga antes del disparo.
                SpriteEffect.Spawn(new[] { ExplosionLibrary.NeonRing }, gun.position, 0.55f,
                    0.6f, 0.12f, 145, 3.2f, 0f);
            }

            SoundManager.PlayBeam();
            ScreenShake.Shake(0.35f, 0.09f);
            yield return new WaitForSeconds(0.55f);

            if (!fighting || boss == null || boss.IsDefeated) yield break;

            for (int i = 0; i < orbsPerVolley; i++) {
                Transform gun = guns[i % guns.Length];
                if (gun == null) continue;

                Vector3 direction = Aim(gun, i % 2 == 0 ? 5f : -5f);
                Projectile projectile = ShotFactory.Create(gun, direction, ShotLayers.EnemyShot,
                    orbSpeed, 1, shotSprite, orbScale, ExplosionLibrary.NeonExplosion, 1.6f, orbColor);

                if (projectile != null) {
                    projectile.hitPower = orbHitPower;
                    Destroy(projectile.gameObject, 8f);
                }
            }

            SoundManager.PlayShoot();
            ScreenShake.Shake(0.5f, 0.13f);
            yield return new WaitForSeconds(0.4f);
        }

        /// <summary>Ráfagas de disparos seguidos apuntando al jugador.</summary>
        IEnumerator RapidBurst() {
            for (int burst = 0; burst < rapidBursts; burst++) {
                for (int i = 0; i < rapidShots; i++) {
                    if (!fighting || boss == null || boss.IsDefeated) yield break;

                    Transform gun = i % 2 == 0 ? leftGun : rightGun;
                    if (gun == null) continue;

                    Vector3 direction = Aim(gun, Random.Range(-rapidSpread, rapidSpread));

                    Projectile projectile = ShotFactory.Create(gun, direction, ShotLayers.EnemyShot,
                        rapidSpeed, 1, shotSprite, rapidScale, EffectLibrary.ImpactSmall, 0.4f, rapidColor);

                    if (projectile != null) {
                        projectile.hitPower = 2;
                        Destroy(projectile.gameObject, 4f);
                    }

                    SpriteEffect.Spawn(new[] { EffectLibrary.MuzzleSmall }, gun.position, 0.38f,
                        0.1f, 0.04f, 132, 1.3f, ShotFactory.ZAngle(direction));

                    yield return new WaitForSeconds(rapidInterval);
                }

                SoundManager.PlayShoot();
                yield return new WaitForSeconds(0.28f);
            }
        }

        Vector3 Aim(Transform gun, float angleOffset) {
            Vector3 direction = Vector3.down;
            Player player = GameManager.Instance != null ? GameManager.Instance.Player : null;

            if (player != null) {
                direction = player.transform.position - gun.position;
                direction.z = 0f;
                if (direction.sqrMagnitude < 0.0001f) {
                    direction = Vector3.down;
                } else {
                    direction.Normalize();
                }
            }

            return Quaternion.Euler(0f, 0f, angleOffset) * direction;
        }

        Vector3 CombatPosition() {
            if (cam == null) cam = Camera.main;
            float z = transform.position.z;

            if (cam == null) {
                return new Vector3(transform.position.x, transform.position.y, z);
            }

            return new Vector3(
                cam.transform.position.x,
                cam.transform.position.y + cam.orthographicSize * heightFraction,
                z);
        }

        void Update() {
            if (!setupDone || boss == null) return;
            if (boss.IsDefeated) {
                StopAttacking();
                return;
            }

            if (!anchored) return;
            if (cam == null) cam = Camera.main;
            if (cam == null) return;

            Vector3 position = transform.position;
            position.y = Mathf.Lerp(position.y,
                cam.transform.position.y + cam.orthographicSize * heightFraction,
                5f * Time.deltaTime);

            if (patrolling && finalPhase) {
                patrolPhase += Time.deltaTime * 0.65f;

                float halfWidth = cam.orthographicSize * cam.aspect;
                float limit = Mathf.Max(0.8f, halfWidth - bodyWidth * 0.55f);
                float targetX = cam.transform.position.x + Mathf.Sin(patrolPhase) * limit * 0.55f;
                position.x = Mathf.Lerp(position.x, targetX, 1.8f * Time.deltaTime);
            }

            transform.position = position;
        }
    }
}
