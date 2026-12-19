using System;

namespace DeepCast.Core
{
    public enum FightOutcome { Ongoing, Landed, LineBreak, HookOut, Escaped, SpoolOut }

    public enum FightEventKind
    {
        DashStart, DashEnd, TensionDanger, SlackDanger,
        JumpStart, JumpSuccess, JumpFail,
        SharkWarn, SharkStart, SharkTap, SharkSuccess, SharkFail,
        LineBreak, HookOut, Escaped, SpoolOut, Landed,
    }

    public struct FightEvent
    {
        public FightEventKind Kind;
        public int Dir; // 돌진 방향 -1 왼쪽, +1 오른쪽
        public FightEvent(FightEventKind k, int dir = 0) { Kind = k; Dir = dir; }
    }

    public enum FightEventPhase { None, Jump, SharkWarn, SharkMash }

    /// <summary>장비가 파이트에 주는 값 (DC-14 강화 + DC-11 매듭 버프)</summary>
    public struct Tackle
    {
        public double LineStrength; // 1 = 기본 줄 강도
        public double ReelSpeed;    // m/s
        public static Tackle Basic => new Tackle { LineStrength = 1.0, ReelSpeed = 3.0 };
    }

    /// <summary>
    /// DC-07 파이트 텐션 물리 (순수 로직, 1/120초 고정 스텝).
    /// 꾹 누르기 = 감기(텐션 ↑, 거리 ↓), 떼기 = 풀기(텐션 ↓, 물고기가 줄을 차고 나감).
    /// 텐션 1.0 초과가 <see cref="Config.LineBreakHold"/> 이어지면 줄 끊김, 너무 느슨하면 바늘 빠짐.
    /// 낚싯대를 물고기 반대쪽으로 기울이면 물고기 힘이 줄고 더 빨리 지칩니다.
    /// DC-08 바늘털이·상어 난입도 여기서 처리합니다.
    /// </summary>
    public sealed class FightSim
    {
        // 공개 상태 (HUD·렌더)
        public HookedFish Fish { get; private set; }
        public double Distance { get; private set; }
        public double Stamina { get; private set; } = 1;
        public double Tension { get; private set; }
        public int FishDir { get; private set; }      // 물고기가 째는 방향
        public double FishLateral { get; private set; } // 렌더용 좌우 위치(m)
        public bool Dashing => _dashLeft > 0;
        public double Time { get; private set; }
        public FightOutcome Outcome { get; private set; }
        public FightEventPhase EventPhase { get; private set; }
        public double EventTimeLeft { get; private set; }
        public int SharkTaps { get; private set; }
        public bool Half { get; private set; }
        public bool SharkCleared { get; private set; }
        public double BreakMeter => _overTime / _c.LineBreakHold;   // 0..1 줄 끊김 위험
        public double SlackMeter => _slackTime / SlackLimit;        // 0..1 바늘 빠짐 위험
        public double LineLeft => _c.SpoolLength - Distance;

        public readonly EventQueue<FightEvent> Events = new EventQueue<FightEvent>(16);

        private Config _c;
        private Tackle _tackle;
        private Rng _rng;
        private double _hookHold;
        private double _dashLeft, _turnIn, _wobble, _wobbleIn;
        private double _overTime, _slackTime;
        private bool _dangerSent, _slackSent;
        private bool _sharkPlanned;
        private double _sharkAt;
        private double _releasedFor;
        private int _jumpCount;

        private double SlackLimit => _c.SlackHold * (0.6 + 0.4 * _hookHold);

