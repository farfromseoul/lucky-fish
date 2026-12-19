# Deep Cast 구조 (2026-12-19, DC-01)

## 한 줄 요약
규칙은 `Core/`(순수 C#, Unity 없음), 보여 주기는 `Runtime/`, 에디터 메뉴는 `Editor/`. Runtime은 Core를 호출만 합니다.

## 흐름
입력(Input System 포인터) → `FishingSession`(1/120초 고정 스텝, 시드 난수) → `Events` 큐 → 소리·햅틱·연출 → 렌더(IMGUI HUD)

| 폴더 | 내용 |
| --- | --- |
| `Core/Data` | 어종 16종·낚시터 8곳(4곳 플레이 가능) 표. 서식은 서울시 한강·팔당호 어류 조사 기준 |
| `Core/` | `Casting`(링 판정), `Sonar`(물속 어군·입질 확률), `Bite`(예신·본신 타임라인), `Fight`(텐션·돌진·바늘털이·상어), `NetLanding`, `Catch`(크기·가격), `Profile`(도감·장비·세이브), `FishingSession`(상태 머신), `Config`(튜닝 값) |
| `Runtime/Art` | 셰이더 전역값(`Atmosphere`), 풍경·반포대교, 낚싯대·찌·줄, 물고기 메시 생성, 물속 컷, 파티클 |
| `Runtime/UI` | `Ui`(Safe Area pt 단위 IMGUI), `Icons`(도감 그림 아틀라스·지도) |
| `Runtime/Audio`, `Feedback` | 합성 효과음(파일로 교체 가능), CoreHaptics 연속 진동 |
| `Editor/` | `Tools > Deep Cast` 1. 씬 만들기 2. iOS 설정 3. iOS 빌드. `Builds/dc_build_request` 파일로 열린 에디터에 빌드 요청 가능 |

## 결정과 버린 대안
- **하늘·물·안개를 자체 셰이더 전역값으로**: URP 조명·스카이박스 대신 `_DC*` 전역값 하나로 시간대를 바꿉니다. 시간대 전환이 값 몇 개로 끝나고, iOS 빌드에서 안개 셰이더 변형이 빠지는 문제(Penguin Dash에서 겪음)를 피합니다. 버린 대안: URP 기본 Lit + 스카이박스(시간대마다 재질·라이트 세팅이 늘어남).
- **반사는 거울 복제 + 투명 물**: 반사 카메라(렌더 2번)는 아이폰 발열·배터리 부담이 커서 뺐습니다.
- **어종 표를 ScriptableObject 대신 C# 표로**: Unity 없이 확률을 테스트하기 위해. 나중에 같은 필드의 ScriptableObject로 옮기기 쉽게 둡니다.
- **UI는 IMGUI**: 코드만으로 빠르게 만들기 위해. 화면이 늘면 UI Toolkit으로 옮길 후보.

## 확인 방법
- Core 테스트: `cd deep-cast && docker run --rm -v "$PWD":/src -w /src/tests/DeepCast.Core.Tests mcr.microsoft.com/dotnet/sdk:8.0 dotnet test`
- 에디터: Play (드래그 조준, 클릭 탭, Space 감기, A·D 기울이기)
- 아이폰: `Tools > Deep Cast > 3` → `Builds/iOS` Xcode 프로젝트 → 서명 팀 5MX986YND9로 빌드·설치
