using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SortItOut.Interaction
{
    /// <summary>
    /// Centralized persistent 2D audio manager (DontDestroyOnLoad) for BGM and SFX across all scenes.
    /// Automatically loads clips from Assets/Resources/Audio/ and switches BGM smoothly per scene
    /// without needing per-scene GameObject placement (including Level 1).
    /// Respects GameSettingsManager.MasterVolume via AudioListener.volume.
    /// </summary>
    public class GameAudioManager : MonoBehaviour
    {
        public enum MusicTrack
        {
            None,
            MainMenu,
            Gameplay,
            SortingMinigame
        }

        public enum SoundId
        {
            PickupTrash,
            FurnitureOpen,
            FurnitureClose,
            FurnitureTake,
            ThrowInBin,
            BinLidOpen,
            BinLidClose,
            StairsStep,
            DogBark,
            DogBite,
            CarryFull,
            UiClick,
            PauseToggle,
            SortCorrect,
            SortWrong,
            WinFanfare,
            LoseJingle,
            ShopBuy,
            CountdownTick,
            CountdownGo,
            TimeWarning
        }

        public static GameAudioManager Instance { get; private set; }

        private const float BaseMusicVolume = 0.36f;
        private const float PausedMusicVolume = 0.16f;
        private const float BaseSfxVolume = 0.88f;

        private AudioSource musicSource;
        private AudioSource sfxSource;
        private MusicTrack currentTrack = MusicTrack.None;

        private readonly Dictionary<MusicTrack, AudioClip> musicCache = new Dictionary<MusicTrack, AudioClip>();
        private readonly Dictionary<SoundId, AudioClip> sfxCache = new Dictionary<SoundId, AudioClip>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AutoBootstrap()
        {
            EnsureInstance();
        }

        public static GameAudioManager EnsureInstance()
        {
            if (Instance != null) return Instance;

            GameAudioManager existing = FindAnyObjectByType<GameAudioManager>();
            if (existing != null)
            {
                Instance = existing;
                return Instance;
            }

            GameObject go = new GameObject("GameAudioManager");
            Instance = go.AddComponent<GameAudioManager>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            transform.SetParent(null);
            DontDestroyOnLoad(gameObject);

            GameSettingsManager.EnsureLoaded();
            GameSettingsManager.ApplyAudioAndDisplay();

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.spatialBlend = 0f;
            musicSource.ignoreListenerPause = true;
            musicSource.volume = BaseMusicVolume;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
            sfxSource.spatialBlend = 0f;
            sfxSource.ignoreListenerPause = true;
            sfxSource.volume = BaseSfxVolume;

            PreloadKnownClips();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void Start()
        {
            ApplyMusicForScene(SceneManager.GetActiveScene().name);
        }

        private void Update()
        {
            if (musicSource != null)
            {
                float targetVol = PauseMenuController.IsPaused ? PausedMusicVolume : BaseMusicVolume;
                musicSource.volume = Mathf.MoveTowards(musicSource.volume, targetVol, Time.unscaledDeltaTime * 1.6f);
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            GameSettingsManager.EnsureLoaded();
            GameSettingsManager.ApplyAudioAndDisplay();
            ApplyMusicForScene(scene.name);
        }

        public void ApplyMusicForScene(string sceneName)
        {
            MusicTrack targetTrack = ResolveTrackForScene(sceneName);
            PlayMusic(targetTrack);
        }

        private static MusicTrack ResolveTrackForScene(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName)) return MusicTrack.MainMenu;

            string lower = sceneName.Trim().ToLowerInvariant();
            if (lower == "mainmenu" || lower == "levelselect" || lower == "powershop" || lower == "powerupsshop")
            {
                return MusicTrack.MainMenu;
            }

            if (lower == "sortingminigame")
            {
                return MusicTrack.SortingMinigame;
            }

            return MusicTrack.Gameplay;
        }

        public void PlayMusic(MusicTrack track)
        {
            if (track == MusicTrack.None)
            {
                if (musicSource != null && musicSource.isPlaying) musicSource.Stop();
                currentTrack = MusicTrack.None;
                return;
            }

            if (currentTrack == track && musicSource != null && musicSource.isPlaying)
            {
                return;
            }

            AudioClip clip = GetMusicClip(track);
            if (clip == null || musicSource == null) return;

            currentTrack = track;
            if (musicSource.clip != clip)
            {
                musicSource.clip = clip;
            }
            musicSource.Play();
        }

        public static void PlaySfx(SoundId id, float volumeScale = 1f)
        {
            PlaySfx(null, id, volumeScale);
        }

        public static void PlaySfx(AudioClip customClip, SoundId fallbackId, float volumeScale = 1f)
        {
            GameAudioManager mgr = EnsureInstance();
            if (mgr == null || mgr.sfxSource == null) return;

            AudioClip clip = customClip != null ? customClip : mgr.GetSfxClip(fallbackId);
            if (clip == null) return;

            mgr.sfxSource.PlayOneShot(clip, Mathf.Clamp01(volumeScale));
        }

        private AudioClip GetMusicClip(MusicTrack track)
        {
            if (musicCache.TryGetValue(track, out AudioClip cached) && cached != null)
            {
                return cached;
            }

            string path = track switch
            {
                MusicTrack.MainMenu => "Audio/bgm_main_menu",
                MusicTrack.Gameplay => "Audio/bgm_gameplay",
                MusicTrack.SortingMinigame => "Audio/bgm_sorting",
                _ => null
            };

            if (string.IsNullOrEmpty(path)) return null;
            AudioClip loaded = Resources.Load<AudioClip>(path);
            musicCache[track] = loaded;
            return loaded;
        }

        private AudioClip GetSfxClip(SoundId id)
        {
            if (sfxCache.TryGetValue(id, out AudioClip cached) && cached != null)
            {
                return cached;
            }

            string path = id switch
            {
                SoundId.PickupTrash => "Audio/sfx_pickup_trash",
                SoundId.FurnitureOpen => "Audio/sfx_furniture_open",
                SoundId.FurnitureClose => "Audio/sfx_furniture_close",
                SoundId.FurnitureTake => "Audio/sfx_furniture_take",
                SoundId.ThrowInBin => "Audio/sfx_throw_bin",
                SoundId.BinLidOpen => "Audio/sfx_bin_lid_open",
                SoundId.BinLidClose => "Audio/sfx_bin_lid_close",
                SoundId.StairsStep => "Audio/sfx_stairs_step",
                SoundId.DogBark => "Audio/sfx_dog_bark",
                SoundId.DogBite => "Audio/sfx_dog_bite",
                SoundId.CarryFull => "Audio/sfx_carry_full",
                SoundId.UiClick => "Audio/sfx_ui_click",
                SoundId.PauseToggle => "Audio/sfx_pause_toggle",
                SoundId.SortCorrect => "Audio/sfx_sort_correct",
                SoundId.SortWrong => "Audio/sfx_sort_wrong",
                SoundId.WinFanfare => "Audio/sfx_win_fanfare",
                SoundId.LoseJingle => "Audio/sfx_lose_jingle",
                SoundId.ShopBuy => "Audio/sfx_shop_buy",
                SoundId.CountdownTick => "Audio/sfx_countdown_tick",
                SoundId.CountdownGo => "Audio/sfx_countdown_go",
                SoundId.TimeWarning => "Audio/sfx_time_warning",
                _ => null
            };

            if (string.IsNullOrEmpty(path)) return null;
            AudioClip loaded = Resources.Load<AudioClip>(path);
            sfxCache[id] = loaded;
            return loaded;
        }

        private void PreloadKnownClips()
        {
            GetMusicClip(MusicTrack.MainMenu);
            GetMusicClip(MusicTrack.Gameplay);
            GetMusicClip(MusicTrack.SortingMinigame);

            foreach (SoundId id in System.Enum.GetValues(typeof(SoundId)))
            {
                GetSfxClip(id);
            }
        }
    }
}
