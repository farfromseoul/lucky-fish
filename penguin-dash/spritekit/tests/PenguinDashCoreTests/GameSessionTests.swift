import XCTest
@testable import PenguinDashCore

final class GameSessionTests: XCTestCase {
    func testNewSessionIsReadyAndDoesNotAdvance() {
        var s = GameSession()
        XCTAssertEqual(s.phase, .ready)
        XCTAssertEqual(s.advance(by: 1.0), 0)
        XCTAssertEqual(s.runTime, 0)
    }

    func testRunningSessionAccumulatesTime() {
        var s = GameSession()
        XCTAssertTrue(s.send(.start))
        for _ in 0..<60 { s.advance(by: 1.0 / 60.0) }
        XCTAssertEqual(s.runTime, 1.0, accuracy: 1e-9)
        XCTAssertEqual(s.tickCount, 120)
        XCTAssertEqual(s.runCount, 1)
    }

    func testPauseFreezesTimeAndResumeDiscardsBacklog() {
        var s = GameSession()
        s.send(.start)
        s.advance(by: 0.5)
        let frozen = s.runTime
        XCTAssertTrue(s.send(.pause))
        XCTAssertEqual(s.advance(by: 3.0), 0)
        XCTAssertEqual(s.runTime, frozen)
        XCTAssertTrue(s.send(.resume))
        XCTAssertEqual(s.runTime, frozen)
        XCTAssertEqual(s.runCount, 1, "resume은 새 판이 아님")
    }

    func testRetryStartsFreshRunImmediately() {
        var s = GameSession()
        s.send(.start)
        s.advance(by: 0.5)
        XCTAssertTrue(s.send(.playerDefeated))
        XCTAssertEqual(s.phase, .gameOver)
        XCTAssertEqual(s.advance(by: 1.0), 0, "게임오버 중에는 시뮬레이션 정지")

        XCTAssertTrue(s.send(.retry))
        XCTAssertEqual(s.phase, .running)
        XCTAssertEqual(s.runTime, 0)
        XCTAssertEqual(s.tickCount, 0)
        XCTAssertEqual(s.runCount, 2)
    }

    func testInvalidEventLeavesStateUntouched() {
        var s = GameSession()
        s.send(.start)
        s.send(.playerDefeated)
        XCTAssertFalse(s.send(.playerDefeated))
        XCTAssertFalse(s.send(.pause))
        XCTAssertEqual(s.phase, .gameOver)
    }

    func testReturnToTitleThenStartCountsNewRun() {
        var s = GameSession()
        s.send(.start)
        s.send(.playerDefeated)
        s.send(.returnToTitle)
        XCTAssertEqual(s.phase, .ready)
        s.send(.start)
        XCTAssertEqual(s.runCount, 2)
        XCTAssertEqual(s.runTime, 0)
    }
}
