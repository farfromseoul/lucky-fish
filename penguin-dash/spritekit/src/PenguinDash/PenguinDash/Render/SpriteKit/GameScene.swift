import SpriteKit
import UIKit
import PenguinDashCore

/// Penguin Dash SpriteKit 렌더 레이어 (귀여운 파스텔 스타일).
///
/// 규칙
/// - 게임 규칙은 전부 `PenguinDashCore`에 있고, 이 씬은 코어 상태를 읽어 그리기만 합니다.
/// - 노드는 빌드/레이아웃 때만 만들고, `update(_:)`에서는 풀(pool)에서 꺼내 재사용합니다.
final class GameScene: SKScene {
    weak var runtime: GameRuntime?

    // MARK: 상태
    private var lastUpdateTime: TimeInterval?
    private var didBuild = false
    private var projection = TrackProjection(config: .standard, width: 390, height: 844)
    private var heightUnit: CGFloat = 58       // z = 0에서 1m가 차지하는 pt
    private var trackHalfWidthLanes: Double = 1.62
    private var lastRunCount = -1
    private let haptics = Haptics()

    // MARK: 노드
    private let stage = SKNode()                // 화면 흔들림용 컨테이너
    private let sky = SKSpriteNode()
    private let auroraA = SKShapeNode()
    private let auroraB = SKShapeNode()
    private var stars: [SKSpriteNode] = []
    private var icebergs: [SKSpriteNode] = []
    private let ground = SKShapeNode()
    private let track = SKShapeNode()
    private let trackGlow = SKShapeNode()
    private let objectLayer = SKNode()
    private let penguin = PenguinNode()
    private let spray = SKEmitterNode()
    private let snow = SKEmitterNode()
    private let flash = SKSpriteNode(color: Palette.scarf, size: .zero)
    private let zoneBanner = SKLabelNode(fontNamed: "AvenirNext-Heavy")

    // MARK: 풀
    private var textures: Textures!
    private var stripePool: SpritePool!
    private var moundPool: SpritePool!
    private var jellyPool: SpritePool!
    private var anchovyPool: SpritePool!
    private var holePool: SpritePool!
    private var archPool: SpritePool!
    private var sparkles: [SKSpriteNode] = []
    private var sparkleCursor = 0
    private var scoreLabels: [SKLabelNode] = []
    private var labelCursor = 0

    private static let stripeSpacing: Double = 5
    private static let moundSpacing: Double = 12

    // MARK: 입력
    private var touchStart: CGPoint?
    private var swipeConsumed = false
    private static let swipeThreshold: CGFloat = 22

    override init(size: CGSize) {
        super.init(size: size)
        scaleMode = .resizeFill
        anchorPoint = .zero
        backgroundColor = Palette.snow
    }

    @available(*, unavailable)
    required init?(coder aDecoder: NSCoder) { fatalError("init(coder:) is not supported") }

    override func didMove(to view: SKView) {
        view.isMultipleTouchEnabled = false
        if !didBuild {
            buildNodes()
            didBuild = true
        }
        layout()
        haptics.prepare()
    }

    override func didChangeSize(_ oldSize: CGSize) {
        super.didChangeSize(oldSize)
        if didBuild { layout() }
    }

    // MARK: - Frame loop

    override func update(_ currentTime: TimeInterval) {
        defer { lastUpdateTime = currentTime }
        guard didBuild, let runtime else { return }
        if let last = lastUpdateTime {
            runtime.advance(by: currentTime - last)
        }

        do {
            let session = runtime.session
            if session.runCount != lastRunCount {
                lastRunCount = session.runCount
                penguin.resetPose()
            }
            render(session.world, phase: session.phase, time: currentTime)
            react(to: session.world, time: currentTime)
        }
        runtime.clearFrameEvents()
    }