        public void Start(HookedFish fish, double distance, double hookHold, Tackle tackle, double sharkChance, Config c, ulong seed)
        {
            Fish = fish;
            Distance = distance;
            Stamina = 1;
            Tension = 0.4;
            _c = c;
            _tackle = tackle;
            _rng = new Rng(seed);
            _hookHold = MathX.Clamp01(hookHold);
            FishDir = _rng.Sign();
            FishLateral = 0;
            _dashLeft = 0;
            _turnIn = _rng.Range(1.2, 2.6);
            _wobble = 1; _wobbleIn = 0.3;
            _overTime = _slackTime = 0;
            _dangerSent = _slackSent = false;
            Time = 0;
            Outcome = FightOutcome.Ongoing;
            EventPhase = FightEventPhase.None;
            EventTimeLeft = 0;
            SharkTaps = 0;
            Half = false;
            SharkCleared = false;
            _jumpCount = 0;
            _sharkPlanned = _rng.Chance(sharkChance);
            _sharkAt = _rng.Range(4.0, 9.0);
            Events.Clear();
        }

        /// <summary>물고기의 현재 당기는 힘 (줄 강도 대비, 낚싯대 기울기 반영 전)</summary>
        public double RawPull
        {
            get
            {
                var sp = Fish.Species;
                double p = sp.Power * Fish.PowerScale * (0.35 + 0.65 * Stamina) * (Dashing ? 1.8 : 1.0) * _wobble;
                if (Half) p *= 0.3;
                return p / _tackle.LineStrength;
            }
        }

