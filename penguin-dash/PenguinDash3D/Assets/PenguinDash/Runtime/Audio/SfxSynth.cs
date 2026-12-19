using UnityEngine;

namespace PenguinDash.Audio
{
    /// <summary>docs/sound-guide.md §2.1의 SFX 11종 ID.</summary>
    public enum Sfx
    {
        LaneSwitch, Jump, DoubleJump, Slide, JellyCollect, GoldAnchovy, IceStar, Hit, FeverStart, ObstacleSmash, Checkpoint,
    }

    /// <summary>
    /// SFX 코드 합성 (sound-guide §1.1 기본 레이어). 외부 파일이 없을 때 쓰입니다.
    /// 수치(주파수·길이)는 sound-guide §2.1 표 그대로입니다.
    /// 배경음악 합성(<see cref="SynthBgm"/>)은 BGM 파일이 아직 없을 때의 임시 대체입니다(SoundManager.SynthBgmFallback).
    /// </summary>
    public static class SfxSynth
    {
        public const int Rate = 44100;

        /// <summary>sound-guide 파일 이름(드롭인 경로 Resources/Audio/SFX/&lt;id&gt;).</summary>
        public static string FileId(Sfx s)
        {
            switch (s)
            {
                case Sfx.LaneSwitch: return "sfx_lane_switch";
                case Sfx.Jump: return "sfx_jump";
                case Sfx.DoubleJump: return "sfx_double_jump";
                case Sfx.Slide: return "sfx_slide";
                case Sfx.JellyCollect: return "sfx_jelly_collect";
                case Sfx.GoldAnchovy: return "sfx_gold_anchovy";
                case Sfx.IceStar: return "sfx_ice_star";
                case Sfx.Hit: return "sfx_hit";
                case Sfx.FeverStart: return "sfx_fever_start";
                case Sfx.ObstacleSmash: return "sfx_obstacle_smash";
                default: return "sfx_checkpoint";
            }
        }

        /// <summary>젤리 펜타토닉 상승 C5 D5 E5 G5 A5 C6.</summary>
        public static readonly int[] JellyScale = { 72, 74, 76, 79, 81, 84 };

        public static AudioClip Make(Sfx s)
        {
            switch (s)
            {
                case Sfx.LaneSwitch: return Clip(s, Sweep(0.06f, 260, 340, 0.35f, Wave.Sine));
                case Sfx.Jump: return Clip(s, Sweep(0.12f, 300, 620, 0.4f, Wave.Triangle));
                case Sfx.DoubleJump:
                    return Clip(s, Concat(Sweep(0.06f, 480, 720, 0.35f, Wave.Triangle), Sweep(0.08f, 720, 960, 0.35f, Wave.Triangle)));
                case Sfx.Slide: return Clip(s, Noise(0.22f, 0.45f, 0.12f, true, false));
                case Sfx.JellyCollect: return JellyNote(0);
                case Sfx.GoldAnchovy: return Clip(s, Arp(new[] { 88, 95 }, 0.06f, 0.09f, 0.35f));
                case Sfx.IceStar: return Clip(s, CrystalBell(0.18f, Midi(96), 0.4f));
                case Sfx.Hit: return Clip(s, Mix(Noise(0.08f, 0.5f, 0.5f, false, false), Sweep(0.2f, 180, 60, 0.7f, Wave.Sine)));
                case Sfx.FeverStart: return Clip(s, Arp(new[] { 72, 76, 79, 84 }, 0.05f, 0.3f, 0.3f));
                case Sfx.ObstacleSmash: return Clip(s, Mix(Noise(0.14f, 0.45f, 0.9f, false, true), Sweep(0.1f, 150, 70, 0.5f, Wave.Sine)));
                default: return Clip(s, Arp(new[] { 72, 76, 79, 84 }, 0.12f, 0.24f, 0.3f));
            }
        }

