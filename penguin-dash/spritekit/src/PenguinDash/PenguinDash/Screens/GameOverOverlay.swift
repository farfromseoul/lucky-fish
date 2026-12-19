import SwiftUI

/// 결과 오버레이. 화면 아무 곳이나 탭하면 즉시 리트라이(1초 원탭 리트라이).
struct GameOverOverlay: View {
    @Environment(GameRuntime.self) private var runtime
    @State private var appeared = false

    var body: some View {
        let world = runtime.session.world
        ZStack {
            Color(red: 0.2, green: 0.28, blue: 0.55).opacity(0.35).ignoresSafeArea()
                .contentShape(Rectangle())
                .onTapGesture { runtime.send(.retry) }
            VStack(spacing: 14) {
                Text("앗, 미끄러졌다!")
                    .font(.system(size: 30, weight: .black, design: .rounded))
                    .foregroundStyle(.white)
                    .shadow(color: .black.opacity(0.15), radius: 4, y: 2)
                VStack(spacing: 10) {
                    ResultRow(icon: "star.fill", label: "점수", value: world.score.formatted())
                    ResultRow(icon: "figure.run", label: "거리", value: "\(Int(world.distance)) m")
                    ResultRow(icon: "fish.fill", label: "생선 젤리", value: "\(world.jelliesCollected)")
                    ResultRow(icon: "circle.hexagongrid.fill", label: "황금 멸치", value: "\(world.coins)")
                }
                .padding(18)
                .frame(maxWidth: 280)
                .background(.white.opacity(0.85), in: RoundedRectangle(cornerRadius: 24, style: .continuous))
                PrimaryButton(title: "다시 달리기", systemImage: "arrow.clockwise") { runtime.send(.retry) }
                    .padding(.top, 6)
                SecondaryButton(title: "타이틀로") { runtime.send(.returnToTitle) }
            }
            .scaleEffect(appeared ? 1 : 0.85)
            .opacity(appeared ? 1 : 0)
        }
        .onAppear {
            withAnimation(.spring(response: 0.3, dampingFraction: 0.7)) { appeared = true }
        }
    }
}

private struct ResultRow: View {
    let icon: String
    let label: String
    let value: String

    var body: some View {
        HStack {
            Image(systemName: icon)
                .foregroundStyle(Color(red: 1, green: 0.66, blue: 0.3))
                .frame(width: 24)
            Text(label)
                .foregroundStyle(Color(red: 0.35, green: 0.42, blue: 0.62))
            Spacer()
            Text(value)
                .foregroundStyle(Color(red: 0.2, green: 0.27, blue: 0.5))
                .monospacedDigit()
        }
        .font(.system(size: 18, weight: .bold, design: .rounded))
    }
}
