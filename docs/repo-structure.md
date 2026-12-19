# 저장소 구조 — 게임별 Unity 프로젝트 모노레포 (v0.1)

- 작성: 2026-12-19 · Claude Code
- 상태: 적용 중 (파일 이동은 Unity 에디터를 닫은 뒤, 커밋·push는 사용자 확인 후)
- 관련: `AGENTS.md`, `CLAUDE.md`, `penguin-dash/docs/unity-migration.md`, GitHub 에픽 #2 (Deep Cast)

## 1. 결정

두 게임 모두 **Unity 6 (6000.7.1f1) + URP** 로 만든다. 저장소는 당분간 하나(`farfromseoul/lucky-fish`)로 두고, 게임마다 최상위 폴더 하나를 갖는다. 그 폴더 안에 Unity 프로젝트, Unity 밖 코어 테스트, 게임 전용 문서가 모두 들어간다.

```text
lucky-fish/
├── AGENTS.md · CLAUDE.md · README.md
├── .gitignore                 # 공통 (macOS, 비밀 파일, IDE, dotnet, Xcode)
├── .gitattributes             # 줄바꿈 + Unity YAML 병합 + Git LFS
├── docs/                      # 두 게임 공용 문서
│   ├── gdd.md                 # 라인업 인덱스 + 공통 설계 원칙
│   ├── repo-structure.md      # 이 문서
│   ├── sound-guide.md         # 사운드 기준 (두 게임 공용)
│   ├── review-checklist.md
│   └── tasks.md               # 태스크 보드 (Deep Cast는 GitHub 이슈 #2~#17이 기준)
├── reviews/
├── penguin-dash/              # 1호작
│   ├── README.md
│   ├── PenguinDash3D/         # ★ Unity 프로젝트 루트 (Assets · Packages · ProjectSettings · .gitignore)
│   ├── tests/PenguinDash.Core.Tests/   # dotnet + xunit, Unity 없이 Core 시험
│   ├── docs/                  # gdd-01-penguin-runner.md, unity-migration.md, concept/
│   └── spritekit/             # 보관용 SpriteKit 버전 (M0~M1), 더 개발하지 않음
│       ├── Package.swift
│       ├── src/PenguinDash/   # Xcode 프로젝트 + PenguinDashCore
│       └── tests/PenguinDashCoreTests/
└── deep-cast/                 # 2호작
    ├── README.md
    ├── DeepCast/              # ★ Unity 프로젝트 루트 (사용자가 Unity Hub로 생성)
    ├── tests/                 # DC-01에서 Core 테스트 추가
    └── docs/                  # gdd-02-deep-fishing.md
```

### 왜 이렇게

- **게임 폴더 = 나중의 저장소 하나.** 게임에 필요한 것이 전부 한 폴더에 있으므로, 분리할 때 `git filter-repo --subdirectory-filter penguin-dash`처럼 폴더 하나만 떼어 내면 히스토리까지 따라간다(미확인, 분리 시 검증).
- **Unity 프로젝트 이름 폴더(`PenguinDash3D`, `DeepCast`)를 한 단계 더 둔다.** Unity Hub는 프로젝트를 폴더 이름으로 보여 주므로 둘 다 `unity/`이면 헷갈린다. 또 Unity 프로젝트 루트 옆에 `tests/`·`docs/`를 두려면 한 단계가 필요하다.
- **Unity 무시 목록은 Unity 프로젝트 루트에 따로 둔다.** github/gitignore의 Unity 목록은 `/Library/`처럼 프로젝트 루트 기준으로 쓰여 있다. 프로젝트 안에 두면 그대로 쓸 수 있고, 저장소를 나눌 때도 그대로 따라간다. 루트 `.gitignore`에는 게임과 무관한 것만 둔다.
- **기존 `unity/` 폴더는 이름만 바뀐다.** `unity/PenguinDash3D` → `penguin-dash/PenguinDash3D`, `unity/tests` → `penguin-dash/tests`. 두 폴더의 상대 위치가 같아서 테스트 csproj의 `../../PenguinDash3D/...` 경로를 고칠 필요가 없다.
- **SpriteKit 버전은 `spritekit/` 아래에 같은 모양으로 옮긴다.** `Package.swift`의 `src/...`, `tests/...` 경로와 Xcode의 로컬 패키지 참조(`relativePath = ../..`)가 그대로 맞아서 빌드 설정을 건드리지 않는다.

### 버린 대안

