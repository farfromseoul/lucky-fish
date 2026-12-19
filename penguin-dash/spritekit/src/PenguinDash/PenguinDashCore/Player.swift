/// 한 손 스와이프 입력 (GDD §2).
public enum PlayerInput: Sendable, Equatable {
    case left
    case right
    /// 위로 스와이프: 점프 / 2단 점프
    case jump
    /// 아래로 스와이프: 지상 배치기 슬라이드 / 공중 급강하
    case slide
}

/// 플레이어 동작 이벤트. 렌더 레이어가 애니메이션·햅틱·사운드에 사용합니다.
public enum PlayerAction: Sendable, Equatable {
    case laneChange(to: Lane)
    case jump
    case doubleJump
    case slide
    case dive
    case land
}

/// 펭귄의 이동 상태 머신. 시간 단위는 초, 높이 단위는 m.
public struct PlayerState: Sendable, Equatable {
    // 레인
    /// 목표(논리) 레인
    public private(set) var lane: Lane = .center
    /// 연속 레인 좌표(-1...1). 화면 x 보간에 사용.
    public private(set) var laneX: Double = 0
    public private(set) var isChangingLane = false
    private var laneFromX: Double = 0
    private var laneElapsed: Double = 0

    // 수직
    public private(set) var height: Double = 0
    public private(set) var verticalVelocity: Double = 0
    public private(set) var airJumpsUsed = 0
    public var isGrounded: Bool { height <= 0 && verticalVelocity <= 0 }

    // 슬라이드
    public private(set) var slideRemaining: Double = 0
    public var isSliding: Bool { slideRemaining > 0 }
    private var slideOnLanding = false

    // 입력 버퍼
    public private(set) var bufferedInput: PlayerInput?
    private var bufferAge: Double = 0

    public init() {}

    /// 입력을 즉시 적용하거나, 지금 불가능하면 버퍼에 담습니다.
    public mutating func handle(_ input: PlayerInput, config: GameConfig, actions: inout [PlayerAction]) {
        if !apply(input, config: config, actions: &actions) {
            bufferedInput = input
            bufferAge = 0
        }
    }

    /// 고정 스텝 1회.
    public mutating func step(_ dt: Double, config: GameConfig, actions: inout [PlayerAction]) {
        // 레인 보간
        if isChangingLane {
            laneElapsed += dt
            let t = min(1, laneElapsed / config.laneSwitchDuration)
            let eased = t * t * (3 - 2 * t) // smoothstep
            laneX = laneFromX + (lane.offset - laneFromX) * eased
            if t >= 1 {
                laneX = lane.offset
                isChangingLane = false
            }
        }

        // 수직 이동
        if height > 0 || verticalVelocity > 0 {
            verticalVelocity -= config.gravity * dt
            height += verticalVelocity * dt
            if height <= 0 {
                height = 0
                verticalVelocity = 0
                airJumpsUsed = 0
                actions.append(.land)
                if slideOnLanding {
                    slideOnLanding = false
                    slideRemaining = config.slideDuration
                    actions.append(.slide)
                }
            }
        }

        // 슬라이드 타이머
        if slideRemaining > 0 {
            slideRemaining = max(0, slideRemaining - dt)
        }

        // 버퍼 처리
        if let buffered = bufferedInput {
            bufferAge += dt
            if apply(buffered, config: config, actions: &actions) {
                bufferedInput = nil
            } else if bufferAge > config.inputBufferDuration {
                bufferedInput = nil
            }
        }
    }

    // MARK: - Private

    /// 입력 적용 시도. 지금 할 수 없으면 `false`.
    private mutating func apply(_ input: PlayerInput, config: GameConfig, actions: inout [PlayerAction]) -> Bool {
        switch input {
        case .left, .right:
            if isChangingLane { return false }
            guard let next = lane.shifted(by: input == .left ? -1 : 1) else {
                return true // 트랙 끝: 버퍼에 남기지 않고 무시
            }
            laneFromX = laneX
            laneElapsed = 0
            lane = next
            isChangingLane = true
            actions.append(.laneChange(to: next))
            return true

        case .jump:
            if isGrounded {
                slideRemaining = 0
                verticalVelocity = config.jumpVelocity
                height = max(height, 0.0001)
                actions.append(.jump)
                return true
            }
            if airJumpsUsed < config.airJumpCount {
                airJumpsUsed += 1
                verticalVelocity = config.airJumpVelocity
                slideOnLanding = false
                actions.append(.doubleJump)
                return true
            }
            return false

        case .slide:
            if isGrounded {
                slideRemaining = config.slideDuration
                actions.append(.slide)
                return true
            }
            // 공중: 즉시 급강하 후 착지 시 슬라이드 연결
            verticalVelocity = -config.diveVelocity
            slideOnLanding = true
            actions.append(.dive)
            return true
        }
    }
}
