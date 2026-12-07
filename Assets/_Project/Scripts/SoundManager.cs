using UnityEngine;
using UnityEngine.SceneManagement;

namespace Shmup {
    /// <summary>
    /// Game-wide sound effects. The clips are generated procedurally at runtime,
    /// so the project needs no audio files to have shooting / explosions / pickups.
    /// </summary>
    public class SoundManager : MonoBehaviour {
        public static SoundManager Instance { get; private set; }

        const int SampleRate = 44100;

        [Range(0f, 2f)] public float sfxVolume = 0.7f;
        [Range(0f, 1f)] public float musicVolume = 0.42f;

        AudioSource sfxSource;
        AudioSource voiceSource;
        AudioSource musicSource;
        AudioSource dragonSource;

        AudioClip shootClip;
        AudioClip explosionClip;
        AudioClip hitClip;
        AudioClip pickupClip;
        AudioClip clickClip;
        AudioClip bossClip;
        AudioClip winClip;
        AudioClip powerupClip;
        AudioClip gameOverClip;
        AudioClip roarClip;
        AudioClip beamClip;
        AudioClip godzillaMusicClip;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap() {
            if (Instance != null) return;
            var go = new GameObject("SoundManager");
            DontDestroyOnLoad(go);
            go.AddComponent<SoundManager>();
        }

