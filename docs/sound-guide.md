# 사운드 설계 & 에셋 제작 가이드 (SFX · BGM)

이 문서는 **1호작 `Penguin Dash`** 와 **2호작 `Deep Cast`** 의 iOS(Unity) 사운드 구현 기준(Opus 참조용)과 외부 사운드 에셋(Suno · JSFXR 등) 제작·적용 규칙을 정의합니다.

---

## 1. iOS 네이티브 오디오 아키텍처 원칙 (`SoundManager`)

### 1.1 듀얼 레이어 전략 (무에셋 MVP → 파일 드롭인 교체)
- **효과음 (SFX)**:
  - **기본(MVP)**: 외부 오디오 파일 없이 `AVAudioEngine` + `AVAudioPlayerNode`로 파형(사인파·삼각파·필터드 노이즈)을 메모리 버퍼에 합성해 즉각 재생(지연 0에 가깝고 앱 용량 증가 없음).
  - **확장(드롭인 오버라이드)**: 지정 경로(`Audio/SFX/<id>.wav` 또는 `.caf`)에 실제 오디오 파일이 존재하면 코드 합성 대신 해당 파일을 자동 우선 재생하도록 설계.
- **배경음악 (BGM)**:
  - `AVAudioPlayer` 기반 `.m4a` (AAC) 무한 루프(`numberOfLoops = -1`) 재생.
  - 일반 BGM ↔ 피버/보스 BGM 전환 시 `0.35초` 크로스페이드(또는 볼륨 페이드) 지원.
  - BGM 파일이 아직 번들에 없을 때는 에러 없이 무음으로 안전하게 폴백.

### 1.2 iOS 오디오 세션 & UX 규칙
- `AVAudioSession.sharedInstance().setCategory(.ambient, options: [.mixWithOthers])` 사용:
  - 사용자의 무음 스위치(하드웨어 벨소리/무음 토글)를 존중하고, Apple Music·Spotify 등 백그라운드 음악을 강제 중단하지 않음.
- 설정 화면에서 **BGM ON/OFF**, **SFX ON/OFF**, **햅틱 ON/OFF** 개별 토글 제공 (Unity `PlayerPrefs` 저장).
- 앱 백그라운드 전환(`sceneWillResignActive`) 시 BGM 자동 일시정지, 복귀 시 재개.

### 1.3 번들 폴더 및 포맷 표준 (Unity, 2026-12-19 갱신)
```text
<game>/<UnityProject>/Assets/<Game>/Resources/Audio/
├── BGM/
│   ├── bgm_penguin_main.ogg      # 일반 주행 루프 (Unity Import: Vorbis 또는 AAC로 압축, Load Type Streaming)
│   └── bgm_penguin_fever.ogg     # 광속 피버 루프
└── SFX/                          # (선택) 코드 합성 대신 교체할 효과음
    └── sfx_*.wav                 # Load Type Decompress On Load (재생 지연 없음)
```
- Unity는 `.m4a`·`.caf`를 가져오지 못합니다. 원본은 BGM `.ogg`/`.mp3`, SFX `.wav`로 넣고, iOS용 압축 형식은 Unity Import Settings에서 정합니다.
- 오디오 파일은 Git LFS로 커밋됩니다(`.gitattributes`).
- 이전 SpriteKit 버전 경로(`penguin-dash/spritekit/src/PenguinDash/PenguinDash/Resources/Audio/`, `.m4a`/`.caf`)는 보관용입니다.

---

## 2. 1호작 《Penguin Dash》 사운드 명세

### 2.1 효과음 (SFX) 테이블 — `AVAudioEngine` 프로시저럴 기본 스펙

