import XCTest
@testable import PenguinDashCore

final class FixedTimestepTests: XCTestCase {
    func testSixtyHertzFramesProduceTwoStepsAt120HzSimulation() {
        var ts = FixedTimestep(stepDuration: 1.0 / 120.0)
        var total = 0
        for _ in 0..<60 { total += ts.consume(1.0 / 60.0) }
        XCTAssertEqual(total, 120)
    }

    func testOneTwentyHertzFramesProduceOneStepEach() {
        var ts = FixedTimestep(stepDuration: 1.0 / 120.0)
        var total = 0
        for _ in 0..<120 { total += ts.consume(1.0 / 120.0) }
        XCTAssertEqual(total, 120)
    }

    func testSimulationIsRefreshRateIndependent() {
        var a = FixedTimestep(), b = FixedTimestep()
        var stepsA = 0, stepsB = 0
        for _ in 0..<600 { stepsA += a.consume(1.0 / 60.0) }   // 10초 @60Hz
        for _ in 0..<1200 { stepsB += b.consume(1.0 / 120.0) } // 10초 @120Hz
        XCTAssertEqual(stepsA, stepsB)
        XCTAssertEqual(stepsA, 1200)
    }

    func testPartialFramesAccumulate() {
        var ts = FixedTimestep(stepDuration: 0.01)
        XCTAssertEqual(ts.consume(0.004), 0)
        XCTAssertEqual(ts.consume(0.004), 0)
        XCTAssertEqual(ts.consume(0.004), 1)
        XCTAssertEqual(ts.accumulator, 0.002, accuracy: 1e-9)
        XCTAssertEqual(ts.interpolationAlpha, 0.2, accuracy: 1e-6)
    }

    func testLongHitchIsClampedAndAccumulatorDropped() {
        var ts = FixedTimestep(stepDuration: 0.01, maxStepsPerFrame: 8)
        XCTAssertEqual(ts.consume(2.0), 8)
        XCTAssertEqual(ts.accumulator, 0)
    }

    func testInvalidDeltasAreIgnored() {
        var ts = FixedTimestep()
        XCTAssertEqual(ts.consume(0), 0)
        XCTAssertEqual(ts.consume(-1), 0)
        XCTAssertEqual(ts.consume(.nan), 0)
        XCTAssertEqual(ts.consume(.infinity), 0)
        XCTAssertEqual(ts.accumulator, 0)
    }

    func testAccumulatorStaysWithinOneStep() {
        var ts = FixedTimestep(stepDuration: 1.0 / 120.0)
        for i in 0..<1000 {
            _ = ts.consume(Double(i % 7 + 1) / 500.0)
            XCTAssertGreaterThanOrEqual(ts.accumulator, 0)
            XCTAssertLessThan(ts.accumulator, ts.stepDuration)
        }
    }
}
