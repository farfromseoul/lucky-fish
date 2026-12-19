using System;
using System.Collections.Generic;

namespace DeepCast.Core
{
    public enum Phase
    {
        Map,         // 낚시터 선택 (Runtime UI)
        Aim,         // 드래그로 조준
        CastRing,    // 링이 줄어드는 중 → 탭
        Flight,      // 채비가 날아가는 중
        Waiting,     // 찌가 떠 있음 (탐지기·수심 조절·밑밥)
        Biting,      // 예신·본신 진행 중 → 챔질 탭
        StrikeMiss,  // 빈챔질·놓침 안내
        HitCut,      // 물속 실루엣 컷 (DC-06)
        Fight,       // 파이트 (DC-07/08)
        Net,         // 뜰채 랜딩 (DC-11 ②)
        Lost,        // 놓침 안내 (줄 끊김·바늘 빠짐 등)
        Reveal,      // 정체 공개 & 도감 등록 (DC-09)
        DayEnd,      // 하루 마무리 (DC-12)
    }

    public enum SessionEventKind
    {
        TripStart, AimStart, RingStart, Cast, Splash, Settled,
        Nibble, MainBite, StrikeEarly, StrikeLate, StrikeHit,
        HitCut, FightStart, Fight, GuessMade, NetStart, NetMiss, NetScoop, NetEscape,
        Lost, Reveal, ChumThrown, RigDepthChanged, DayEnd,
    }

    public struct SessionEvent
    {
        public SessionEventKind Kind;
        public int Value;           // 판정 등급, 방향 등
        public FightEvent Fight;    // Kind == Fight 일 때
        public SessionEvent(SessionEventKind k, int v = 0) { Kind = k; Value = v; Fight = default; }
    }

    /// <summary>미끼 슬롯 등으로 얻는 오늘 하루 버프 (DC-13)</summary>
    public struct TripBuffs
    {
        public double RareMult;         // 희귀종 +30% → 1.3
        public double PerfectBonus;     // 캐스팅 PERFECT 판정 +0.03초
        public double UnregisteredMult; // 도감 미등록 어종 우선
        public int ExtraBait;
        public double KnotBuff;         // 매듭 미니게임: 라인 강도 +20% (다음 3판)
        public static TripBuffs None => new TripBuffs { RareMult = 1, UnregisteredMult = 1 };
    }

    /// <summary>
    /// 한 번의 출조(하루) 전체 흐름을 담는 상태 머신. Runtime은 입력만 넘기고, 화면은 이 객체의 상태를 그립니다.
    /// 캐스팅 → 입질 읽기 → 챔질 → 히트 컷 → 파이트(+정체 추리, 돌발 이벤트) → 뜰채 → 정체 공개·도감 → 반복 → 하루 마무리.
    /// 모든 진행은 <see cref="Tick"/>의 1/120초 고정 스텝에서만 일어나고, 난수는 출조 시드 하나에서 파생됩니다.
    /// </summary>
    public sealed class FishingSession
    {
        public readonly Config Config;
        public readonly Profile Profile;
        public readonly WaterColumn Water = new WaterColumn();
        public readonly FightSim FightSim = new FightSim();
        public readonly NetLanding NetLanding = new NetLanding();
        public readonly EventQueue<SessionEvent> Events = new EventQueue<SessionEvent>(48);
        public readonly List<CatchRecord> TodayCatches = new List<CatchRecord>(64);

        public Phase Phase { get; private set; } = Phase.Map;
        public double PhaseTime { get; private set; }
        public Spot Spot { get; private set; }
        public double WindX { get; private set; }
        public TripBuffs Buffs { get; private set; } = TripBuffs.None;

        // 캐스팅
        public double AimAngle { get; private set; }
        public double AimPower { get; private set; } = 0.55;
        public CastResult LastCast { get; private set; }
        public double FloatX { get; private set; }
        public double FloatZ { get; private set; }

        // 대기·입질
        public double RigDepth { get; private set; } = 3;
        public int Bait { get; private set; }
        public int Chum { get; private set; }
        public double ChumLeft { get; private set; }
        public double ChumX { get; private set; }
        public double ChumZ { get; private set; }
        public BiteTimeline Bite { get; private set; }
        public int BitingContact { get; private set; } = -1;
        public int StrikeCombo { get; private set; }
        public StrikeResult LastStrike { get; private set; }
        public double FloatSink => Phase == Phase.Biting ? Bite.FloatSink(PhaseTime) : 0;

        // 걸린 물고기
        public HookedFish Hooked { get; private set; }
        public readonly int[] GuessOptions = new int[4];
        public int GuessCount { get; private set; }
        public int GuessChoice { get; private set; } = -1;
        public FightOutcome LostReason { get; private set; }
        public CatchRecord LastCatch { get; private set; }
        public DexUpdate LastDex { get; private set; }

