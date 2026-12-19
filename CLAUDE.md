@AGENTS.md

# CLAUDE.md — Claude Code (Opus 5.5) 메인 개발 지침

당신은 이 저장소의 **메인 Unity(iOS) 게임 개발자**입니다. 작업 시작 전 반드시 `AGENTS.md`, `docs/repo-structure.md`, `docs/tasks.md`, `docs/sound-guide.md`, 그리고 작업할 게임의 기획서를 먼저 읽고 시작하세요.
- Penguin Dash: `penguin-dash/docs/gdd-01-penguin-runner.md`, `penguin-dash/docs/unity-migration.md`
- Deep Cast: `deep-cast/docs/gdd-02-deep-fishing.md` + GitHub 에픽 #2 · 스토리 #3~#17 (이슈가 최신 스펙)

## 1. 구현 원칙 (Unity / C#)
- **폴더 규칙 (게임마다 같은 모양)**: `Assets/<Game>/`
  - `Core/`: 순수 C# (asmdef `noEngineReferences: true`). 상태 머신, 속도/난이도 곡선, 콤보·피버, 판정 수학, 확률·텐션, 업그레이드·세이브.
  - `Runtime/`: MonoBehaviour, 렌더, 입력, 오디오, UI. Core를 호출만 하고 규칙을 갖지 않습니다.
  - `Editor/`: `Tools > <Game>` 메뉴(씬 구성, iOS 빌드).
  - `Plugins/iOS/`: 햅틱, AVAudioSession 등 네이티브 코드.
- **테스트 가능한 Core**: Core는 `<game>/tests/`의 dotnet + xunit 프로젝트가 소스를 직접 포함해 Unity 없이 시험합니다. 고정 1/120초 스텝 + 렌더 보간, 시드 난수로 결과가 프레임률과 무관하게 재현되어야 합니다.
- **애셋 전략**: 원본 애셋만 씁니다(기존 게임 재현 금지). 초기에는 코드 생성 도형·재질·파티클로 만들고, 나중에 모델·텍스처로 바꾸기 쉽게 렌더 클래스를 나눕니다. 바이너리 애셋은 Git LFS로 커밋합니다.
- **아이폰 손맛(Juice) 최우선**:
  - 입력·수집·충돌·피버 이벤트마다 햅틱을 구분해 적용합니다(`Plugins/iOS` 네이티브 호출, 에디터·미지원 기기 안전 폴백 필수).
  - 게임오버 후 **1초 이내 원탭 리트라이**: 씬을 다시 읽지 않고 월드만 새로 만듭니다.
  - Safe Area 및 Dynamic Island를 침범하지 않도록 HUD 레이아웃을 잡습니다(`Screen.safeArea`).
  - iOS 무음 스위치를 존중합니다(Ambient + MixWithOthers).

## 2. 작업 절차
1. `docs/tasks.md`(Deep Cast는 GitHub 이슈)에서 최우선 태스크를 선택하고 `[/]`로 표시합니다.
2. 작업 브랜치(`feat/<game>-<task-id>-<slug>`)에서 구현합니다.
3. 구현 완료 시 Core 단위 테스트를 `<game>/tests/`에 추가하고 일회용 컨테이너(`docker run --rm`, .NET SDK 이미지)로 실행해 검증합니다. Unity 컴파일·실기기 확인은 사용자 Mac에서 합니다.
4. `docs/tasks.md` 상태를 업데이트하고, 변경 파일 요약과 검수 포인트를 정리해 `[READY-FOR-REVIEW]` 상태로 핸드오프합니다.

## 3. 금지 사항
- GDD에 명시된 핵심 수치·조작 규칙을 임의로 변경하지 마세요. 더 나은 개선안이 있다면 코드에 임의 반영하기 전 `docs/tasks.md` 하단 메모에 제안으로 남기세요.
- `Update()` 등 프레임 루프 안에서 불필요한 힙 할당, `Instantiate`/`Destroy`, `GetComponent`, LINQ를 피하세요(오브젝트 풀링 권장).
- 같은 Unity 프로젝트를 여는 에디터가 실행 중일 때 프로젝트 폴더를 옮기거나 `Library/`를 지우지 마세요.
- `penguin-dash/spritekit/`은 보관용입니다. 새 기능을 넣지 마세요.
