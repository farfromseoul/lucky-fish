import Foundation
import XCTest

/// AGENTS.md §4: 코어 모듈은 UI/렌더 프레임워크에 의존하면 안 됩니다.
/// 소스 파일의 import 문을 정적으로 검사해 의존성 누수를 잡습니다.
final class CoreIsolationTests: XCTestCase {
    private static let forbiddenModules = [
        "UIKit", "SwiftUI", "SpriteKit", "SceneKit", "RealityKit",
        "CoreHaptics", "AVFoundation", "GameplayKit", "Metal", "AppKit",
    ]

    private var coreSourceDirectory: URL {
        // tests/PenguinDashCoreTests/<this file> → repo root
        URL(fileURLWithPath: #filePath)
            .deletingLastPathComponent()
            .deletingLastPathComponent()
            .deletingLastPathComponent()
            .appendingPathComponent("src/PenguinDash/PenguinDashCore")
    }

    func testCoreSourcesDoNotImportUIFrameworks() throws {
        let fm = FileManager.default
        let files = try fm.contentsOfDirectory(atPath: coreSourceDirectory.path)
            .filter { $0.hasSuffix(".swift") }
        XCTAssertFalse(files.isEmpty, "코어 소스를 찾지 못함: \(coreSourceDirectory.path)")

        for file in files {
            let text = try String(contentsOf: coreSourceDirectory.appendingPathComponent(file), encoding: .utf8)
            for line in text.split(separator: "\n") {
                let trimmed = line.trimmingCharacters(in: .whitespaces)
                guard trimmed.hasPrefix("import ") || trimmed.contains(" import ") else { continue }
                guard !trimmed.hasPrefix("//") else { continue }
                for module in Self.forbiddenModules {
                    let tokens = trimmed.split(whereSeparator: { $0 == " " || $0 == "." })
                    XCTAssertFalse(tokens.contains(Substring(module)),
                                   "\(file): 코어에서 금지된 모듈 import → \(trimmed)")
                }
            }
        }
    }
}
