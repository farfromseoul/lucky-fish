# 태스크 보드 (SSOT)

- 상태 표기: `[ ]` 대기 · `[/]` 진행 중 · `[x]` 완료
- 에이전트 태그: `[Gemini]` 기획 · `[Claude]` 메인 개발 · `[Codex]` 검수/서브테스트

---

## 1호작: Penguin Dash (남극 대시) — Active
기준 기획서: `penguin-dash/docs/gdd-01-penguin-runner.md` · 코드: `penguin-dash/` (Unity `PenguinDash3D/`, 보관용 SpriteKit `spritekit/`)
> 2026-12-19 저장소 재구성: 아래 M0·M1 기록의 `src/`, `tests/`, `Package.swift` 경로는 이제 `penguin-dash/spritekit/` 아래, U0의 `unity/` 경로는 `penguin-dash/` 아래입니다 (`docs/repo-structure.md` §4 대응표).

### M0. 프로젝트 부트스트랩 `[READY-FOR-REVIEW]`
- [x] **P0-1 `[Claude]`**: iOS 네이티브 프로젝트 구조 생성 (`src/PenguinDash/` — SwiftUI App + SpriteKit GameView + `PenguinDashCore` 순수 Swift 모듈 분리)
- [x] **P0-2 `[Claude]`**: 순수 Swift 코어 단위 테스트 타깃 구성 (`tests/PenguinDashCoreTests/`) 및 기본 테스트 실행 검증
- [ ] **P0-3 `[Codex]`**: 프로젝트 구조·의존성 분리(UIKit/SpriteKit 무의존 코어) 및 `.gitignore` 검수

#### M0 핸드오프 `[READY-FOR-REVIEW]` — 2026-12-17 · Claude Code (Opus 5.5)
- **브랜치**: `feat/penguin-m0-bootstrap`
- **변경 요약**
  - `Package.swift`(저장소 루트, 패키지명 `GameCores`): `PenguinDashCore` 라이브러리 + `PenguinDashCoreTests` 테스트 타깃. 2호작 `DeepCastCore`도 같은 패키지에 타깃으로 추가 예정.
    - SwiftPM은 패키지 루트 밖 경로를 타깃으로 쓸 수 없어서 `src/`와 `tests/`를 함께 담기 위해 루트에 둠.
  - `src/PenguinDash/PenguinDashCore/` (Foundation 외 import 없음)
    - `GameConfig`: GDD 확정 수치 단일 출처(레인·입력 버퍼·슬라이드·원근·하트·피버·히트스톱).
    - `GamePhase` / `GameEvent` / `GameStateMachine`: ready → running ⇄ paused, running → gameOver → (retry) running, 타이틀 복귀.
    - `FixedTimestep`: 60/120Hz 무관한 1/120초 고정 스텝 누산기(프레임 히치 클램프, 무할당).
    - `GameSession`: 상태 머신 + 고정 스텝을 묶은 렌더 독립 세션(`send(_:)`, `advance(by:)`).
  - `src/PenguinDash/PenguinDash.xcodeproj` + `src/PenguinDash/PenguinDash/` (iOS 17+, iPhone 세로 전용, Xcode 16 폴더 동기화 그룹)
    - SwiftUI 셸: `RootView`(GameView 상시 마운트 + 단계별 오버레이), `TitleView`, `HUDView`(DEBUG 게임오버 버튼 포함), `PauseOverlay`, `GameOverOverlay`(화면 탭 즉시 리트라이).
    - `Runtime/GameRuntime`: SwiftUI는 `phase`만 관찰, 프레임 값은 관찰 제외.
    - `Render/SpriteKit/`: `GameView`(SpriteView, 120fps) + `GameScene`(하늘 그라데이션·빙원·3레인 가이드·펭귄 자리표시자·눈 파티클, update 루프 무할당).
    - `Support/Info.plist`: ProMotion 120Hz 해제 키(`CADisableMinimumFrameDurationOnPhone`).
  - `tests/PenguinDashCoreTests/`: 22개 테스트(GDD 수치 계약, 상태 전이 전수, 고정 스텝, 세션, 코어 import 격리 검사).
  - `.github/workflows/ci.yml`: Linux `swift test` + macOS `xcodebuild`(시뮬레이터, 서명 없음).
