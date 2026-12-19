# Penguin Dash — Unity 3D 전환 설계 (v0.1)

- 작성: 2026-12-17 · Claude Code
- 상태: 초안, 사용자 승인 대기
- 관련: `penguin-dash/docs/gdd-01-penguin-runner.md`, `docs/sound-guide.md`, `docs/tasks.md`, `docs/repo-structure.md`

> **2026-12-19 경로 변경**: 저장소 재구성으로 `unity/` → `penguin-dash/`, `src/PenguinDash/` → `penguin-dash/spritekit/src/PenguinDash/`. 아래 본문의 옛 경로는 이 대응으로 읽으세요. `.gitignore`는 `penguin-dash/PenguinDash3D/.gitignore`로 옮겨 적용했습니다(§5의 목록은 기록용).

## 1. 왜 바꾸나

iPhone 16e에서 SpriteKit M1을 해 본 뒤 사용자가 정한 방향이다.

- 목표 룩: 펭귄 뒤를 따라가는 체이스 카메라의 진짜 3D, 오로라 하늘, 얼음 아치, 반짝이는 사탕색 생선 젤리, 파티클.
- 고칠 점: 좌우 이동이 "뚝뚝 끊어지는" 느낌을 없애고 더 세밀하게 조작하고 싶다. 소리(음악·효과음)가 필요하다.

| 후보 | 판단 |
| :--- | :--- |
| **Unity 6 LTS (채택)** | 3D 조명·그림자·블룸·파티클이 기본 제공. 사용자가 이미 Unity 전환을 정함. C# 재작성 비용은 코어가 작아(약 900줄) 감당 가능. |
| SpriteKit 의사 3D 유지 | 목표 룩(실제 3D 카메라·광택 재질)을 내기 어렵다. |
| RealityKit | iOS 18+ 필요, 게임용 도구·자료가 Unity보다 적다. 이전 제안이었지만 사용자 결정으로 보류. |

SpriteKit 버전(`src/PenguinDash/`)은 그대로 둔다. Unity 작업은 `unity/` 폴더에만 있다.

## 2. 구조

```text
unity/
├── staging/PenguinDash/        # Unity 프로젝트의 Assets/PenguinDash/ 로 옮길 소스
│   ├── Core/                   # 순수 C# (UnityEngine 참조 금지, asmdef noEngineReferences)
│   │   GameConfig, Basics(Lane·SpeedCurve·FixedTimestep·SeededRandom), PlayerState, Track, GameWorld, GameSession
│   ├── Runtime/                # MonoBehaviour와 렌더
│   │   PenguinDashGame(진입점) · Art/(펭귄·트랙·하늘·파티클·재질) · Audio/ · Controls/ · Feedback/ · UI/
│   ├── Editor/                 # Tools > Penguin Dash 메뉴
│   └── Plugins/iOS/PenguinNative.mm   # 햅틱 + Ambient 오디오 세션
└── tests/PenguinDash.Core.Tests/      # dotnet + xunit, Core 소스를 직접 포함해 Unity 없이 시험
```

설계 결정

- **코어를 Swift에서 C#으로 1:1 이식.** 규칙, 수치, 시드 수열(SplitMix64)이 SpriteKit 버전과 같다. GDD 핵심 수치는 바꾸지 않았다.
  - 버린 대안: Unity 물리(Rigidbody·Collider)로 판정. 프레임마다 결과가 달라지고 Unity 없이 시험할 수 없다.
- **1/120초 고정 스텝 + 렌더 보간.** 60Hz(iPhone 16e)와 120Hz(ProMotion)에서 판정이 같고, 화면은 스텝 사이를 보간해 매끈하다.
- **펭귄은 z = 0에 고정하고 세계가 흘러온다.** 오래 달려도 좌표가 커지지 않아 부동소수 오차가 없다.
- **외부 애셋 0.** 펭귄·젤리·아치·하늘은 기본 도형과 코드 재질, 소리는 코드 합성이다. 기존 게임을 본뜬 요소는 없다. 나중에 Asset Store 모델이나 파일로 교체하기 쉽게 렌더 클래스별로 나눴다.
- **씬도 코드로 만든다.** 씬에는 `PenguinDashGame` 컴포넌트 하나만 있다. 리트라이는 씬을 다시 읽지 않고 월드 객체만 새로 만들어 1초 리트라이 예산을 지킨다.
- **풀링.** 트랙 오브젝트는 종류별 풀에서 재사용하고, 프레임 루프에서 노드를 만들지 않는다.
- **HUD는 v0에서 IMGUI로 그린다.** 코드만으로 바로 돌아가는 것이 우선이다. 상점·도감이 생기는 M3에서 UI Toolkit으로 바꾼다.

## 3. 조작감 개선 ("뚝뚝 끊어짐")

SpriteKit M1의 원인: 레인 이동이 0.10초 smoothstep이라 시작과 끝이 딱 끊기고, 이동이 끝날 때까지 다음 좌우 입력을 버퍼에 담아 연타 시 한 박자 멈칫했다. 스와이프도 손을 뗄 때 인식했다.

