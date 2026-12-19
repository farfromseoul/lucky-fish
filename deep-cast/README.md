# Deep Cast (2호작)

해질녘 리얼 낚시 + 손목 어군탐지기 + 도감 수집. Unity 6 (6000.7.1f1) + URP 3D, iPhone 세로.
최신 스펙은 GitHub 에픽 #2와 스토리 #3~#17 (칸반 "Deep Cast 칸반")입니다. `docs/gdd-02-deep-fishing.md`는 초기 기획서입니다.

```text
deep-cast/
├── DeepCast/                      # Unity 프로젝트 루트 (Unity Hub로 생성: Universal 3D 템플릿)
│   └── Assets/DeepCast/           # DC-01에서 Penguin Dash와 같은 모양으로 구성
│       ├── Core/                  # 순수 C# 규칙 (판정·확률·텐션·도감·세이브)
│       ├── Runtime/
│       ├── Editor/
│       └── Plugins/iOS/
├── tests/DeepCast.Core.Tests/     # dotnet + xunit (DC-01)
└── docs/
    └── gdd-02-deep-fishing.md
```