        /// <summary>젤리 음계 n번째 음(0..5). 0.08s 종소리.</summary>
        public static AudioClip JellyNote(int index)
        {
            float f = Midi(JellyScale[index % JellyScale.Length]);
            const float dur = 0.08f;
            const float release = 0.04f; // 끝 딸깍임 방지 꼬리
            int n = (int)((dur + release) * Rate);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Min(1f, t / 0.002f) * Mathf.Exp(-t * 22f);
                if (t > dur) env *= 1f - (t - dur) / release;
                float s = Mathf.Sin(2 * Mathf.PI * f * t) + 0.3f * Mathf.Sin(2 * Mathf.PI * f * 2f * t) * Mathf.Exp(-t * 40f);
                d[i] = s * env * 0.5f;
            }
            var c = AudioClip.Create("sfx_jelly_collect_" + index, n, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        // ── 합성 도구 ───────────────────────────────────────────────

        enum Wave { Sine, Triangle, Square }

        static float Midi(int m) => 440f * Mathf.Pow(2f, (m - 69) / 12f);

        static float Osc(Wave w, float phase)
        {
            float p = phase - Mathf.Floor(phase);
            switch (w)
            {
                case Wave.Triangle: return 4f * Mathf.Abs(p - 0.5f) - 1f;
                case Wave.Square: return p < 0.5f ? 0.6f : -0.6f;
                default: return Mathf.Sin(p * 2f * Mathf.PI);
            }
        }

        static AudioClip Clip(Sfx id, float[] data)
        {
            var c = AudioClip.Create(FileId(id), data.Length, 1, Rate, false);
            c.SetData(data, 0);
            return c;
        }

        static float[] Sweep(float dur, float f0, float f1, float amp, Wave w)
        {
            int n = (int)(dur * Rate);
            var d = new float[n];
            float phase = 0;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                phase += Mathf.Lerp(f0, f1, u * (2 - u)) / Rate;
                float env = Mathf.Min(1f, u * 30f) * (1 - u) * (1 - u);
                d[i] = Osc(w, phase) * env * amp;
            }
            return d;
        }

        /// <param name="lowpass">0..1, 작을수록 어두운 노이즈</param>
        /// <param name="highpass">true면 고역만 남겨 "얼음 깨짐" 질감</param>
        static float[] Noise(float dur, float amp, float lowpass, bool swell, bool highpass)
        {
            int n = (int)(dur * Rate);
            var d = new float[n];
            var rng = new System.Random(1234);
            float lp = 0, prev = 0;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                float white = (float)rng.NextDouble() * 2 - 1;
                lp += (white - lp) * lowpass;
                float s = highpass ? lp - prev : lp;
                prev = lp;
                float env = swell ? Mathf.Sin(u * Mathf.PI) : Mathf.Exp(-u * 6f);
                d[i] = s * env * amp * (highpass ? 2f : 1f);
            }
            return d;
        }

