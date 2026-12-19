using System;
using System.Runtime.InteropServices;
using UnityEngine;

namespace DeepCast.Audio
{
    public enum Sfx
    {
        CastWhoosh, CastPerfect, CastGood, Splash, Nibble, Plop, Strike, StrikeMiss,
        LineSnap, JumpSplash, SharkDrone, Tap, Reveal, Stamp, Coin, Gull, NetScoop, Ui, Count,
    }

    /// <summary>
    /// docs/sound-guide.md §1 기준 사운드: 효과음은 코드 합성이 기본이고 Resources/Audio/SFX/&lt;id&gt;.wav가 있으면 그 파일을 우선(드롭인).
    /// 환경음(파도·밤 도시)은 합성 루프, 릴 감는 소리는 감는 동안만 루프. BGM은 Resources/Audio/BGM/bgm_deepcast_main 이
    /// 있을 때만 재생(없으면 가이드대로 무음). iOS 오디오 세션은 Ambient + MixWithOthers.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class Sound
    {
        const string PrefBgm = "dc.bgm", PrefSfx = "dc.sfx";
        const int Rate = 44100;

        private readonly AudioClip[] _clips = new AudioClip[(int)Sfx.Count];
        private readonly AudioSource[] _voices = new AudioSource[8];
        private readonly AudioSource _ambience, _reel, _bgm;
        private AudioClip _wavesDay, _cityNight;
        private int _next;
        private float _reelLevel;

        public bool BgmOn { get; private set; }
        public bool SfxOn { get; private set; }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void DC_SetAmbientAudioSession();
#endif
        public static void ApplyAmbientSession()
        {
#if UNITY_IOS && !UNITY_EDITOR
            DC_SetAmbientAudioSession();
#endif
        }

        public Sound(GameObject host)
        {
            ApplyAmbientSession();
            BgmOn = PlayerPrefs.GetInt(PrefBgm, 1) == 1;
            SfxOn = PlayerPrefs.GetInt(PrefSfx, 1) == 1;
            for (int i = 0; i < _voices.Length; i++) { _voices[i] = host.AddComponent<AudioSource>(); _voices[i].playOnAwake = false; }
            _ambience = host.AddComponent<AudioSource>(); _ambience.loop = true; _ambience.playOnAwake = false; _ambience.volume = 0.5f;
            _reel = host.AddComponent<AudioSource>(); _reel.loop = true; _reel.playOnAwake = false; _reel.volume = 0;
            _bgm = host.AddComponent<AudioSource>(); _bgm.loop = true; _bgm.playOnAwake = false; _bgm.volume = 0.35f;

            for (int i = 0; i < (int)Sfx.Count; i++)
            {
                var file = Resources.Load<AudioClip>("Audio/SFX/sfx_" + ((Sfx)i).ToString().ToLowerInvariant());
                _clips[i] = file != null ? file : Synth((Sfx)i);
            }
            _reel.clip = MakeClip("reel", 0.5f, (t, i) => Click(t, 1 / 28f) * 0.5f + Noise(i) * 0.02f);
            _wavesDay = MakeClip("waves", 8f, (t, i) =>
            {
                float swell = 0.55f + 0.45f * Mathf.Sin(t * Mathf.PI * 2 / 8f) * Mathf.Sin(t * Mathf.PI * 2 / 4f + 1);
                return Brown(i) * 0.9f * swell + Noise(i) * 0.03f * swell * swell;
            });
            _cityNight = MakeClip("city", 8f, (t, i) => Brown(i) * 0.55f + Mathf.Sin(t * 2 * Mathf.PI * 55) * 0.04f + Noise(i) * 0.012f);
            var bgm = Resources.Load<AudioClip>("Audio/BGM/bgm_deepcast_main");
            if (bgm != null) _bgm.clip = bgm;
        }

        public void SetAmbience(bool night)
        {
            _ambience.clip = night ? _cityNight : _wavesDay;
            _ambience.volume = night ? 0.4f : 0.55f;
            if (SfxOn && !_ambience.isPlaying) _ambience.Play();
            if (SfxOn && _bgm.clip != null && BgmOn && !_bgm.isPlaying) _bgm.Play();
        }

        public void Play(Sfx id, float volume = 1, float pitch = 1)
        {
            if (!SfxOn) return;
            var v = _voices[_next];
            _next = (_next + 1) % _voices.Length;
            v.pitch = pitch;
            v.PlayOneShot(_clips[(int)id], volume);
        }

        /// <summary>파이트 중 릴 소리: level 0..1 (감는 속도)</summary>
        public void Reel(float level, float dt)
        {
            _reelLevel = Mathf.MoveTowards(_reelLevel, SfxOn ? level : 0, dt * 6);
            _reel.volume = _reelLevel * 0.55f;
            _reel.pitch = 0.8f + _reelLevel * 0.5f;
            if (_reelLevel > 0.01f && !_reel.isPlaying) _reel.Play();
            else if (_reelLevel <= 0.01f && _reel.isPlaying) _reel.Stop();
        }

        public void ToggleSfx()
        {
            SfxOn = !SfxOn;
            PlayerPrefs.SetInt(PrefSfx, SfxOn ? 1 : 0);
            if (!SfxOn) { _ambience.Stop(); _reel.Stop(); } else _ambience.Play();
        }

        public void ToggleBgm()
        {
            BgmOn = !BgmOn;
            PlayerPrefs.SetInt(PrefBgm, BgmOn ? 1 : 0);
            if (!BgmOn) _bgm.Stop(); else if (_bgm.clip != null) _bgm.Play();
        }

        public void Pause(bool paused)
        {
            if (paused) { _bgm.Pause(); _ambience.Pause(); }
            else { if (BgmOn && _bgm.clip != null) _bgm.UnPause(); if (SfxOn) _ambience.UnPause(); }
        }

        // ── 합성 ──

        private static uint _seed = 1234567;
        private static float Noise(int i) { _seed = _seed * 1664525u + 1013904223u; return ((_seed >> 9) / 8388608f) * 2 - 1; }
        private static float _brown;
        private static float Brown(int i) { _brown = Mathf.Clamp(_brown + Noise(i) * 0.04f, -1, 1); _brown *= 0.998f; return _brown * 3f; }
        private static float Env(float t, float attack, float decay) => t < attack ? t / attack : Mathf.Exp(-(t - attack) / decay);
        private static float Click(float t, float period) { float p = t % period; return p < 0.004f ? (1 - p / 0.004f) * (Noise(0) * 0.6f + 0.4f) : 0; }

        private static AudioClip MakeClip(string name, float seconds, Func<float, int, float> f)
        {
            int n = (int)(seconds * Rate);
            var data = new float[n];
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float v = f(i / (float)Rate, i);
                lp += (v - lp) * 0.6f;
                data[i] = Mathf.Clamp(lp, -1, 1);
            }
            // 루프 이음새를 부드럽게
            int fade = Mathf.Min(n / 8, 2000);
            for (int i = 0; i < fade; i++) { float k = i / (float)fade; data[i] *= k; data[n - 1 - i] *= k; }
            var clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip Synth(Sfx id)
        {
            float lpState = 0;
            float Lp(float x, float k) { lpState += (x - lpState) * k; return lpState; }
            switch (id)
            {
                case Sfx.CastWhoosh: return MakeClip("whoosh", 0.45f, (t, i) => Lp(Noise(i), 0.05f + t * 0.5f) * Env(t, 0.12f, 0.12f) * 1.6f);
                case Sfx.CastPerfect: return MakeClip("perfect", 0.8f, (t, i) => (Mathf.Sin(t * 2 * Mathf.PI * 1318.5f) + Mathf.Sin(t * 2 * Mathf.PI * 1975.5f) * 0.6f) * Env(t, 0.005f, 0.25f) * 0.35f
                                                                       + Mathf.Sin(t * 2 * Mathf.PI * 2637f) * Env(t - 0.08f < 0 ? 0 : t - 0.08f, 0.005f, 0.2f) * (t > 0.08f ? 0.25f : 0));
                case Sfx.CastGood: return MakeClip("good", 0.5f, (t, i) => Mathf.Sin(t * 2 * Mathf.PI * 1046.5f) * Env(t, 0.005f, 0.18f) * 0.35f);
                case Sfx.Splash: return MakeClip("splash", 0.6f, (t, i) => Lp(Noise(i), 0.25f) * Env(t, 0.01f, 0.15f) * 1.2f + Mathf.Sin(t * 2 * Mathf.PI * (260 - t * 200)) * Env(t, 0.005f, 0.06f) * 0.3f);
                case Sfx.Nibble: return MakeClip("nibble", 0.12f, (t, i) => (Mathf.Sin(t * 2 * Mathf.PI * 820) * 0.5f + Lp(Noise(i), 0.4f) * 0.3f) * Env(t, 0.002f, 0.025f));
                case Sfx.Plop: return MakeClip("plop", 0.35f, (t, i) => Mathf.Sin(t * 2 * Mathf.PI * (320 - t * 600)) * Env(t, 0.004f, 0.08f) * 0.8f + Lp(Noise(i), 0.2f) * Env(t, 0.004f, 0.05f) * 0.4f);
                case Sfx.Strike: return MakeClip("strike", 0.35f, (t, i) => Lp(Noise(i), 0.3f) * Env(t, 0.02f, 0.08f) * 1.4f + Mathf.Sin(t * 2 * Mathf.PI * 140) * Env(t, 0.003f, 0.05f) * 0.6f);
                case Sfx.StrikeMiss: return MakeClip("miss", 0.4f, (t, i) => Mathf.Sin(t * 2 * Mathf.PI * (420 - t * 500)) * Env(t, 0.005f, 0.12f) * 0.4f);
                case Sfx.LineSnap: return MakeClip("snap", 0.5f, (t, i) => Noise(i) * Env(t, 0.001f, 0.02f) * 1.2f + Mathf.Sin(t * 2 * Mathf.PI * (2400 - t * 4000)) * Env(t, 0.001f, 0.08f) * 0.35f);
                case Sfx.JumpSplash: return MakeClip("jump", 1.0f, (t, i) => Lp(Noise(i), 0.18f + 0.1f * Mathf.Sin(t * 20)) * Env(t, 0.03f, 0.3f) * 1.4f);
                case Sfx.SharkDrone: return MakeClip("shark", 1.4f, (t, i) => (Mathf.Sin(t * 2 * Mathf.PI * 62) + Mathf.Sin(t * 2 * Mathf.PI * 65.5f) * 0.7f) * (0.5f + 0.5f * Mathf.Sin(t * 2 * Mathf.PI * 3)) * Env(t, 0.2f, 0.6f) * 0.6f);
                case Sfx.Tap: return MakeClip("tap", 0.08f, (t, i) => Mathf.Sin(t * 2 * Mathf.PI * 1500) * Env(t, 0.001f, 0.015f) * 0.5f);
                case Sfx.Reveal: return MakeClip("reveal", 1.4f, (t, i) =>
                {
                    float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
                    float s = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        float tt = t - k * 0.11f;
                        if (tt < 0) continue;
                        s += (Mathf.Sin(tt * 2 * Mathf.PI * notes[k]) + 0.3f * Mathf.Sin(tt * 4 * Mathf.PI * notes[k])) * Env(tt, 0.005f, k == 3 ? 0.5f : 0.2f);
                    }
                    return s * 0.22f;
                });
                case Sfx.Stamp: return MakeClip("stamp", 0.35f, (t, i) => Mathf.Sin(t * 2 * Mathf.PI * (110 - t * 120)) * Env(t, 0.002f, 0.06f) + Lp(Noise(i), 0.5f) * Env(t, 0.001f, 0.03f) * 0.5f);
                case Sfx.Coin: return MakeClip("coin", 0.4f, (t, i) => Mathf.Sin(t * 2 * Mathf.PI * (t < 0.07f ? 1318.5f : 1975.5f)) * Env(t, 0.002f, 0.12f) * 0.35f);
                case Sfx.Gull: return MakeClip("gull", 0.5f, (t, i) => Mathf.Sin(t * 2 * Mathf.PI * (1900 - t * 1500 + 60 * Mathf.Sin(t * 70))) * Env(t, 0.02f, 0.12f) * 0.18f);
                case Sfx.NetScoop: return MakeClip("net", 0.6f, (t, i) => Lp(Noise(i), 0.35f) * Env(t, 0.01f, 0.12f) + Mathf.Sin(t * 2 * Mathf.PI * 180) * Env(t, 0.005f, 0.08f) * 0.4f);
                default: return MakeClip("ui", 0.06f, (t, i) => Mathf.Sin(t * 2 * Mathf.PI * 1200) * Env(t, 0.001f, 0.012f) * 0.35f);
            }
        }
    }
}
