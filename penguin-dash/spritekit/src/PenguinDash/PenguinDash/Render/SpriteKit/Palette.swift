import UIKit

/// 귀여운 파스텔 남극 팔레트. M2 구역 테마 전환 때 구역별 팔레트로 확장합니다.
enum Palette {
    static let skyTop = UIColor(hex: 0x8DB6F5)
    static let skyHorizon = UIColor(hex: 0xFFDDEB)
    static let auroraMint = UIColor(hex: 0x9CF5D3)
    static let auroraPink = UIColor(hex: 0xF7B5E6)
    static let snow = UIColor(hex: 0xF7FBFF)
    static let snowShade = UIColor(hex: 0xDCEBFA)
    static let ice = UIColor(hex: 0xBFE6FA)
    static let iceDeep = UIColor(hex: 0x7CC4EC)
    static let iceLine = UIColor(white: 1, alpha: 0.55)
    static let iceberg = UIColor(hex: 0xD6EEFC)
    static let icebergShade = UIColor(hex: 0xA9D7F3)

    static let penguin = UIColor(hex: 0x2E3A66)
    static let penguinLight = UIColor(hex: 0x46558A)
    static let belly = UIColor(hex: 0xFFFFFF)
    static let beakFeet = UIColor(hex: 0xFFA94D)
    static let scarf = UIColor(hex: 0xFF5C6C)
    static let scarfDark = UIColor(hex: 0xE0434F)
    static let cheek = UIColor(hex: 0xFF9DB0)

    static let holeDark = UIColor(hex: 0x2F6F9E)
    static let holeMid = UIColor(hex: 0x4F9BCB)
    static let archIce = UIColor(hex: 0xA8E1F7)
    static let archIceDeep = UIColor(hex: 0x6FC1E8)

    /// 생선 젤리 사탕 색 (id로 순환)
    static let jellyColors: [UIColor] = [
        UIColor(hex: 0xFF8FB8), // 딸기
        UIColor(hex: 0x7FE3C4), // 민트
        UIColor(hex: 0xFFD66B), // 레몬
        UIColor(hex: 0x8FC3FF), // 소다
        UIColor(hex: 0xC4A3FF), // 포도
    ]
    static let gold = UIColor(hex: 0xFFC83D)
    static let goldLight = UIColor(hex: 0xFFF1B0)
}

extension UIColor {
    convenience init(hex: UInt32, alpha: CGFloat = 1) {
        self.init(
            red: CGFloat((hex >> 16) & 0xFF) / 255,
            green: CGFloat((hex >> 8) & 0xFF) / 255,
            blue: CGFloat(hex & 0xFF) / 255,
            alpha: alpha
        )
    }
}
