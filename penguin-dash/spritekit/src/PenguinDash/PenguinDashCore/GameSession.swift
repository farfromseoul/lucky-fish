/// 한 판의 진행을 소유하는 렌더 독립 세션.
///
/// 렌더 레이어(SpriteKit, 추후 다른 엔진)는 매 프레임 `advance(by:)`를 호출하고
/// `phase`, `runTime` 등 읽기 전용 상태만 읽어 그립니다.
/// 질주 시뮬레이션은 `world`(GameWorld)가 담당합니다.
public struct GameSession: Sendable {
    public let config: GameConfig
    public private(set) var phase: GamePhase = .ready
    /// 현재 판에서 running 상태로 흐른 시뮬레이션 시간(초). 일시정지 시간은 제외.
    public private(set) var runTime: Double = 0
    /// 현재 판에서 실행된 고정 스텝 수.
    public private(set) var tickCount: Int = 0
    /// 앱 실행 이후 시작한 판 수 (리트라이 포함).
    public private(set) var runCount: Int = 0

    /// 현재 판의 질주 시뮬레이션. ready 상태에서는 다음 판 미리보기 트랙입니다.
    public private(set) var world: GameWorld
    /// 이번 판 트랙 시드 (재현·버그 리포트용)
    public private(set) var currentSeed: UInt64

    private var timestep: FixedTimestep
    private let baseSeed: UInt64
    /// `world`가 아직 한 번도 달리지 않은 새 트랙인지
    private var worldIsFresh = true

    /// - Parameter seed: 첫 판 시드. 이후 판은 결정적으로 파생됩니다. 앱은 무작위 값을 넘깁니다.
    public init(config: GameConfig = .standard, timestep: FixedTimestep = FixedTimestep(), seed: UInt64 = 0) {
        self.config = config
        self.timestep = timestep
        self.baseSeed = seed
        self.currentSeed = seed
        self.world = GameWorld(config: config, seed: seed)
    }

    /// 플레이어 입력. running일 때만 반영됩니다.
    public mutating func handle(_ input: PlayerInput) {
        guard phase == .running else { return }
        world.handle(input)
    }

    /// 렌더 레이어가 이번 프레임 이벤트를 다 읽은 뒤 호출합니다.
    public mutating func clearFrameEvents() {
        world.clearFrameEvents()
    }

    public var stepDuration: Double { timestep.stepDuration }
    public var interpolationAlpha: Double { timestep.interpolationAlpha }

    /// 이벤트를 적용합니다. 상태가 바뀌었으면 `true`.
    @discardableResult
    public mutating func send(_ event: GameEvent) -> Bool {
        guard let next = GameStateMachine.transition(from: phase, on: event) else { return false }
        let previous = phase
        phase = next
        if next == .running, previous == .ready || previous == .gameOver {
            beginRun()
        }
        if next == .ready {
            prepareFreshWorld() // 타이틀 배경에 깨끗한 다음 판 트랙
        }
        if next == .running, previous == .paused {
            // 일시정지 동안 쌓였을 수 있는 프레임 시간이 한꺼번에 들어오지 않도록
            timestep.reset()
        }
        return true
    }

    /// 프레임 경과 시간을 반영합니다. running이 아닐 때는 아무것도 하지 않습니다.
    /// - Returns: 이번 프레임에 실행된 고정 스텝 수
    @discardableResult
    public mutating func advance(by frameDelta: Double) -> Int {
        guard phase == .running else { return 0 }
        let steps = timestep.consume(frameDelta)
        var i = 0
        while i < steps, phase == .running {
            step()
            i += 1
        }
        return steps
    }

    // MARK: - Private

    private mutating func beginRun() {
        runTime = 0
        tickCount = 0
        if !worldIsFresh { prepareFreshWorld() }
        worldIsFresh = false
        runCount += 1
        timestep.reset()
    }

    /// 다음 판(runCount번째) 트랙을 만듭니다. 시드는 첫 시드에서 결정적으로 파생됩니다.
    private mutating func prepareFreshWorld() {
        currentSeed = Self.seed(base: baseSeed, run: runCount)
        world = GameWorld(config: config, seed: currentSeed)
        worldIsFresh = true
    }

    static func seed(base: UInt64, run: Int) -> UInt64 {
        base &+ UInt64(run) &* 0x9E37_79B9_7F4A_7C15
    }

    /// 고정 스텝 1회. M1에서 이동/충돌/스폰 시뮬레이션이 여기에 연결됩니다.
    private mutating func step() {
        tickCount += 1
        runTime = Double(tickCount) * timestep.stepDuration
        world.step(timestep.stepDuration)
        if world.isDefeated, phase == .running {
            phase = .gameOver
        }
    }
}
