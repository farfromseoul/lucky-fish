import XCTest
@testable import PenguinDashCore

final class GameWorldTests: XCTestCase {
    private let dt = 1.0 / 120.0

    private func run(_ w: inout GameWorld, seconds: Double) {
        var t = 0.0
        while t < seconds - 1e-9, !w.isDefeated {
            w.step(dt)
            t += dt
        }
    }

    func testSameSeedSameTrack() {
        let a = GameWorld(seed: 42), b = GameWorld(seed: 42), c = GameWorld(seed: 43)
        XCTAssertEqual(a.objects, b.objects)
        XCTAssertNotEqual(a.objects, c.objects)
    }

    func testDistanceFollowsSpeedCurve() {
        var w = GameWorld(seed: 1)
        // 장애물을 무시하기 위해 무적 시간이 아닌, 처음 45m 안전 구간만 사용
        run(&w, seconds: 2.0)
        XCTAssertEqual(w.distance, 36.4, accuracy: 0.5) // 18 m/s → 약간 가속
        XCTAssertEqual(w.hearts, 3)
    }

    func testNoPatternBlocksAllThreeLanesWithHoles() {
        for seed in UInt64(0)..<50 {
            var objects: [TrackObject] = []
            var spawner = TrackSpawner(seed: seed)
            spawner.fill(upTo: 3000, into: &objects)
            var holesAt: [Double: Set<Int>] = [:]
            for o in objects where o.kind == .iceHole {
                holesAt[o.distance, default: []].insert(o.lane!.rawValue)
            }
            for (_, lanes) in holesAt { XCTAssertLessThan(lanes.count, 3, "seed \(seed)") }
        }
    }

    func testArchesOnlyFromZoneTwo() {
        for seed in UInt64(0)..<30 {
            var objects: [TrackObject] = []
            var spawner = TrackSpawner(seed: seed)
            spawner.fill(upTo: 1200, into: &objects)
            for o in objects where o.kind == .iceArch {
                XCTAssertGreaterThanOrEqual(o.distance, 500 - 40, "seed \(seed)")
            }
        }
    }

    func testStandingStillInHoleLaneLosesHeartThenInvincible() {
        var (w, hole) = worldWithHoleAhead()
        moveTo(lane: hole.lane!, &w)
        run(&w, seconds: (hole.distance - w.distance) / 18 + 0.3)
        XCTAssertEqual(w.hearts, 2)
        XCTAssertTrue(w.events.contains(.hit(.iceHole)))
        XCTAssertGreaterThan(w.invincibleRemaining, 0)
    }

    func testJumpingOverHoleAvoidsHitAndCanGrabAnchovy() {
        var (w, hole) = worldWithHoleAhead()
        moveTo(lane: hole.lane!, &w)
        // 균열 3m 앞에서 점프
        while w.distance < hole.distance - 3 { w.step(dt) }
        w.handle(.jump)
        run(&w, seconds: 1.0)
        XCTAssertEqual(w.hearts, 3)
        XCTAssertFalse(w.events.contains(.hit(.iceHole)))
        XCTAssertEqual(w.coins, 1, "균열 위 황금 멸치")
    }

    func testCollectingJelliesScoresTenEach() {
        var w = GameWorld(seed: 3)
        guard let jelly = w.objects.first(where: { $0.kind == .fishJelly }) else { return XCTFail() }
        moveTo(lane: jelly.lane!, &w)
        while w.distance < jelly.distance + 0.5 { w.step(dt) }
        XCTAssertGreaterThanOrEqual(w.jelliesCollected, 1)
        XCTAssertEqual(w.score, w.jelliesCollected * 10 + w.coins * 50)
    }

    func testThreeHitsDefeat() {
        var w = GameWorld(seed: 11)
        var hits = 0
        // 장애물 레인을 따라가며 계속 부딪힘
        for _ in 0..<(120 * 120) where !w.isDefeated {
            if let next = w.objects.first(where: { $0.kind == .iceHole && !$0.isResolved && $0.distance > w.distance }),
               w.player.lane != next.lane!, !w.player.isChangingLane {
                w.handle(next.lane!.rawValue < w.player.lane.rawValue ? .left : .right)
            }
            w.step(dt)
            hits += w.events.filter { if case .hit = $0 { return true } else { return false } }.count
            w.clearFrameEvents()
        }
        XCTAssertTrue(w.isDefeated)
        XCTAssertEqual(w.hearts, 0)
        XCTAssertEqual(hits, 3)
    }

    func testDefeatedWorldIgnoresInputAndTime() {
        var w = GameWorld(seed: 11)
        w.forceDefeatForTesting()
        let d = w.distance
        w.handle(.jump)
        w.step(dt)
        XCTAssertEqual(w.distance, d)
        XCTAssertTrue(w.playerActions.isEmpty)
    }

    func testObjectsBehindPlayerAreDespawned() {
        var w = GameWorld(seed: 5)
        // 처음 안전 구간 이후 충돌 무시: 무적 상태를 계속 유지할 수는 없으니 짧게만 확인
        while w.distance < 200, !w.isDefeated {
            w.step(dt)
            for o in w.objects {
                XCTAssertGreaterThanOrEqual(w.depth(of: o) + o.kind.length / w.config.viewDistance, w.config.despawnDepth - 0.01)
            }
        }
    }

    // MARK: helpers

    /// 첫 화면 안에 균열이 있는 시드를 찾아 돌려줍니다.
    private func worldWithHoleAhead() -> (GameWorld, TrackObject) {
        for seed in UInt64(0)..<200 {
            let w = GameWorld(seed: seed)
            if let hole = w.objects.first(where: { $0.kind == .iceHole }) { return (w, hole) }
        }
        fatalError("균열이 있는 시드를 찾지 못함")
    }

    private func moveTo(lane: Lane, _ w: inout GameWorld) {
        while w.player.lane != lane {
            w.handle(lane.rawValue < w.player.lane.rawValue ? .left : .right)
            for _ in 0..<15 { w.step(dt) }
        }
    }
}