- **검증**: `swift test` (Swift 6.0.3, Ubuntu 24.04 컨테이너) → 22 tests, 0 failures. iOS 앱 빌드는 macOS CI 또는 로컬 Xcode에서 확인 필요(리눅스 세션에서는 불가).
- **Codex 검수 포인트 (P0-3)**
  1. `PenguinDashCore`가 UIKit/SpriteKit/SwiftUI 등에 의존하지 않는지 (`CoreIsolationTests`가 정적 검사, 우회 여부 확인).
  2. `GameConfig.standard` 수치가 GDD와 일치하는지, 누락된 핵심 수치가 없는지.
  3. `GameStateMachine` 전이 7종이 GDD 코어 루프(1탭 출발, 원탭 리트라이, 백그라운드 일시정지)와 맞는지.
  4. `FixedTimestep`의 부동소수 보정·히치 클램프(최대 8스텝) 경계값.
  5. `GameScene.update(_:)`·`GameRuntime.advance(by:)`에 매 프레임 할당/노드 생성이 없는지.
  6. 루트 `Package.swift` 배치와 Xcode 로컬 패키지 참조(`relativePath = ../..`)가 Xcode 16에서 정상 해석되는지.
  7. `.gitignore`: 서명 파일·DerivedData·`build/` 제외 확인, `PenguinDash.xcodeproj/xcshareddata` 공유 스킴은 커밋 대상.

### M1. 코어 플레이어블 루프 (v0.1) `[READY-FOR-REVIEW]`
- [x] **P1-1 `[Claude]`**: 의사 3D 원근 투영 엔진(`TrackProjection`) 및 3레인 상태 머신 구현 + 단위 테스트
- [x] **P1-2 `[Claude]`**: 한 손 스와이프 입력(좌/우 레인, 점프/2단 점프, 배치기 슬라이드/급강하, 입력 버퍼 0.12s) 구현
- [x] **P1-3 `[Claude]`**: 장애물(빙하 균열, 고드름 아치) & 수집물(생선 젤리, 황금 멸치) 스포너 및 충돌 판정 구현
- [x] **P1-4 `[Claude]`**: 기본 HUD(거리·점수·하트 3칸), 게임오버 결과 오버레이, 1초 원탭 리트라이 연결
- [ ] **P1-5 `[Codex]`**: `/review` M1 기획 정합성 및 60fps 프레임 루프 메모리/성능 검수 (`reviews/`)

#### M1 핸드오프 `[READY-FOR-REVIEW]` — 2026-12-17 · Claude Code (Opus 5.5)
- **브랜치**: `feat/penguin-m1-core-loop` (M0 브랜치 위에 쌓음)
- **아트 방향**: 사용자 요청으로 SpriteKit 유지 + "더 귀여운" 파스텔 스타일 (뒤에서 본 빨간 목도리 펭귄, 사탕색 생선 젤리, 오로라 하늘). 추후 Unity 3D 버전 계획 있음 → 규칙은 전부 코어에 두어 이식 가능하게 유지.
- **코어 (`PenguinDashCore`)**
  - `TrackProjection`: GDD §3 수식 그대로 (scale, y, 레인 x 부채꼴).
  - `Lane`, `PlayerState`: 레인 이동 0.10s smoothstep, 입력 버퍼 0.12s, 점프/2단 점프, 지상 슬라이드 0.65s, 공중 급강하→착지 슬라이드.
  - `SpeedCurve`: GDD §6 구역 테이블과 거리 기반 선형 속도.
  - `TrackSpawner` + `SeededRandom`: 시드 기반 패턴 5종(젤리 라인, 균열+황금 멸치, 2레인 균열, 아치 터널, 점프→슬라이드). 균열은 최대 2레인, 아치는 Zone 2부터, 2레인 균열·연속 패턴은 Zone 3부터.
  - `GameWorld`: 거리·속도·충돌(균열=지면일 때, 아치=슬라이드 아닐 때)·하트 3칸·1.2s 무적·히트스톱 0.06s·균열 감속·점수(젤리 10, 멸치 50+코인 1)·구역 진입 이벤트.
  - `GameSession`: 월드 통합, 하트 0 → gameOver, 리트라이/타이틀 복귀 시 결정적 파생 시드로 새 트랙.
