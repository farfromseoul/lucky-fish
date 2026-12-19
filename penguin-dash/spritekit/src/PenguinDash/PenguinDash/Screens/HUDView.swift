import SwiftUI

/// 플레이 중 HUD: 하트 3칸 · 점수 · 거리 · 일시정지.
/// Safe Area 안쪽에만 배치해 Dynamic Island / Home Indicator와 겹치지 않게 합니다.
struct HUDView: View {
    @Environment(GameRuntime.self) private var runtime

    var body: some View {
        // 매 프레임 SwiftUI를 갱신하지 않도록 20Hz로만 코어 값을 읽습니다.
        TimelineView(.periodic(from: .now, by: 0.05)) { _ in
            let world = runtime.session.world
            VStack {
                HStack(alignment: .top, spacing: 10) {
                    HeartsPill(hearts: world.hearts, maxHearts: world.config.baseHearts)
                    Spacer(minLength: 0)
                    ScorePill(score: world.score, distance: world.distance)
                    Spacer(minLength: 0)
                    Button {
                        runtime.send(.pause)
                    } label: {
                        Image(systemName: "pause.fill")
                            .font(.system(size: 17, weight: .black))
                            .foregroundStyle(Color(red: 0.25, green: 0.33, blue: 0.6))
                            .frame(width: 46, height: 46)
                            .background(.white.opacity(0.75), in: Circle())
                            .shadow(color: .black.opacity(0.08), radius: 4, y: 2)
                    }
                    .accessibilityLabel("일시정지")
                }
                .padding(.horizontal, 14)
                .padding(.top, 6)
                Spacer()
            }
        }
    }
}

private struct HeartsPill: View {
    let hearts: Int
    let maxHearts: Int

    var body: some View {
        HStack(spacing: 4) {
            ForEach(0..<maxHearts, id: \.self) { i in
                Image(systemName: i < hearts ? "heart.fill" : "heart")
                    .font(.system(size: 20, weight: .bold))
                    .foregroundStyle(i < hearts ? Color(red: 1, green: 0.36, blue: 0.45) : Color.white.opacity(0.8))
                    .scaleEffect(i < hearts ? 1 : 0.85)
                    .animation(.spring(response: 0.25, dampingFraction: 0.5), value: hearts)
            }
        }
        .padding(.horizontal, 12)
        .frame(height: 46)
        .background(.white.opacity(0.55), in: Capsule())
        .accessibilityElement(children: .ignore)
        .accessibilityLabel("하트 \(hearts)개")
    }
}

private struct ScorePill: View {
    let score: Int
    let distance: Double

    var body: some View {
        VStack(spacing: 0) {
            Text(score, format: .number)
                .font(.system(size: 24, weight: .heavy, design: .rounded).monospacedDigit())
                .foregroundStyle(Color(red: 0.2, green: 0.27, blue: 0.5))
                .contentTransition(.numericText())
            Text("\(Int(distance)) m")
                .font(.system(size: 13, weight: .bold, design: .rounded).monospacedDigit())
                .foregroundStyle(Color(red: 0.35, green: 0.45, blue: 0.7))
        }
        .padding(.horizontal, 18)
        .padding(.vertical, 5)
        .background(.white.opacity(0.7), in: RoundedRectangle(cornerRadius: 18, style: .continuous))
        .shadow(color: .black.opacity(0.06), radius: 4, y: 2)
    }
}