        /// <param name="reel">꾹 누르는 중</param>
        /// <param name="tilt">낚싯대 기울기 -1(왼쪽)..+1(오른쪽)</param>
        public void Step(double dt, bool reel, double tilt)
        {
            if (Outcome != FightOutcome.Ongoing) return;
            Time += dt;
            var sp = Fish.Species;

            // ── 돌발 이벤트 진행 중 ──
            if (EventPhase == FightEventPhase.SharkWarn || EventPhase == FightEventPhase.SharkMash)
            {
                StepShark(dt);
                return;
            }
            if (EventPhase == FightEventPhase.Jump)
            {
                EventTimeLeft -= dt;
                if (!reel) _releasedFor += dt;
                if (_releasedFor >= 0.1)
                {
                    EventPhase = FightEventPhase.None;
                    Stamina = Math.Max(0, Stamina - _c.JumpStaminaHit);
                    Events.Push(new FightEvent(FightEventKind.JumpSuccess));
                }
                else if (EventTimeLeft <= 0)
                {
                    EventPhase = FightEventPhase.None;
                    Events.Push(new FightEvent(FightEventKind.JumpFail));
                    if (_rng.Chance(_c.JumpFailEscape * (1 - _hookHold * 0.4))) { Finish(FightOutcome.Escaped, FightEventKind.Escaped); return; }
                }
                // 공중에 있는 동안은 텐션만 흔들린다
                Tension = MathX.Approach(Tension, reel ? 1.05 : 0.2, 10, dt);
                return;
            }

            // ── 방향·돌진 ──
            _wobbleIn -= dt;
            if (_wobbleIn <= 0) { _wobble = _rng.Range(0.88, 1.12); _wobbleIn = _rng.Range(0.2, 0.5); }
            if (_dashLeft > 0)
            {
                _dashLeft -= dt;
                if (_dashLeft <= 0) Events.Push(new FightEvent(FightEventKind.DashEnd));
            }
            else
            {
                _turnIn -= dt;
                if (_turnIn <= 0) { FishDir = _rng.Chance(0.6) ? -FishDir : FishDir; _turnIn = _rng.Range(1.4, 3.2); }
                if (_rng.NextDouble() < sp.DashRate * (0.4 + 0.6 * Stamina) * dt)
                {
                    _dashLeft = _rng.Range(0.8, 1.6);
                    FishDir = _rng.Sign();
                    Events.Push(new FightEvent(FightEventKind.DashStart, FishDir));
                }
            }

            // ── 바늘털이 시작 ──
            if (sp.JumpRate > 0 && Stamina > 0.25 && Distance < 30 && _jumpCount < 3 && _rng.NextDouble() < sp.JumpRate * dt)
            {
                _jumpCount++;
                EventPhase = FightEventPhase.Jump;
                EventTimeLeft = _c.JumpReleaseWindow;
                _releasedFor = 0;
                Events.Push(new FightEvent(FightEventKind.JumpStart));
                return;
            }

            // ── 상어 난입 시작 ──
            if (_sharkPlanned && Time >= _sharkAt && Distance > 6)
            {
                _sharkPlanned = false;
                EventPhase = FightEventPhase.SharkWarn;
                EventTimeLeft = _c.SharkWarnSeconds;
                SharkTaps = 0;
                Events.Push(new FightEvent(FightEventKind.SharkWarn));
                return;
            }

            // ── 텐션 물리 ──
            double opp = -MathX.Clamp(tilt, -1, 1) * FishDir; // +1 = 반대쪽으로 잘 기울임
            double pull = RawPull * (1 - 0.3 * Math.Max(0, opp) + 0.2 * Math.Max(0, -opp));
            double target;
            double dDist;
            if (reel)
            {
                target = 0.2 + pull * 1.15;
                dDist = -_tackle.ReelSpeed * Math.Max(0.05, 1 - pull) + (Dashing ? sp.Speed * 0.8 : 0);
            }
            else
            {
                target = pull * 0.35;
                dDist = sp.Speed * (pull * 0.9 - 0.15);
            }
            Tension = MathX.Approach(Tension, target, 8, dt);
            Distance = Math.Max(0, Distance + dDist * dt);
            FishLateral = MathX.Clamp(FishLateral + FishDir * sp.Speed * (Dashing ? 0.9 : 0.35) * dt, -14, 14);

            double drain = (0.02 + 0.07 * Tension) * (1 + 0.6 * Math.Max(0, opp)) / (sp.Stamina * Fish.PowerScale);
            Stamina = Math.Max(0, Stamina - drain * dt);

            // ── 실패 판정 ──
            if (Tension > 1.0) _overTime += dt; else _overTime = Math.Max(0, _overTime - dt * 2);
            if (Tension < _c.SlackTension) _slackTime += dt; else _slackTime = Math.Max(0, _slackTime - dt * 2);

            if (BreakMeter > 0.4 && !_dangerSent) { _dangerSent = true; Events.Push(new FightEvent(FightEventKind.TensionDanger)); }
            if (BreakMeter < 0.1) _dangerSent = false;
            if (SlackMeter > 0.5 && !_slackSent) { _slackSent = true; Events.Push(new FightEvent(FightEventKind.SlackDanger)); }
            if (SlackMeter < 0.1) _slackSent = false;

            if (_overTime >= _c.LineBreakHold) { Finish(FightOutcome.LineBreak, FightEventKind.LineBreak); return; }
            if (_slackTime >= SlackLimit) { Finish(FightOutcome.HookOut, FightEventKind.HookOut); return; }
            if (Distance > _c.SpoolLength) { Finish(FightOutcome.SpoolOut, FightEventKind.SpoolOut); return; }
            if (Distance <= _c.LandingDistance) { Finish(FightOutcome.Landed, FightEventKind.Landed); }
        }

        /// <summary>상어 난입 연타 (화면 탭 한 번마다)</summary>
        public void SharkTap()
        {
            if (EventPhase != FightEventPhase.SharkMash) return;
            SharkTaps++;
            Events.Push(new FightEvent(FightEventKind.SharkTap));
            if (SharkTaps >= _c.SharkMashTaps)
            {
                EventPhase = FightEventPhase.None;
                SharkCleared = true;
                Events.Push(new FightEvent(FightEventKind.SharkSuccess));
            }
        }

