import XCTest
@testable import PenguinDashCore

final class TrackProjectionTests: XCTestCase {
    private let p = TrackProjection(config: .standard, width: 400, height: 1000)

    func testScaleFormulaMatchesGDD() {
        XCTAssertEqual(p.scale(0), 1, accuracy: 1e-12)
        XCTAssertEqual(p.scale(1), 1 / 4.2, accuracy: 1e-12)
        XCTAssertEqual(p.scale(0.5), 1 / (1 + 0.5 * 3.2), accuracy: 1e-12)
    }

    func testHorizonAtSixtyEightPercent() {
        XCTAssertEqual(p.horizonY, 680, accuracy: 1e-9)
    }

    func testPlayerDepthMapsToPlayerY() {
        XCTAssertEqual(p.y(0), p.playerY, accuracy: 1e-9)
        XCTAssertEqual(p.x(laneOffset: 1, z: 0), 200 + p.laneSpacing, accuracy: 1e-9)
    }

    func testYIncreasesMonotonicallyTowardHorizonAndNeverPassesIt() {
        var last = p.y(-0.15)
        var z = -0.14
        while z <= 1.0 {
            let y = p.y(z)
            XCTAssertGreaterThan(y, last)
            XCTAssertLessThan(y, p.horizonY)
            last = y
            z += 0.01
        }
    }

    func testApproachSpeedsUpNearPlayer() {
        // 같은 깊이 변화라도 가까울수록 화면 이동량이 큼 (다가올수록 빨라지는 입체감)
        let far = p.y(0.9) - p.y(0.8)
        let near = p.y(0.1) - p.y(0.0)
        XCTAssertGreaterThan(near, far * 3)
    }

    func testLanesFanOutTowardPlayer() {
        let farGap = p.x(laneOffset: 1, z: 1) - p.x(laneOffset: -1, z: 1)
        let nearGap = p.x(laneOffset: 1, z: 0) - p.x(laneOffset: -1, z: 0)
        XCTAssertGreaterThan(nearGap, farGap)
        XCTAssertEqual(p.x(laneOffset: 0, z: 0.7), 200, accuracy: 1e-9)
    }
}
