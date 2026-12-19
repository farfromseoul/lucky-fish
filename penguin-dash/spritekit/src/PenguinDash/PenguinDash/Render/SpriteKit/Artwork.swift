import SpriteKit
import UIKit

/// 코드로 그린 귀여운 아트워크. 모두 앱 시작 시 한 번 텍스처로 구워(bake) 스프라이트로 씁니다.
/// (SKShapeNode를 매 프레임 많이 그리는 것보다 훨씬 가볍고 안티앨리어싱도 깔끔합니다.)
enum Artwork {
    /// 텍스처 해상도 배율. 가까이 오면 1.9배까지 커지므로 넉넉하게 굽습니다.
    static let bakeScale: CGFloat = 3

    static func image(size: CGSize, _ draw: (CGContext, CGSize) -> Void) -> SKTexture {
        let format = UIGraphicsImageRendererFormat()
        format.scale = bakeScale
        format.opaque = false
        let img = UIGraphicsImageRenderer(size: size, format: format).image { ctx in
            draw(ctx.cgContext, size)
        }
        let tex = SKTexture(image: img)
        tex.filteringMode = .linear
        return tex
    }

    // MARK: 생선 젤리 (흰색 바탕으로 구워 colorBlend로 색 입힘)

    static let jellySize = CGSize(width: 56, height: 40)

    static func fishJelly() -> SKTexture {
        image(size: jellySize) { c, s in
            let body = CGRect(x: 4, y: 6, width: s.width * 0.66, height: s.height - 12)
            // 꼬리
            c.setFillColor(UIColor(white: 0.86, alpha: 1).cgColor)
            c.move(to: CGPoint(x: body.maxX - 4, y: s.height / 2))
            c.addLine(to: CGPoint(x: s.width - 2, y: 6))
            c.addQuadCurve(to: CGPoint(x: s.width - 2, y: s.height - 6), control: CGPoint(x: s.width - 10, y: s.height / 2))
            c.closePath()
            c.fillPath()
            // 몸통 (말랑한 젤리)
            c.setFillColor(UIColor(white: 0.95, alpha: 0.95).cgColor)
            c.fillEllipse(in: body)
            // 아래쪽 음영
            c.setFillColor(UIColor(white: 0.78, alpha: 0.6).cgColor)
            c.fillEllipse(in: body.insetBy(dx: 4, dy: 0).offsetBy(dx: 0, dy: body.height * 0.3).intersection(body))
            // 광택 하이라이트
            c.setFillColor(UIColor(white: 1, alpha: 0.95).cgColor)
            c.fillEllipse(in: CGRect(x: body.minX + 8, y: body.minY + 4, width: body.width * 0.45, height: body.height * 0.25))
            // 눈
            c.setFillColor(UIColor(hex: 0x2B2B45).cgColor)
            c.fillEllipse(in: CGRect(x: body.minX + 7, y: s.height / 2 - 6, width: 7, height: 8))
            c.setFillColor(UIColor.white.cgColor)
            c.fillEllipse(in: CGRect(x: body.minX + 8, y: s.height / 2 - 5, width: 3, height: 3))
        }
    }

    static func goldenAnchovy() -> SKTexture {
        let size = CGSize(width: 64, height: 40)
        return image(size: size) { c, s in
            // 반짝이 후광
            c.setFillColor(Palette.goldLight.withAlphaComponent(0.55).cgColor)
            c.fillEllipse(in: CGRect(origin: .zero, size: s))
            let body = CGRect(x: 8, y: 11, width: s.width * 0.62, height: s.height - 22)
            c.setFillColor(Palette.gold.cgColor)
            c.move(to: CGPoint(x: body.maxX - 3, y: s.height / 2))
            c.addLine(to: CGPoint(x: s.width - 6, y: 10))
            c.addLine(to: CGPoint(x: s.width - 6, y: s.height - 10))
            c.closePath()
            c.fillPath()
            c.fillEllipse(in: body)
            c.setFillColor(UIColor.white.withAlphaComponent(0.9).cgColor)
            c.fillEllipse(in: CGRect(x: body.minX + 6, y: body.minY + 2, width: body.width * 0.5, height: 4))
            c.setFillColor(UIColor(hex: 0x6B4A00).cgColor)
            c.fillEllipse(in: CGRect(x: body.minX + 5, y: s.height / 2 - 3, width: 5, height: 5))
            // 별 반짝이
            drawSparkle(c, center: CGPoint(x: 10, y: 8), r: 6)
            drawSparkle(c, center: CGPoint(x: s.width - 12, y: s.height - 8), r: 5)
        }
    }

