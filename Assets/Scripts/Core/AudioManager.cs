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
    /// 음악 켜기/끄기는 저장돼서 껐다 켜도 유지돼요.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        const string HuntTrack = "hunt";
        const string DungeonTrack = "dungeon";
        const string RaidTrack = "raid";
        const float FadeTime = 1.2f;

        /// <summary>음악 기본 크기 (0~1). 효과음이 생기면 그보다 조금 작게 두면 좋아요.</summary>
        public float musicVolume = 0.55f;

        GameManager game;
        AudioSource[] sources;
        int active;      // 지금 들리는 쪽 (0 또는 1)
        float fade = 1f; // 0 → 1 로 가며 이전 곡에서 새 곡으로 넘어가요
        string current;

        public bool IsMusicOn => game == null || !game.Save.musicMuted;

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

            game.Battle.WaveStarted += OnWaveStarted;
            Play(HuntTrack);
        }

        void OnDestroy()
        {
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

        /// <summary>음악 켜기/끄기 (저장돼요).</summary>
        public void SetMusicOn(bool on)
        {
            game.Save.musicMuted = !on;
            game.SaveNow();
            game.NotifyChanged();
        }

        void Update()
        {
            if (sources == null) return;
            // 배속(Time.timeScale)과 상관없이 실제 시간으로 넘어가요
            if (fade < 1f) fade = Mathf.Min(1f, fade + Time.unscaledDeltaTime / FadeTime);

            float master = IsMusicOn ? musicVolume : 0f;
            var next = sources[active];
            var prev = sources[1 - active];
            next.volume = master * fade;
            prev.volume = master * (1f - fade);
            if (fade >= 1f && prev.isPlaying) prev.Stop();
        }
    }
}
