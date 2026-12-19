import SwiftUI
import PenguinDashCore

/// 화면 구성의 최상위.
///
/// 게임 렌더 뷰(`GameView`)는 항상 마운트된 상태로 두고, 그 위에 단계별 SwiftUI 오버레이만 바꿉니다.
/// 씬을 다시 만들지 않으므로 게임오버 → 리트라이가 즉시 이어집니다(1초 원탭 리트라이 원칙).
struct RootView: View {
    @Environment(GameRuntime.self) private var runtime
    @Environment(\.scenePhase) private var scenePhase

    var body: some View {
        ZStack {
            GameView(runtime: runtime)
                .ignoresSafeArea()

            overlay
                .transition(.opacity)
        }
        .animation(.easeOut(duration: 0.15), value: runtime.phase)
        .onChange(of: scenePhase) { _, newPhase in
            // 백그라운드/알림센터 진입 시 자동 일시정지
            if newPhase != .active { runtime.send(.pause) }
        }
    }

    @ViewBuilder
    private var overlay: some View {
        switch runtime.phase {
        case .ready:    TitleView()
        case .running:  HUDView()
        case .paused:   PauseOverlay()
        case .gameOver: GameOverOverlay()
        }
    }
}