| 대안 | 버린 이유 |
| :--- | :--- |
| 지금 바로 게임별 저장소 2개 | 사용자 결정으로 나중에. 공용 문서·에이전트 규칙을 한곳에서 고치는 편이 아직은 쉽다. |
| `unity/PenguinDash3D` + `unity/DeepCast` (엔진 기준 묶음) | 게임별로 떼어 내기 어렵고, 테스트·문서가 게임과 떨어진다. |
| `games/penguin-dash/` 처럼 한 단계 더 | 게임이 두 개뿐이라 경로만 길어진다. 늘어나면 그때 묶는다. |
| 루트 `.gitignore` 하나에 `[Ll]ibrary/` 같은 비고정 패턴 | `Assets/` 안의 `Build`·`Library` 이름 폴더까지 무시될 수 있다. |
| SpriteKit 버전 삭제 | 사용자가 유지하기로 함(2026-12-17). 히스토리 보존용으로만 둔다. |

## 2. Git LFS

- `.gitattributes`에서 이미지(png·psd…), 오디오(wav·mp3·ogg…), 3D 모델(fbx·blend·glb…), 영상, 폰트, 네이티브 바이너리(a·dylib·dll)를 LFS로 보낸다.
- Unity 직렬화 파일(`.unity`, `.prefab`, `.asset`, `.mat` 등)은 텍스트(Force Text)로 두고 LFS에 넣지 않는다. 대신 `merge=unityyamlmerge`를 걸어 두었다. 드라이버를 등록하지 않으면 Git 기본 병합으로 동작한다.
- GitHub 무료 LFS는 저장 용량·전송량 한도가 있다(미확인, 수치는 GitHub 요금 문서에서 확인).

## 3. 적용 절차 (사용자 실행)

1. **할 일**: Unity 에디터를 닫는다(PenguinDash3D를 연 채로 폴더를 옮기면 에디터가 깨진다).
   **확인**: `pgrep -fl "Unity.app/Contents/MacOS/Unity"` 결과가 비어 있다.
2. **할 일**: Git LFS 설치.
   **명령**: `brew install git-lfs` → `git lfs install`
   **확인**: `git lfs version`이 버전을 출력한다. `git lfs install`은 `~/.gitconfig`에 LFS 필터를 등록한다.
3. **할 일**: 폴더 이동(Claude가 `mv`로 실행). 이동은 되돌릴 수 있고 지우는 파일은 없다.
4. **할 일**: Unity Hub에서 Penguin Dash 프로젝트를 다시 연결한다.
   **명령**: Hub > Projects > 기존 `PenguinDash3D` 항목 제거(목록에서만 빠짐, 파일 유지) → Add > Add project from disk → `penguin-dash/PenguinDash3D`
   **확인**: 에디터가 열리고 Console에 컴파일 오류가 없다. 처음 열 때 Library를 다시 읽느라 오래 걸릴 수 있다.
5. **할 일**: Deep Cast Unity 프로젝트 생성.
   **명령**: Hub > New project > Universal 3D, Editor 6000.7.1f1, Project name `DeepCast`, Location `…/game-project/deep-cast`
   **확인**: `deep-cast/DeepCast/ProjectSettings/ProjectVersion.txt`가 생긴다. 이후 Claude가 `.gitignore`를 넣고 iOS·세로 화면 설정과 Core 폴더(DC-01)를 이어서 만든다.
6. **할 일**: 커밋 전 검사.
   **명령**: `git status --short` 와 `git lfs status`
   **확인**: `Library/`, `Builds/`, `Temp/`, `*.csproj`(Unity 생성분)가 목록에 없고, png·wav는 LFS 대상으로 표시된다.

## 4. 이동 대응표

| 이전 | 이후 |
| :--- | :--- |
| `unity/PenguinDash3D/` | `penguin-dash/PenguinDash3D/` |
| `unity/tests/` | `penguin-dash/tests/` |
| `src/PenguinDash/` | `penguin-dash/spritekit/src/PenguinDash/` |
| `tests/PenguinDashCoreTests/` | `penguin-dash/spritekit/tests/PenguinDashCoreTests/` |
| `Package.swift` | `penguin-dash/spritekit/Package.swift` |
| `docs/gdd-01-penguin-runner.md` | `penguin-dash/docs/gdd-01-penguin-runner.md` |
| `docs/unity-migration.md` | `penguin-dash/docs/unity-migration.md` |
| `p1.png`, `p2.png` (콘셉트 아트) | `penguin-dash/docs/concept/` |
| `docs/gdd-02-deep-fishing.md` | `deep-cast/docs/gdd-02-deep-fishing.md` |

루트의 `.build/`, `.swiftpm/`은 SwiftPM 빌드 캐시라 옮기지 않는다(무시 대상). 지워도 되지만 지우는 것은 사용자 확인 후.
