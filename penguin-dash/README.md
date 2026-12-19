# Penguin Dash (1호작)

펭귄 3D 러너. Unity 6 (6000.7.1f1) + URP, iPhone 세로.

```text
penguin-dash/
├── PenguinDash3D/                 # Unity 프로젝트 루트 (Hub > Add project from disk)
│   └── Assets/PenguinDash/
│       ├── Core/                  # 순수 C# 규칙 (UnityEngine 참조 없음)
│       ├── Runtime/               # MonoBehaviour·렌더·입력·오디오·UI
│       ├── Editor/                # Tools > Penguin Dash 메뉴 (씬 만들기, iOS 설정, iOS 빌드)
│       └── Plugins/iOS/           # 햅틱 + Ambient 오디오 세션
├── tests/PenguinDash.Core.Tests/  # dotnet + xunit, Core를 Unity 없이 시험
├── docs/
│   ├── gdd-01-penguin-runner.md   # 기획서
│   ├── unity-migration.md         # Unity 전환 설계·조작감·사운드·검증 기록
│   └── concept/                   # 콘셉트 아트
└── spritekit/                     # 보관용 SpriteKit 버전 (M0~M1). 개발 중단, 지우지 않음
```

## Core 테스트 (Unity 없이)
```bash
docker run --rm -v /Users/allnewjh/game-project/penguin-dash:/w -w /w/tests/PenguinDash.Core.Tests mcr.microsoft.com/dotnet/sdk:8.0 dotnet test
```
