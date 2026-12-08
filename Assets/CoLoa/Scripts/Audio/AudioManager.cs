using System.Collections.Generic;
using CoLoa.Online;
using UnityEngine;

namespace CoLoa
{
    public enum Sfx { Arrow, Bolt, Catapult, Impact, Drum, Hit, EnemyDie, Coin, Build, Sell, CastleHit, Click, Error, Horn, Win, Lose }

    /// <summary>
    /// Quản lý âm thanh: nhạc nền, âm môi trường và hiệu ứng (pool AudioSource).
    /// Âm lượng nhạc / hiệu ứng là lớp "gain" tĩnh, lưu trong bảng settings của SQLite.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        readonly Dictionary<Sfx, AudioClip> clips = new();
        readonly Dictionary<Sfx, float> lastPlayed = new();
        readonly List<AudioSource> pool = new();
        AudioSource music, ambience;
        float musicVol = 0.6f, sfxVol = 0.8f;

        public float MusicVolume
        {
            get => musicVol;
            set { musicVol = Mathf.Clamp01(value); if (GameServices.Instance) GameServices.Instance.MusicVolume = musicVol; ApplyVolumes(); }
        }

        public float SfxVolume
        {
            get => sfxVol;
            set { sfxVol = Mathf.Clamp01(value); if (GameServices.Instance) GameServices.Instance.SfxVolume = sfxVol; ApplyVolumes(); }
        }

        public static AudioManager Ensure()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("[Audio]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<AudioManager>();
            Instance.Init();
            return Instance;
        }

        void Init()
        {
            clips[Sfx.Arrow] = SoundSynth.Arrow();
            clips[Sfx.Bolt] = SoundSynth.Bolt();
            clips[Sfx.Catapult] = SoundSynth.Catapult();
            clips[Sfx.Impact] = SoundSynth.Impact();
            clips[Sfx.Drum] = SoundSynth.Drum();
            clips[Sfx.Hit] = SoundSynth.Hit();
            clips[Sfx.EnemyDie] = SoundSynth.EnemyDie();
            clips[Sfx.Coin] = SoundSynth.Coin();
            clips[Sfx.Build] = SoundSynth.Build();
            clips[Sfx.Sell] = SoundSynth.Sell();
            clips[Sfx.CastleHit] = SoundSynth.CastleHit();
            clips[Sfx.Click] = SoundSynth.Click();
            clips[Sfx.Error] = SoundSynth.Error();
            clips[Sfx.Horn] = SoundSynth.Horn();
            clips[Sfx.Win] = SoundSynth.Sting(true);
            clips[Sfx.Lose] = SoundSynth.Sting(false);

            music = gameObject.AddComponent<AudioSource>();
            music.clip = SoundSynth.Music();
            music.loop = true;
            music.playOnAwake = false;
            ambience = gameObject.AddComponent<AudioSource>();
            ambience.clip = SoundSynth.Ambience();
            ambience.loop = true;

            if (GameServices.Instance)
            {
                musicVol = GameServices.Instance.MusicVolume;
                sfxVol = GameServices.Instance.SfxVolume;
            }
            ApplyVolumes();
            music.Play();
            ambience.Play();
        }

        void ApplyVolumes()
        {
            if (music) music.volume = 0.55f * musicVol * duck;
            if (ambience) ambience.volume = 0.25f * sfxVol;
        }

        float duck = 1f;
        /// <summary>Giảm âm lượng nhạc (khi tạm dừng).</summary>
        public void SetDuck(bool on) { duck = on ? 0.5f : 1f; ApplyVolumes(); }

        /// <summary>Phát hiệu ứng. Giới hạn tần suất cùng một âm để không bị ồn khi nhiều trụ cùng bắn.</summary>
        public void Play(Sfx sfx, float volume = 1f, float pitchJitter = 0.08f, float minInterval = 0.04f)
        {
            if (!clips.TryGetValue(sfx, out var clip)) return;
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(sfx, out var last) && now - last < minInterval) return;
            lastPlayed[sfx] = now;

            AudioSource src = null;
            foreach (var s in pool) if (!s.isPlaying) { src = s; break; }
            if (src == null)
            {
                if (pool.Count >= 24) return;
                src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                pool.Add(src);
            }
            src.clip = clip;
            src.volume = volume * sfxVol;
            src.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            src.Play();
        }

        public static void PlayStatic(Sfx sfx, float volume = 1f, float pitchJitter = 0.08f, float minInterval = 0.04f)
        {
            if (Instance) Instance.Play(sfx, volume, pitchJitter, minInterval);
        }
    }
}
