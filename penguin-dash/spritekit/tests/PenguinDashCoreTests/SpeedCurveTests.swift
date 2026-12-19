import XCTest
@testable import PenguinDashCore

final class SpeedCurveTests: XCTestCase {
    func testZoneTableMatchesGDD() {
        let z = SpeedCurve.zones
        XCTAssertEqual(z.count, 5)
        XCTAssertEqual(z.map(\.startDistance), [0, 500, 1000, 1500, 2000])
        XCTAssertEqual(z.map(\.startSpeed), [18, 22, 26, 30, 34])
        XCTAssertEqual(z.map(\.endSpeed), [22, 26, 30, 34, 40])
    }

    func testBoundaries() {
        XCTAssertEqual(SpeedCurve.baseSpeed(at: 0), 18, accuracy: 1e-9)
        XCTAssertEqual(SpeedCurve.baseSpeed(at: 250), 20, accuracy: 1e-9)
        XCTAssertEqual(SpeedCurve.baseSpeed(at: 499.999), 22, accuracy: 1e-3)
        XCTAssertEqual(SpeedCurve.baseSpeed(at: 500), 22, accuracy: 1e-9)
        XCTAssertEqual(SpeedCurve.zoneIndex(at: 499.9), 0)
        XCTAssertEqual(SpeedCurve.zoneIndex(at: 500), 1)
        XCTAssertEqual(SpeedCurve.zoneIndex(at: 2000), 4)
    }

    func testSpeedIsContinuousAndCapped() {
        var last = SpeedCurve.baseSpeed(at: 0)
        var d = 0.0
        while d < 6000 {
            let v = SpeedCurve.baseSpeed(at: d)
            XCTAssertGreaterThanOrEqual(v, last - 1e-9)
            XCTAssertLessThan(v - last, 0.05, "구역 경계에서 속도가 튀면 안 됨")
            XCTAssertLessThanOrEqual(v, 40)
            last = v
            d += 1
        }
        XCTAssertEqual(SpeedCurve.baseSpeed(at: 100_000), 40)
    }

    func testNegativeDistanceIsClamped() {
        XCTAssertEqual(SpeedCurve.baseSpeed(at: -10), 18)
    }
}