| 개선 | 내용 |
| :--- | :--- |
| 임계 감쇠 스프링 | 좌우 위치를 스프링으로 움직인다. 0.10초(GDD 값) 안에 거리의 90%에 닿고 넘치지 않는다(테스트로 확인). 이동 중 목표가 바뀌어도 속도가 이어진다. |
| 이동 중 즉시 재목표 | 좌우 입력은 버퍼를 거치지 않고 바로 다음 레인을 목표로 삼는다. 점프·슬라이드는 GDD대로 0.12초 버퍼를 쓴다. |
| 움직이는 도중 인식 | 22pt를 넘는 순간 인식하고 기준점을 옮긴다. 손을 떼지 않고 좌→좌, 좌→우로 이어서 그을 수 있다. |
| 드래그 미세 조향(선택) | 손가락을 댄 채 좌우로 밀면 그 위치로 0.08초 스프링이 따라간다. 화면 폭 50%가 트랙 끝에서 끝이다. |
| 시각 피드백 | 좌우 속도만큼 몸을 기울이고(최대 28°), 카메라가 늦게 따라오며 살짝 기운다. 속도에 따라 화면 각(FOV)이 넓어진다. |

**2026-12-18 갱신 (실기기 피드백 "어지럽고 끊어진다")**: 기본 조작을 드래그(자유 조향)로 바꿨다. 판정도 "가장 가까운 레인"이 아니라 펭귄의 실제 좌우 위치와 물체 폭의 겹침으로 본다(펭귄 반폭 0.18, 균열 반폭 0.36, 수집 반경 0.45 레인 단위). 카메라는 좌우를 35%만 따라가고 기울기를 없앴다. 스와이프는 타이틀에서 고를 수 있다.

### 3-1. 아이템과 랜덤 난이도 (2026-12-18, 사용자 요청)

| 항목 | 규칙 | 이유 / 버린 대안 |
| :--- | :--- | :--- |
| 가속 빙판 | 밟으면 1.5s 동안 속도 ×1.35, 화면 각 +6° | "속도 빨라지는 아이템" 요청. 상시 가속 대신 짧은 보상형으로 해서 난이도 곡선을 해치지 않게 함 |
| 자석 | 6s 동안 앞 9m 안 젤리·멸치를 레인·높이 무관하게 수집 | 자유 조향에서 젤리 줄을 놓치기 쉬움 |
| 프로펠러 모자 | 4s 동안 높이 1.1m 비행, 균열 무시 | 아치까지 무시하면 무적이 되어 긴장감이 사라짐 → 아치는 유지 |
| 등장 | 4~7패턴마다 무작위 1종, 뒤에 3레인 젤리 6줄 | 고정 간격은 예측 가능해 지루함 |
| 난이도 | 판마다 계수 0.7~1.3(시드 고정), 간격 ÷계수, 어려운 패턴 확률 10%+구역당 6%(최대 60%) | 구역별 고정 해금(GDD §6)은 매 판이 같아서 "랜덤" 요청과 맞지 않음. 완전 무작위는 첫 구간이 너무 어려워질 수 있어 거리에 따른 가중을 남김 |

GDD와 다른 규칙이라 `docs/tasks.md` 메모에 제안으로 남겼다. 코어는 `Track.cs`(스포너)와 `GameWorld.cs`(타이머·판정)에 있고 테스트로 확인했다.

## 4. 사운드 (`docs/sound-guide.md`를 Unity로)

| 가이드 항목 | Unity 구현 |
| :--- | :--- |
| SFX 11종 코드 합성 | `SfxSynth`: 표의 주파수·길이 그대로. `AudioClip.Create`로 시작할 때 한 번 만든다. |
| 젤리 펜타토닉 상승 | C5 D5 E5 G5 A5 C6 루프, 0.8초 안 먹으면 C5로 리셋. |
| 드롭인 파일 우선 | `Assets/PenguinDash/Resources/Audio/SFX/<sfx_id>.wav`가 있으면 그 파일을 재생한다. 젤리 파일은 C5로 녹음했다고 보고 음높이를 올려 음계를 낸다. |
| BGM 루프 + 0.35초 크로스페이드 | `Resources/Audio/BGM/bgm_penguin_main`, `bgm_penguin_fever`. AudioSource 2개를 번갈아 쓴다. 피버(M2)가 생기면 `PlayBgm(BgmTrack.Fever)`. |
| 파일 없으면 무음 | 지원한다. 단 지금은 파일이 없어서, 임시 합성 루프(132/152BPM)를 대신 튼다. `SoundManager.SynthBgmFallback = false`로 가이드 원칙(무음)으로 돌린다. |
| BGM / SFX / 햅틱 개별 ON·OFF | 타이틀 버튼 3개, PlayerPrefs 저장. |
| 백그라운드에서 BGM 정지·복귀 시 재개 | `OnApplicationPause`. |
| Ambient + 무음 스위치 존중 | 아래 §4.1. |

