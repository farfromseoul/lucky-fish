import XCTest
@testable import PenguinDashCore

final class PlayerStateTests: XCTestCase {
    private let config = GameConfig.standard
    private let dt = 1.0 / 120.0
    private var actions: [PlayerAction] = []

    private func run(_ p: inout PlayerState, seconds: Double) {
        var t = 0.0
        while t < seconds - 1e-9 {
            p.step(dt, config: config, actions: &actions)
            t += dt
        }
    }

    func testLaneChangeTakesTenthOfSecond() {
        var p = PlayerState()
        p.handle(.left, config: config, actions: &actions)
        XCTAssertEqual(p.lane, .left)
        XCTAssertTrue(p.isChangingLane)
        run(&p, seconds: 0.05)
        XCTAssertEqual(p.laneX, -0.5, accuracy: 0.05)
        run(&p, seconds: 0.051)
        XCTAssertFalse(p.isChangingLane)
        XCTAssertEqual(p.laneX, -1)
    }

    func testCannotLeaveTrack() {
        var p = PlayerState()
        p.handle(.left, config: config, actions: &actions)
        run(&p, seconds: 0.2)
        p.handle(.left, config: config, actions: &actions)
        XCTAssertEqual(p.lane, .left)
        XCTAssertNil(p.bufferedInput)
    }

    func testRapidSwipesAreBufferedNotDropped() {
        var p = PlayerState()
        p.handle(.right, config: config, actions: &actions)
        run(&p, seconds: 0.04)
        p.handle(.left, config: config, actions: &actions) // 이동 중 → 버퍼
        XCTAssertEqual(p.bufferedInput, .left)
        run(&p, seconds: 0.25)
        XCTAssertEqual(p.lane, .center)
        XCTAssertEqual(p.laneX, 0)
    }

    func testBufferedInputExpiresAfter120ms() {
        var p = PlayerState()
        p.handle(.jump, config: config, actions: &actions)
        p.handle(.jump, config: config, actions: &actions) // 2단 점프
        p.handle(.jump, config: config, actions: &actions) // 3번째 → 버퍼
        XCTAssertEqual(p.bufferedInput, .jump)
        run(&p, seconds: 0.13)
        XCTAssertNil(p.bufferedInput)
    }

    func testJumpThenDoubleJumpThenLand() {
        var p = PlayerState()
        p.handle(.jump, config: config, actions: &actions)
        XCTAssertEqual(actions.last, .jump)
        run(&p, seconds: 0.2)
        XCTAssertGreaterThan(p.height, 0.5)
        p.handle(.jump, config: config, actions: &actions)
        XCTAssertEqual(actions.last, .doubleJump)
        XCTAssertEqual(p.airJumpsUsed, 1)
        run(&p, seconds: 2)
        XCTAssertTrue(p.isGrounded)
        XCTAssertEqual(p.height, 0)
        XCTAssertEqual(p.airJumpsUsed, 0)
        XCTAssertTrue(actions.contains(.land))
    }

    func testJumpApexClearsIceHoleWindow() {
        // 단일 점프로 최고 속도(40 m/s)에서도 균열(2.4m)을 넘을 만큼 체공
        let airTime = 2 * config.jumpVelocity / config.gravity
        XCTAssertGreaterThan(airTime * 40, TrackObjectKind.iceHole.length + 4)
    }

    func testGroundSlideLasts065Seconds() {
        var p = PlayerState()
        p.handle(.slide, config: config, actions: &actions)
        XCTAssertTrue(p.isSliding)
        run(&p, seconds: 0.6)
        XCTAssertTrue(p.isSliding)
        run(&p, seconds: 0.06)
        XCTAssertFalse(p.isSliding)
    }

    func testAirSlideDivesThenSlidesOnLanding() {
        var p = PlayerState()
        p.handle(.jump, config: config, actions: &actions)
        run(&p, seconds: 0.15)
        p.handle(.slide, config: config, actions: &actions)
        XCTAssertEqual(actions.last, .dive)
        XCTAssertLessThan(p.verticalVelocity, 0)
        run(&p, seconds: 0.15)
        XCTAssertTrue(p.isGrounded)
        XCTAssertTrue(p.isSliding)
        XCTAssertTrue(actions.contains(.slide))
    }

    func testJumpCancelsSlide() {
        var p = PlayerState()
        p.handle(.slide, config: config, actions: &actions)
        p.handle(.jump, config: config, actions: &actions)
        XCTAssertFalse(p.isSliding)
        XCTAssertGreaterThan(p.verticalVelocity, 0)
    }
}