- **렌더 (`Render/SpriteKit/`)**: 코드로 그린 아트를 앱 시작 시 텍스처로 구워 스프라이트 풀로 재사용(`update` 루프 노드 생성 없음). 빙판 줄무늬·길가 눈더미로 속도감, 수집 반짝이·점수 팝업, 충돌 흔들림(4pt/0.12s)·붉은 플래시, 구역 배너, 눈보라·발밑 눈가루 파티클.
- **입력·UI**: 씬 스와이프(22pt 임계값), SwiftUI HUD(하트·점수·거리, 20Hz 갱신), 결과 화면(점수·거리·젤리·멸치, 화면 탭 리트라이), 타이틀 조작 힌트. M0 DEBUG 게임오버 버튼 제거.
- **햅틱**: GDD §8 기본 매핑을 `UIFeedbackGenerator`로 먼저 연결(P4-1에서 CoreHaptics로 확장).
- **검증**: `swift test` (Swift 6.0.3, Linux) → 51 tests, 0 failures. **iOS 앱 컴파일·실행은 아직 미검증** (작성 환경에 Xcode 없음).
- **Codex 검수 포인트 (P1-5)**
  1. `GameScene.update(_:)`의 프레임당 할당: 풀 사용, `runtime.session` 복사 후 `clearFrameEvents()` 시 COW 복사가 일어나지 않는지(복사본 수명이 `do` 블록 안에서 끝나는지).
  2. 충돌 판정이 고정 스텝(1/120s) 사이 터널링 없이 동작하는지 (최고 속도 40m/s → 스텝당 0.33m, 균열 2.4m / 아치 1.0m).
  3. 입력 버퍼가 레인 이동 중 연타·3연속 점프에서 의도대로 소비/만료되는지.
  4. 스포너가 어떤 시드에서도 피할 수 없는 조합을 만들지 않는지 (특히 `jumpThenSlide` 간격 16m).
  5. 아래 튜닝 값 제안의 타당성.

