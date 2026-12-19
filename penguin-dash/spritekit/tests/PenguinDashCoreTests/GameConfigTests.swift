import XCTest
@testable import PenguinDashCore

/// GDD 수치 계약 테스트: `docs/gdd-01-penguin-runner.md`와 다르면 실패합니다.
final class GameConfigTests: XCTestCase {
    private let c = GameConfig.standard

    func testControlValuesMatchGDD() {
        XCTAssertEqual(c.laneCount, 3)
        XCTAssertEqual(c.laneSwitchDuration, 0.10, accuracy: 1e-12)
        XCTAssertEqual(c.inputBufferDuration, 0.12, accuracy: 1e-12)
        XCTAssertEqual(c.slideDuration, 0.65, accuracy: 1e-12)
        XCTAssertEqual(c.airJumpCount, 1)
    }

    func testPerspectiveValuesMatchGDD() {
        XCTAssertEqual(c.horizonHeightRatio, 0.68, accuracy: 1e-12)
        XCTAssertEqual(c.perspectiveFactor, 3.2, accuracy: 1e-12)
        XCTAssertEqual(c.spawnDepth, 1.0, accuracy: 1e-12)
        XCTAssertEqual(c.playerDepth, 0.0, accuracy: 1e-12)
        XCTAssertEqual(c.despawnDepth, -0.15, accuracy: 1e-12)
        XCTAssertGreaterThan(c.spawnDepth, c.playerDepth)
        XCTAssertGreaterThan(c.playerDepth, c.despawnDepth)
    }

    func testHealthFeverAndJuiceValuesMatchGDD() {
        XCTAssertEqual(c.baseHearts, 3)
        XCTAssertEqual(c.hitInvincibilityDuration, 1.2, accuracy: 1e-12)
        XCTAssertEqual(c.checkpointInterval, 500, accuracy: 1e-12)
        XCTAssertEqual(c.feverDuration, 5.0, accuracy: 1e-12)
        XCTAssertEqual(c.feverSpeedMultiplier, 1.6, accuracy: 1e-12)
        XCTAssertEqual(c.hitStopDuration, 0.06, accuracy: 1e-12)
        XCTAssertLessThanOrEqual(c.retryLatencyBudget, 1.0)
    }
}
