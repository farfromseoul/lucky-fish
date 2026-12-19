import Foundation
import Observation
import PenguinDashCore

/// SwiftUI 셸 ↔ 순수 Swift 코어(`GameSession`) ↔ 렌더 레이어를 잇는 얇은 어댑터.
///
/// - SwiftUI는 `phase`만 관찰합니다. 매 프레임 바뀌는 값(점수·거리 등)은 관찰 대상에서 빼고
///   HUD가 주기적으로 읽어 갑니다. 프레임마다 SwiftUI 재계산이 일어나지 않게 하기 위함입니다.
/// - 렌더 레이어(현재 SpriteKit `GameScene`)는 프레임마다 `advance(by:)` → 상태 읽기 →
///   `clearFrameEvents()` 순서로 호출합니다. 엔진을 바꿔도 이 인터페이스는 그대로 둡니다.
@Observable
final class GameRuntime {
    private(set) var phase: GamePhase = .ready

    @ObservationIgnored private(set) var session = GameSession(seed: UInt64.random(in: 0...UInt64.max))

    var config: GameConfig { session.config }

    /// 사용자 메뉴 입력/시스템 이벤트를 코어에 전달합니다.
    func send(_ event: GameEvent) {
        guard session.send(event) else { return }
        syncPhase()
    }

    /// 스와이프 입력.
    func handle(_ input: PlayerInput) {
        session.handle(input)
    }

    /// 렌더 루프에서 프레임마다 호출됩니다.
    func advance(by frameDelta: TimeInterval) {
        session.advance(by: frameDelta)
        syncPhase()
    }

    /// 렌더 레이어가 이번 프레임 이벤트를 소비한 뒤 호출합니다.
    func clearFrameEvents() {
        session.clearFrameEvents()
    }

    private func syncPhase() {
        // 실제로 바뀔 때만 써서 불필요한 SwiftUI 무효화를 막습니다.
        if phase != session.phase { phase = session.phase }
    }
}
