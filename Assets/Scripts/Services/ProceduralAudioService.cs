using System.Collections.Generic;
using UnityEngine;

namespace TinyAlchemist.Services
{
    public class ProceduralAudioService : MonoBehaviour
    {
        public static ProceduralAudioService Instance { get; private set; }
        public static float SfxVolume { get; private set; } = 0.48f;
        public static float MusicVolume { get; private set; } = 0.14f;

        private AudioSource _sfxSource;
        private AudioSource _bgmSource;
        public bool IsBgmEnabled { get; private set; } = true;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _sfxSource = gameObject.GetComponent<AudioSource>();
            if (_sfxSource == null)
            {
                _sfxSource = gameObject.AddComponent<AudioSource>();
            }
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;
            _sfxSource.volume = SfxVolume;

            _bgmSource = gameObject.AddComponent<AudioSource>();
            _bgmSource.playOnAwake = false;
            _bgmSource.loop = true;
            _bgmSource.spatialBlend = 0f;
            _bgmSource.volume = MusicVolume;

            GenerateClips();
            if (Application.isPlaying && IsBgmEnabled && _clips.TryGetValue("bgm_lullaby", out var bgm))
            {
                _bgmSource.clip = bgm;
                _bgmSource.Play();
            }
        }

        public static void SetGainVolumes(float sfxVol, float musicVol)
        {
            SfxVolume = Mathf.Clamp01(sfxVol);
            MusicVolume = Mathf.Clamp01(musicVol);
            if (Instance != null)
            {
                if (Instance._sfxSource != null) Instance._sfxSource.volume = SfxVolume;
                if (Instance._bgmSource != null) Instance._bgmSource.volume = MusicVolume;
            }
        }

        public void SetBgmEnabled(bool enabled)
        {
            IsBgmEnabled = enabled;
            if (_bgmSource == null) return;
            if (enabled)
            {
                if (!_bgmSource.isPlaying && _clips.TryGetValue("bgm_lullaby", out var bgm))
                {
                    _bgmSource.clip = bgm;
                    _bgmSource.Play();
                }
            }
            else
            {
                _bgmSource.Stop();
            }
        }

        private void GenerateClips()
        {
            _clips["pop"] = CreateToneClip("pop", 0.12f, new[] { 440f, 660f }, 0.35f);
            _clips["sparkle"] = CreateToneClip("sparkle", 0.28f, new[] { 587.33f, 880f, 1174.66f }, 0.40f);
            _clips["burn"] = CreateToneClip("burn", 0.25f, new[] { 190f, 145f, 110f }, 0.40f);
            _clips["fanfare"] = CreateToneClip("fanfare", 0.50f, new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.45f);
            _clips["coin"] = CreateToneClip("coin", 0.22f, new[] { 987.77f, 1318.51f }, 0.38f);
            _clips["purr"] = CreateToneClip("purr", 0.32f, new[] { 330f, 392f, 493.88f }, 0.35f);
            _clips["click"] = CreateToneClip("click", 0.08f, new[] { 520f, 620f }, 0.25f);
            _clips["clink"] = CreateToneClip("clink", 0.14f, new[] { 1046.50f, 1567.98f }, 0.30f);
            _clips["bgm_lullaby"] = CreateToneClip("bgm_lullaby", 4.8f,
                new[] { 261.63f, 329.63f, 392.00f, 523.25f, 440.00f, 392.00f, 329.63f, 293.66f }, 0.22f);
        }

        private AudioClip CreateToneClip(string clipName, float duration, float[] notes, float amplitude)
        {
            int sampleRate = 22050;
            int totalSamples = Mathf.Max(256, Mathf.RoundToInt(sampleRate * duration));
            float[] samples = new float[totalSamples];

            int noteCount = notes.Length;
            int fadeSamples = Mathf.Min(totalSamples / 4, Mathf.RoundToInt(sampleRate * 0.006f)); // 6ms click-free edge fade
            for (int i = 0; i < totalSamples; i++)
            {
                float t = (float)i / sampleRate;
                float norm = (float)i / totalSamples;
                int noteIdx = Mathf.Min(noteCount - 1, Mathf.FloorToInt(norm * noteCount));
                float freq = notes[noteIdx];

                float env = Mathf.Sin(norm * Mathf.PI); // Smooth macro envelope
                if (i < fadeSamples) env *= (float)i / fadeSamples;
                else if (i > totalSamples - fadeSamples) env *= (float)(totalSamples - i) / fadeSamples;

                float wave = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.30f * Mathf.Sin(4f * Mathf.PI * freq * t);
                samples[i] = Mathf.Clamp(wave * env * amplitude, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(clipName, totalSamples, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public void Play(string soundId, float pitchOverride = -1f)
        {
            if (_sfxSource == null || AudioListener.volume <= 0.001f) return;
            if (_clips.TryGetValue(soundId, out AudioClip clip) && clip != null)
            {
                if (pitchOverride > 0f)
                {
                    _sfxSource.pitch = Mathf.Clamp(pitchOverride, 0.65f, 1.85f);
                }
                else if (soundId == "click" || soundId == "pop" || soundId == "coin" || soundId == "clink")
                {
                    // craft-game-floors game-audio floor: +-7% pitch variation prevents listener fatigue
                    _sfxSource.pitch = Random.Range(0.93f, 1.07f);
                }
                else
                {
                    _sfxSource.pitch = 1f;
                }
                _sfxSource.volume = SfxVolume;
                _sfxSource.PlayOneShot(clip);
            }
        }
    }
}