        static float[] CrystalBell(float dur, float f, float amp)
        {
            int n = (int)(dur * Rate);
            var d = new float[n];
            float[] ratios = { 1f, 2.76f, 5.4f, 8.93f }; // 비정수 배음 → 유리·크리스탈 느낌
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float s = 0;
                for (int k = 0; k < ratios.Length; k++) s += Mathf.Sin(2 * Mathf.PI * f * ratios[k] * t) * Mathf.Exp(-t * (10f + k * 12f)) / (k + 1);
                float fade = 1f - Mathf.Clamp01((t - dur * 0.8f) / (dur * 0.2f));
                d[i] = s * Mathf.Min(1f, t / 0.002f) * fade * amp;
            }
            return d;
        }

        static float[] Arp(int[] notes, float step, float noteDur, float amp)
        {
            int n = (int)(((notes.Length - 1) * step + noteDur) * Rate);
            var d = new float[n];
            for (int k = 0; k < notes.Length; k++)
            {
                float f = Midi(notes[k]);
                int start = (int)(k * step * Rate);
                int len = (int)(noteDur * Rate);
                for (int i = 0; i < len && start + i < n; i++)
                {
                    float t = i / (float)Rate;
                    float env = Mathf.Min(1f, t / 0.004f) * Mathf.Exp(-t * 7f) * (1f - i / (float)len);
                    d[start + i] += (Mathf.Sin(2 * Mathf.PI * f * t) + 0.25f * Osc(Wave.Triangle, f * 2 * t)) * env * amp;
                }
            }
            return d;
        }

        static float[] Mix(float[] a, float[] b)
        {
            var d = new float[Mathf.Max(a.Length, b.Length)];
            for (int i = 0; i < a.Length; i++) d[i] += a[i];
            for (int i = 0; i < b.Length; i++) d[i] += b[i];
            return d;
        }

        static float[] Concat(float[] a, float[] b)
        {
            var d = new float[a.Length + b.Length];
            a.CopyTo(d, 0);
            b.CopyTo(d, a.Length);
            return d;
        }

        // ── 임시 합성 BGM (파일이 없을 때만) ─────────────────────────

        /// <summary>132BPM(가이드 일반 주행 템포) 8마디 루프. fever면 152BPM에 한 옥타브 밝게.</summary>
        public static AudioClip SynthBgm(bool fever)
        {
            float bpm = fever ? 152f : 132f;
            const int bars = 8;
            float beat = 60f / bpm;
            int total = (int)(bars * 4 * beat * Rate);
            var d = new float[total];
            int lift = fever ? 12 : 0;

            int[][] chords =
            {
                new[] { 48, 60, 64, 67 }, new[] { 45, 57, 60, 64 }, new[] { 41, 57, 60, 65 }, new[] { 43, 55, 59, 62 },
                new[] { 48, 60, 64, 67 }, new[] { 45, 57, 60, 64 }, new[] { 41, 57, 60, 65 }, new[] { 43, 55, 59, 67 },
            };
            // 자체 작곡 5음계 멜로디 (8분음표 64칸, -1 = 쉼표)
            int[] melody =
            {
                76, -1, 79, 81, 79, -1, 76, 74,   72, -1, 74, 76, -1, 72, 69, -1,
                72, -1, 76, 77, 76, -1, 74, 72,   74, -1, 71, 74, 79, -1, -1, -1,
                76, 79, 81, -1, 84, 81, 79, -1,   81, -1, 79, 76, 74, -1, 72, -1,
                77, -1, 76, 72, 69, -1, 72, 74,   76, -1, 74, -1, 72, -1, -1, -1,
            };

            float eighth = beat / 2;
            for (int bar = 0; bar < bars; bar++)
            {
                var ch = chords[bar];
                float barStart = bar * 4 * beat;
                for (int v = 1; v < 4; v++) AddTone(d, barStart, 4 * beat, Midi(ch[v]), 0.04f, Wave.Sine, 0.25f, 0.6f);
                for (int s = 0; s < 8; s++)
                {
                    float t = barStart + s * eighth;
                    int bassNote = (s % 4 == 2) ? ch[0] + 7 : ch[0];
                    AddTone(d, t, eighth * 0.9f, Midi(bassNote), 0.2f, Wave.Triangle, 0.005f, 6f);
                    if (s % 2 == 1 || fever) AddNoise(d, t, 0.03f, 0.05f, s * 31 + bar); // 하이햇 (썰매 방울 느낌)
                    int m = melody[(bar * 8 + s) % melody.Length];
                    if (m > 0) AddTone(d, t, eighth * 1.6f, Midi(m + lift), 0.085f, Wave.Square, 0.004f, 5f);
                    // 실로폰풍 반짝이 아르페지오 (뒤 4마디, 피버는 항상)
                    if (bar >= 4 || fever)
                    {
                        AddTone(d, t, eighth * 0.5f, Midi(ch[1 + s % 3] + 24), 0.03f, Wave.Sine, 0.002f, 14f);
                        AddTone(d, t + eighth / 2, eighth * 0.5f, Midi(ch[1 + (s + 1) % 3] + 24), 0.025f, Wave.Sine, 0.002f, 14f);
                    }
                }
                for (int b = 0; b < 4; b++)
                {
                    float t = barStart + b * beat;
                    if (b % 2 == 0 || fever) AddKick(d, t);
                    if (b % 2 == 1) AddNoise(d, t, 0.11f, 0.12f, bar * 7 + b);
                }
            }

            float peak = 0.001f;
            for (int i = 0; i < d.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(d[i]));
            float g = 0.85f / peak;
            for (int i = 0; i < d.Length; i++) d[i] *= g;
            var c = AudioClip.Create(fever ? "bgm_synth_fever" : "bgm_synth_main", d.Length, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        /// <summary>루프 끝을 넘는 꼬리는 앞으로 감아 이음새 없이 반복되게 합니다.</summary>
        static void AddTone(float[] d, float start, float dur, float f, float amp, Wave w, float attack, float decay)
        {
            int s0 = (int)(start * Rate);
            int n = (int)((dur + 0.15f) * Rate);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Min(1f, t / attack) * Mathf.Exp(-t * decay);
                if (t > dur) env *= Mathf.Exp(-(t - dur) * 40f);
                d[(s0 + i) % d.Length] += Osc(w, f * t) * env * amp;
            }
        }

        static void AddNoise(float[] d, float start, float dur, float amp, int seed)
        {
            var rng = new System.Random(seed);
            int s0 = (int)(start * Rate);
            int n = (int)(dur * Rate);
            float prev = 0;
            for (int i = 0; i < n; i++)
            {
                float white = (float)rng.NextDouble() * 2 - 1;
                d[(s0 + i) % d.Length] += (white - prev) * Mathf.Exp(-i / (float)n * 5f) * amp;
                prev = white;
            }
        }

        static void AddKick(float[] d, float start)
        {
            int s0 = (int)(start * Rate);
            int n = (int)(0.2f * Rate);
            float phase = 0;
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                phase += Mathf.Lerp(120f, 45f, u) / Rate;
                d[(s0 + i) % d.Length] += Mathf.Sin(phase * 2 * Mathf.PI) * (1 - u) * (1 - u) * 0.45f;
            }
        }
    }
}
