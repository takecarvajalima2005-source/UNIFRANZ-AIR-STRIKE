using System.Collections;
using Eflatun.SceneReference;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Shmup {
    public class GameManager : MonoBehaviour {
        [SerializeField] SceneReference mainMenuScene;
        [SerializeField] GameObject gameOverUI;

        [Header("Lives")]
        [Tooltip("Extra lives the player can spend before the run ends.")]
        [SerializeField] int startingLives = 3;

        [Header("Level flow")]
        [Tooltip("Small enemies to destroy before the final boss appears.")]
        [SerializeField] int killsToSpawnBoss = 25;
        [Tooltip("Nivel 2: aliens pequeños antes de que vuelva el jefe.")]
        [SerializeField] int killsToSpawnBossLevel2 = 45;
        [Tooltip("Nivel 2: impactos que aguanta el jugador.")]
        [SerializeField] int playerHitsLevel2 = 15;
        [Tooltip("Nivel 3: enemigos pequeños antes de que aparezca Godzilla.")]
        [SerializeField] int killsToSpawnBossLevel3 = 40;
        [Tooltip("Nivel 3: impactos que aguanta el jugador.")]
        [SerializeField] int playerHitsLevel3 = 20;
        [Tooltip("Nivel 3: impactos que necesita Godzilla para caer.")]
        [SerializeField] int godzillaHitsToKill = 120;
        [Tooltip("Segundos de explosiones antes de mostrar el resultado de victoria.")]
        [SerializeField] float victoryResultsDelay = 2.8f;

        public static GameManager Instance { get; private set; }
        public Player Player => player;
        public Boss CurrentBoss => boss;
        public int Lives { get; private set; }
        public int Level { get; private set; } = 1;
        public int Kills { get; private set; }
        public int KillsToSpawnBoss => killsToSpawnBoss;
        public bool BossSpawned => bossSpawned;

        Player player;
        Boss boss;
        EnemySpawner[] spawners;
        bool bossSpawned;
        int score;
        float restartTimer = 3f;
        float winDelay;
        bool resultsShown;
        bool gameOverSound;
        bool gameOverShown;
        bool debugGameOver;

        public bool IsGameOver() {
            if (player == null) return false;
            if (player.IsDeathSequencePlaying) return false;

            bool dead = player.GetHealthNormalized() <= 0 || player.GetFuelNormalized() <= 0;
            if (!dead) return false;

            // Si todavía quedan vidas, primero debe consumirse una y reaparecer.
            // Esto evita que el GAME OVER aparezca con las 3 vidas intactas
            // cuando el combustible llega a cero en el mismo frame.
            return Lives <= 0;
        }
        public bool IsGameWon { get; private set; }

        void Awake() {
            Instance = this;

            // Atajo de pruebas: -level 3 (y -boss para saltar directo al jefe).
            int forcedLevel = DebugLaunch.ForcedLevel;
            if (forcedLevel > 0) {
                Level = Mathf.Clamp(forcedLevel, 1, LevelTheme.MaxLevel);
                Lives = startingLives;
                score = 0;
                GameProgress.Reset();
            } else if (GameProgress.PendingNextLevel > 0) {
                Level = Mathf.Clamp(GameProgress.PendingNextLevel, 1, LevelTheme.MaxLevel);
                Lives = Mathf.Max(0, GameProgress.Lives);
                score = GameProgress.Score;
                GameProgress.PendingNextLevel = 0;
            } else if (GameSave.TryLoad(out int savedLevel, out int savedLives, out int savedScore)) {
                // Continuar una partida guardada desde el menú de pausa.
                Level = Mathf.Clamp(savedLevel, 1, LevelTheme.AvailableLevels);
                Lives = Mathf.Max(0, savedLives);
                score = Mathf.Max(0, savedScore);
                GameProgress.Reset();
            } else {
                Level = 1;
                Lives = startingLives;
                score = 0;
                GameProgress.Reset();
            }

            // Elige el nivel respetando la campaña visible.
            if (!LevelTheme.IsPlayable(Level)) {
                Level = 1;
            }

            player = GameObject.FindGameObjectWithTag("Player").GetComponent<Player>();
            boss = GameObject.FindGameObjectWithTag("Boss").GetComponent<Boss>();

            // Nivel 2: 45 aliens y un jugador más frágil (15 impactos).
            // Nivel 3: 40 enemigos y después aparece Godzilla (120 impactos).
            if (Level == 2) {
                killsToSpawnBoss = killsToSpawnBossLevel2;
            } else if (Level == 3) {
                killsToSpawnBoss = killsToSpawnBossLevel3;
            }

            if (DebugLaunch.HasFlag("-boss")) {
                killsToSpawnBoss = 1;
            }

            // Small enemies spawn only up to the kill target; the boss comes after.
            spawners = FindObjectsOfType<EnemySpawner>();
            foreach (EnemySpawner spawner in spawners) {
                if (spawner != null) spawner.SetSpawnLimit(killsToSpawnBoss);
            }

            // The boss waits, hidden, until the player clears the kill target.
            if (boss != null) {
                boss.gameObject.SetActive(false);
            }

            if (GetComponent<UnifranzQuest>() == null) {
                gameObject.AddComponent<UnifranzQuest>();
            }

            if (GetComponent<LevelLighting>() == null) {
                gameObject.AddComponent<LevelLighting>();
            }

            if (GetComponent<VerticalBackgroundScroller>() == null) {
                gameObject.AddComponent<VerticalBackgroundScroller>();
            }

            if (GetComponent<HudBarStyle>() == null) {
                gameObject.AddComponent<HudBarStyle>();
            }

            // Aliados UNIFRANZ: botón, cargas y drones de apoyo en todos los niveles.
            if (GetComponent<AllySquadron>() == null) {
                gameObject.AddComponent<AllySquadron>();
            }

            // Habilidades del mando: rayo (Y) y turbo (B).
            if (player != null && player.GetComponent<PlayerAbilities>() == null) {
                player.gameObject.AddComponent<PlayerAbilities>();
            }

            // Nivel 2: presentación del jefe, oleada de 45 aliens y jefe final.
            if (Level == 2 && GetComponent<Level2Director>() == null) {
                gameObject.AddComponent<Level2Director>();
            }

            // Nivel 7 (Santa Cruz): Godzilla.
            if (Level == 7 && GetComponent<Level3Director>() == null) {
                gameObject.AddComponent<Level3Director>();
            }

            // Nivel 3 (Cochabamba): dragón dorado de 3 cabezas como jefe final.
            if (Level == 3 && GetComponent<DragonLevelDirector>() == null) {
                gameObject.AddComponent<DragonLevelDirector>();
            }

            // Nivel 4: La Paz navideña, con nieve animada y nubes suaves.
            if (Level == 4 && GetComponent<SnowEffect>() == null) {
                gameObject.AddComponent<SnowEffect>();
            }

            if (Level == 4 && GetComponent<Level4Director>() == null) {
                gameObject.AddComponent<Level4Director>();
            }

            // Niveles solo de mapa: Potosí, Tarija y Beni.
            bool mapOnly = Level == 5 || Level == 6 || Level == 8;
            if (mapOnly && GetComponent<MapPreviewDirector>() == null) {
                gameObject.AddComponent<MapPreviewDirector>();
            }

            // Nivel 9 (Pando): nave madre alienígena como jefe final.
            if (Level == 9 && GetComponent<Level9Director>() == null) {
                Level9Director alienDirector = gameObject.AddComponent<Level9Director>();
                if (DebugLaunch.HasFlag("-fastalien")) {
                    alienDirector.EnableFastTest();
                }
            }

            // Botones de pausa, play y sonido de disparo.
            if (GetComponent<GameControlsHUD>() == null) {
                gameObject.AddComponent<GameControlsHUD>();
            }

            if (DebugLaunch.HasFlag("-showboss")) {
                StartCoroutine(ShowBossDebugRoutine());
            }

            if (DebugLaunch.HasFlag("-testlobby")) {
                StartCoroutine(TestLobbyDebugRoutine());
            }

            // -gameover se lee antes de consumir los atajos de consola.
            debugGameOver = DebugLaunch.HasFlag("-gameover");

            // A partir de aquí los atajos de consola ya no se repiten.
            DebugLaunch.MarkFirstLevelUsed();
        }

        /// <summary>Prueba rápida: invulnerabilidad y salto directo a Godzilla.</summary>
        IEnumerator ShowBossDebugRoutine() {
            if (player != null) player.SetInvulnerable(true);
            yield return new WaitForSeconds(4.5f);
            SpawnBoss();
            yield return new WaitForSeconds(1f);
            if (player != null) player.SetInvulnerable(true);
        }

        /// <summary>Prueba del botón VOLVER AL LOBBY sin tener que jugar.</summary>
        IEnumerator TestLobbyDebugRoutine() {
            yield return new WaitForSeconds(4f);
            ReturnToLobby();
        }

        void Start() {
            // Se aplica aquí (no en Awake) para que Player.Awake no lo pise.
            if (Level == 2 && player != null) {
                player.SetHitsToDie(playerHitsLevel2);
            } else if (Level == 3 && player != null) {
                player.SetHitsToDie(playerHitsLevel3);
            }

            // Atajo de pruebas: -gameover abre la pantalla de derrota.
            if (debugGameOver) {
                StartCoroutine(ShowGameOverDebugRoutine());
            }
        }

        IEnumerator ShowGameOverDebugRoutine() {
            yield return new WaitForSeconds(2.5f);
            GameOverScreen.Show();
        }

        /// <summary>Impactos que necesita Godzilla para caer en el nivel 3.</summary>
        public int GodzillaHitsToKill => Mathf.Max(1, godzillaHitsToKill);

        void Update() {
            if (!IsGameWon && bossSpawned && boss != null && boss.GetHealthNormalized() <= 0f) {
                IsGameWon = true;
            }

            if (IsGameWon) {
                if (!resultsShown) {
                    winDelay += Time.deltaTime;
                    if (winDelay >= victoryResultsDelay) {
                        resultsShown = true;
                        int next = LevelTheme.NextPlayable(Level);
                        if (next > 0) {
                            GameResults.ShowLevelComplete(next);
                        } else {
                            GameResults.Show();
                        }
                    }
                }
                return;
            }

            if (IsGameOver()) {
                if (!gameOverShown) {
                    gameOverShown = true;
                    gameOverSound = true;
                    GameSave.Clear();
                    SoundManager.PlayGameOver();

                    if (gameOverUI != null) {
                        gameOverUI.SetActive(false);
                    }

                    GameOverScreen.Show();
                }
                return;
            }
        }

        /// <summary>Takes one life away. Returns false when the player has none left.</summary>
        public bool ConsumeLife() {
            if (Lives <= 0) return false;
            Lives--;
            return true;
        }

        public void AddLife(int amount = 1) => Lives += Mathf.Max(0, amount);

        public void AddScore(int amount) => score += amount;
        public int GetScore() => score;

        /// <summary>Called by every small enemy when it dies.</summary>
        public void RegisterEnemyKill() {
            if (bossSpawned || IsGameWon) return;

            Kills++;
            if (Kills >= killsToSpawnBoss) {
                SpawnBoss();
            }
        }

        void SpawnBoss() {
            if (bossSpawned) return;
            bossSpawned = true;

            // Stop the regular wave so only the boss (and its minions) remain.
            foreach (EnemySpawner spawner in spawners) {
                if (spawner != null) spawner.StopSpawning();
            }

            if (boss != null) {
                boss.gameObject.SetActive(true);
            }

            if (Camera.main != null) {
                FloatingText.Spawn(Camera.main.transform.position + Vector3.up * 3f,
                    "¡JEFE FINAL!", new Color(1f, 0.3f, 0.2f));
            }

            SoundManager.PlayBoss();
        }

        /// <summary>
        /// Nivel 3: activa al jefe sin alarma ni texto, después del grito de
        /// Godzilla. Marca bossSpawned para que el nivel pueda terminar.
        /// </summary>
        public void ForceSpawnBoss() {
            if (bossSpawned) return;
            bossSpawned = true;

            foreach (EnemySpawner spawner in spawners) {
                if (spawner != null) spawner.StopSpawning();
            }

            if (boss != null) {
                boss.gameObject.SetActive(true);
            }
        }

        /// <summary>Called by the boss when it is destroyed; guarantees the results screen.</summary>
        public void OnBossDefeated() {
            IsGameWon = true;
            SoundManager.PlayWin();

            foreach (EnemySpawner spawner in spawners) {
                if (spawner != null) spawner.StopSpawning();
            }

            // Clear any leftover small planes so the level truly ends and the
            // player goes straight to the level-complete screen.
            for (int i = Enemy.All.Count - 1; i >= 0; i--) {
                Enemy enemy = Enemy.All[i];
                if (enemy != null) Destroy(enemy.gameObject);
            }
        }

        /// <summary>Reloads the combat level for another run.</summary>
        public void RetryLevel() {
            GameProgress.Reset();
            GameSave.Clear();
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        /// <summary>Reinicia el nivel actual desde la pantalla de GAME OVER.</summary>
        public void RetryAfterGameOver() {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            GameSave.Clear();

            GameProgress.PendingNextLevel = Mathf.Clamp(Level, 1, LevelTheme.AvailableLevels);
            GameProgress.Lives = startingLives;
            GameProgress.Score = 0;

            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        /// <summary>Moves on to the next level keeping score and lives.</summary>
        public void ContinueToNextLevel() {
            GameProgress.Lives = Lives;
            GameProgress.Score = score;

            int next = LevelTheme.NextPlayable(Level);
            GameProgress.PendingNextLevel = next > 0 ? next : Level;
            Time.timeScale = 1f;
            Debug.Log("[GameManager] ContinueToNextLevel -> " + GameProgress.PendingNextLevel);

            // Make sure the results panel cannot stay on top of the next level.
            foreach (GameResults results in FindObjectsByType<GameResults>(FindObjectsSortMode.None)) {
                if (results != null) Destroy(results.gameObject);
            }

            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        /// <summary>Returns to the main menu.</summary>
        public void ReturnToLobby() {
            GameProgress.Reset();
            GameSave.Clear();
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Loader.Load(mainMenuScene);
        }

        /// <summary>
        /// Sale al menú desde el botón Salir. Si saveProgress es true, guarda
        /// el nivel, las vidas y el puntaje para continuar después.
        /// </summary>
        public void ExitToMainMenu(bool saveProgress) {
            if (saveProgress) {
                GameSave.Save(Level, Lives, score);
            }

            GameProgress.Reset();
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Loader.Load(mainMenuScene);
        }
    }
}
