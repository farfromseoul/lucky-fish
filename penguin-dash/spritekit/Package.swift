// swift-tools-version:6.0
//
// 저장소 루트 Swift 패키지: 게임별 "순수 Swift 코어" 모듈을 담습니다.
// - UIKit / SpriteKit / SwiftUI 의존성 금지 (Linux 클라우드 세션에서도 `swift test` 가능해야 함)
// - iOS 앱 프로젝트(src/PenguinDash/PenguinDash.xcodeproj)는 이 패키지를 로컬 패키지로 참조합니다.
// - 2호작 착수 시 `DeepCastCore` 타깃을 같은 방식으로 추가합니다.

import PackageDescription

let package = Package(
    name: "GameCores",
    platforms: [
        .iOS(.v17),
        .macOS(.v14),
    ],
    products: [
        .library(name: "PenguinDashCore", targets: ["PenguinDashCore"]),
    ],
    targets: [
        .target(
            name: "PenguinDashCore",
            path: "src/PenguinDash/PenguinDashCore"
        ),
        .testTarget(
            name: "PenguinDashCoreTests",
            dependencies: ["PenguinDashCore"],
            path: "tests/PenguinDashCoreTests"
        ),
    ]
)
