/// GDD(`docs/gdd-01-penguin-runner.md`)에 명시된 핵심 수치의 단일 출처.
///
/// 이 값들은 기획 확정 수치이므로 코드에서 임의로 바꾸지 않습니다.
/// 변경이 필요하면 `docs/tasks.md` 하단 메모에 제안을 남기고 GDD를 먼저 갱신하세요.
/// `GameConfigTests`가 GDD 수치와의 일치를 검증합니다.
public struct GameConfig: Sendable, Equatable {
    // MARK: 조작 (GDD §2)
    /// 레인 수 (Left / Center / Right)
    public var laneCount: Int
    /// 레인 이동 보간 시간(초)
    public var laneSwitchDuration: Double
    /// 입력 버퍼(초)
    public var inputBufferDuration: Double
    /// 지상 배치기 슬라이드 지속 시간(초)
    public var slideDuration: Double
    /// 공중에서 가능한 추가 점프 횟수 (2단 점프 = 1)
    public var airJumpCount: Int

    // MARK: 시점 & 원근 (GDD §3)
    /// 소실점 높이 비율 (화면 높이 대비)
    public var horizonHeightRatio: Double
    /// 원근 계수: scale(z) = 1 / (1 + z * perspectiveFactor)
    public var perspectiveFactor: Double
    /// 스폰 깊이 (지평선)
    public var spawnDepth: Double
    /// 플레이어 깊이
    public var playerDepth: Double
    /// 소멸 깊이 (화면 밖)
    public var despawnDepth: Double

    // MARK: 체력 (GDD §4)
    /// 기본 하트 수
    public var baseHearts: Int
    /// 피격 후 무적 점멸 시간(초)
    public var hitInvincibilityDuration: Double
    /// 남극 기지 체크포인트 간격(m)
    public var checkpointInterval: Double

    // MARK: 피버 (GDD §5)
    /// 광속 빙판 피버 기본 지속 시간(초)
    public var feverDuration: Double
    /// 피버 중 이동 속도 배율
    public var feverSpeedMultiplier: Double

    // MARK: 손맛 (GDD §8, CLAUDE.md)
    /// 충돌 히트스톱(초)
    public var hitStopDuration: Double
    /// 게임오버 → 리트라이 가능까지의 최대 허용 지연(초)
    public var retryLatencyBudget: Double

    // MARK: 점수 (GDD §5)
    /// 생선 젤리 기본 점수
    public var fishJellyScore: Int
    /// 황금 멸치 점수
    public var goldenAnchovyScore: Int
    /// 황금 멸치 코인
    public var goldenAnchovyCoins: Int

    // MARK: 튜닝 값 (GDD 미지정 — 손맛 조정용, 변경 시 tasks.md 메모에 기록)
    /// 지평선(z = 1)까지의 트랙 거리(m). z = (오브젝트 거리 - 플레이어 거리) / viewDistance
    public var viewDistance: Double
    /// 점프 초속(m/s)
    public var jumpVelocity: Double
    /// 2단 점프 초속(m/s)
    public var airJumpVelocity: Double
    /// 중력 가속도(m/s²)
    public var gravity: Double
    /// 공중 급강하 초속(m/s)
    public var diveVelocity: Double
    /// 빙하 균열 충돌 시 "잠시 감속" 배율과 시간(초)
    public var holeSlowFactor: Double
    public var holeSlowDuration: Double

    /// GDD v1.0 확정 수치.
    public static let standard = GameConfig(
        laneCount: 3,
        laneSwitchDuration: 0.10,
        inputBufferDuration: 0.12,
        slideDuration: 0.65,
        airJumpCount: 1,
        horizonHeightRatio: 0.68,
        perspectiveFactor: 3.2,
        spawnDepth: 1.0,
        playerDepth: 0.0,
        despawnDepth: -0.15,
        baseHearts: 3,
        hitInvincibilityDuration: 1.2,
        checkpointInterval: 500,
        feverDuration: 5.0,
        feverSpeedMultiplier: 1.6,
        hitStopDuration: 0.06,
        retryLatencyBudget: 1.0,
        fishJellyScore: 10,
        goldenAnchovyScore: 50,
        goldenAnchovyCoins: 1,
        viewDistance: 60,
        jumpVelocity: 9.5,
        airJumpVelocity: 8.5,
        gravity: 30,
        diveVelocity: 22,
        holeSlowFactor: 0.7,
        holeSlowDuration: 0.6
    )
}
