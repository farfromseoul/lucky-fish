# iOS Killing-Time Game Studio (Multi-AI SSOT)

멀티 AI 에이전트(Gemini · Claude Code · Codex/ChatGPT)가 협업해 **아이폰 네이티브(Swift + SpriteKit) 킬링타임 게임**을 제작하는 공용 SSOT 저장소입니다.

## 프로젝트 라인업
1. **1호작 (진행 중)**: **Penguin Dash (가제: 남극 대시)** — 《남극탐험》의 정면 빙하 질주 + 《쿠키런》의 젤리 콤보·2단 점프·슬라이드·광속 피버 ([기획서](docs/gdd-01-penguin-runner.md))
2. **2호작 (예정)**: **Deep Cast (가제: 딥캐스트 낚시)** — 1초 리듬 캐스팅 + 딥다이브 심해 하강/상승 싹쓸이 + 보스 텐션 줄다리기 ([기획서](docs/gdd-02-deep-fishing.md))

## 폴더 구조
```text
.
├── AGENTS.md                   # 멀티 AI 공용 R&R, Git/worktree, Herdr 릴레이 규칙
├── CLAUDE.md                   # Claude Code (Opus 5.5) 메인 개발 지침
├── docs/
│   ├── gdd.md                  # 마스터 GDD 인덱스 & 공통 iOS 설계 원칙
│   ├── gdd-01-penguin-runner.md # 1호작 기획서 (남극 대시)
│   ├── gdd-02-deep-fishing.md  # 2호작 기획서 (딥캐스트 낚시)
│   ├── tasks.md                # 마일스톤 및 태스크 보드
│   └── review-checklist.md     # Codex/ChatGPT 코드·기획 검수 체크리스트
├── src/                        # iOS 네이티브 게임 소스 (Swift / SwiftUI / SpriteKit)
├── tests/                      # 순수 로직 단위 테스트
└── reviews/                    # 에이전트 리뷰 리포트
```

## GitHub 원격 저장소 연결 방법
```bash
git remote add origin <YOUR_GITHUB_REPO_URL>
git push -u origin main
```
