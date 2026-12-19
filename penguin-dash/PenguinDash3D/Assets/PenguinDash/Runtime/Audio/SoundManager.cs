using System.Runtime.InteropServices;
using UnityEngine;

namespace PenguinDash.Audio
{
    public enum BgmTrack { None, Main, Fever }

    /// <summary>
    /// docs/sound-guide.md §1을 Unity 오디오로 옮긴 사운드 매니저.
    ///
    /// SFX: 코드 합성이 기본. Resources/Audio/SFX/&lt;sfx_id&gt;(.wav 권장)가 있으면 그 파일을 우선 재생(드롭인).
    /// BGM: Resources/Audio/BGM/bgm_penguin_main, bgm_penguin_fever 루프, 전환 시 0.35초 크로스페이드.
    ///      파일이 없으면 가이드대로 무음. 단 <see cref="SynthBgmFallback"/>이 켜져 있으면 임시 합성 루프를 씁니다.
    /// 설정: BGM / SFX ON·OFF 개별 저장(PlayerPrefs). 햅틱 ON·OFF는 Feedback.Haptics.
    /// iOS: 오디오 세션을 Ambient + MixWithOthers로 맞춰 무음 스위치를 존중하고 다른 앱 음악을 끊지 않습니다.
    ///
    /// 참고: Unity는 .m4a를 가져오지 못합니다. BGM은 .ogg/.mp3/.wav로 넣으면 Unity가 iOS용으로 다시 압축합니다.
    /// </summary>
    // 정적 캐시·설정은 앱 수명 동안 유지(도메인 리로드 시 초기화됨)
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class SoundManager
    {
        const string PrefBgm = "pd.bgm";
        const string PrefSfx = "pd.sfx";
        public const float CrossfadeSeconds = 0.35f;
        const float BgmVolume = 0.45f;
        const float JellyResetSeconds = 0.8f;

        /// <summary>BGM 파일이 아직 없을 때 임시 합성 루프를 틀지 여부. 가이드 원칙(무음)으로 돌리려면 false.</summary>
        public static bool SynthBgmFallback = true;

        private readonly AudioSource[] _bgm = new AudioSource[2]; // 크로스페이드용 2채널
        private readonly AudioSource[] _sfx = new AudioSource[6];
        private readonly AudioClip[] _sfxClips;
        private readonly bool[] _sfxIsFile;
        private readonly AudioClip[] _jellyNotes;
        private AudioClip _bgmMain, _bgmFever;
        private int _bgmFront;
        private float _fadeT = 1f;
        private float _duck = 1f;
        private BgmTrack _track = BgmTrack.None;
        private int _nextSfx;
        private int _jellyStep;
        private float _lastJelly = -10f;

        public bool BgmOn { get; private set; }
        public bool SfxOn { get; private set; }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void PD_SetAmbientAudioSession();
#endif

        /// <summary>iOS 오디오 세션을 Ambient + MixWithOthers로. 시작할 때와 앱 복귀할 때 부릅니다.</summary>
        public static void ApplyAmbientSession()
        {
#if UNITY_IOS && !UNITY_EDITOR
            PD_SetAmbientAudioSession();
#endif
        }

        public SoundManager(GameObject host)
        {
            ApplyAmbientSession();
            BgmOn = PlayerPrefs.GetInt(PrefBgm, 1) == 1;
            SfxOn = PlayerPrefs.GetInt(PrefSfx, 1) == 1;

            for (int i = 0; i < _bgm.Length; i++)
            {
                var s = host.AddComponent<AudioSource>();
                s.loop = true;
                s.playOnAwake = false;
                s.volume = 0f;
                s.ignoreListenerPause = false;
                _bgm[i] = s;
            }
            for (int i = 0; i < _sfx.Length; i++)
            {
                _sfx[i] = host.AddComponent<AudioSource>();
                _sfx[i].playOnAwake = false;
            }

            // SFX: 드롭인 파일 우선, 없으면 합성
            int count = System.Enum.GetValues(typeof(Sfx)).Length;
            _sfxClips = new AudioClip[count];
            _sfxIsFile = new bool[count];
            for (int i = 0; i < count; i++)
            {
                var id = (Sfx)i;
                var file = Resources.Load<AudioClip>("Audio/SFX/" + SfxSynth.FileId(id));
                _sfxIsFile[i] = file != null;
                _sfxClips[i] = file != null ? file : SfxSynth.Make(id);
            }
            _jellyNotes = new AudioClip[SfxSynth.JellyScale.Length];
            for (int i = 0; i < _jellyNotes.Length; i++) _jellyNotes[i] = SfxSynth.JellyNote(i);

            _bgmMain = Resources.Load<AudioClip>("Audio/BGM/bgm_penguin_main");
            _bgmFever = Resources.Load<AudioClip>("Audio/BGM/bgm_penguin_fever");
            if (SynthBgmFallback)
            {
                if (_bgmMain == null) _bgmMain = SfxSynth.SynthBgm(false);
                if (_bgmFever == null) _bgmFever = SfxSynth.SynthBgm(true);
            }
        }

        // ── 설정 ────────────────────────────────────────────────────

        public void SetBgm(bool on)
        {
            BgmOn = on;
            PlayerPrefs.SetInt(PrefBgm, on ? 1 : 0);
            if (!on) { foreach (var s in _bgm) s.Stop(); }
            else { var t = _track; _track = BgmTrack.None; PlayBgm(t); }
        }

        public void SetSfx(bool on)
        {
            SfxOn = on;
            PlayerPrefs.SetInt(PrefSfx, on ? 1 : 0);
        }

        // ── BGM ─────────────────────────────────────────────────────

        /// <summary>트랙 전환. 이미 재생 중인 트랙이면 아무것도 하지 않습니다.</summary>
        public void PlayBgm(BgmTrack track)
        {
            if (track == _track) return;
            _track = track;
            if (!BgmOn) return;
            var clip = track == BgmTrack.Main ? _bgmMain : track == BgmTrack.Fever ? _bgmFever : null;

            // 뒤 채널에 새 곡을 걸고 0.35초 동안 앞/뒤를 맞바꿈. 곡이 없으면(파일 없음) 페이드 아웃만 → 무음 폴백.
            _bgmFront ^= 1;
            var incoming = _bgm[_bgmFront];
            incoming.Stop();
            incoming.clip = clip;
            incoming.volume = 0f;
            if (clip != null) incoming.Play();
            _fadeT = 0f;
        }

        /// <summary>게임오버·일시정지 때 BGM을 낮춥니다.</summary>
        public void Duck(bool ducked) => _duck = ducked ? 0.35f : 1f;

        /// <summary>앱 백그라운드 전환 시 BGM 일시정지, 복귀 시 재개 (sound-guide §1.2).</summary>
        public void OnAppPause(bool paused)
        {
            foreach (var s in _bgm)
            {
                if (paused) s.Pause();
                else s.UnPause();
            }
            if (!paused) ApplyAmbientSession(); // 전화·알람 등 중단 후 세션이 바뀌어 있을 수 있음
        }

        /// <summary>매 프레임 호출: 크로스페이드와 덕킹.</summary>
        public void Tick(float dt)
        {
            if (_fadeT < 1f) _fadeT = Mathf.Min(1f, _fadeT + dt / CrossfadeSeconds);
            float target = BgmVolume * _duck;
            var front = _bgm[_bgmFront];
            var back = _bgm[_bgmFront ^ 1];
            front.volume = front.clip != null ? target * _fadeT : 0f;
            back.volume = target * (1f - _fadeT);
            if (_fadeT >= 1f && back.isPlaying) back.Stop();
        }

        // ── SFX ─────────────────────────────────────────────────────

        public void Play(Sfx id, float volume = 1f, float pitchJitter = 0.03f)
        {
            if (!SfxOn) return;
            PlayClip(_sfxClips[(int)id], volume, 1f + Random.Range(-pitchJitter, pitchJitter));
        }

        /// <summary>젤리 펜타토닉 상승 C5→D5→E5→G5→A5→C6 루프, 0.8초 미섭취 시 C5로 리셋.</summary>
        public void PlayJelly(float now)
        {
            if (now - _lastJelly > JellyResetSeconds) _jellyStep = 0;
            _lastJelly = now;
            int step = _jellyStep % SfxSynth.JellyScale.Length;
            _jellyStep++;
            if (!SfxOn) return;

            int i = (int)Sfx.JellyCollect;
            if (_sfxIsFile[i])
            {
                // 드롭인 파일은 C5 기준으로 녹음했다고 보고 음높이를 올려 같은 음계를 냄
                float semis = SfxSynth.JellyScale[step] - SfxSynth.JellyScale[0];
                PlayClip(_sfxClips[i], 0.8f, Mathf.Pow(2f, semis / 12f));
            }
            else PlayClip(_jellyNotes[step], 0.8f, 1f);
        }

        private void PlayClip(AudioClip clip, float volume, float pitch)
        {
            var s = _sfx[_nextSfx];
            _nextSfx = (_nextSfx + 1) % _sfx.Length;
            s.pitch = pitch;
            s.PlayOneShot(clip, volume);
        }
    }
}