        // 하루 마무리
        public int TripGold { get; private set; }
        public bool BottleFound { get; private set; }

        private Rng _rng;
        private FixedClock _clock;
        private double _strikeHold;
        private bool _castTapped;
        private double _castTapTime;
        private int _nextNibble;
        private bool _mainSent;

        public FishingSession(Config config, Profile profile, ulong seed)
        {
            Config = config;
            Profile = profile;
            _rng = new Rng(seed);
            Water.IsRegistered = profile.IsRegistered;
        }

        public double RigDepthMax => Spot != null ? Spot.DepthMax : 10;

        // ───────────── 입력 ─────────────

        public bool StartTrip(Spot spot, TripBuffs buffs, int month)
        {
            if (spot == null || !Profile.IsUnlocked(spot)) return false;
            Spot = spot;
            Buffs = buffs;
            Water.RareMult = buffs.RareMult <= 0 ? 1 : buffs.RareMult;
            Water.UnregisteredMult = buffs.UnregisteredMult <= 0 ? 1 : buffs.UnregisteredMult;
            Water.Setup(spot, spot.Time, Catalog.SeasonOf(month), ref _rng, Config);
            WindX = Math.Round(_rng.Range(-3.0, 3.0), 1);
            Bait = Config.BaitPerDay + buffs.ExtraBait;
            Chum = Config.ChumPerDay;
            ChumLeft = 0;
            RigDepth = Math.Round(MathX.Lerp(spot.DepthMin, spot.DepthMax, 0.35));
            StrikeCombo = 0;
            TodayCatches.Clear();
            TripGold = 0;
            BottleFound = false;
            Profile.LastSpot = spot.Id;
            Profile.Trips++;
            _clock.Reset();
            Events.Clear();
            Push(SessionEventKind.TripStart);
            SetPhase(Phase.Aim);
            Push(SessionEventKind.AimStart);
            return true;
        }

        public void SetAim(double angle, double power)
        {
            if (Phase != Phase.Aim) return;
            AimAngle = MathX.Clamp(angle, -0.75, 0.75);
            AimPower = MathX.Clamp01(power);
        }

        /// <summary>드래그를 놓음 → 링 시작</summary>
        public void ReleaseAim()
        {
            if (Phase != Phase.Aim || Bait <= 0) return;
            _castTapped = false;
            SetPhase(Phase.CastRing);
            Push(SessionEventKind.RingStart);
        }

        /// <summary>화면 탭: 단계에 따라 링 판정, 챔질, 컷 스킵, 뜰채, 다음으로.</summary>
        public void Tap()
        {
            switch (Phase)
            {
                case Phase.CastRing:
                    if (!_castTapped) { _castTapped = true; _castTapTime = PhaseTime; ResolveCast(); }
                    break;
                case Phase.Biting: Strike(); break;
                case Phase.Waiting: Strike(); break; // 아무 입질 없을 때 챔질 = 빈챔질은 아님 (헛챔질 무시)
                case Phase.HitCut: if (PhaseTime > 0.3) BeginFight(); break;
                case Phase.Fight: FightSim.SharkTap(); break;
                case Phase.Net:
                    var g = NetLanding.Scoop();
                    if (NetLanding.Escaped) { Push(SessionEventKind.NetEscape); Lose(FightOutcome.Escaped); }
                    else if (NetLanding.Done) { Push(SessionEventKind.NetScoop, (int)g); Land(g); }
                    else Push(SessionEventKind.NetMiss);
                    break;
                case Phase.StrikeMiss:
                case Phase.Lost:
                    if (PhaseTime > 0.5) AfterOutcome();
                    break;
                case Phase.Reveal:
                    if (PhaseTime > 0.8) AfterOutcome();
                    break;
            }
        }

        /// <summary>찌 회수 (입질 없을 때 다시 던지기). 미끼는 그대로.</summary>
        public void ReelIn()
        {
            if (Phase != Phase.Waiting) return;
            BackToAim();
        }

        public void SetRigDepth(double depth)
        {
            if (Spot == null) return;
            double d = Math.Round(MathX.Clamp(depth, 0.5, RigDepthMax) * 2) / 2; // 0.5m 단위
            if (Math.Abs(d - RigDepth) < 0.01) return;
            RigDepth = d;
            Push(SessionEventKind.RigDepthChanged);
        }

        public bool ThrowChum()
        {
            if (Phase != Phase.Waiting || Chum <= 0) return false;
            Chum--;
            ChumLeft = Config.ChumDuration;
            ChumX = FloatX; ChumZ = FloatZ;
            Push(SessionEventKind.ChumThrown);
            return true;
        }