    private func render(_ world: GameWorld, phase: GamePhase, time: TimeInterval) {
        let config = world.config
        let distance = world.distance
        let running = phase == .running && !world.isDefeated

        // 빙판 줄무늬 (속도감)
        stripePool.begin()
        let firstStripe = (distance / Self.stripeSpacing).rounded(.down) - 2
        for i in 0..<16 {
            let d = (firstStripe + Double(i)) * Self.stripeSpacing
            let z = (d - distance) / config.viewDistance
            guard z >= config.despawnDepth, z <= 1.2 else { continue }
            let s = projection.scale(z)
            let sprite = stripePool.next()
            sprite.position = CGPoint(x: projection.centerX, y: projection.y(z))
            sprite.xScale = CGFloat(s)
            sprite.yScale = CGFloat(max(0.35, s))
            sprite.zPosition = -45
            sprite.alpha = CGFloat(min(1, (1.25 - z) * 2))
        }
        stripePool.end()

        // 길가 눈더미 / 얼음 결정
        moundPool.begin()
        let firstMound = (distance / Self.moundSpacing).rounded(.down) - 1
        for i in 0..<8 {
            let k = firstMound + Double(i)
            let d = k * Self.moundSpacing
            let z = (d - distance) / config.viewDistance
            guard z >= config.despawnDepth, z <= 1.1 else { continue }
            let s = projection.scale(z)
            let ki = Int(k)
            for sideIndex in 0..<2 {
                let side: Double = sideIndex == 0 ? -1 : 1
                let sprite = moundPool.next()
                let crystal = (ki + (side > 0 ? 1 : 0)) % 3 == 0
                sprite.texture = crystal ? textures.crystal : textures.mound
                sprite.size = sprite.texture!.size()
                let jitter = Double((ki * 7 + (side > 0 ? 3 : 0)) % 5) * 0.08
                sprite.position = CGPoint(x: projection.x(laneOffset: side * (2.25 + jitter), z: z), y: projection.y(z))
                sprite.setScale(CGFloat(s) * (crystal ? 0.9 : 1.1) * layoutScale)
                sprite.zPosition = 100 - CGFloat(z) * 80 - 0.5
                sprite.alpha = z > 0.9 ? CGFloat(max(0, (1.1 - z) / 0.2)) : 1
            }
        }
        moundPool.end()

        // 트랙 오브젝트
        jellyPool.begin(); anchovyPool.begin(); holePool.begin(); archPool.begin()
        for object in world.objects {
            let center = object.distance + object.kind.length / 2
            let z = (center - distance) / config.viewDistance
            guard z >= config.despawnDepth, z <= 1.05 else { continue }
            let s = CGFloat(projection.scale(z))
            let laneOffset = object.lane?.offset ?? 0
            let x = CGFloat(projection.x(laneOffset: laneOffset, z: z))
            let groundY = CGFloat(projection.y(z))
            let sprite: SKSpriteNode
            var bob: CGFloat = 0
            switch object.kind {
            case .fishJelly:
                sprite = jellyPool.next()
                sprite.color = Palette.jellyColors[object.id % Palette.jellyColors.count]
                sprite.colorBlendFactor = 0.75
                bob = 5 * sin(CGFloat(time) * 5 + CGFloat(object.id))
                sprite.setScale(s * textures.jellyScale)
                sprite.zRotation = 0.12 * sin(CGFloat(time) * 4 + CGFloat(object.id))
            case .goldenAnchovy:
                sprite = anchovyPool.next()
                bob = 6 * sin(CGFloat(time) * 6)
                sprite.setScale(s * textures.anchovyScale * (1 + 0.06 * sin(CGFloat(time) * 9)))
            case .iceHole:
                sprite = holePool.next()
                sprite.setScale(s * textures.holeScale)
            case .iceArch:
                sprite = archPool.next()
                sprite.setScale(s * textures.archScale)
            }
            sprite.position = CGPoint(x: x, y: groundY + CGFloat(object.height) * heightUnit * s + bob * s)
            sprite.zPosition = object.kind == .iceHole ? -40 + CGFloat(1 - z) : 100 - CGFloat(z) * 80
            sprite.alpha = z > 0.85 ? CGFloat(max(0, (1.05 - z) / 0.2)) : 1
        }
        jellyPool.end(); anchovyPool.end(); holePool.end(); archPool.end()

        // 펭귄
        let player = world.player
        let px = CGFloat(projection.x(laneOffset: player.laneX, z: 0))
        penguin.position = CGPoint(x: px, y: CGFloat(projection.playerY))
        let blink = world.isInvincible && Int(time * 14) % 2 == 0
        let lean = CGFloat(player.lane.offset - player.laneX)
        penguin.update(time: time,
                       lift: CGFloat(player.height) * heightUnit / penguin.xScale,
                       isSliding: player.isSliding,
                       isGrounded: player.isGrounded,
                       moving: running || phase == .ready,
                       blink: blink,
                       lean: lean)

        spray.position = CGPoint(x: px, y: CGFloat(projection.playerY) + 4)
        spray.particleBirthRate = running && player.isGrounded ? (player.isSliding ? 160 : 70) : 0
    }

