using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

namespace Shmup {
    public class EnemySpawner : MonoBehaviour {
        [SerializeField] List<EnemyType> enemyTypes;
        [SerializeField] int maxEnemies = 10;
        [SerializeField] float spawnInterval = 2f;
        
        List<SplineContainer> splines;
        EnemyFactory enemyFactory;
        
        float spawnTimer;
        int enemiesSpawned;
        bool stopped;

        /// <summary>Caps how many enemies this spawner will release in total.</summary>
        public void SetSpawnLimit(int limit) {
            maxEnemies = Mathf.Max(0, limit);
        }

        /// <summary>Stops the regular enemy waves (used when the boss arrives).</summary>
        public void StopSpawning() {
            stopped = true;
        }

        /// <summary>
        /// Reactiva las oleadas con un cupo nuevo (nivel 2: 45 aliens después
        /// de la presentación del jefe).
        /// </summary>
        public void ResumeSpawning(int limit) {
            stopped = false;
            maxEnemies = Mathf.Max(0, limit);
            enemiesSpawned = 0;
            spawnTimer = 0f;
        }

        void OnValidate() {
            splines = new List<SplineContainer>(GetComponentsInChildren<SplineContainer>());
        }

        void Start() {
            enemyFactory = new EnemyFactory();
            // OnValidate only runs in the editor; make sure the spline list is
            // populated at runtime too, otherwise no enemy can ever spawn.
            if (splines == null || splines.Count == 0) {
                splines = new List<SplineContainer>(GetComponentsInChildren<SplineContainer>());
            }
        }

        void Update() {
            if (stopped) return;

            spawnTimer += Time.deltaTime;
            
            if (enemiesSpawned < maxEnemies && spawnTimer >= spawnInterval) {
                SpawnEnemy();
                spawnTimer = 0f;
            }
        }

        void SpawnEnemy() {
            EnemyType enemyType = enemyTypes[Random.Range(0, enemyTypes.Count)];
            SplineContainer spline = splines[Random.Range(0, splines.Count)];
            
            // TODO: Possible optimization - pool enemies
            GameObject enemy = enemyFactory.CreateEnemy(enemyType, spline);
            Level2Director.DecorateMinion(enemy);
            enemiesSpawned++;
        }

        /// <summary>
        /// Spawns a small enemy at an arbitrary world position (used by the boss).
        /// The enemy is given a simple chase/drift movement instead of a spline.
        /// </summary>
        public GameObject SpawnEnemyAt(Vector3 worldPosition, Transform parent = null) {
            if (enemyTypes == null || enemyTypes.Count == 0) return null;
            EnemyType enemyType = enemyTypes[Random.Range(0, enemyTypes.Count)];
            if (enemyType == null || enemyType.enemyPrefab == null) return null;

            GameObject minion = Instantiate(enemyType.enemyPrefab, worldPosition, Quaternion.identity, parent);
            minion.AddComponent<MinionMover>();
            Level2Director.DecorateMinion(minion);
            return minion;
        }
    }
}