        void Awake() {
            if (Instance != null && Instance != this) {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;

            voiceSource = gameObject.AddComponent<AudioSource>();
            voiceSource.playOnAwake = false;
            voiceSource.spatialBlend = 0f;
            voiceSource.loop = false;

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.spatialBlend = 0f;
            musicSource.loop = true;
            musicSource.volume = musicVolume;

            // Voz propia del dragón: así su grito no corta el sonido del rayo.
            dragonSource = gameObject.AddComponent<AudioSource>();
            dragonSource.playOnAwake = false;
            dragonSource.spatialBlend = 0f;
            dragonSource.loop = false;

            BuildClips();
        }

        void OnEnable() {
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        void OnDisable() {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode) {
            // Ningún rugido debe arrastrarse de un nivel a otro.
            StopAllRoars();
        }

        /// <summary>Corta el grito de Godzilla y el del dragón a la vez.</summary>
        public static void StopAllRoars() {
            if (Instance == null) return;

            if (Instance.voiceSource != null) {
                Instance.voiceSource.Stop();
                Instance.voiceSource.clip = null;
            }

            if (Instance.dragonSource != null) {
                Instance.dragonSource.Stop();
                Instance.dragonSource.clip = null;
            }
        }

        void BuildClips() {
            shootClip = MakeTone("shoot", 0.11f, 1250f, 480f, Wave.Square, 0.45f);
            explosionClip = MakeNoise("explosion", 0.5f, 0.8f, 0.22f);
            hitClip = MakeTone("hit", 0.18f, 220f, 120f, Wave.Square, 0.45f, 0.35f);
            pickupClip = MakeTone("pickup", 0.22f, 520f, 1250f, Wave.Sine, 0.5f);
            clickClip = MakeTone("click", 0.06f, 820f, 700f, Wave.Square, 0.35f);
            powerupClip = MakeArpeggio("powerup", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.08f, 0.5f);
            winClip = MakeArpeggio("win", new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 783.99f, 1046.5f }, 0.13f, 0.55f);
            gameOverClip = MakeTone("gameOver", 0.9f, 440f, 110f, Wave.Sine, 0.5f);
            bossClip = MakeBossAlarm("boss", 1.3f, 0.6f);

            // Audios reales de Godzilla (carpeta Resources/Audio).
            roarClip = Resources.Load<AudioClip>("Audio/godzilla_roar");
            if (roarClip == null) roarClip = MakeGodzillaRoar("godzillaRoar", 1.4f, 0.62f);

            beamClip = Resources.Load<AudioClip>("Audio/godzilla_beam");
            if (beamClip == null) beamClip = MakeBeam("godzillaBeam", 1.0f, 0.55f);

            godzillaMusicClip = Resources.Load<AudioClip>("Audio/shin_godzilla_theme");
        }

        // ---------- public API ----------

        public static void PlayShoot() { if (Instance != null && ShootSoundEnabled) Instance.Play(Instance.shootClip); }

        /// <summary>Permite activar/desactivar solo el sonido de los disparos.</summary>
        public static bool ShootSoundEnabled { get; private set; } = true;

        public static bool ToggleShootSound() {
            ShootSoundEnabled = !ShootSoundEnabled;
            return ShootSoundEnabled;
        }

        public static void SetShootSoundEnabled(bool enabled) {
            ShootSoundEnabled = enabled;
        }
        public static void PlayExplosion() { if (Instance != null) Instance.Play(Instance.explosionClip); }
        public static void PlayHit() { if (Instance != null) Instance.Play(Instance.hitClip); }
        public static void PlayPickup() { if (Instance != null) Instance.Play(Instance.pickupClip); }
        public static void PlayClick() { if (Instance != null) Instance.Play(Instance.clickClip); }
        public static void PlayPowerup() { if (Instance != null) Instance.Play(Instance.powerupClip); }
        public static void PlayBoss() { if (Instance != null) Instance.Play(Instance.bossClip); }
        public static void PlayWin() { if (Instance != null) Instance.Play(Instance.winClip); }
        public static void PlayGameOver() { if (Instance != null) Instance.Play(Instance.gameOverClip); }
        public static void PlayGodzillaRoar() {
            if (Instance == null) return;

            // Godzilla y el dragón nunca deben rugir a la vez.
            StopDragonRoar();
            Instance.PlayVoice(Instance.roarClip);
        }

        public static void PlayBeam() { if (Instance != null) Instance.PlayVoice(Instance.beamClip); }

        /// <summary>Grito del dragón dorado (nivel 3) al disparar sus rayos.</summary>
        public static void PlayDragonRoar() {
            if (Instance == null || Instance.dragonSource == null || Instance.roarClip == null) return;

            // Corta el rugido de Godzilla si todavía estuviera sonando.
            if (Instance.voiceSource != null) {
                Instance.voiceSource.Stop();
                Instance.voiceSource.clip = null;
            }

            Instance.dragonSource.Stop();
            Instance.dragonSource.clip = Instance.roarClip;
            Instance.dragonSource.pitch = 1.22f; // más agudo que Godzilla: grito de dragón
            Instance.dragonSource.loop = false;
            Instance.dragonSource.volume = Mathf.Clamp01(Instance.sfxVolume * 1.15f);
            Instance.dragonSource.Play();
        }

        /// <summary>Corta el grito del dragón al terminar la pelea o salir del nivel.</summary>
        public static void StopDragonRoar() {
            if (Instance != null && Instance.dragonSource != null) {
                Instance.dragonSource.Stop();
            }
        }

        /// <summary>Música de Shin Godzilla en el nivel 3 (en bucle).</summary>
        public static void PlayGodzillaMusic() {
            if (Instance == null || Instance.musicSource == null) return;

            if (Instance.musicSource.isPlaying && Instance.musicSource.clip == Instance.godzillaMusicClip) return;
            if (Instance.godzillaMusicClip == null) return;

            Instance.musicSource.Stop();
            Instance.musicSource.clip = Instance.godzillaMusicClip;
            Instance.musicSource.loop = true;
            Instance.musicSource.volume = Instance.musicVolume;
            Instance.musicSource.Play();
        }

        public static void StopGodzillaMusic() {
            if (Instance != null && Instance.musicSource != null) {
                Instance.musicSource.Stop();
                Instance.musicSource.clip = null;
            }
        }

        public static bool IsGodzillaMusicPlaying {
            get { return Instance != null && Instance.musicSource != null && Instance.musicSource.isPlaying; }
        }

        /// <summary>Corta el grito o el rayo en el momento exacto en que termina el ataque.</summary>
        public static void StopGodzillaVoice() {
            if (Instance != null && Instance.voiceSource != null) {
                Instance.voiceSource.Stop();
                Instance.voiceSource.clip = null;
            }
        }

        public static bool IsGodzillaVoicePlaying {
            get { return Instance != null && Instance.voiceSource != null && Instance.voiceSource.isPlaying; }
        }

        /// <summary>Duración real del grito (para que Godzilla aparezca al terminar).</summary>
        public static float GodzillaRoarLength {
            get { return Instance != null && Instance.roarClip != null ? Instance.roarClip.length : 2.5f; }
        }

        public static float GodzillaBeamLength {
            get { return Instance != null && Instance.beamClip != null ? Instance.beamClip.length : 1.5f; }
        }

        void PlayVoice(AudioClip clip) {
            if (clip == null || voiceSource == null) return;

            voiceSource.Stop();
            voiceSource.clip = clip;
            voiceSource.loop = false;
            voiceSource.volume = Mathf.Clamp01(sfxVolume * 1.2f);
            voiceSource.Play();
        }

        void Play(AudioClip clip) {
            if (clip != null && sfxSource != null) {
                sfxSource.PlayOneShot(clip, Mathf.Max(0f, sfxVolume));
            }
        }

        // ---------- procedural clip helpers ----------

        enum Wave { Sine, Square }

        AudioClip MakeTone(string name, float duration, float startFreq, float endFreq, Wave wave, float volume,
            float noiseMix = 0f) {
            int count = Mathf.Max(1, Mathf.CeilToInt(SampleRate * duration));
            var data = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++) {
                float t = i / (float)count;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2f * Mathf.PI * freq / SampleRate;

                float sample = wave == Wave.Sine ? Mathf.Sin(phase) : Mathf.Sign(Mathf.Sin(phase));
                if (noiseMix > 0f) {
                    sample = Mathf.Lerp(sample, Random.Range(-1f, 1f), noiseMix);
                }

                float envelope = Mathf.Pow(1f - t, 2f);
                data[i] = Mathf.Clamp(sample * envelope * volume, -1f, 1f);
            }

            return FromData(name, data);
        }

