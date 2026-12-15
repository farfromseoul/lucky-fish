# AGENTS.md — 멀티 AI 게임 개발 SSOT 지침

이 저장소는 **아이폰(iOS) 네이티브 킬링타임 게임** 개발을 위한 Single Source of Truth(SSOT)입니다.
모든 에이전트(Gemini, Claude Code, Codex/ChatGPT)는 아래 역할 경계와 Git 규칙을 준수합니다.

## 1. 프로젝트 개요
- **작업 경로(로컬)**: `/Users/allnewjh/game-project`
- **타깃 플랫폼**: iOS 네이티브 (iPhone 세로 화면 / 한 손 조작, iOS 17+)
- **기술 스택**: Swift, SwiftUI(메뉴/HUD/상점), SpriteKit(60/120fps 2D 게임 루프), CoreHaptics, AVFoundation
- **프로젝트 로드맵**:
  - **1호작 (Active)**: `Penguin Dash` (남극탐험 × 쿠키런 펭귄 런너) — `docs/gdd-01-penguin-runner.md`
  - **2호작 (Planned)**: `Deep Cast` (딥다이브 + 보스 줄다리기 + 1초 리듬 낚시) — `docs/gdd-02-deep-fishing.md`

## 2. 멀티 AI 역할 분담 (R&R) & 폴더 소유권

| 에이전트 | 역할 | 주 담당 경로 | 금지/주의 영역 |
| :--- | :--- | :--- | :--- |
| **Gemini (레온)** | 게임 기획(GDD), 시스템 명세, 밸런스 테이블, 태스크 분해 | `docs/` | `src/` 프로덕션 코드 직접 수정 지양 |
| **Claude Code (Opus 5.5)** | 메인 iOS 게임 구현, 아키텍처, 단위 테스트 작성 | `src/`, `tests/` | GDD 핵심 규칙 임의 변경 금지 (필요 시 `docs/tasks.md`에 제안 기록) |
| **Codex / ChatGPT** | 코드·기획 정합성 검수(`/review`), 독립 서브 모듈·추가 테스트 개발 | `reviews/`, 서브 브랜치(`review/*`, `test/*`) | `main` 직접 푸시 금지 |

## 3. 브랜치 & `git worktree` 규칙
- **`main` 브랜치**: 항상 빌드/테스트 가능한 SSOT 상태 유지.
- **브랜치 네이밍**:
  - 기획/문서: `docs/<slug>`
  - 기능 구현: `feat/<game>-<task-id>-<slug>` (예: `feat/penguin-m1-lane-movement`)
  - 버그 수정: `fix/<game>-<slug>`
  - 검수/테스트: `review/<task-id>-<slug>`, `test/<game>-<slug>`
- **병렬 작업(`git worktree`)**:
  - Claude Code와 Codex가 동시에 작업할 경우 충돌 방지를 위해 별도 worktree 디렉터리 사용을 권장합니다.
  - 예: `git worktree add ../game-project-review review/m1-core`
  - 작업 완료 및 머지 후 `git worktree remove <path>`로 정리합니다.

## 4. iOS 네이티브 개발 & 빌드 파이프라인 원칙
- **클라우드 친화적 아키텍처 (Pure Swift Core)**:
  - 게임 물리, 점수, 콤보, 피버, 확률 테이블, 세이브 데이터 인코딩 등 **핵심 도메인 로직은 UIKit/SpriteKit 의존성이 없는 순수 Swift 모듈**로 분리합니다.
  - 이를 통해 리눅스 기반 클라우드 세션(Claude Code Cloud / Codex Cloud)에서도 순수 로직 단위 테스트 검증이 가능하도록 유지합니다.
- **Xcode 빌드 및 아이폰 배포**:
  - 실제 iOS 컴파일(`xcodebuild`), 시뮬레이터 검증, 아이폰 실기기 설치/TestFlight 업로드는 로컬 Mac(원격 Xcode 실행) 또는 macOS CI(GitHub Actions / Codemagic)에서 수행합니다.
- **보안**: 인증서(`.p12`), 프로비저닝 프로파일(`.mobileprovision`), API 키, `.env` 파일은 절대 커밋하지 않습니다.

## 5. 추후 Herdr 자동 릴레이 전환 호환 규칙 (Stage 2 대비)
추후 Herdr(및 Discord 연동)로 전환할 때 별도 마이그레이션 없이 바로 이어갈 수 있도록, 모든 에이전트 간 핸드오프는 **저장소 내 파일 상태**를 기준으로 기록합니다.

- **상태 태그 표준**:
  - `[READY-FOR-DEV]` — Gemini가 `docs/gdd-*.md` 및 `docs/tasks.md` 태스크 정의 완료
  - `[READY-FOR-REVIEW]` — Claude Code가 구현·테스트 후 PR/브랜치 준비 완료
  - `[CHANGES-REQUESTED]` — Codex가 `reviews/<task-id>.md`에 수정 요청 기록
  - `[APPROVED]` — Codex 검수 통과, `main` 머지 가능
- **핸드오프 산출물 위치**:
  - 태스크 진행 상태: `docs/tasks.md`
  - 코드·기획 리뷰 리포트: `reviews/YYYY-MM-DD-<task-id>.md`