포맷 차이: Unity는 `.m4a`와 `.caf`를 가져오지 못한다. BGM은 `.ogg`(또는 `.mp3`·`.wav`), SFX는 `.wav`로 넣는다. iOS 빌드 때 Unity가 다시 압축한다. 가이드 §1.3의 포맷 표는 SpriteKit 버전 기준이다.

### 4.1 무음 스위치 존중 (iOS)

두 겹으로 처리했다.

1. Player Settings: `Mute Other Audio Sources` 끔, `Prepare iOS for Recording` 끔. 녹음 준비가 켜져 있으면 세션이 PlayAndRecord가 되어 무음 스위치를 무시한다. 메뉴 **Tools > Penguin Dash > 2. iOS 권장 설정 적용**으로 바꾼다(사용자가 직접 누름).
2. 네이티브 `PD_SetAmbientAudioSession()`: `AVAudioSessionCategoryAmbient` + `MixWithOthers`로 설정한다. 앱 시작과 백그라운드 복귀 때 다시 부른다(전화·알람 뒤 Unity가 세션을 바꿔 둘 수 있어서).

실기기 확인(미확인): 무음 스위치를 켜면 게임 소리가 꺼지는지, Apple Music을 틀어 둔 채 게임을 켜도 음악이 이어지는지.

## 5. 설치와 첫 실행 (사용자 작업)

| 할 일 | 방법 | 확인 |
| :--- | :--- | :--- |
| 1. Unity Hub 설치 | https://unity.com/download 에서 Unity Hub 다운로드·설치 | Hub가 열림 |
| 2. Unity 계정 로그인, Personal 라이선스 | Hub에서 Sign in → 라이선스 추가(Personal, 무료) | Hub 왼쪽 아래 계정 표시 |
| 3. Unity 6 LTS 설치 | Hub > Installs > Install Editor > 최신 Unity 6 LTS(2026-12 기준 6.7 LTS) 선택, 모듈에서 **iOS Build Support** 체크 | Installs 목록에 iOS 아이콘 |
| 4. 프로젝트 만들기 | Hub > New project > **Universal 3D** 템플릿, 이름 `PenguinDash3D`, 위치 `/Users/allnewjh/game-project/unity` | 에디터가 열림 |
| 5. 소스 넣기 | 아래 명령 (또는 Claude에게 "프로젝트 만들었어"라고 알려 주면 대신 옮김) | Project 창에 `Assets/PenguinDash` |
| 6. 씬 만들고 실행 | 메뉴 Tools > Penguin Dash > 1. 씬 만들기 → Play | 게임 화면, 방향키·Space로 조작 |
| 7. iOS 설정 | Tools > Penguin Dash > 2. iOS 권장 설정 적용 | Player Settings 세로 고정 |
| 8. 아이폰 빌드 | File > Build Profiles > iOS > Build → 생성된 Xcode 프로젝트를 Xcode로 열어 기존처럼 무료 Apple ID로 서명·설치 | 폰에서 실행 |

5번 명령:

```bash
mv /Users/allnewjh/game-project/unity/staging/PenguinDash /Users/allnewjh/game-project/unity/PenguinDash3D/Assets/PenguinDash
```

`.gitignore`에 넣을 줄 (사용자가 추가):

```text
unity/PenguinDash3D/[Ll]ibrary/
unity/PenguinDash3D/[Tt]emp/
unity/PenguinDash3D/[Oo]bj/
unity/PenguinDash3D/[Bb]uild*/
unity/PenguinDash3D/[Ll]ogs/
unity/PenguinDash3D/[Uu]ser[Ss]ettings/
unity/PenguinDash3D/*.csproj
unity/PenguinDash3D/*.sln
unity/tests/**/bin/
unity/tests/**/obj/
```

## 6. 검증 상태

- Core 단위 테스트: `dotnet test` (일회용 컨테이너 `mcr.microsoft.com/dotnet/sdk:8.0`) → 22개 통과 (2026-12-18, 아이템·랜덤 난이도 포함).
  ```bash
  docker run --rm -v /Users/allnewjh/game-project/penguin-dash:/w -w /w/tests/PenguinDash.Core.Tests mcr.microsoft.com/dotnet/sdk:8.0 dotnet test
  ```
- Runtime·Editor: Unity 6000.7.1f1에서 컴파일 확인. iOS 빌드 → Xcode → iPhone 16e 설치·실행 확인.
- 한글 글꼴: iOS·macOS의 Apple SD Gothic Neo를 OS 글꼴로 불러온다(미확인).

## 7. 다음 단계

- U1: Unity에서 컴파일·실행 확인, 실기기 조작감 튜닝(스프링 시간, 드래그 감도).
- U2: GDD M2(피버·체크포인트·물개)를 Unity에 구현. 아이템 3종은 먼저 들어감(3-1). 이후 마일스톤은 Unity 기준으로 진행.
- 앱 아이콘: 프로젝트 채팅의 아이콘 세트(Unity용 PNG)를 Player Settings > Icon에 연결.