    private func react(to world: GameWorld, time: TimeInterval) {
        for action in world.playerActions {
            switch action {
            case .laneChange, .jump: haptics.move()
            case .doubleJump:
                haptics.doubleJump()
                penguin.spin()
            case .slide, .dive: haptics.slide()
            case .land: break
            }
        }
        for event in world.events {
            switch event {
            case let .collected(kind, _, height):
                let anchor = CGPoint(x: penguin.position.x,
                                     y: penguin.position.y + CGFloat(height) * heightUnit + 30)
                if kind == .goldenAnchovy {
                    haptics.anchovy()
                    burst(at: anchor, color: Palette.gold, count: 6)
                    popLabel("+\(world.config.goldenAnchovyScore)", at: anchor, color: Palette.gold)
                } else {
                    haptics.jelly(at: time)
                    burst(at: anchor, color: Palette.jellyColors[sparkleCursor % Palette.jellyColors.count], count: 3)
                    popLabel("+\(world.config.fishJellyScore)", at: anchor, color: .white)
                }
            case .hit:
                haptics.hit()
                shake()
                flash.removeAllActions()
                flash.alpha = 0.28
                flash.run(.fadeOut(withDuration: 0.25))
            case .zoneEntered(let index):
                haptics.zone()
                showZoneBanner(SpeedCurve.zones[index].name)
            case .defeated:
                haptics.defeated()
                penguin.faint()
            }
        }
    }

    // MARK: - Input (한 손 스와이프)

    override func touchesBegan(_ touches: Set<UITouch>, with event: UIEvent?) {
        touchStart = touches.first?.location(in: self)
        swipeConsumed = false
    }

    override func touchesMoved(_ touches: Set<UITouch>, with event: UIEvent?) {
        guard !swipeConsumed, let start = touchStart, let p = touches.first?.location(in: self) else { return }
        let dx = p.x - start.x, dy = p.y - start.y
        guard max(abs(dx), abs(dy)) >= Self.swipeThreshold else { return }
        swipeConsumed = true
        let input: PlayerInput = abs(dx) > abs(dy)
            ? (dx < 0 ? .left : .right)
            : (dy > 0 ? .jump : .slide) // SpriteKit은 위쪽이 +y
        runtime?.handle(input)
    }

    override func touchesEnded(_ touches: Set<UITouch>, with event: UIEvent?) {
        touchStart = nil
    }

    override func touchesCancelled(_ touches: Set<UITouch>, with event: UIEvent?) {
        touchStart = nil
    }

    // MARK: - Build (1회)

    private var layoutScale: CGFloat = 1

