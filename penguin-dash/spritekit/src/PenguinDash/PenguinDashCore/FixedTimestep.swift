/// 가변 프레임 시간(60/120Hz, 프레임 드랍)을 고정 시뮬레이션 스텝으로 바꾸는 누산기.
///
/// 렌더 엔진과 무관하게 시뮬레이션 결과가 주사율에 따라 달라지지 않도록 합니다.
/// 값 타입이며 `consume(_:)`는 힙 할당을 하지 않습니다.
public struct FixedTimestep: Sendable, Equatable {
    /// 시뮬레이션 1스텝 길이(초). 기본 1/120초.
    public let stepDuration: Double
    /// 한 프레임에서 처리할 최대 스텝 수. 초과분은 버려 "죽음의 나선"을 막습니다.
    public let maxStepsPerFrame: Int
    /// 아직 소비되지 않은 누적 시간(초). 항상 `0 ..< stepDuration`.
    public private(set) var accumulator: Double = 0

    public init(stepDuration: Double = 1.0 / 120.0, maxStepsPerFrame: Int = 8) {
        precondition(stepDuration > 0, "stepDuration must be positive")
        precondition(maxStepsPerFrame > 0, "maxStepsPerFrame must be positive")
        self.stepDuration = stepDuration
        self.maxStepsPerFrame = maxStepsPerFrame
    }

    /// 프레임 경과 시간을 넣고 이번 프레임에 실행할 고정 스텝 수를 돌려받습니다.
    /// 음수·NaN·무한대 입력은 0으로 취급합니다 (씬 복귀 직후 첫 프레임 등).
    public mutating func consume(_ frameDelta: Double) -> Int {
        guard frameDelta.isFinite, frameDelta > 0 else { return 0 }
        accumulator += frameDelta
        var steps = Int(accumulator / stepDuration)
        // 부동소수 오차로 accumulator가 stepDuration의 정수배 바로 아래에 걸리는 경우 보정
        let remainder = accumulator - Double(steps) * stepDuration
        if stepDuration - remainder < 1e-9 { steps += 1 }
        if steps > maxStepsPerFrame {
            steps = maxStepsPerFrame
            accumulator = 0
        } else {
            accumulator = max(0, accumulator - Double(steps) * stepDuration)
        }
        return steps
    }

    /// 보간용 알파값 (0...1). 렌더 레이어가 이전/현재 스텝 사이를 보간할 때 사용.
    public var interpolationAlpha: Double { accumulator / stepDuration }

    public mutating func reset() { accumulator = 0 }
}
