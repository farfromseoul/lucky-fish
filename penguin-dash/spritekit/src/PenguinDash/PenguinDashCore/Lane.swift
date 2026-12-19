/// 3레인. rawValue는 중앙 기준 오프셋(-1, 0, +1).
public enum Lane: Int, Sendable, CaseIterable, Equatable {
    case left = -1
    case center = 0
    case right = 1

    /// 한 칸 이동한 레인. 트랙 밖이면 `nil`.
    public func shifted(by delta: Int) -> Lane? {
        Lane(rawValue: rawValue + delta)
    }

    public var offset: Double { Double(rawValue) }

    /// 연속 레인 좌표(-1...1)에서 가장 가까운 레인.
    public static func nearest(to laneX: Double) -> Lane {
        if laneX <= -0.5 { return .left }
        if laneX >= 0.5 { return .right }
        return .center
    }
}
