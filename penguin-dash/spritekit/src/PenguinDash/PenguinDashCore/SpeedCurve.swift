/// 구역(테마) 정의와 거리 기반 속도 곡선 (GDD §6).
public struct Zone: Sendable, Equatable {
    public let index: Int
    public let name: String
    public let startDistance: Double
    /// 구역 끝(다음 구역 시작). 마지막 구역은 `nil`(무한).
    public let endDistance: Double?
    public let startSpeed: Double
    public let endSpeed: Double
}

public enum SpeedCurve {
    /// GDD §6 구역 테이블.
    /// Zone 5는 길이가 정해져 있지 않아 다른 구역과 같은 500m 동안 34 → 40으로 오른 뒤 40에서 유지합니다(튜닝 가정).
    public static let zones: [Zone] = [
        Zone(index: 1, name: "백야 빙원",   startDistance: 0,    endDistance: 500,  startSpeed: 18, endSpeed: 22),
        Zone(index: 2, name: "오로라 협곡", startDistance: 500,  endDistance: 1000, startSpeed: 22, endSpeed: 26),
        Zone(index: 3, name: "심야 빙산",   startDistance: 1000, endDistance: 1500, startSpeed: 26, endSpeed: 30),
        Zone(index: 4, name: "수정 동굴",   startDistance: 1500, endDistance: 2000, startSpeed: 30, endSpeed: 34),
        Zone(index: 5, name: "남극점 기지", startDistance: 2000, endDistance: nil,  startSpeed: 34, endSpeed: 40),
    ]

    /// 마지막 구역에서 상한까지 오르는 데 쓰는 거리(m).
    public static let finalZoneRampLength: Double = 500
    public static let maxSpeed: Double = 40

    public static func zoneIndex(at distance: Double) -> Int {
        var i = zones.count - 1
        while i > 0, distance < zones[i].startDistance { i -= 1 }
        return i
    }

    public static func zone(at distance: Double) -> Zone {
        zones[zoneIndex(at: max(0, distance))]
    }

    /// 기본 속도(m/s). 피버·감속 배율은 호출 측에서 곱합니다.
    public static func baseSpeed(at distance: Double) -> Double {
        let d = max(0, distance)
        let z = zones[zoneIndex(at: d)]
        let length = (z.endDistance ?? (z.startDistance + finalZoneRampLength)) - z.startDistance
        let t = min(1, (d - z.startDistance) / length)
        return min(maxSpeed, z.startSpeed + (z.endSpeed - z.startSpeed) * t)
    }
}
