/// 월드 이벤트. 렌더 레이어가 이펙트·햅틱·사운드를 붙이는 지점입니다.
public enum WorldEvent: Sendable, Equatable {
    case collected(TrackObjectKind, lane: Lane, height: Double)
    case hit(TrackObjectKind)
    case zoneEntered(index: Int)
    case defeated
}

/// 한 판의 질주 시뮬레이션 (P1-1 ~ P1-4 코어).
///
/// 프레임 루프 안에서 호출되는 `step(_:)`은 미리 확보한 배열 용량만 쓰도록 작성했습니다.
public struct GameWorld: Sendable {
    public let config: GameConfig
    public private(set) var player = PlayerState()

    /// 달린 거리(m)
    public private(set) var distance: Double = 0
    /// 이번 스텝의 실제 속도(m/s)
    public private(set) var speed: Double
    public private(set) var hearts: Int
    public private(set) var score = 0
    public private(set) var coins = 0
    public private(set) var jelliesCollected = 0
    public private(set) var zoneIndex = 0

    public private(set) var invincibleRemaining: Double = 0
    public private(set) var slowRemaining: Double = 0
    public private(set) var hitStopRemaining: Double = 0
    public private(set) var isDefeated = false

    /// 화면 범위 안팎의 활성 오브젝트. 렌더는 읽기만 합니다.
    public private(set) var objects: [TrackObject] = []
    /// 마지막 `clearFrameEvents()` 이후의 플레이어 동작
    public private(set) var playerActions: [PlayerAction] = []
    /// 마지막 `clearFrameEvents()` 이후의 월드 이벤트
    public private(set) var events: [WorldEvent] = []

    private var spawner: TrackSpawner

    public init(config: GameConfig = .standard, seed: UInt64) {
        self.config = config
        self.hearts = config.baseHearts
        self.speed = SpeedCurve.baseSpeed(at: 0)
        self.spawner = TrackSpawner(seed: seed)
        objects.reserveCapacity(256)
        playerActions.reserveCapacity(32)
        events.reserveCapacity(64)
        spawner.fill(upTo: config.viewDistance * 1.1, into: &objects)
    }

    public var isInvincible: Bool { invincibleRemaining > 0 }

    /// 이 오브젝트의 깊이 z (1 = 지평선, 0 = 플레이어, 음수 = 지나감).
    @inline(__always)
    public func depth(of object: TrackObject) -> Double {
        (object.distance - distance) / config.viewDistance
    }

    public mutating func handle(_ input: PlayerInput) {
        guard !isDefeated else { return }
        player.handle(input, config: config, actions: &playerActions)
    }

    public mutating func clearFrameEvents() {
        playerActions.removeAll(keepingCapacity: true)
        events.removeAll(keepingCapacity: true)
    }

    /// 고정 스텝 1회.
    public mutating func step(_ dt: Double) {
        guard !isDefeated else { return }

        // 히트스톱: 충돌 직후 아주 짧게 세계를 멈춰 타격감을 줍니다.
        if hitStopRemaining > 0 {
            hitStopRemaining = max(0, hitStopRemaining - dt)
            return
        }

        if invincibleRemaining > 0 { invincibleRemaining = max(0, invincibleRemaining - dt) }
        if slowRemaining > 0 { slowRemaining = max(0, slowRemaining - dt) }

        player.step(dt, config: config, actions: &playerActions)

        speed = SpeedCurve.baseSpeed(at: distance) * (slowRemaining > 0 ? config.holeSlowFactor : 1)
        let previous = distance
        distance += speed * dt

        let zone = SpeedCurve.zoneIndex(at: distance)
        if zone != zoneIndex {
            zoneIndex = zone
            events.append(.zoneEntered(index: zone))
        }

        resolveCollisions(from: previous, to: distance)
        despawnPassedObjects()
        spawner.fill(upTo: distance + config.viewDistance * 1.1, into: &objects)
    }

    // MARK: - Collisions

    private mutating func resolveCollisions(from previous: Double, to current: Double) {
        let playerLane = Lane.nearest(to: player.laneX)
        var i = 0
        while i < objects.count {
            let object = objects[i]
            if object.isResolved || object.distance > current {
                i += 1
                continue
            }
            if object.kind.isObstacle {
                // 플레이어가 장애물 구간 [distance, distance + length] 안에 있으면 판정
                if current <= object.distance + object.kind.length,
                   object.occupies(playerLane),
                   collides(with: object.kind) {
                    objects[i].isResolved = true
                    applyHit(object.kind)
                    if isDefeated { return }
                }
                i += 1
            } else {
                // 수집물: 이번 스텝에 지나쳤는지
                if object.distance > previous, object.occupies(playerLane), reaches(height: object.height) {
                    collect(object)
                    objects.remove(at: i) // 용량 유지, 재할당 없음
                    continue
                }
                i += 1
            }
        }
    }

    private func collides(with kind: TrackObjectKind) -> Bool {
        switch kind {
        case .iceHole: return player.height < 0.25
        case .iceArch: return !player.isSliding
        case .fishJelly, .goldenAnchovy: return false
        }
    }

    /// 펭귄 몸통(서 있을 때 약 1m, 슬라이드 중 0.6m)이 수집물 높이에 닿는지
    private func reaches(height objectHeight: Double) -> Bool {
        let body = player.isSliding ? 0.6 : 1.0
        return objectHeight >= player.height - 0.3 && objectHeight <= player.height + body + 0.3
    }

    private mutating func applyHit(_ kind: TrackObjectKind) {
        guard !isInvincible else { return }
        hearts -= 1
        invincibleRemaining = config.hitInvincibilityDuration
        hitStopRemaining = config.hitStopDuration
        if kind == .iceHole { slowRemaining = config.holeSlowDuration }
        events.append(.hit(kind))
        if hearts <= 0 {
            hearts = 0
            isDefeated = true
            events.append(.defeated)
        }
    }

    private mutating func collect(_ object: TrackObject) {
        switch object.kind {
        case .fishJelly:
            score += config.fishJellyScore
            jelliesCollected += 1
        case .goldenAnchovy:
            score += config.goldenAnchovyScore
            coins += config.goldenAnchovyCoins
        case .iceHole, .iceArch:
            return
        }
        events.append(.collected(object.kind, lane: object.lane ?? .center, height: object.height))
    }

    private mutating func despawnPassedObjects() {
        let limit = distance + config.despawnDepth * config.viewDistance
        objects.removeAll { $0.distance + $0.kind.length < limit }
    }
}

#if DEBUG
extension GameWorld {
    /// 테스트 전용: 즉시 패배 상태로 만듭니다.
    mutating func forceDefeatForTesting() {
        hearts = 0
        isDefeated = true
    }
}
#endif
