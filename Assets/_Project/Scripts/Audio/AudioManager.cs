using DunyaMutfagi.Data;
using DunyaMutfagi.Economy;
using DunyaMutfagi.Flow;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace DunyaMutfagi.Audio
{
    /// <summary>
    /// Sahneler arası kalıcı ses yöneticisi: müzik, ses efektleri ve titreşim.
    /// Oyun açılınca kendiliğinden oluşur; AudioLibrary'yi Resources'tan yükler.
    /// Ayarlar (müzik/ses/titreşim) PlayerProgress'ten okunur.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        const int SfxVoices = 10;
        const float MinVibrationInterval = 0.15f;

        public static AudioManager Instance { get; private set; }

        AudioLibrary library;
        AudioSource musicSource;
        AudioSource[] sfxSources;
        int nextVoice;
        Music? currentMusic;
        float lastVibration = -1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Bootstrap()
        {
            if (Instance != null) return;
            var go = new GameObject("AudioManager");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<AudioManager>();
        }

        void Awake()
        {
            library = Resources.Load<AudioLibrary>("AudioLibrary");
            if (library == null) Debug.LogWarning("Resources/AudioLibrary bulunamadı; sesler çalmayacak.");

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.playOnAwake = false;

            sfxSources = new AudioSource[SfxVoices];
            for (int i = 0; i < SfxVoices; i++)
            {
                sfxSources[i] = gameObject.AddComponent<AudioSource>();
                sfxSources[i].playOnAwake = false;
            }

            SceneManager.sceneLoaded += OnSceneLoaded;
            PlayerProgress.Changed += ApplySettings;
        }

        void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            PlayerProgress.Changed -= ApplySettings;
            if (Instance == this) Instance = null;
        }

        void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            // Her butona tıklama sesi (çoğaltılan şablonlar da bileşeni taşır)
            foreach (var button in FindObjectsByType<Button>(FindObjectsInactive.Include))
                if (button.GetComponent<ButtonSound>() == null) button.gameObject.AddComponent<ButtonSound>();

            PlayMusic(scene.name == GameFlow.GameScene ? Music.Game : Music.Menu);
        }

        void ApplySettings()
        {
            musicSource.mute = !PlayerProgress.MusicOn;
            if (!PlayerProgress.SfxOn)
                foreach (var s in sfxSources) s.Stop();
        }

        // ---------- Müzik ----------

        public void PlayMusic(Music id)
        {
            if (currentMusic == id && musicSource.isPlaying) return;
            currentMusic = id;
            var entry = library != null ? library.Get(id) : null;
            if (entry == null || entry.clip == null) { musicSource.Stop(); return; }
            musicSource.clip = entry.clip;
            musicSource.volume = entry.volume;
            musicSource.mute = !PlayerProgress.MusicOn;
            musicSource.Play();
        }

        // ---------- Ses efektleri ----------

        public static void Play(Sfx id, float pitch = 1f) => Instance?.PlaySfx(id, pitch);

        public void PlaySfx(Sfx id, float pitch = 1f)
        {
            if (!PlayerProgress.SfxOn || library == null) return;
            var entry = library.Get(id);
            if (entry == null || entry.clips == null || entry.clips.Length == 0) return;
            var clip = entry.clips[Random.Range(0, entry.clips.Length)];
            if (clip == null) return;

            var source = sfxSources[nextVoice];
            nextVoice = (nextVoice + 1) % sfxSources.Length;
            source.pitch = pitch * (1f + Random.Range(-entry.pitchVariance, entry.pitchVariance));
            source.PlayOneShot(clip, entry.volume);
        }

        // ---------- Titreşim ----------

        public static void Vibrate() => Instance?.DoVibrate();

        void DoVibrate()
        {
            if (!PlayerProgress.VibrationOn || Time.unscaledTime - lastVibration < MinVibrationInterval) return;
            lastVibration = Time.unscaledTime;
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }
    }
}
