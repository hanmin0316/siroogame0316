using System.Collections.Generic;
using IdleGacha.Content;
using UnityEngine;

namespace IdleGacha.Core
{
    /// <summary>
    /// 배경음악. 지금 도는 전투 컨텐츠에 맞춰 곡을 골라 부드럽게 바꿔 틀어요.
    ///   기본 사냥        → Audio/BGM/hunt
    ///   요일·주말 던전   → Audio/BGM/dungeon
    ///   레이드(심연의 군주) → Audio/BGM/raid
    /// 곡 파일은 Assets/Resources/Audio/BGM 에 있고, Art_Source/Audio/make_bgm.py 로 다시 만들 수 있어요.
    /// 배경음·효과음 크기는 설정 화면에서 따로 조절하고, 저장돼서 껐다 켜도 유지돼요 (0 = 꺼짐).
    ///
    /// 효과음도 여기서 틀어요: AudioManager.Sfx("hit"). 파일은 Assets/Resources/Audio/SFX 에 있고
    /// Art_Source/Audio/make_sfx.py 로 다시 만들 수 있어요. 스킬 효과음은 스킬 id 와 같은 이름이에요 (예: knight_skill1).
    /// 같은 소리가 한꺼번에 몰리면 시끄러워서, 같은 소리는 짧은 간격 안에 한 번만, 동시에 몇 개까지만 나게 해요.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        const string HuntTrack = "hunt";
        const string DungeonTrack = "dungeon";
        const string RaidTrack = "raid";
        const float FadeTime = 1.2f;

        /// <summary>음악 기본 크기 (0~1). 설정 화면의 배경음 크기(0~1)가 여기에 곱해져요.</summary>
        public float musicVolume = 0.55f;

        GameManager game;
        AudioSource[] sources;
        int active;      // 지금 들리는 쪽 (0 또는 1)
        float fade = 1f; // 0 → 1 로 가며 이전 곡에서 새 곡으로 넘어가요
        string current;

        /// <summary>효과음 기본 크기 (0~1). 설정 화면의 효과음 크기(0~1)가 여기에 곱해져요.</summary>
        public float sfxVolume = 0.8f;
        const int SfxVoices = 10;          // 동시에 날 수 있는 효과음 수
        const float SameSfxGap = 0.05f;    // 같은 효과음 사이 최소 간격 (초)

        AudioSource[] sfxSources;
        int nextSfx;
        readonly Dictionary<string, AudioClip> sfxClips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> sfxLastPlayed = new Dictionary<string, float>();

        static AudioManager instance;

        /// <summary>설정 화면의 배경음 크기 (0~1).</summary>
        public float MusicLevel => game == null ? 1f : game.Save.bgmVolume;
        /// <summary>설정 화면의 효과음 크기 (0~1).</summary>
        public float SfxLevel => game == null ? 1f : game.Save.sfxVolume;
        public bool IsMusicOn => MusicLevel > 0.001f;
        public bool IsSfxOn => SfxLevel > 0.001f;

        public void Init(GameManager owner)
        {
            game = owner;
            if (FindAnyObjectByType<AudioListener>() == null)
            {
                var cam = Camera.main;
                (cam != null ? cam.gameObject : gameObject).AddComponent<AudioListener>();
            }

            sources = new AudioSource[2];
            for (int i = 0; i < 2; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.loop = true;
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                src.volume = 0f;
                sources[i] = src;
            }

            sfxSources = new AudioSource[SfxVoices];
            for (int i = 0; i < SfxVoices; i++)
            {
                var src = gameObject.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 0f;
                sfxSources[i] = src;
            }
            instance = this;

            game.Battle.WaveStarted += OnWaveStarted;
            Play(HuntTrack);
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
            if (game != null && game.Battle != null) game.Battle.WaveStarted -= OnWaveStarted;
        }

        void OnWaveStarted(string title, int wave, int waveCount, bool boss)
        {
            Play(TrackFor(game.Battle.Content));
        }