    private func buildNodes() {
        textures = Textures()
        addChild(stage)

        sky.anchorPoint = CGPoint(x: 0.5, y: 0)
        sky.zPosition = -100
        stage.addChild(sky)

        for (node, color) in [(auroraA, Palette.auroraMint), (auroraB, Palette.auroraPink)] {
            node.strokeColor = color.withAlphaComponent(0.35)
            node.lineWidth = 34
            node.lineCap = .round
            node.zPosition = -95
            node.alpha = 0.7
            stage.addChild(node)
        }
        auroraA.run(.repeatForever(.sequence([.fadeAlpha(to: 1, duration: 2.4), .fadeAlpha(to: 0.5, duration: 2.4)])))
        auroraB.run(.repeatForever(.sequence([.fadeAlpha(to: 0.45, duration: 3.1), .fadeAlpha(to: 0.9, duration: 3.1)])))

        for i in 0..<9 {
            let star = SKSpriteNode(texture: textures.sparkle)
            star.zPosition = -94
            star.setScale(0.28 + CGFloat(i % 3) * 0.08)
            star.run(.repeatForever(.sequence([
                .wait(forDuration: Double(i) * 0.37),
                .fadeAlpha(to: 0.25, duration: 0.9),
                .fadeAlpha(to: 1, duration: 0.9),
            ])))
            stars.append(star)
            stage.addChild(star)
        }

        for i in 0..<4 {
            let berg = SKSpriteNode(texture: textures.icebergs[i % textures.icebergs.count])
            berg.anchorPoint = CGPoint(x: 0.5, y: 0)
            berg.zPosition = -80 + CGFloat(i % 2)
            icebergs.append(berg)
            stage.addChild(berg)
        }

        ground.fillColor = Palette.snow
        ground.strokeColor = .clear
        ground.zPosition = -60
        stage.addChild(ground)

        trackGlow.fillColor = .clear
        trackGlow.strokeColor = UIColor.white
        trackGlow.lineWidth = 10
        trackGlow.zPosition = -49
        stage.addChild(trackGlow)

        track.fillColor = Palette.ice
        track.strokeColor = .clear
        track.zPosition = -50
        stage.addChild(track)

        objectLayer.zPosition = 0
        stage.addChild(objectLayer)

        stripePool = SpritePool(parent: stage, prewarm: 16) {
            SKSpriteNode(color: Palette.iceLine, size: CGSize(width: 10, height: 4))
        }
        moundPool = SpritePool(parent: objectLayer, prewarm: 16) { [textures] in
            let s = SKSpriteNode(texture: textures!.mound)
            s.anchorPoint = CGPoint(x: 0.5, y: 0.15)
            return s
        }
        jellyPool = SpritePool(parent: objectLayer, prewarm: 40) { [textures] in
            SKSpriteNode(texture: textures!.jelly)
        }
        anchovyPool = SpritePool(parent: objectLayer, prewarm: 6) { [textures] in
            SKSpriteNode(texture: textures!.anchovy)
        }
        holePool = SpritePool(parent: objectLayer, prewarm: 8) { [textures] in
            SKSpriteNode(texture: textures!.hole)
        }
        archPool = SpritePool(parent: objectLayer, prewarm: 3) { [textures] in
            let s = SKSpriteNode(texture: textures!.arch)
            s.anchorPoint = CGPoint(x: 0.5, y: 0.02)
            return s
        }

        penguin.zPosition = 100.5
        stage.addChild(penguin)

        spray.particleTexture = textures.dot
        spray.particleBirthRate = 0
        spray.particleLifetime = 0.45
        spray.particleLifetimeRange = 0.15
        spray.particleSpeed = 120
        spray.particleSpeedRange = 60
        spray.emissionAngle = -.pi / 2
        spray.emissionAngleRange = 1.6
        spray.yAcceleration = -300
        spray.particleScale = 0.35
        spray.particleScaleRange = 0.25
        spray.particleScaleSpeed = -0.5
        spray.particleAlpha = 0.95
        spray.particleAlphaSpeed = -2
        spray.particleColor = .white
        spray.particleColorBlendFactor = 1
        spray.particlePositionRange = CGVector(dx: 40, dy: 4)
        spray.zPosition = 101
        spray.targetNode = stage
        stage.addChild(spray)

        for _ in 0..<18 {
            let s = SKSpriteNode(texture: textures.sparkle)
            s.isHidden = true
            s.zPosition = 300
            s.colorBlendFactor = 0.6
            sparkles.append(s)
            stage.addChild(s)
        }
        for _ in 0..<8 {
            let l = SKLabelNode(fontNamed: "AvenirNext-Heavy")
            l.fontSize = 20
            l.isHidden = true
            l.zPosition = 310
            scoreLabels.append(l)
            stage.addChild(l)
        }

        snow.particleTexture = textures.dot
        snow.particleBirthRate = 26
        snow.particleLifetime = 8
        snow.particleSpeed = 50
        snow.particleSpeedRange = 25
        snow.emissionAngle = -.pi / 2
        snow.emissionAngleRange = 0.5
        snow.particleAlpha = 0.9
        snow.particleAlphaRange = 0.1
        snow.particleScale = 0.45
        snow.particleScaleRange = 0.3
        snow.particleColor = .white
        snow.particleColorBlendFactor = 1
        snow.zPosition = 400
        addChild(snow)

        flash.alpha = 0
        flash.zPosition = 500
        flash.anchorPoint = .zero
        addChild(flash)

        zoneBanner.fontSize = 30
        zoneBanner.fontColor = .white
        zoneBanner.alpha = 0
        zoneBanner.zPosition = 450
        addChild(zoneBanner)
    }

    // MARK: - Layout (크기 변경 시에만)

