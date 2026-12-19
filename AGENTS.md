# AGENTS.md — 멀티 AI 게임 개발 SSOT 지침

이 저장소는 **Unity로 만드는 아이폰(iOS) 킬링타임 게임** 개발을 위한 Single Source of Truth(SSOT)입니다.
모든 에이전트(Gemini, Claude Code, Codex/ChatGPT)는 아래 역할 경계와 Git 규칙을 준수합니다.

## 1. 프로젝트 개요
- **작업 경로(로컬)**: `/Users/allnewjh/game-project` (원격: `farfromseoul/lucky-fish`)
- **타깃 플랫폼**: iOS (iPhone 세로 화면 / 한 손 조작). Unity iOS 빌드 → Xcode → 실기기.
- **엔진·기술 스택 (두 게임 공통)**: Unity 6 (6000.7.1f1) + URP, C#, Input System, Unity 오디오, iOS 네이티브 플러그인(`Plugins/iOS/*.mm`: 햅틱·오디오 세션)
- **저장소 구조**: 게임마다 최상위 폴더 하나 = Unity 프로젝트 하나 (모노레포, 나중에 게임별 저장소로 분리 예정). 자세한 이유와 대응표는 `docs/repo-structure.md`.
- **프로젝트 로드맵**:
  - **1호작 (Active)**: `Penguin Dash` (펭귄 3D 러너) — `penguin-dash/` · 기획서 `penguin-dash/docs/gdd-01-penguin-runner.md`
  - **2호작 (Planned)**: `Deep Cast` (해질녘 리얼 낚시) — `deep-cast/` · 기획서 `deep-cast/docs/gdd-02-deep-fishing.md`, 스펙은 GitHub 에픽 #2 · 스토리 #3~#17

```text
penguin-dash/
├── PenguinDash3D/                 # Unity 프로젝트 루트 (Assets/PenguinDash/{Core,Runtime,Editor,Plugins})
├── tests/PenguinDash.Core.Tests/  # dotnet + xunit, Unity 없이 Core 시험
├── docs/                          # 게임 전용 문서
└── spritekit/                     # 보관용 SpriteKit 버전 (개발 중단, 지우지 않음)
deep-cast/
├── DeepCast/                      # Unity 프로젝트 루트
├── tests/
└── docs/
docs/                              # 공용: gdd.md, tasks.md, sound-guide.md, review-checklist.md, repo-structure.md
reviews/
```

## 2. 멀티 AI 역할 분담 (R&R) & 폴더 소유권

| 에이전트 | 역할 | 주 담당 경로 | 금지/주의 영역 |
| :--- | :--- | :--- | :--- |
| **Gemini (레온)** | 게임 기획(GDD), 시스템 명세, 밸런스 테이블, 태스크 분해 | `docs/`, `<game>/docs/` | Unity 프로젝트(`<game>/<UnityProject>/`) 직접 수정 지양 |
| **Claude Code (Opus 5.5)** | 메인 Unity 게임 구현, 아키텍처, 단위 테스트 작성 | `<game>/<UnityProject>/Assets/`, `<game>/tests/` | GDD 핵심 규칙 임의 변경 금지 (필요 시 `docs/tasks.md`에 제안 기록) |
| **Codex / ChatGPT** | 코드·기획 정합성 검수(`/review`), 독립 서브 모듈·추가 테스트 개발 | `reviews/`, 서브 브랜치(`review/*`, `test/*`) | `main` 직접 푸시 금지 |

- `ProjectSettings/`, `Packages/manifest.json`(패키지 추가·버전 변경)은 바꿀 내용을 먼저 제안하고, 사용자가 Unity 에디터에서 적용하거나 승인한 뒤 반영합니다.

## 3. 브랜치 & `git worktree` 규칙
- **`main` 브랜치**: 항상 Unity에서 열리고 Core 테스트가 통과하는 SSOT 상태 유지.
- **브랜치 네이밍**:
  - 기획/문서: `docs/<slug>`
  - 기능 구현: `feat/<game>-<task-id>-<slug>` (예: `feat/penguin-m2-fever`, `feat/deepcast-dc01-setup`)
  - 버그 수정: `fix/<game>-<slug>`
  - 검수/테스트: `review/<task-id>-<slug>`, `test/<game>-<slug>`
