# iOS Killing-Time Game Studio (Multi-AI SSOT)

멀티 AI 에이전트(Gemini · Claude Code · Codex/ChatGPT)가 협업해 **Unity로 아이폰 킬링타임 게임**을 제작하는 공용 SSOT 저장소입니다. 게임마다 폴더 하나가 Unity 프로젝트 하나입니다.

## 프로젝트 라인업
1. **1호작 (진행 중)**: **Penguin Dash (가제: 남극 대시)** — 펭귄 3D 러너, 젤리 콤보·2단 점프·슬라이드·피버 ([폴더](penguin-dash/) · [기획서](penguin-dash/docs/gdd-01-penguin-runner.md))
2. **2호작 (예정)**: **Deep Cast (가제: 딥캐스트 낚시)** — 해질녘 리얼 낚시 + 어군탐지기 + 도감 수집 ([폴더](deep-cast/) · [기획서](deep-cast/docs/gdd-02-deep-fishing.md) · GitHub 에픽 #2)

## 폴더 구조
```text
.
├── AGENTS.md                   # 멀티 AI 공용 R&R, Git/worktree, Herdr 릴레이 규칙
├── CLAUDE.md                   # Claude Code 메인 개발 지침
├── .gitattributes              # Git LFS(이미지·오디오·모델) + Unity YAML 병합
├── docs/                       # 공용 문서 (gdd.md, tasks.md, sound-guide.md, review-checklist.md, repo-structure.md)
├── penguin-dash/
│   ├── PenguinDash3D/          # Unity 프로젝트 (Unity 6 · URP)
│   ├── tests/                  # Core 단위 테스트 (dotnet, Unity 없이)
│   ├── docs/                   # 기획서, Unity 전환 설계, 콘셉트 아트
│   └── spritekit/              # 보관용 SpriteKit 버전
├── deep-cast/
│   ├── DeepCast/               # Unity 프로젝트 (Unity 6 · URP)
│   ├── tests/
│   └── docs/
└── reviews/                    # 에이전트 리뷰 리포트
```

## 처음 받을 때
```bash
brew install git-lfs
```
```bash
git lfs install
```
```bash
git clone https://github.com/farfromseoul/lucky-fish.git
```
Unity Hub > Add > Add project from disk 로 `penguin-dash/PenguinDash3D` 또는 `deep-cast/DeepCast`를 엽니다 (Editor 6000.7.1f1).
