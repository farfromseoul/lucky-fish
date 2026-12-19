import SwiftUI

struct PauseOverlay: View {
    @Environment(GameRuntime.self) private var runtime

    var body: some View {
        ZStack {
            Color.black.opacity(0.45).ignoresSafeArea()
            VStack(spacing: 20) {
                Text("일시정지")
                    .font(.system(size: 32, weight: .black, design: .rounded))
                    .foregroundStyle(.white)
                PrimaryButton(title: "계속 달리기", systemImage: "play.fill") { runtime.send(.resume) }
                SecondaryButton(title: "타이틀로") { runtime.send(.returnToTitle) }
            }
        }
    }
}
