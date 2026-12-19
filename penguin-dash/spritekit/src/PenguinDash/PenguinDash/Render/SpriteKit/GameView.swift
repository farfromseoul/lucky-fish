import SwiftUI
import SpriteKit

/// SpriteKit 렌더 레이어의 SwiftUI 진입점.
///
/// 렌더 엔진 교체 지점: `Render/` 아래 폴더 하나만 갈아 끼우면 되도록
/// 앱 셸은 `GameView(runtime:)`라는 이름과 시그니처에만 의존합니다.
struct GameView: View {
    let runtime: GameRuntime
    @State private var scene = GameScene(size: CGSize(width: 390, height: 844))

    var body: some View {
        SpriteView(
            scene: scene,
            preferredFramesPerSecond: 120,
            options: [.ignoresSiblingOrder]
        )
        .onAppear { scene.runtime = runtime }
    }
}
