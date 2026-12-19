/// 의사 3D 원근 투영 (GDD §3).
///
/// - `scale(z) = 1 / (1 + z * perspectiveFactor)`
/// - 화면 y = `playerY + (horizonY - playerY) * (1 - scale(z))`
/// - 레인 x = `centerX + laneOffset * laneSpacing * scale(z)` (지평선으로 갈수록 부채꼴로 좁아짐)
///
/// 좌표계는 화면 아래가 y = 0인 SpriteKit 기준이지만, 수식 자체는 렌더 엔진과 무관합니다.
public struct TrackProjection: Sendable, Equatable {
    public var perspectiveFactor: Double
    public var horizonY: Double
    public var playerY: Double
    public var centerX: Double
    /// z = 0(플레이어 위치)에서 레인 사이 간격(pt)
    public var laneSpacing: Double

    public init(perspectiveFactor: Double, horizonY: Double, playerY: Double, centerX: Double, laneSpacing: Double) {
        self.perspectiveFactor = perspectiveFactor
        self.horizonY = horizonY
        self.playerY = playerY
        self.centerX = centerX
        self.laneSpacing = laneSpacing
    }

    /// 화면 크기에서 GDD 비율대로 투영을 만듭니다.
    /// - Parameters:
    ///   - playerYRatio: 플레이어 발 위치 높이 비율 (튜닝 값)
    ///   - laneSpacingRatio: 화면 폭 대비 z = 0 레인 간격 (튜닝 값)
    public init(config: GameConfig, width: Double, height: Double,
                playerYRatio: Double = 0.17, laneSpacingRatio: Double = 0.30) {
        self.init(
            perspectiveFactor: config.perspectiveFactor,
            horizonY: height * config.horizonHeightRatio,
            playerY: height * playerYRatio,
            centerX: width / 2,
            laneSpacing: width * laneSpacingRatio
        )
    }

    @inline(__always)
    public func scale(_ z: Double) -> Double {
        1.0 / (1.0 + z * perspectiveFactor)
    }

    @inline(__always)
    public func y(_ z: Double) -> Double {
        playerY + (horizonY - playerY) * (1.0 - scale(z))
    }

    @inline(__always)
    public func x(laneOffset: Double, z: Double) -> Double {
        centerX + laneOffset * laneSpacing * scale(z)
    }
}
