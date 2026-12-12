using UnityEngine;
using UnityEngine.Audio;

namespace SecondLife.Managers
{
    /// <summary>
    /// Persistent music player + UI sound player. Volumes are written to the AudioMixer
    /// (exposed parameters "MusicVolume" / "SFXVolume") and to PlayerPrefs.
    /// Swap the music/click clips on Assets/Resources/Managers.prefab.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public const string MusicParam = "MusicVolume";
        public const string SfxParam = "SFXVolume";
        private const string MusicPrefKey = "Settings.MusicVolume";
        private const string SfxPrefKey = "Settings.SFXVolume";
        private const float DefaultVolume = 0.8f;

        public static AudioManager Instance { get; private set; }

        [SerializeField] private AudioMixer mixer;
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;

        [Header("Clips (drop your own audio here)")]
        [SerializeField] private AudioClip musicClip;
        [SerializeField] private AudioClip uiClickClip;

        /// <summary>Linear 0..1 slider values.</summary>
        public float MusicVolume { get; private set; } = DefaultVolume;
        public float SfxVolume { get; private set; } = DefaultVolume;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            MusicVolume = PlayerPrefs.GetFloat(MusicPrefKey, DefaultVolume);
            SfxVolume = PlayerPrefs.GetFloat(SfxPrefKey, DefaultVolume);
        }

        private void Start()
        {
            // AudioMixer.SetFloat is ignored in Awake, so the saved volumes are applied here.
            ApplyVolume(MusicParam, MusicVolume, musicSource);
            ApplyVolume(SfxParam, SfxVolume, sfxSource);

            if (musicSource != null && musicClip != null)
            {
                musicSource.clip = musicClip;
                musicSource.loop = true;
                musicSource.Play();
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void SetMusicVolume(float value)
        {
            MusicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MusicPrefKey, MusicVolume);
            ApplyVolume(MusicParam, MusicVolume, musicSource);
        }

        public void SetSfxVolume(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(SfxPrefKey, SfxVolume);
            ApplyVolume(SfxParam, SfxVolume, sfxSource);
        }

        /// <summary>Writes PlayerPrefs to disk (called when the settings panel closes).</summary>
        public void SaveSettings() => PlayerPrefs.Save();

        public void PlayUIClick() => PlaySfx(uiClickClip);

        public void PlaySfx(AudioClip clip)
        {
            if (clip != null && sfxSource != null) sfxSource.PlayOneShot(clip);
        }

        private void ApplyVolume(string param, float linear, AudioSource fallbackSource)
        {
            if (mixer != null && mixer.SetFloat(param, LinearToDecibels(linear)))
                return;

            // No mixer / parameter not exposed: fall back to the source volume so sliders still work.
            if (fallbackSource != null) fallbackSource.volume = linear;
        }

        private static float LinearToDecibels(float linear) =>
            linear <= 0.0001f ? -80f : Mathf.Log10(linear) * 20f;
    }
}