    // MARK: 장애물

    /// 위에서 비스듬히 본 빙하 균열 (납작한 타원 구덩이)
    static func iceHole() -> SKTexture {
        let size = CGSize(width: 120, height: 44)
        return image(size: size) { c, s in
            let rect = CGRect(origin: .zero, size: s).insetBy(dx: 2, dy: 2)
            c.setFillColor(UIColor.white.cgColor)
            c.fillEllipse(in: rect)
            c.setFillColor(Palette.holeMid.cgColor)
            c.fillEllipse(in: rect.insetBy(dx: 6, dy: 4))
            c.setFillColor(Palette.holeDark.cgColor)
            c.fillEllipse(in: rect.insetBy(dx: 14, dy: 8).offsetBy(dx: 0, dy: 3))
            // 갈라진 금
            c.setStrokeColor(UIColor.white.withAlphaComponent(0.8).cgColor)
            c.setLineWidth(2)
            c.setLineCap(.round)
            c.move(to: CGPoint(x: 8, y: s.height / 2))
            c.addLine(to: CGPoint(x: -4, y: s.height / 2 - 8))
            c.move(to: CGPoint(x: s.width - 8, y: s.height / 2 + 2))
            c.addLine(to: CGPoint(x: s.width + 4, y: s.height / 2 + 10))
            c.strokePath()
        }
    }

    /// 고드름 아치. 3레인 전체 폭 기준.
    static let archSize = CGSize(width: 360, height: 170)

    static func iceArch() -> SKTexture {
        image(size: archSize) { c, s in
            let thickness: CGFloat = 46
            let outer = UIBezierPath()
            outer.move(to: CGPoint(x: 0, y: s.height))
            outer.addLine(to: CGPoint(x: 0, y: 70))
            outer.addQuadCurve(to: CGPoint(x: s.width, y: 70), controlPoint: CGPoint(x: s.width / 2, y: -40))
            outer.addLine(to: CGPoint(x: s.width, y: s.height))
            outer.addLine(to: CGPoint(x: s.width - thickness, y: s.height))
            outer.addLine(to: CGPoint(x: s.width - thickness, y: 80))
            outer.addQuadCurve(to: CGPoint(x: thickness, y: 80), controlPoint: CGPoint(x: s.width / 2, y: 4))
            outer.addLine(to: CGPoint(x: thickness, y: s.height))
            outer.close()
            c.setFillColor(Palette.archIce.cgColor)
            c.addPath(outer.cgPath)
            c.fillPath()
            // 안쪽 깊은 얼음
            c.setFillColor(Palette.archIceDeep.withAlphaComponent(0.6).cgColor)
            c.fill(CGRect(x: thickness - 12, y: 90, width: 12, height: s.height - 90))
            c.fill(CGRect(x: s.width - thickness, y: 90, width: 12, height: s.height - 90))
            // 눈 모자
            let cap = UIBezierPath()
            cap.move(to: CGPoint(x: -2, y: 78))
            cap.addQuadCurve(to: CGPoint(x: s.width + 2, y: 78), controlPoint: CGPoint(x: s.width / 2, y: -52))
            cap.addQuadCurve(to: CGPoint(x: -2, y: 78), controlPoint: CGPoint(x: s.width / 2, y: -14))
            c.setFillColor(UIColor.white.cgColor)
            c.addPath(cap.cgPath)
            c.fillPath()
            // 고드름
            c.setFillColor(UIColor.white.withAlphaComponent(0.9).cgColor)
            var x: CGFloat = 70
            var i = 0
            while x < s.width - 60 {
                let t = (x / s.width - 0.5)
                let baseY: CGFloat = 30 + 200 * t * t + 10
                let len: CGFloat = i % 2 == 0 ? 26 : 16
                c.move(to: CGPoint(x: x - 7, y: baseY))
                c.addLine(to: CGPoint(x: x + 7, y: baseY))
                c.addLine(to: CGPoint(x: x, y: baseY + len))
                c.closePath()
                c.fillPath()
                x += 26
                i += 1
            }
            // 반짝임
            drawSparkle(c, center: CGPoint(x: 30, y: 110), r: 6)
            drawSparkle(c, center: CGPoint(x: s.width - 24, y: 130), r: 5)
        }
    }