        public bool Guess(int option)
        {
            if (Phase != Phase.Fight || GuessChoice >= 0 || option < 0 || option >= GuessCount) return false;
            GuessChoice = GuessOptions[option];
            Push(SessionEventKind.GuessMade, GuessChoice == Hooked.SpeciesIndex ? 1 : 0);
            return true;
        }

        /// <summary>오늘은 여기까지 (언제든)</summary>
        public void EndDay()
        {
            if (Phase == Phase.Map || Phase == Phase.DayEnd) return;
            if (Phase == Phase.Fight || Phase == Phase.Net || Phase == Phase.HitCut) return; // 파이트 중엔 못 끝냄
            GoDayEnd();
        }

        /// <summary>정산 확정 (DC-12/13). multiplier는 조과 슬롯 결과.</summary>
        public int Settle(double multiplier = 1)
        {
            if (Phase != Phase.DayEnd) return 0;
            int gold = (int)Math.Round(TripGold * Math.Max(1, multiplier));
            Profile.Gold += gold;
            TripGold = 0;
            return gold;
        }

        public void BackToMap()
        {
            SetPhase(Phase.Map);
            Spot = null;
        }

        // ───────────── 진행 ─────────────

        /// <param name="reel">파이트 중 꾹 누르기</param>
        /// <param name="tilt">파이트 중 낚싯대 기울기 -1..1</param>
        public void Tick(double dt, bool reel, double tilt)
        {
            int n = _clock.Advance(dt);
            for (int i = 0; i < n; i++) Step(FixedClock.Step, reel, tilt);
        }

        public double Alpha => _clock.Alpha;

        public void Step(double dt, bool reel, double tilt)
        {
            PhaseTime += dt;
            if (Spot != null) Water.Step(dt, ChumLeft > 0, ChumX, ChumZ);
            if (ChumLeft > 0) ChumLeft = Math.Max(0, ChumLeft - dt);

            switch (Phase)
            {
                case Phase.CastRing:
                    if (PhaseTime >= Config.RingDuration && !_castTapped) { _castTapped = true; _castTapTime = double.NaN; ResolveCast(); }
                    break;
                case Phase.Flight:
                    if (PhaseTime >= LastCast.FlightTime) { SetPhase(Phase.Waiting); Push(SessionEventKind.Splash); }
                    break;
                case Phase.Waiting:
                    if (PhaseTime < Config.SettleTime) break;
                    if (PhaseTime - dt < Config.SettleTime) Push(SessionEventKind.Settled);
                    double mult = (ChumLeft > 0 ? Config.ChumBiteMult : 1);
                    int k = Water.RollBite(FloatX, FloatZ, RigDepth, mult, dt, ref _rng, Config);
                    if (k >= 0) BeginBite(k);
                    break;
                case Phase.Biting:
                    while (_nextNibble < Bite.NibbleCount && PhaseTime >= Bite.Nibble(_nextNibble)) { _nextNibble++; Push(SessionEventKind.Nibble); }
                    if (!_mainSent && PhaseTime >= Bite.MainAt) { _mainSent = true; Push(SessionEventKind.MainBite); }
                    if (PhaseTime > Bite.End) MissStrike(StrikeResult.TooLate);
                    break;
                case Phase.HitCut:
                    if (PhaseTime >= Config.HitCutSeconds) BeginFight();
                    break;
                case Phase.Fight:
                    FightSim.Step(dt, reel, tilt);
                    for (int i = 0; i < FightSim.Events.Count; i++) Events.Push(new SessionEvent(SessionEventKind.Fight) { Fight = FightSim.Events[i] });
                    FightSim.Events.Clear();
                    if (FightSim.Outcome == FightOutcome.Landed) BeginNet();
                    else if (FightSim.Outcome != FightOutcome.Ongoing) Lose(FightSim.Outcome);
                    break;
                case Phase.Net:
                    NetLanding.Step(dt);
                    break;
            }
        }

        // ───────────── 내부 ─────────────

        private void ResolveCast()
        {
            LastCast = CastJudge.Resolve(AimAngle, AimPower, _castTapTime, WindX, Config, ref _rng,
                Water.Hotspots, Water.HotspotCount, Buffs.PerfectBonus);
            FloatX = LastCast.X;
            FloatZ = LastCast.Z;
            Push(SessionEventKind.Cast, (int)LastCast.Grade);
            SetPhase(Phase.Flight);
        }

        private void BeginBite(int contact)
        {
            BitingContact = contact;
            Bite = BiteTimeline.Create(Water.Contacts[contact].Species, ref _rng);
            _nextNibble = 0;
            _mainSent = false;
            SetPhase(Phase.Biting);
        }

