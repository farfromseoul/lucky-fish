namespace DeepCast.Core
{
    /// <summary>
    /// 판정 창·확률 등 조정 값의 단일 출처. 이슈에서 "(초안)"으로 표시된 값은 그대로 옮기고 주석에 [초안]을 붙였습니다.
    /// 이슈에 수치가 없는 값은 [튜닝]으로 표시했고, docs/tasks.md 메모에 제안으로 남깁니다.
    /// </summary>
    public sealed class Config
    {
        public static readonly Config Standard = new Config();

        // ── 캐스팅 (DC-03) ─────────────────────
        public double RingDuration = 1.1;          // [튜닝] 링이 1 → 0으로 줄어드는 시간(s)
        public double RingPerfectAt = 0.62;        // [튜닝] 금색 존 중심 = 링 시작 후 이 시간(s)
        public double PerfectWindow = 0.06;        // 목업 "PERFECT ±0.06초"
        public double GoodWindow = 0.16;           // [튜닝]
        public double PerfectDistanceBonus = 0.20; // 목업 "비거리 +20%"
        public double GoodDistanceBonus = 0.08;    // [튜닝]
        public double ScatterPerfect = 0.3, ScatterGood = 1.2, ScatterNormal = 2.8; // m [튜닝]
        public double CastMinDistance = 8, CastMaxDistance = 38; // m [튜닝]
        public double WindDrift = 0.35;            // [튜닝] 바람 1m/s 당 착수점이 밀리는 거리(m)
        public double HotspotRadius = 4.5;         // [튜닝] 갈매기 포인트 명중 반경(m)
        public double HotspotBigFishMult = 2.0;    // [초안] 포인트 명중 시 대물 확률 ×2

        // ── 탐지기 (DC-04) ─────────────────────
        public double SonarRadius = 7;             // [튜닝] 찌 주변 이 거리 안의 반응만 입질 후보
        public double DepthMatchRange = 2.5;       // [튜닝] 채비 수심과 반응 수심 차가 이 안이면 입질 ↑
        public int ContactsMin = 6, ContactsMax = 9; // [튜닝]
        public int FinderNameLevel = 3;            // 이슈: 탐지기 Lv.3부터 어종 이름 표시

        // ── 입질 (DC-05) ───────────────────────
        public double SettleTime = 1.2;            // 찌가 자리 잡는 시간(s)
        public double BiteRatePerSecond = 0.22;    // [튜닝] 수심이 맞는 반응 1개당 기본 접근률
        public double OffDepthFactor = 0.12;       // [튜닝] 수심이 안 맞을 때 배율
        public double StrikePerfectWindow = 0.30;  // 목업 "본신 0.3초 안 = PERFECT"
        public double ChumBiteMult = 1.5;          // [초안] 밑밥 효과 ×1.5
        public double ChumDuration = 45;           // [튜닝] s
        public int MaxStrikeCombo = 4;             // 목업 "챔질 콤보 ×4"
        public double ComboGoldStep = 0.05;        // [튜닝] 콤보 1당 판매가 +5%

        // ── 히트 컷 (DC-06) ────────────────────
        public double HitCutSeconds = 2.0;         // 이슈: 2초 내외, 탭으로 스킵

        // ── 파이트 (DC-07) ─────────────────────
        public double LineBreakHold = 0.35;        // [튜닝] 텐션 1.0 초과가 이만큼 이어지면 줄 끊김
        public double SlackHold = 1.6;             // [튜닝] 텐션이 너무 낮은 상태가 이만큼 이어지면 바늘 빠짐 (챔질 품질로 늘어남)
        public double SlackTension = 0.10;         // [튜닝]
        public double LandingDistance = 3.0;       // 이 거리 안으로 끌어오면 뜰채
        public double SpoolLength = 120;           // m
        public int GuessBonusGold = 500;           // 이슈: 맞히면 +500G

        // ── 돌발 이벤트 (DC-08) ────────────────
        public double JumpReleaseWindow = 0.5;     // 이슈: 0.5초 안에 RELEASE
        public double JumpStaminaHit = 0.25;       // [초안] 성공 시 체력 −25%
        public double JumpFailEscape = 0.45;       // [튜닝] 실패 시 바늘 빠질 확률
        public double SharkWarnSeconds = 1.4;      // [튜닝] 경고 후 연타 시작까지
        public double SharkMashSeconds = 2.6;      // [튜닝]
        public int SharkMashTaps = 14;             // [튜닝]
        public int SharkThrillGold = 400;          // [튜닝]

        // ── 뜰채 랜딩 (DC-11 미니게임 ②) ────────
        public double NetPerfect = 0.10, NetGood = 0.28; // 원 겹침 오차 (반지름 비율) [튜닝]
        public double NetPerfectPriceBonus = 0.30; // [초안] PERFECT = 판매가 +30%
        public double NetMissEscape = 0.05;        // 목업: 놓치면 5% 확률로 대탈출
        public int NetAttempts = 3;

        // ── 하루 (DC-12) ───────────────────────
        public int BaitPerDay = 12;                // [튜닝]
        public int ChumPerDay = 2;                 // [튜닝]
        public double BottleChance = 0.06;         // [튜닝] 하루 마무리 유리병 편지 확률
    }
}