        private void StepShark(double dt)
        {
            EventTimeLeft -= dt;
            Tension = MathX.Approach(Tension, 0.7 + 0.25 * Math.Sin(Time * 9), 6, dt);
            if (EventTimeLeft > 0) return;
            if (EventPhase == FightEventPhase.SharkWarn)
            {
                EventPhase = FightEventPhase.SharkMash;
                EventTimeLeft = _c.SharkMashSeconds;
                Events.Push(new FightEvent(FightEventKind.SharkStart));
            }
            else
            {
                EventPhase = FightEventPhase.None;
                Half = true;
                Stamina = 0;
                Events.Push(new FightEvent(FightEventKind.SharkFail));
            }
        }

        private void Finish(FightOutcome o, FightEventKind k)
        {
            Outcome = o;
            EventPhase = FightEventPhase.None;
            Events.Push(new FightEvent(k));
        }
    }

    /// <summary>정체 추리 후보 (DC-07): 정답 1개 + 같은 낚시터·비슷한 크기의 오답 2~3개.</summary>
    public static class GuessQuiz
    {
        public static int Build(int answer, Spot spot, ref Rng rng, int[] output)
        {
            int want = Math.Min(output.Length, 4);
            var ans = Catalog.AllSpecies[answer];
            int n = 0;
            output[n++] = answer;
            // 후보 점수: 크기 차가 작을수록 우선 + 약간의 무작위
            Span3 best = default;
            for (int pass = 0; pass < 2 && n < want; pass++)
            {
                best.Reset();
                foreach (var f in pass == 0 ? spot.Fish : AllAsSpotFish(ans.Water))
                {
                    var sp = Catalog.Get(f.SpeciesId);
                    if (sp == null) continue;
                    int idx = Catalog.IndexOf(sp);
                    if (Contains(output, n, idx)) continue;
                    double score = Math.Abs(Math.Log((sp.LenMax + sp.LenMin) / (ans.LenMax + ans.LenMin))) + rng.NextDouble() * 0.6;
                    best.Offer(idx, score);
                }
                for (int i = 0; i < best.Count && n < want; i++) if (!Contains(output, n, best.Get(i))) output[n++] = best.Get(i);
            }
            // 섞기 (정답이 항상 첫 칸이면 안 되니까)
            for (int i = n - 1; i > 0; i--)
            {
                int j = rng.Range(0, i + 1);
                int t = output[i]; output[i] = output[j]; output[j] = t;
            }
            return n;
        }

        private static SpotFish[] _fresh, _salt;
        private static SpotFish[] AllAsSpotFish(Water w)
        {
            ref var cache = ref (w == Water.Fresh ? ref _fresh : ref _salt);
            if (cache != null) return cache;
            int count = 0;
            foreach (var s in Catalog.AllSpecies) if (s.Water == w) count++;
            cache = new SpotFish[count];
            int k = 0;
            foreach (var s in Catalog.AllSpecies) if (s.Water == w) cache[k++] = new SpotFish(s.Id, 1);
            return cache;
        }

        private static bool Contains(int[] a, int n, int v)
        {
            for (int i = 0; i < n; i++) if (a[i] == v) return true;
            return false;
        }

        /// <summary>점수가 낮은 3개를 고정 크기로 들고 있는 작은 버퍼 (할당 없음)</summary>
        private struct Span3
        {
            private int _i0, _i1, _i2;
            private double _s0, _s1, _s2;
            public int Count;
            public void Reset() { Count = 0; _s0 = _s1 = _s2 = double.MaxValue; }
            public void Offer(int idx, double s)
            {
                if (s < _s0) { _i2 = _i1; _s2 = _s1; _i1 = _i0; _s1 = _s0; _i0 = idx; _s0 = s; }
                else if (s < _s1) { _i2 = _i1; _s2 = _s1; _i1 = idx; _s1 = s; }
                else if (s < _s2) { _i2 = idx; _s2 = s; }
                else return;
                if (Count < 3) Count++;
            }
            public int Get(int i) => i == 0 ? _i0 : (i == 1 ? _i1 : _i2);
        }
    }
}
