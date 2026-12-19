# Penguin Dash — iOS 앱

```text
Package.swift                         # (저장소 루트) GameCores 패키지 → PenguinDashCore
src/PenguinDash/
├── PenguinDashCore/                  # 순수 Swift 코어 (Foundation만 사용, Linux에서 테스트 가능)
├── PenguinDash.xcodeproj             # iOS 17+ 앱 프로젝트 (루트 패키지를 로컬 패키지로 참조)
├── PenguinDash/
│   ├── App/                          # @main, RootView
│   ├── Runtime/                      # GameRuntime: SwiftUI ↔ Core ↔ Render 어댑터
│   ├── Screens/                      # SwiftUI 타이틀/HUD/일시정지/결과
│   ├── Render/SpriteKit/             # 렌더 레이어 (엔진 교체 시 이 폴더만 교체)
│   └── Assets.xcassets
└── Support/Info.plist                # 생성 Info.plist에 병합되는 추가 키
tests/PenguinDashCoreTests/           # 코어 단위 테스트
```

## 실행
- **코어 테스트 (Mac/Linux)**: 저장소 루트에서 `swift test`
- **앱**: `src/PenguinDash/PenguinDash.xcodeproj`를 Xcode 16+로 열고 `PenguinDash` 스킴 실행.
  실기기는 Signing & Capabilities에서 Team을 지정하세요 (`DEVELOPMENT_TEAM`은 비워서 커밋).