    private func layout() {
        let w = size.width, h = size.height
        guard w > 0, h > 0 else { return }
        let config = runtime?.config ?? .standard
        projection = TrackProjection(config: config, width: Double(w), height: Double(h))
        let horizonY = CGFloat(projection.horizonY)
        let spacing = CGFloat(projection.laneSpacing)
        heightUnit = spacing * 0.5
        layoutScale = spacing / 117
        textures.updateScales(laneSpacing: spacing)

        sky.texture = Self.makeSkyTexture(height: h - horizonY + 40)
        sky.size = CGSize(width: w, height: h - horizonY + 40)
        sky.position = CGPoint(x: w / 2, y: horizonY - 40)

        // 오로라 리본
        let a = CGMutablePath()
        a.move(to: CGPoint(x: -40, y: h * 0.86))
        a.addCurve(to: CGPoint(x: w + 40, y: h * 0.9),
                   control1: CGPoint(x: w * 0.3, y: h * 0.98), control2: CGPoint(x: w * 0.6, y: h * 0.78))
        auroraA.path = a
        let b = CGMutablePath()
        b.move(to: CGPoint(x: -40, y: h * 0.8))
        b.addCurve(to: CGPoint(x: w + 40, y: h * 0.84),
                   control1: CGPoint(x: w * 0.35, y: h * 0.74), control2: CGPoint(x: w * 0.7, y: h * 0.92))
        auroraB.path = b

        for (i, star) in stars.enumerated() {
            let fx = CGFloat((i * 37) % 100) / 100
            let fy = CGFloat((i * 53) % 100) / 100
            star.position = CGPoint(x: 20 + fx * (w - 40), y: horizonY + 60 + fy * (h - horizonY - 90))
        }

        let bergX: [CGFloat] = [0.08, 0.3, 0.72, 0.94]
        for (i, berg) in icebergs.enumerated() {
            berg.position = CGPoint(x: w * bergX[i], y: horizonY - 6)
            berg.setScale(layoutScale * (i == 1 || i == 2 ? 0.8 : 1.1))
        }

        let groundPath = CGMutablePath()
        groundPath.addRect(CGRect(x: 0, y: 0, width: w, height: horizonY))
        ground.path = groundPath

        // 트랙: 화면 아래(z = -0.15)에서 지평선 근처(z = 40)까지
        // z가 -1/perspectiveFactor(≈ -0.31) 이하로 가면 scale이 음수가 되어 투영이 뒤집히므로 소멸 깊이까지만 그립니다.
        let near = config.despawnDepth, far = 40.0
        let hw = trackHalfWidthLanes
        let trackPath = CGMutablePath()
        trackPath.move(to: CGPoint(x: projection.x(laneOffset: -hw, z: near), y: projection.y(near)))
        trackPath.addLine(to: CGPoint(x: projection.x(laneOffset: hw, z: near), y: projection.y(near)))
        trackPath.addLine(to: CGPoint(x: projection.x(laneOffset: hw, z: far), y: projection.y(far)))
        trackPath.addLine(to: CGPoint(x: projection.x(laneOffset: -hw, z: far), y: projection.y(far)))
        trackPath.closeSubpath()
        track.path = trackPath
        trackGlow.path = trackPath

        let stripeWidth = CGFloat(hw * 2) * spacing
        for s in stripePool.all { s.size = CGSize(width: stripeWidth, height: 4) }

        penguin.setScale(spacing * 0.62 / 64)

        snow.position = CGPoint(x: w / 2, y: h + 10)
        snow.particlePositionRange = CGVector(dx: w * 1.2, dy: 0)
        snow.advanceSimulationTime(4)

        flash.size = CGSize(width: w, height: h)
        zoneBanner.position = CGPoint(x: w / 2, y: h * 0.6)
    }

    // MARK: - Effects

    private func burst(at point: CGPoint, color: UIColor, count: Int) {
        for i in 0..<count {
            let s = sparkles[sparkleCursor % sparkles.count]
            sparkleCursor += 1
            s.removeAllActions()
            s.isHidden = false
            s.color = color
            s.position = point
            s.alpha = 1
            s.setScale(0.3)
            let angle = CGFloat(i) / CGFloat(count) * .pi * 2 + CGFloat(sparkleCursor)
            s.run(Self.burstAction(dx: cos(angle) * 34, dy: sin(angle) * 34 + 18))
        }
    }

    private func popLabel(_ text: String, at point: CGPoint, color: UIColor) {
        let l = scoreLabels[labelCursor % scoreLabels.count]
        labelCursor += 1
        l.removeAllActions()
        l.text = text
        l.fontColor = color
        l.position = CGPoint(x: point.x + 26, y: point.y)
        l.alpha = 1
        l.setScale(0.8)
        l.isHidden = false
        l.run(Self.labelAction)
    }

    private func shake() {
        stage.removeAction(forKey: "shake")
        stage.position = .zero
        stage.run(Self.shakeAction, withKey: "shake")
    }

    private func showZoneBanner(_ name: String) {
        zoneBanner.text = name
        zoneBanner.removeAllActions()
        zoneBanner.setScale(0.6)
        zoneBanner.alpha = 0
        zoneBanner.run(.sequence([
            .group([.fadeIn(withDuration: 0.2), .scale(to: 1, duration: 0.25)]),
            .wait(forDuration: 1.0),
            .fadeOut(withDuration: 0.4),
        ]))
    }

