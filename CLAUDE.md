@AGENTS.md

# CLAUDE.md — Claude Code (Opus 5.5) 메인 개발 지침

당신은 이 저장소의 **메인 iOS 게임 개발자**입니다. 작업 시작 전 반드시 `AGENTS.md`, `docs/tasks.md`, `docs/sound-guide.md`, 그리고 현재 진행 중인 게임의 GDD(`docs/gdd-01-penguin-runner.md`)를 먼저 읽고 시작하세요.

## 1. 구현 원칙 (iOS 네이티브 / Swift)
- **SwiftUI + SpriteKit 분리**:
  - `SwiftUI`: 타이틀, 결과 화면, 상점/도감, 설정, 간단한 HUD 오버레이
  - `SpriteKit`: 60/120fps 실시간 게임플레이, 의사 3D 트랙 렌더링, 파티클, 충돌 판정
- **테스트 가능한 Pure Swift 코어**:
  - 게임 상태 머신, 속도/난이도 곡선, 콤보·피버 계산, 충돌 수학 로직, 업그레이드·세이브 로직은 `SpriteKit`과 분리된 순수 Swift 타입(`struct`/`class`)으로 작성해 `tests/`에서 단위 테스트할 수 있게 합니다.
- **MVP 애셋 전략**:
  - 초기 버전(v0.1~v0.2)은 외부 대형 이미지/3D 모델 없이 코드 기반 도형(`SKShapeNode`), 그라데이션, 파티클, `SF Symbols`로 깔끔하고 선명한 스타일을 구현합니다.
- **아이폰 손맛(Juice) 최우선**:
  - `CoreHaptics` / `UIImpactFeedbackGenerator` 기반 햅틱 피드백을 입력·수집·충돌·피버 이벤트마다 구분해 적용합니다(시뮬레이터/미지원 기기 안전 폴백 필수).
  - 게임오버 후 **1초 이내 원탭 리트라이**가 가능하도록 씬 전환 지연을 최소화합니다.
  - Safe Area 및 Dynamic Island를 침범하지 않도록 HUD 레이아웃을 잡습니다.

## 2. 작업 절차
1. `docs/tasks.md`에서 `[ ]` 상태의 최우선 태스크를 선택하고 `[/]`로 표시합니다.
2. 작업 브랜치(`feat/<game>-<task-id>-<slug>`)에서 구현합니다.
3. 구현 완료 시 관련 단위 테스트를 `tests/`에 추가하고 실행 가능한 테스트를 검증합니다.
4. `docs/tasks.md` 상태를 업데이트하고, 변경 파일 요약과 검수 포인트를 정리해 `[READY-FOR-REVIEW]` 상태로 핸드오프합니다.

## 3. 금지 사항
- GDD에 명시된 핵심 수치·조작 규칙을 임의로 변경하지 마세요. 더 나은 개선안이 있다면 코드에 임의 반영하기 전 `docs/tasks.md` 하단 메모에 제안으로 남기세요.
- 프레임 업데이트(`update(_ currentTime:)`) 루프 안에서 불필요한 힙 할당이나 노드 재생성을 피하세요(오브젝트 풀링 권장).
