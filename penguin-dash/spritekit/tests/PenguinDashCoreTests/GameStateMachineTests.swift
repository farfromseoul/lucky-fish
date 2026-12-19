import XCTest
@testable import PenguinDashCore

final class GameStateMachineTests: XCTestCase {
    private let allPhases: [GamePhase] = [.ready, .running, .paused, .gameOver]
    private let allEvents: [GameEvent] = [.start, .pause, .resume, .playerDefeated, .retry, .returnToTitle]

    func testAllowedTransitions() {
        XCTAssertEqual(GameStateMachine.transition(from: .ready, on: .start), .running)
        XCTAssertEqual(GameStateMachine.transition(from: .running, on: .pause), .paused)
        XCTAssertEqual(GameStateMachine.transition(from: .running, on: .playerDefeated), .gameOver)
        XCTAssertEqual(GameStateMachine.transition(from: .paused, on: .resume), .running)
        XCTAssertEqual(GameStateMachine.transition(from: .paused, on: .returnToTitle), .ready)
        XCTAssertEqual(GameStateMachine.transition(from: .gameOver, on: .retry), .running)
        XCTAssertEqual(GameStateMachine.transition(from: .gameOver, on: .returnToTitle), .ready)
    }

    func testExactlySevenTransitionsAreAllowed() {
        var allowed = 0
        for p in allPhases {
            for e in allEvents where GameStateMachine.transition(from: p, on: e) != nil {
                allowed += 1
            }
        }
        XCTAssertEqual(allowed, 7, "전이 테이블이 바뀌었다면 테스트와 GDD 흐름을 함께 검토하세요")
    }

    func testDuplicateDefeatAfterGameOverIsIgnored() {
        XCTAssertNil(GameStateMachine.transition(from: .gameOver, on: .playerDefeated))
    }

    func testRetrySkipsTitle() {
        // 1초 원탭 리트라이: 결과 화면에서 곧바로 running
        XCTAssertEqual(GameStateMachine.transition(from: .gameOver, on: .retry), .running)
        XCTAssertNil(GameStateMachine.transition(from: .ready, on: .retry))
    }

    func testCannotPauseOutsideRun() {
        XCTAssertNil(GameStateMachine.transition(from: .ready, on: .pause))
        XCTAssertNil(GameStateMachine.transition(from: .gameOver, on: .pause))
        XCTAssertNil(GameStateMachine.transition(from: .paused, on: .pause))
    }
}
