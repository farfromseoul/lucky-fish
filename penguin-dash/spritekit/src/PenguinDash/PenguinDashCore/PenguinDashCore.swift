// PenguinDashCore — Penguin Dash의 렌더링 독립 도메인 로직.
//
// 규칙
// - Foundation 외 Apple UI 프레임워크(UIKit/SwiftUI/SpriteKit/RealityKit) import 금지.
// - 프레임 루프에서 호출되는 API(`GameSession.advance(by:)` 등)는 힙 할당이 없어야 합니다.
// - 렌더 레이어는 이 모듈의 상태를 "읽기만" 하고, 입력은 이벤트로만 전달합니다.

public enum PenguinDashCore {
    /// 코어 모듈 버전. 세이브 스키마 버전과는 별개입니다.
    public static let version = "0.1.0-m0"
}