| 사운드 ID | 발생 이벤트 | 코드 합성 사운드 가이드 | 길이 | 연계 햅틱 |
| :--- | :--- | :--- | :--- | :--- |
| `sfx_lane_switch` | 좌/우 레인 이동 | 부드러운 사인파 짧은 스윕 (260Hz → 340Hz) | 0.06s | `.soft` |
| `sfx_jump` | 1단 점프 | 경쾌한 상승 스윕 (300Hz → 620Hz, 삼각파) | 0.12s | `.soft` |
| `sfx_double_jump` | 2단 점프 | 밝은 고음 2단 스윕 (480Hz → 960Hz) | 0.14s | `.light` |
| `sfx_slide` | 배치기 슬라이드 | 로우패스 필터 적용 화이트 노이즈 (눈 미끄러짐) | 0.22s | `.medium` |
| `sfx_jelly_collect` | 생선 젤리 섭취 | **펜타토닉 음계 상승** (C5→D5→E5→G5→A5→C6 루프, 0.8초 미섭취 시 C5 리셋) | 0.08s | `.light` |
| `sfx_gold_anchovy` | 황금 멸치(코인) | 밝은 2음 아르페지오 차임 (E6 → B6) | 0.15s | `.light` |
| `sfx_ice_star` | 얼음별(피버+) | 맑은 크리스탈 벨 (고주파 배음 사인파) | 0.18s | `.medium` |
| `sfx_hit` | 장애물 충돌 | 짧은 펀치 노이즈 + 급하강 저음 (180Hz → 60Hz) | 0.20s | `.error` |
| `sfx_fever_start` | 광속 피버 발동 | 상승 코드 스윕 (C5-E5-G5-C6 동시 아르페지오) | 0.45s | `.heavy` |
| `sfx_obstacle_smash` | 피버 중 장애물 파괴 | 경쾌한 얼음 파쇄 노이즈 + 펀치감 | 0.14s | `.heavy` |
| `sfx_checkpoint` | 500m 기지 돌파 | 밝은 3화음 성공 팡파르 (C5 → E5 → G5 → C6) | 0.60s | `.success` |

### 2.2 배경음악 (BGM) — Suno 제작 프롬프트

- **일반 주행 (`bgm_penguin_main.m4a`)** — *Instrumental 체크 필수*
  ```text
  Upbeat winter arcade game BGM, energetic chiptune synth-pop, bouncy bassline, sparkling xylophone and sleigh bells, playful penguin runner vibe, seamless loop, 132 BPM, instrumental
  ```
- **광속 피버 (`bgm_penguin_fever.m4a`)** — *Instrumental 체크 필수*
  ```text
  High-energy arcade fever mode game music, fast Eurobeat meets bright chiptune synth, euphoric melody, driving rhythm, invincible dash feeling, seamless loop, 152 BPM, instrumental
  ```

---

## 3. 2호작 《Deep Cast》 사운드 명세 (예정)

### 3.1 핵심 SFX
- `sfx_cast_perfect` / `sfx_cast_good`: 낚싯대 휘두르는 스우시 + PERFECT 시 맑은 성공 차임
- `sfx_splash`: 수면 입수 물보라 (밴드패스 노이즈)
- `sfx_ring_combo`: 하강 중 골든 링 통과 시 콤보별 피치 상승 벨
- `sfx_catch_pop`: 상승 싹쓸이 중 물고기 1마리 꿸 때마다 톡톡 터지는 버블 팝
- `sfx_boss_alert`: 대물 보스 출현 시 묵직한 저음 경고음
- `sfx_just_hook`: 보스전 저스트 챔질 성공 시 강렬한 타격음
- `sfx_new_record`: 도감 신기록 등록 팡파르

### 3.2 BGM Suno 프롬프트
- **바다 주행 (`bgm_fishing_ocean.m4a`)**:
  ```text
  Cheerful tropical ocean arcade game BGM, marimba and bright synth pluck, bouncy relaxed yet rhythmic beat, deep sea diving adventure vibe, 118 BPM, instrumental
  ```
- **대물 보스전 (`bgm_fishing_boss.m4a`)**:
  ```text
  Exciting arcade fishing boss battle music, fast percussion, dramatic brass stabs and synth bass, tense 15-second showdown energy, 148 BPM, instrumental
  ```

---

## 4. 외부 툴 & 라이선스 체크리스트
- **BGM**: **Suno** (`suno.com`) — *Instrumental* 활성화. 앱스토어 정식 출시·수익화 시 반드시 **유료 플랜에서 생성한 트랙**만 사용(무료 플랜은 비상업용).
- **SFX 보강(선택)**:
  - 레트로/아케이드: **JSFXR** / **ChipTone** (무료, CC0/상업 가능)
  - 실사/캐주얼(눈·얼음·물소리): **ElevenLabs Sound Effects** 또는 **Kenney.nl / Freesound (CC0 라이선스 필터)**