    // MARK: 배경 소품

    static func snowMound() -> SKTexture {
        image(size: CGSize(width: 80, height: 44)) { c, s in
            c.setFillColor(Palette.snowShade.cgColor)
            c.fillEllipse(in: CGRect(x: 0, y: 10, width: s.width, height: s.height * 1.4))
            c.setFillColor(UIColor.white.cgColor)
            c.fillEllipse(in: CGRect(x: 6, y: 2, width: s.width - 18, height: s.height * 1.2))
        }
    }

    static func iceCrystal() -> SKTexture {
        image(size: CGSize(width: 40, height: 70)) { c, s in
            let p = UIBezierPath()
            p.move(to: CGPoint(x: s.width / 2, y: 0))
            p.addLine(to: CGPoint(x: s.width, y: 22))
            p.addLine(to: CGPoint(x: s.width * 0.8, y: s.height))
            p.addLine(to: CGPoint(x: s.width * 0.2, y: s.height))
            p.addLine(to: CGPoint(x: 0, y: 22))
            p.close()
            c.setFillColor(Palette.archIce.cgColor)
            c.addPath(p.cgPath)
            c.fillPath()
            c.setFillColor(UIColor.white.withAlphaComponent(0.7).cgColor)
            c.fill(CGRect(x: s.width / 2 - 3, y: 10, width: 5, height: s.height - 20))
        }
    }

    static func iceberg(width: CGFloat, height: CGFloat, seed: Int) -> SKTexture {
        image(size: CGSize(width: width, height: height)) { c, s in
            let p = UIBezierPath()
            let peaks = 3 + seed % 2
            p.move(to: CGPoint(x: 0, y: s.height))
            for i in 0...peaks {
                let x = s.width * CGFloat(i) / CGFloat(peaks)
                let y = (i % 2 == 0) ? s.height * 0.35 : s.height * (0.05 + 0.1 * CGFloat(seed % 3))
                p.addLine(to: CGPoint(x: x, y: i == 0 || i == peaks ? s.height * 0.6 : y))
            }
            p.addLine(to: CGPoint(x: s.width, y: s.height))
            p.close()
            c.setFillColor(Palette.iceberg.cgColor)
            c.addPath(p.cgPath)
            c.fillPath()
            c.setFillColor(Palette.icebergShade.withAlphaComponent(0.7).cgColor)
            c.fill(CGRect(x: s.width * 0.55, y: s.height * 0.45, width: s.width * 0.45, height: s.height * 0.55))
        }
    }

    static func softDot(diameter: CGFloat) -> SKTexture {
        image(size: CGSize(width: diameter, height: diameter)) { c, s in
            c.setFillColor(UIColor.white.cgColor)
            c.fillEllipse(in: CGRect(origin: .zero, size: s))
        }
    }

    static func sparkle() -> SKTexture {
        image(size: CGSize(width: 32, height: 32)) { c, s in
            drawSparkle(c, center: CGPoint(x: s.width / 2, y: s.height / 2), r: 15)
        }
    }

    static func drawSparkle(_ c: CGContext, center p: CGPoint, r: CGFloat) {
        let s = UIBezierPath()
        s.move(to: CGPoint(x: p.x, y: p.y - r))
        s.addQuadCurve(to: CGPoint(x: p.x + r, y: p.y), controlPoint: p)
        s.addQuadCurve(to: CGPoint(x: p.x, y: p.y + r), controlPoint: p)
        s.addQuadCurve(to: CGPoint(x: p.x - r, y: p.y), controlPoint: p)
        s.addQuadCurve(to: CGPoint(x: p.x, y: p.y - r), controlPoint: p)
        c.setFillColor(UIColor.white.cgColor)
        c.addPath(s.cgPath)
        c.fillPath()
    }
}