        private void Strike()
        {
            if (Phase == Phase.Waiting) return;
            var r = Bite.Judge(PhaseTime, Config);
            LastStrike = r;
            if (r == StrikeResult.TooEarly || r == StrikeResult.TooLate) { MissStrike(r); return; }

            StrikeCombo = Math.Min(Config.MaxStrikeCombo, StrikeCombo + 1);
            _strikeHold = r == StrikeResult.Perfect ? 1.0 : 0.7;
            var contact = Water.Contacts[BitingContact];
            double big = LastCast.HitHotspot ? Config.HotspotBigFishMult : 1; // 포인트 명중 = 대물 확률 ×2
            Hooked = HookedFish.Roll(contact.SpeciesIndex, big, ref _rng);
            GuessCount = GuessQuiz.Build(contact.SpeciesIndex, Spot, ref _rng, GuessOptions);
            GuessChoice = -1;
            // 걸린 반응은 물속에서 빠지고, 다른 반응이 하나 새로 들어온다
            Water.Remove(BitingContact);
            Water.Spawn(ref _rng, _rng.Chance(0.4) && Water.HotspotCount > 0 ? 0 : -1);
            Push(SessionEventKind.StrikeHit, (int)r);
            SetPhase(Phase.HitCut);
            Push(SessionEventKind.HitCut);
        }

        private void MissStrike(StrikeResult r)
        {
            LastStrike = r;
            StrikeCombo = 0;
            Bait = Math.Max(0, Bait - 1);
            if (BitingContact >= 0) Water.Contacts[BitingContact].Spooked = r == StrikeResult.TooEarly ? 12 : 4;
            Push(r == StrikeResult.TooEarly ? SessionEventKind.StrikeEarly : SessionEventKind.StrikeLate);
            SetPhase(Phase.StrikeMiss);
        }

        private void BeginFight()
        {
            double dist = Math.Sqrt(FloatX * FloatX + FloatZ * FloatZ);
            FightSim.Start(Hooked, dist, _strikeHold, Profile.Tackle(Buffs.KnotBuff), Spot.SharkChance, Config, _rng.DeriveSeed());
            SetPhase(Phase.Fight);
            Push(SessionEventKind.FightStart);
        }

        private void BeginNet()
        {
            NetLanding.Start(Hooked.Species, Config, _rng.DeriveSeed());
            SetPhase(Phase.Net);
            Push(SessionEventKind.NetStart);
        }

        private void Land(NetGrade net)
        {
            Bait = Math.Max(0, Bait - 1);
            bool half = FightSim.Half;
            var sp = Hooked.Species;
            double spotBonus = Spot.Time == TimeOfDay.Night ? Spot.NightGoldBonus : 1;
            var rec = new CatchRecord
            {
                SpeciesIndex = Hooked.SpeciesIndex, LengthCm = Hooked.LengthCm, WeightKg = half ? Math.Round(Hooked.WeightKg * 0.5, 2) : Hooked.WeightKg,
                TopPercent = Hooked.TopPercent, Net = net, Half = half, Combo = StrikeCombo,
                GuessedRight = GuessChoice == Hooked.SpeciesIndex,
            };
            rec.Gold = Pricing.Value(sp, rec.WeightKg, net, half, StrikeCombo, spotBonus, Config);
            rec.BonusGold = (rec.GuessedRight ? Config.GuessBonusGold : 0) + (FightSim.SharkCleared ? Config.SharkThrillGold : 0);
            LastCatch = rec;
            LastDex = Profile.Register(rec);
            TodayCatches.Add(rec);
            TripGold += rec.Gold + rec.BonusGold;
            SetPhase(Phase.Reveal);
            Push(SessionEventKind.Reveal, LastDex.IsNew ? 1 : 0);
        }

        private void Lose(FightOutcome why)
        {
            LostReason = why;
            Bait = Math.Max(0, Bait - 1);
            StrikeCombo = 0;
            Push(SessionEventKind.Lost, (int)why);
            SetPhase(Phase.Lost);
        }

        private void AfterOutcome()
        {
            if (Bait <= 0) GoDayEnd();
            else BackToAim();
        }

        private void BackToAim()
        {
            BitingContact = -1;
            SetPhase(Phase.Aim);
            Push(SessionEventKind.AimStart);
        }

        private void GoDayEnd()
        {
            BottleFound = _rng.Chance(Config.BottleChance + (TodayCatches.Count >= 6 ? 0.04 : 0));
            SetPhase(Phase.DayEnd);
            Push(SessionEventKind.DayEnd);
        }

        private void SetPhase(Phase p) { Phase = p; PhaseTime = 0; }

        private void Push(SessionEventKind k, int v = 0) => Events.Push(new SessionEvent(k, v));
    }
}