- **병렬 작업(`git worktree`)**:
  - Claude Code와 Codex가 동시에 작업할 경우 충돌 방지를 위해 별도 worktree 디렉터리 사용을 권장합니다.
  - 예: `git worktree add ../game-project-review review/m1-core`
  - Unity 프로젝트는 worktree마다 `Library/`를 새로 만들어 처음 열 때 오래 걸립니다. 같은 Unity 프로젝트를 두 에디터에서 동시에 열지 마세요.
  - 작업 완료 및 머지 후 `git worktree remove <path>`로 정리합니다.

## 4. Unity 개발 & 빌드 파이프라인 원칙
- **엔진 독립 코어 (Pure C# Core)**:
  - 게임 규칙, 점수, 콤보·피버, 확률 테이블, 텐션 물리, 세이브 데이터 인코딩 등 **핵심 도메인 로직은 `UnityEngine`을 참조하지 않는 순수 C#** 으로 `Assets/<Game>/Core/`에 둡니다. 해당 asmdef는 `noEngineReferences: true`.
  - 이를 통해 Unity가 없는 리눅스 클라우드 세션에서도 `<game>/tests/`의 dotnet 테스트로 검증할 수 있게 합니다. Unity Test Framework(EditMode) 테스트는 에디터가 있는 Mac에서 추가로 돌립니다.
  - 난수는 고정 시드로 재현 가능해야 합니다.
- **Git LFS**: 이미지·오디오·3D 모델·영상·폰트·네이티브 바이너리는 `.gitattributes`에 따라 LFS로 커밋합니다. 커밋 전에 `git lfs install`이 되어 있어야 합니다.
- **무시 목록**: Unity 생성물(`Library/`, `Temp/`, `Logs/`, `Builds/`, `UserSettings/`, IDE `*.csproj`·`*.sln`)은 각 Unity 프로젝트 루트의 `.gitignore`가 막습니다. `Assets/`의 `.meta` 파일은 반드시 함께 커밋합니다.
- **Xcode 빌드 및 아이폰 배포**: Unity iOS 빌드(Xcode 프로젝트 내보내기), `xcodebuild`, 실기기 설치/TestFlight 업로드는 로컬 Mac 또는 macOS CI에서 수행합니다. 내보낸 Xcode 프로젝트(`Builds/iOS`)는 커밋하지 않습니다.
- **원격 push**: 클라우드 세션에서는 GitHub push가 막혀 있으므로(403) 커밋·push는 사용자 Mac에서 합니다.
- **보안**: 인증서(`.p12`), 프로비저닝 프로파일(`.mobileprovision`), API 키, `.env` 파일은 절대 커밋하지 않습니다.

## 5. 추후 Herdr 자동 릴레이 전환 호환 규칙 (Stage 2 대비)
추후 Herdr(및 Discord 연동)로 전환할 때 별도 마이그레이션 없이 바로 이어갈 수 있도록, 모든 에이전트 간 핸드오프는 **저장소 내 파일 상태**를 기준으로 기록합니다.

- **상태 태그 표준**:
  - `[READY-FOR-DEV]` — Gemini가 GDD 및 `docs/tasks.md` 태스크 정의 완료
  - `[READY-FOR-REVIEW]` — Claude Code가 구현·테스트 후 PR/브랜치 준비 완료
  - `[CHANGES-REQUESTED]` — Codex가 `reviews/<task-id>.md`에 수정 요청 기록
  - `[APPROVED]` — Codex 검수 통과, `main` 머지 가능
- **핸드오프 산출물 위치**:
  - 태스크 진행 상태: `docs/tasks.md` (Deep Cast는 GitHub 이슈·칸반이 기준, tasks.md에는 요약만)
  - 코드·기획 리뷰 리포트: `reviews/YYYY-MM-DD-<task-id>.md`