    private static func burstAction(dx: CGFloat, dy: CGFloat) -> SKAction {
        .sequence([
            .group([
                .moveBy(x: dx, y: dy, duration: 0.35),
                .scale(to: 0.75, duration: 0.15),
                .sequence([.wait(forDuration: 0.15), .fadeOut(withDuration: 0.2)]),
                .rotate(byAngle: 1.5, duration: 0.35),
            ]),
            .hide(),
        ])
    }

    private static let labelAction: SKAction = .sequence([
        .group([
            .moveBy(x: 0, y: 46, duration: 0.5),
            .sequence([.scale(to: 1.1, duration: 0.1), .scale(to: 1, duration: 0.1)]),
            .sequence([.wait(forDuration: 0.3), .fadeOut(withDuration: 0.2)]),
        ]),
        .hide(),
    ])

    /// GDD §8: 짧은 흔들림(4pt, 0.12s)
    private static let shakeAction: SKAction = .sequence([
        .moveBy(x: 4, y: -2, duration: 0.03),
        .moveBy(x: -8, y: 3, duration: 0.03),
        .moveBy(x: 6, y: -2, duration: 0.03),
        .moveBy(x: -2, y: 1, duration: 0.03),
    ])

    private static func makeSkyTexture(height: CGFloat) -> SKTexture {
        let renderer = UIGraphicsImageRenderer(size: CGSize(width: 4, height: max(height, 1)))
        let image = renderer.image { ctx in
            let colors = [Palette.skyTop.cgColor, Palette.skyHorizon.cgColor] as CFArray
            guard let gradient = CGGradient(colorsSpace: CGColorSpaceCreateDeviceRGB(), colors: colors, locations: [0, 1]) else { return }
            // UIKit 좌표는 위쪽이 0 → 위는 하늘색, 아래(지평선)는 분홍빛
            ctx.cgContext.drawLinearGradient(gradient, start: .zero, end: CGPoint(x: 0, y: height), options: [])
        }
        return SKTexture(image: image)
    }
}

// MARK: - Textures

/// 구운 텍스처와, 레인 간격에 맞춘 기본 배율.
private final class Textures {
    let jelly = Artwork.fishJelly()
    let anchovy = Artwork.goldenAnchovy()
    let hole = Artwork.iceHole()
    let arch = Artwork.iceArch()
    let mound = Artwork.snowMound()
    let crystal = Artwork.iceCrystal()
    let dot = Artwork.softDot(diameter: 10)
    let sparkle = Artwork.sparkle()
    let icebergs: [SKTexture] = [
        Artwork.iceberg(width: 150, height: 70, seed: 0),
        Artwork.iceberg(width: 110, height: 52, seed: 1),
        Artwork.iceberg(width: 130, height: 60, seed: 2),
    ]

    private(set) var jellyScale: CGFloat = 1
    private(set) var anchovyScale: CGFloat = 1
    private(set) var holeScale: CGFloat = 1
    private(set) var archScale: CGFloat = 1

    func updateScales(laneSpacing: CGFloat) {
        jellyScale = laneSpacing * 0.42 / Artwork.jellySize.width
        anchovyScale = laneSpacing * 0.52 / 64
        holeScale = laneSpacing * 0.95 / 120
        archScale = laneSpacing * 3.5 / Artwork.archSize.width
    }
}

// MARK: - Pool

/// 프레임마다 begin → next()… → end 순서로 쓰는 스프라이트 풀. 부족할 때만 새로 만듭니다.
private final class SpritePool {
    private(set) var all: [SKSpriteNode] = []
    private var used = 0
    private let parent: SKNode
    private let make: () -> SKSpriteNode

    init(parent: SKNode, prewarm: Int, make: @escaping () -> SKSpriteNode) {
        self.parent = parent
        self.make = make
        all.reserveCapacity(prewarm * 2)
        for _ in 0..<prewarm { grow() }
    }

    func begin() { used = 0 }

    func next() -> SKSpriteNode {
        if used == all.count { grow() }
        let sprite = all[used]
        used += 1
        sprite.isHidden = false
        return sprite
    }

    func end() {
        var i = used
        while i < all.count {
            all[i].isHidden = true
            i += 1
        }
    }

    private func grow() {
        let sprite = make()
        sprite.isHidden = true
        parent.addChild(sprite)
        all.append(sprite)
    }
}
