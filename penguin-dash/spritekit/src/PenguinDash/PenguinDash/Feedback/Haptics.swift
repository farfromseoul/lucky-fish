import UIKit

/// GDD §8 이벤트별 햅틱. UIKit 피드백 제너레이터는 시뮬레이터·미지원 기기에서 조용히 무시되므로 안전합니다.
/// M4(P4-1)에서 CoreHaptics 패턴으로 확장합니다.
final class Haptics {
    private let light = UIImpactFeedbackGenerator(style: .light)
    private let soft = UIImpactFeedbackGenerator(style: .soft)
    private let medium = UIImpactFeedbackGenerator(style: .medium)
    private let heavy = UIImpactFeedbackGenerator(style: .heavy)
    private let notify = UINotificationFeedbackGenerator()
    private var lastJellyTime: TimeInterval = 0

    var isEnabled = true

    func prepare() {
        light.prepare(); soft.prepare(); medium.prepare(); heavy.prepare(); notify.prepare()
    }

    /// 생선 젤리: 가벼운 톡 (연속 섭취 시 너무 촘촘하지 않게 40ms 간격 제한)
    func jelly(at time: TimeInterval) {
        guard isEnabled, time - lastJellyTime > 0.04 else { return }
        lastJellyTime = time
        light.impactOccurred(intensity: 0.7)
    }

    func anchovy() { guard isEnabled else { return }; medium.impactOccurred(intensity: 0.8) }
    func move() { guard isEnabled else { return }; soft.impactOccurred(intensity: 0.6) }
    func doubleJump() { guard isEnabled else { return }; soft.impactOccurred(intensity: 1.0) }
    func slide() { guard isEnabled else { return }; medium.impactOccurred() }
    func hit() { guard isEnabled else { return }; notify.notificationOccurred(.error) }
    func defeated() { guard isEnabled else { return }; heavy.impactOccurred() }
    func zone() { guard isEnabled else { return }; notify.notificationOccurred(.success) }
}
