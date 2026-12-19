/// 트랙 위 오브젝트 종류 (GDD §4, §5). M2에서 물개·가속 빙판·얼음별·아이템이 추가됩니다.
public enum TrackObjectKind: Sendable, Equatable, CaseIterable {
    case fishJelly
    case goldenAnchovy
    case iceHole
    case iceArch

    public var isObstacle: Bool {
        switch self {
        case .iceHole, .iceArch: return true
        case .fishJelly, .goldenAnchovy: return false
        }
    }

    /// 트랙 진행 방향 길이(m). 장애물 판정 구간.
    public var length: Double {
        switch self {
        case .iceHole: return 2.4
        case .iceArch: return 1.0
        case .fishJelly, .goldenAnchovy: return 0
        }
    }
}

public struct TrackObject: Sendable, Equatable {
    public let id: Int
    public let kind: TrackObjectKind
    /// `nil`이면 3레인 전체를 덮습니다(고드름 아치).
    public let lane: Lane?
    /// 트랙 시작점에서의 거리(m). 오브젝트의 앞쪽 끝.
    public let distance: Double
    /// 지면에서의 높이(m). 수집물만 의미가 있습니다.
    public let height: Double
    /// 이미 판정이 끝난 오브젝트(충돌한 장애물). 화면에는 남지만 다시 판정하지 않습니다.
    public internal(set) var isResolved: Bool = false

    public init(id: Int, kind: TrackObjectKind, lane: Lane?, distance: Double, height: Double = 0) {
        self.id = id
        self.kind = kind
        self.lane = lane
        self.distance = distance
        self.height = height
    }

    public func occupies(_ lane: Lane) -> Bool {
        self.lane == nil || self.lane == lane
    }
}
