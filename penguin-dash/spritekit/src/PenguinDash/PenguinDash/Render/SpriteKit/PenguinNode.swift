import SpriteKit
import UIKit

/// 뒤에서 본 동글동글 펭귄 (빨간 목도리). 모든 파츠는 init에서 한 번만 만듭니다.
///
/// - `figure`: 점프 높이만큼 위로 움직이는 몸체
/// - `shadow`: 항상 지면에 남는 그림자 (높이에 따라 작아짐)
final class PenguinNode: SKNode {
    let figure = SKNode()
    private let shadow = SKShapeNode(ellipseOf: CGSize(width: 62, height: 16))
    private let body = SKShapeNode(ellipseOf: CGSize(width: 64, height: 74))
    private let backShine = SKShapeNode(ellipseOf: CGSize(width: 22, height: 30))
    private let bottom = SKShapeNode(ellipseOf: CGSize(width: 34, height: 14))
    private let scarf = SKShapeNode(rectOf: CGSize(width: 56, height: 13), cornerRadius: 6.5)
    private let scarfTail = SKShapeNode(rectOf: CGSize(width: 12, height: 26), cornerRadius: 5)
    private let leftFlipper = SKShapeNode(ellipseOf: CGSize(width: 15, height: 36))
    private let rightFlipper = SKShapeNode(ellipseOf: CGSize(width: 15, height: 36))
    private let leftFoot = SKShapeNode(ellipseOf: CGSize(width: 22, height: 11))
    private let rightFoot = SKShapeNode(ellipseOf: CGSize(width: 22, height: 11))
    private let tuft = SKShapeNode(ellipseOf: CGSize(width: 8, height: 12))

    private var spinning = false

    override init() {
        super.init()

        shadow.fillColor = UIColor(hex: 0x5A86B8, alpha: 0.28)
        shadow.strokeColor = .clear
        shadow.position = CGPoint(x: 0, y: -2)
        addChild(shadow)
        addChild(figure)

        func style(_ n: SKShapeNode, _ color: UIColor) {
            n.fillColor = color
            n.strokeColor = .clear
            n.isAntialiased = true
        }

        style(leftFoot, Palette.beakFeet)
        style(rightFoot, Palette.beakFeet)
        leftFoot.position = CGPoint(x: -13, y: 4)
        rightFoot.position = CGPoint(x: 13, y: 4)

        style(leftFlipper, Palette.penguin)
        style(rightFlipper, Palette.penguin)
        leftFlipper.position = CGPoint(x: -31, y: 36)
        rightFlipper.position = CGPoint(x: 31, y: 36)
        leftFlipper.zRotation = -0.45
        rightFlipper.zRotation = 0.45

        style(body, Palette.penguin)
        body.position = CGPoint(x: 0, y: 40)

        style(backShine, Palette.penguinLight)
        backShine.position = CGPoint(x: -12, y: 56)
        backShine.zRotation = 0.3

        style(bottom, Palette.belly)
        bottom.position = CGPoint(x: 0, y: 9)

        style(scarf, Palette.scarf)
        scarf.position = CGPoint(x: 0, y: 58)
        style(scarfTail, Palette.scarfDark)
        scarfTail.position = CGPoint(x: 16, y: 46)
        scarfTail.zRotation = 0.35

        style(tuft, Palette.penguin)
        tuft.position = CGPoint(x: 0, y: 79)
        tuft.zRotation = -0.3

        // 뒤에서부터 앞으로 쌓기
        [leftFoot, rightFoot, leftFlipper, rightFlipper, body, backShine, bottom, tuft, scarf, scarfTail]
            .forEach(figure.addChild)
    }

    @available(*, unavailable)
    required init?(coder aDecoder: NSCoder) { fatalError() }

    /// 매 프레임 갱신 (할당 없음).
    /// - Parameters:
    ///   - lift: 지면에서 띄울 높이(pt)
    ///   - moving: 달리는 중이면 뒤뚱 애니메이션
    func update(time: TimeInterval, lift: CGFloat, isSliding: Bool, isGrounded: Bool,
                moving: Bool, blink: Bool, lean: CGFloat) {
        figure.position.y = lift

        // 그림자: 높이 올라갈수록 작고 옅게
        let shadowScale = max(0.45, 1 - lift / 260)
        shadow.setScale(shadowScale)
        shadow.alpha = shadowScale

        if isSliding {
            // 배치기: 납작하게 엎드림
            figure.xScale = 1.18
            figure.yScale = 0.58
            leftFlipper.zRotation = -1.3
            rightFlipper.zRotation = 1.3
        } else {
            let t = CGFloat(time)
            let squash: CGFloat = isGrounded && moving ? 0.03 * sin(t * 28) : 0
            figure.xScale = 1 + squash
            figure.yScale = 1 - squash
            let flap: CGFloat = isGrounded ? 0.08 * sin(t * 14) : 0.5 + 0.35 * sin(t * 30)
            leftFlipper.zRotation = -0.45 - flap
            rightFlipper.zRotation = 0.45 + flap
            // 발 번갈아 들기
            let step: CGFloat = isGrounded && moving ? 3 * sin(t * 14) : 0
            leftFoot.position.y = 4 + max(0, step)
            rightFoot.position.y = 4 + max(0, -step)
        }

        if !spinning {
            let waddle: CGFloat = isGrounded && moving && !isSliding ? 0.07 * sin(CGFloat(time) * 14) : 0
            figure.zRotation = waddle - lean * 0.18
        }
        scarfTail.zRotation = 0.35 + 0.25 * sin(CGFloat(time) * 22)

        figure.alpha = blink ? 0.35 : 1
    }

    /// 2단 점프 공중 회전
    func spin() {
        spinning = true
        figure.removeAction(forKey: "spin")
        figure.run(.sequence([
            .rotate(byAngle: -.pi * 2, duration: 0.42),
            .run { [weak self] in self?.spinning = false; self?.figure.zRotation = 0 },
        ]), withKey: "spin")
    }

    /// 패배 시 어지러운 빙글
    func faint() {
        spinning = true
        figure.removeAction(forKey: "spin")
        figure.run(.group([
            .rotate(byAngle: .pi * 3, duration: 0.7),
            .sequence([.scaleY(to: 0.7, duration: 0.35), .scaleY(to: 1, duration: 0.35)]),
        ]), withKey: "spin")
    }

    func resetPose() {
        figure.removeAllActions()
        spinning = false
        figure.zRotation = 0
        figure.setScale(1)
        figure.alpha = 1
    }
}
