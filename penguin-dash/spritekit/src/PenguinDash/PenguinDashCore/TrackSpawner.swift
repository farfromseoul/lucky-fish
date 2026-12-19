/// 구역별 패턴으로 트랙 오브젝트를 앞쪽에 미리 깔아 두는 스포너 (P1-3).
///
/// 규칙
/// - 균열은 한 패턴에서 최대 2레인까지만 막아 항상 피할 길이 있습니다.
/// - 고드름 아치는 Zone 2부터, 2레인 동시 균열과 점프-슬라이드 연속은 Zone 3부터 (GDD §6).
/// - 모든 위치는 시드 난수로 결정되어 테스트에서 재현됩니다.
public struct TrackSpawner: Sendable {
    public enum Pattern: Sendable, Equatable, CaseIterable {
        case jellyLine
        case holeWithReward
        case doubleHole
        case archTunnel
        case jumpThenSlide
    }

    /// 출발 후 첫 패턴이 시작되는 거리(m)
    public static let startGrace: Double = 45
    public static let jellySpacing: Double = 3.2

    private var rng: SeededRandom
    private var nextID = 0
    /// 다음 패턴을 놓을 거리(m)
    public private(set) var cursor: Double = TrackSpawner.startGrace

    public init(seed: UInt64) {
        rng = SeededRandom(seed: seed)
    }

    public static func allowedPatterns(zoneIndex: Int) -> [Pattern] {
        switch zoneIndex {
        case 0: return [.jellyLine, .holeWithReward, .holeWithReward]
        case 1: return [.jellyLine, .holeWithReward, .archTunnel, .archTunnel]
        default: return [.jellyLine, .holeWithReward, .doubleHole, .archTunnel, .jumpThenSlide]
        }
    }

    /// `horizon`(m)까지 패턴을 채웁니다.
    public mutating func fill(upTo horizon: Double, into objects: inout [TrackObject]) {
        while cursor < horizon {
            let zone = SpeedCurve.zoneIndex(at: cursor)
            let patterns = Self.allowedPatterns(zoneIndex: zone)
            let pattern = patterns[Int(rng.next() % UInt64(patterns.count))]
            let length = place(pattern, at: cursor, into: &objects)
            // 패턴 사이 숨 고르기: 빠를수록 거리상 간격도 넓게 (≈0.55초)
            cursor += length + SpeedCurve.baseSpeed(at: cursor) * 0.55
        }
    }

    // MARK: - Patterns

    private mutating func place(_ pattern: Pattern, at d: Double, into objects: inout [TrackObject]) -> Double {
        switch pattern {
        case .jellyLine:
            let lane = randomLane()
            let count = 5 + Int(rng.next() % 4) // 5~8개 (GDD §5)
            jellies(lane: lane, from: d, count: count, height: 0.5, into: &objects)
            return Double(count) * Self.jellySpacing

        case .holeWithReward:
            let hole = randomLane()
            add(.iceHole, lane: hole, at: d + 10, into: &objects)
            // 균열 위 점프 정점에 황금 멸치 (리스크-리턴)
            add(.goldenAnchovy, lane: hole, at: d + 11.2, height: 2.0, into: &objects)
            let other = otherLane(than: hole)
            jellies(lane: other, from: d, count: 6, height: 0.5, into: &objects)
            return 6 * Self.jellySpacing + 4

        case .doubleHole:
            let free = randomLane()
            for lane in Lane.allCases where lane != free {
                add(.iceHole, lane: lane, at: d + 10, into: &objects)
            }
            jellies(lane: free, from: d + 2, count: 6, height: 0.5, into: &objects)
            return 6 * Self.jellySpacing + 6

        case .archTunnel:
            add(.iceArch, lane: nil, at: d + 12, into: &objects)
            // 슬라이드로 지나가며 먹는 낮은 젤리
            jellies(lane: randomLane(), from: d + 6, count: 5, height: 0.3, into: &objects)
            return 5 * Self.jellySpacing + 8

        case .jumpThenSlide:
            let hole = randomLane()
            add(.iceHole, lane: hole, at: d + 8, into: &objects)
            add(.iceArch, lane: nil, at: d + 8 + 16, into: &objects)
            jellies(lane: hole, from: d + 14, count: 4, height: 0.3, into: &objects)
            return 30
        }
    }

    private mutating func jellies(lane: Lane, from d: Double, count: Int, height: Double, into objects: inout [TrackObject]) {
        for i in 0..<count {
            add(.fishJelly, lane: lane, at: d + Double(i) * Self.jellySpacing, height: height, into: &objects)
        }
    }

    private mutating func add(_ kind: TrackObjectKind, lane: Lane?, at d: Double, height: Double = 0, into objects: inout [TrackObject]) {
        objects.append(TrackObject(id: nextID, kind: kind, lane: lane, distance: d, height: height))
        nextID += 1
    }

    private mutating func randomLane() -> Lane {
        Lane.allCases[Int(rng.next() % 3)]
    }

    private mutating func otherLane(than lane: Lane) -> Lane {
        let step = 1 + Int(rng.next() % 2)
        return Lane(rawValue: (lane.rawValue + 1 + step) % 3 - 1)!
    }
}