        static string TrackFor(IBattleContent content)
        {
            if (content is RaidContent) return RaidTrack;
            if (content is DailyDungeonContent || content is WeekendDungeonContent) return DungeonTrack;
            return HuntTrack;
        }

        /// <summary>곡 이름(Resources/Audio/BGM 아래 파일 이름)으로 틀어요. 이미 그 곡이면 그대로 둬요.</summary>
        public void Play(string track)
        {
            if (track == current) return;
            var clip = Resources.Load<AudioClip>("Audio/BGM/" + track);
            if (clip == null)
            {
                Debug.LogWarning("[AudioManager] 배경음악 파일이 없어요: Resources/Audio/BGM/" + track);
                return;
            }
            current = track;

            // 반대쪽 소스에서 새 곡을 시작하고, 서로 크기를 바꿔 가며 넘어가요 (크로스페이드)
            active = 1 - active;
            var next = sources[active];
            next.clip = clip;
            next.time = 0f;
            next.volume = 0f;
            next.Play();
            fade = 0f;
        }

        /// <summary>
        /// 배경음 크기 (0~1). 슬라이더를 끄는 동안은 저장하지 않고, 손을 뗄 때(설정 창을 닫을 때) save 로 저장해요.
        /// </summary>
        public void SetMusicLevel(float level, bool save = false)
        {
            game.Save.bgmVolume = Mathf.Clamp01(level);
            if (save) game.SaveNow();
        }

        /// <summary>효과음 크기 (0~1).</summary>
        public void SetSfxLevel(float level, bool save = false)
        {
            game.Save.sfxVolume = Mathf.Clamp01(level);
            if (save) game.SaveNow();
        }

        /// <summary>
        /// 효과음 한 번 틀기. name 은 Resources/Audio/SFX 아래 파일 이름.
        /// volume 은 0~1 (기본 크기에 곱해져요), pitchJitter 는 소리를 조금씩 다르게 들리게 하는 높낮이 흔들림.
        /// 파일이 없으면 조용히 넘어가요.
        /// </summary>
        public static void Sfx(string name, float volume = 1f, float pitchJitter = 0.05f)
        {
            if (instance != null) instance.PlaySfx(name, volume, pitchJitter);
        }

        public void PlaySfx(string name, float volume = 1f, float pitchJitter = 0.05f)
        {
            if (!IsSfxOn || sfxSources == null || string.IsNullOrEmpty(name)) return;
            float now = Time.unscaledTime;
            if (sfxLastPlayed.TryGetValue(name, out float last) && now - last < SameSfxGap) return;

            if (!sfxClips.TryGetValue(name, out var clip))
            {
                clip = Resources.Load<AudioClip>("Audio/SFX/" + name);
                sfxClips[name] = clip; // 없는 것도 기억해서 매번 찾지 않아요
            }
            if (clip == null) return;
            sfxLastPlayed[name] = now;

            // 비어 있는 소스를 먼저 쓰고, 다 차 있으면 가장 오래된 것부터 끊고 써요
            AudioSource src = null;
            for (int i = 0; i < sfxSources.Length; i++)
            {
                var s = sfxSources[(nextSfx + i) % sfxSources.Length];
                if (!s.isPlaying) { src = s; break; }
            }
            if (src == null) src = sfxSources[nextSfx];
            nextSfx = (System.Array.IndexOf(sfxSources, src) + 1) % sfxSources.Length;

            src.Stop();
            src.clip = clip;
            src.volume = sfxVolume * SfxLevel * Mathf.Clamp01(volume);
            src.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            src.Play();
        }

        void Update()
        {
            if (sources == null) return;
            // 배속(Time.timeScale)과 상관없이 실제 시간으로 넘어가요
            if (fade < 1f) fade = Mathf.Min(1f, fade + Time.unscaledDeltaTime / FadeTime);

            float master = musicVolume * MusicLevel;
            var next = sources[active];
            var prev = sources[1 - active];
            next.volume = master * fade;
            prev.volume = master * (1f - fade);
            if (fade >= 1f && prev.isPlaying) prev.Stop();
        }
    }
}
