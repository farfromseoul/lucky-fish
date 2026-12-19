import SwiftUI

struct TitleView: View {
    @Environment(GameRuntime.self) private var runtime
    @State private var pulse = false

    private let navy = Color(red: 0.2, green: 0.27, blue: 0.5)

    var body: some View {
        VStack(spacing: 10) {
            Spacer().frame(height: 70)
            Text("PENGUIN DASH")
                .font(.system(size: 44, weight: .black, design: .rounded))
                .foregroundStyle(.white)
                .shadow(color: Color(red: 0.45, green: 0.6, blue: 0.95).opacity(0.9), radius: 0, x: 0, y: 4)
                .shadow(color: .black.opacity(0.12), radius: 10, y: 6)
            Text("남극 대시")
                .font(.system(size: 20, weight: .heavy, design: .rounded))
                .foregroundStyle(navy.opacity(0.85))
            Spacer()
            VStack(spacing: 8) {
                Text("탭해서 출발!")
                    .font(.system(size: 22, weight: .heavy, design: .rounded))
                    .foregroundStyle(navy)
                    .scaleEffect(pulse ? 1.06 : 0.96)
                HStack(spacing: 14) {
                    hint("arrow.left.and.right", "레인")
                    hint("arrow.up", "점프")
                    hint("arrow.down", "슬라이드")
                }
            }
            .padding(.vertical, 14)
            .padding(.horizontal, 22)
            .background(.white.opacity(0.75), in: RoundedRectangle(cornerRadius: 24, style: .continuous))
            .padding(.bottom, 36)
        }
        .frame(maxWidth: .infinity, maxHeight: .infinity)
        .contentShape(Rectangle())
        .onTapGesture { runtime.send(.start) }
        .onAppear {
            withAnimation(.easeInOut(duration: 0.7).repeatForever(autoreverses: true)) { pulse = true }
        }
        .accessibilityAddTraits(.isButton)
        .accessibilityLabel("탭해서 출발")
    }

    private func hint(_ symbol: String, _ label: String) -> some View {
        HStack(spacing: 4) {
            Image(systemName: symbol)
            Text(label)
        }
        .font(.system(size: 13, weight: .bold, design: .rounded))
        .foregroundStyle(navy.opacity(0.7))
    }
}