        AudioClip MakeNoise(string name, float duration, float volume, float smoothing) {
            int count = Mathf.Max(1, Mathf.CeilToInt(SampleRate * duration));
            var data = new float[count];
            float lowPass = 0f;

            for (int i = 0; i < count; i++) {
                float t = i / (float)count;
                float white = Random.Range(-1f, 1f);
                lowPass = Mathf.Lerp(lowPass, white, smoothing);
                float envelope = Mathf.Pow(1f - t, 2.5f);
                data[i] = Mathf.Clamp(lowPass * envelope * volume, -1f, 1f);
            }

            return FromData(name, data);
        }

        AudioClip MakeArpeggio(string name, float[] freqs, float noteDuration, float volume) {
            int noteSamples = Mathf.Max(1, Mathf.CeilToInt(SampleRate * noteDuration));
            var data = new float[noteSamples * freqs.Length];

            for (int n = 0; n < freqs.Length; n++) {
                for (int i = 0; i < noteSamples; i++) {
                    float t = i / (float)noteSamples;
                    float envelope = Mathf.Sin(Mathf.PI * t);
                    float sample = Mathf.Sin(2f * Mathf.PI * freqs[n] * i / SampleRate);
                    data[n * noteSamples + i] = Mathf.Clamp(sample * envelope * volume, -1f, 1f);
                }
            }

            return FromData(name, data);
        }

        AudioClip MakeBossAlarm(string name, float duration, float volume) {
            int count = Mathf.Max(1, Mathf.CeilToInt(SampleRate * duration));
            var data = new float[count];

            for (int i = 0; i < count; i++) {
                float t = i / (float)count;
                float tone = Mathf.Sin(2f * Mathf.PI * 70f * i / SampleRate);
                float tone2 = Mathf.Sin(2f * Mathf.PI * 105f * i / SampleRate) * 0.5f;
                float pulse = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 5f * i / SampleRate);
                float envelope = Mathf.Clamp01(t * 8f) * Mathf.Pow(1f - t, 1.5f);
                data[i] = Mathf.Clamp((tone + tone2) * pulse * envelope * volume, -1f, 1f);
            }

            return FromData(name, data);
        }

        AudioClip MakeGodzillaRoar(string name, float duration, float volume) {
            int count = Mathf.Max(1, Mathf.CeilToInt(SampleRate * duration));
            var data = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++) {
                float t = i / (float)count;
                float freq = Mathf.Lerp(72f, 28f, t);
                phase += 2f * Mathf.PI * freq / SampleRate;

                float growl = Mathf.Sign(Mathf.Sin(phase)) * 0.55f
                    + Mathf.Sin(phase * 0.5f) * 0.3f
                    + Random.Range(-1f, 1f) * 0.18f;

                float tremolo = 0.72f + 0.28f * Mathf.Sin(2f * Mathf.PI * 9f * i / SampleRate);
                float envelope = Mathf.Clamp01(t * 7f) * Mathf.Pow(1f - t, 1.1f);
                data[i] = Mathf.Clamp(growl * tremolo * envelope * volume, -1f, 1f);
            }

            return FromData(name, data);
        }

        AudioClip MakeBeam(string name, float duration, float volume) {
            int count = Mathf.Max(1, Mathf.CeilToInt(SampleRate * duration));
            var data = new float[count];
            float phase = 0f;
            float phase2 = 0f;

            for (int i = 0; i < count; i++) {
                float t = i / (float)count;
                float freq = Mathf.Lerp(240f, 140f, t);
                phase += 2f * Mathf.PI * freq / SampleRate;
                phase2 += 2f * Mathf.PI * (freq * 2.03f) / SampleRate;

                float tone = Mathf.Sin(phase) * 0.55f + Mathf.Sign(Mathf.Sin(phase2)) * 0.25f;
                float crackle = Random.Range(-1f, 1f) * 0.25f;
                float envelope = Mathf.Clamp01(t * 12f) * Mathf.Pow(1f - t, 0.7f);
                data[i] = Mathf.Clamp((tone + crackle) * envelope * volume, -1f, 1f);
            }

            return FromData(name, data);
        }

        static AudioClip FromData(string name, float[] data) {
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