### U0. Unity 3D 전환 (사용자 결정 2026-12-17) `[READY-FOR-REVIEW]`
설계: `penguin-dash/docs/unity-migration.md` · 브랜치: `claude/project-thread-51a42i` · SpriteKit 버전은 유지
- [x] **U0-1 `[Claude]`**: 순수 C# 코어 이식(`unity/staging/PenguinDash/Core`, GDD 수치·시드 수열 동일) + dotnet 단위 테스트 14개 (`unity/tests/`)
- [x] **U0-2 `[Claude]`**: 부드러운 조작(임계 감쇠 스프링, 이동 중 즉시 재목표, 움직이는 도중 스와이프 인식, 선택형 드래그 미세 조향)
- [x] **U0-3 `[Claude]`**: 코드로 만든 3D 룩(펭귄, 사탕 젤리, 고드름 아치, 균열, 오로라·별·빙산 하늘, 구역 팔레트, 블룸, 파티클) + 체이스 카메라
- [x] **U0-4 `[Claude]`**: `docs/sound-guide.md` 기준 SoundManager(SFX 11종 합성 + 드롭인, BGM 0.35s 크로스페이드, BGM/SFX/햅틱 개별 토글, iOS Ambient 세션) + 햅틱 플러그인
- [x] **U0-5 `[사용자]`**: Unity 설치·프로젝트 생성 후 첫 컴파일 확인 (코드는 `unity/PenguinDash3D/Assets/PenguinDash/`로 이동, iPhone 16e 설치 확인)
- [x] **U0-7 `[Claude]`**: 자유 조향(레인 스냅 대신 좌우 겹침 판정), 차분한 카메라, 점프 판정 수정, iOS 빌드 메뉴(아이콘·서명 자동)
- [x] **U0-8 `[Claude]`**: 아이템 3종(가속 빙판·자석·프로펠러 모자) + 판마다·패턴마다 랜덤 난이도, 테스트 22개
- [ ] **U0-6 `[Codex]`**: Core 이식 정합성(Swift ↔ C#) 및 Runtime 프레임당 할당 검수

### M2. 광속 피버 & 남극 기지 체크포인트 (v0.2)
- [ ] **P2-1 `[Claude]`**: 얼음별·콤보 기반 피버 게이지 및 **광속 빙판 피버**(5초 무적·장애물 파괴·자석) 구현
- [ ] **P2-2 `[Claude]`**: 500m 남극 기지 체크포인트(하트 회복·보너스) 및 5개 구역 테마/속도 곡선 전환 구현
- [ ] **P2-3 `[Claude]`**: 튀어나오는 물개 패턴, 가속 빙판 패드, 프로펠러 모자(저공 비행)·자석 아이템 구현
- [ ] **P2-4 `[Codex]`**: `/review` M2 밸런스 수치·속도 곡선·피버 상태 전환 엣지케이스 테스트 보강

### M3. 메타 성장 & 로컬 저장 (v0.3)
- [ ] **P3-1 `[Claude]`**: 로컬 세이브 매니저(`Codable` + `UserDefaults`, 스키마 버전 포함) 구현 및 테스트
- [ ] **P3-2 `[Claude]`**: 펭귄 캐릭터 3종(피코·황제·로켓) 및 펫 2종(아기 물범·눈부엉이) 스킬 적용
- [ ] **P3-3 `[Claude]`**: 영구 업그레이드 3종(피버 부스터·자석 강화·스타트 대시) 및 SwiftUI 상점/선택 화면 구현
- [ ] **P3-4 `[Codex]`**: `/review` M3 재화/해금/세이브 복구 안전성 검수

### M4. 아이폰 손맛(Juice) & 실기기 검증 (v1.0)
- [ ] **P4-1 `[Claude]`**: `CoreHaptics` / `UIImpactFeedbackGenerator` 이벤트별 햅틱 패턴 + 시뮬레이터 안전 폴백 구현
- [ ] **P4-2 `[Claude]`**: 생선 젤리 음계 상승 효과음 및 프로시저럴 사운드 적용, Safe Area/Dynamic Island 최종 점검
- [ ] **P4-3 `[Codex]`**: 최종 v1.0 릴리즈 검수 리포트 작성 (`reviews/v1.0-penguin-dash.md`)

---

## 2호작: Deep Cast (딥캐스트 낚시) — Planned
기준 스펙: GitHub 에픽 #2 · 스토리 #3~#17 (칸반 "Deep Cast 칸반"). 초기 기획서: `deep-cast/docs/gdd-02-deep-fishing.md`
코드: `deep-cast/` (Unity 6 · URP 프로젝트 `DeepCast/`, Core 테스트 `tests/`). 엔진은 Penguin Dash와 같은 Unity로 확정(2026-12-19), 기존 F0~F3(Swift 모듈) 계획은 이슈로 대체.

- [/] **DC-00 `[Claude]`**: 저장소 재구성 + `deep-cast/` 폴더·Unity 프로젝트 자리 마련 (`docs/repo-structure.md`)
- [ ] **DC-01 (#3) `[Claude]`**: Unity 프로젝트 셋업(iOS·세로) & 순수 C# Core 분리, EditMode 테스트, 고정 시드 난수
- [ ] **DC-02~DC-15 (#4~#17)**: 이슈 순서대로 진행

---

## 에이전트 제안 / 논의 메모
- (개발 중 GDD 수치 조정이나 아키텍처 제안이 필요할 경우 여기에 날짜와 에이전트명을 함께 기록하세요.)
- **2026-12-17 · Claude Code — [제안] 렌더링 엔진 3D 전환 검토 (사용자 결정 대기)**: 사용자가 "3D 느낌"을 원함. 후보는 (1) GDD대로 SpriteKit 의사 3D, (2) RealityKit 실제 3D(iOS 18+ 필요, SceneKit은 WWDC25에서 지원 중단 발표), (3) Unity(C# 전면 재작성). Claude 권장은 (2). 결정 전까지 렌더 레이어를 `src/PenguinDash/PenguinDash/Render/` 아래로 격리하고 코어·셸·테스트는 엔진 무관하게 유지함. 전환이 확정되면 GDD §3(의사 3D 트랙)과 최소 iOS 버전을 Gemini가 갱신해야 함.
- **2026-12-17 · Claude Code — [결정] 엔진**: 사용자가 SpriteKit(더 귀여운 스타일)으로 먼저 완성 후 Unity 3D 버전을 만들기로 결정. 위 RealityKit 제안은 보류.
- **2026-12-17 · Claude Code — [제안] GDD 미지정 튜닝 값 (M1에서 임시 적용, `GameConfig` 튜닝 섹션)**: 시야 거리 60m(z = 1), 점프 9.5m/s · 2단 점프 8.5m/s · 중력 30m/s²(체공 ≈0.63s, 정점 ≈1.5m), 급강하 22m/s, 균열 감속 ×0.7 / 0.6s, 플레이어 발 위치 화면 17%, 레인 간격 화면 폭 30%. Gemini가 GDD에 확정 수치로 반영해 주세요.
- **2026-12-17 · Claude Code — [제안] GDD §3 원근 수식**: GDD 수식 그대로면 z = 1(스폰)이 지평선이 아니라 플레이어~지평선 사이 약 76% 높이에 찍힙니다. 지금은 z > 0.85에서 페이드인으로 튀어나옴을 가렸습니다. `(1 - scale(z)) / (1 - scale(1))`로 정규화해 스폰을 지평선에 맞추는 안을 제안합니다.
- **2026-12-17 · Claude Code — [질문] 미정 규칙**: (1) Zone 5(2000m+)의 34→40 상승 구간 길이(임시 500m), (2) 생선 젤리 "콤보 배율" 공식(M1은 배율 1 고정, M2 피버와 함께 정의 필요), (3) 거리 자체의 점수 반영 여부(현재 수집물 점수만).
- **2026-12-17 · Claude Code — [메모] 앱 타깃 Swift 언어 모드**: 코어 패키지는 Swift 6 언어 모드, 앱 타깃은 SpriteKit 액터 격리 충돌을 피하려고 `SWIFT_VERSION = 5.0`으로 시작. M1 이후 Swift 6 모드 전환 검토.
- **2026-12-17 · Claude Code — [결정] 엔진 Unity로 전환**: 사용자가 iPhone 16e 실기기 확인 후 Unity 3D를 메인으로 결정. 이후 M2~M4는 Unity(`unity/`) 기준으로 진행. GDD §3(SpriteKit 의사 3D 투영)과 플랫폼 줄(SwiftUI + SpriteKit)은 Gemini가 Unity 기준으로 갱신 필요.
- **2026-12-17 · Claude Code — [제안] 좌우 조작 규칙 (Unity판에 적용, GDD 반영 요청)**: (1) 레인 이동 0.10s를 smoothstep 대신 "0.10s에 90% 도달하는 임계 감쇠 스프링"으로 해석, (2) 좌우 입력은 이동 중에도 버퍼 없이 즉시 다음 레인을 목표로(점프·슬라이드는 0.12s 버퍼 유지), (3) 선택 조작 "드래그 미세 조향"(손가락 x → 좌우 위치, 0.08s 스프링, 화면 폭 50% = 트랙 끝↔끝, 판정은 가장 가까운 레인). 근거: 실기기에서 "뚝뚝 끊어진다"는 피드백.
- **2026-12-18 · Claude Code — [제안] 아이템·랜덤 난이도 (사용자 요청으로 Unity판에 적용, GDD 반영 요청)**: (1) 가속 빙판: 밟으면 1.5s 동안 속도 ×1.35. (2) 자석: 6s 동안 앞 9m 안의 젤리·멸치를 레인·높이와 무관하게 수집. (3) 프로펠러 모자: 4s 동안 높이 1.1m로 비행, 균열 무시(아치는 슬라이드 필요). 아이템은 4~7패턴마다(첫 등장 3~5번째) 무작위 1종, 뒤에 3레인 젤리 6줄. (4) 난이도: 판마다 계수 0.7~1.3을 시드로 뽑아 패턴 간격(÷계수)과 어려운 패턴 확률(최대 60%, 구역마다 +6%)에 반영, 패턴은 매번 쉬움/보통/어려움 풀에서 뽑음. GDD §6 "구역별 고정 패턴 해금"과 다름.
- **2026-12-17 · Claude Code — [메모] 사운드 가이드의 Unity 차이**: Unity는 `.m4a`·`.caf`를 가져오지 못함 → BGM `.ogg`/`.mp3`, SFX `.wav`로. BGM 파일이 아직 없어 임시 합성 루프를 대신 재생(`SoundManager.SynthBgmFallback`, false면 가이드대로 무음). 게임오버·시작 효과음은 가이드 11종에 없어 넣지 않음.
- **2026-12-19 · Claude Code — [결정] 저장소 구조**: 두 게임 모두 Unity. 모노레포 유지, 게임마다 최상위 폴더(`penguin-dash/`, `deep-cast/`) 하나에 Unity 프로젝트·Core 테스트·게임 문서를 둠. Unity 무시 목록은 Unity 프로젝트 루트 `.gitignore`, 바이너리는 Git LFS. 이유·대안은 `docs/repo-structure.md`. GDD 본문의 SpriteKit·Swift 표현(gdd-01 §3, 두 GDD의 플랫폼 줄)은 Gemini가 Unity 기준으로 갱신 필요.
