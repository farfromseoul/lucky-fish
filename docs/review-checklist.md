# 코드·기획 검수 체크리스트 (Codex / ChatGPT `/review`용)

리뷰 완료 시 결과를 `reviews/YYYY-MM-DD-<task-id>.md`에 기록하고, 상태 태그(`[APPROVED]` 또는 `[CHANGES-REQUESTED]`)를 명시합니다.

## 1. 기획 정합성 (GDD Alignment)
- [ ] 구현된 조작, 속도 곡선, 점수/재화, 쿨타임/지속시간 수치가 해당 GDD(`<game>/docs/gdd-*.md`, Deep Cast는 GitHub 이슈)와 일치하는가?
- [ ] GDD에 없는 임의 변경이 있다면 `docs/tasks.md` 메모에 사유가 기록되어 있는가?
- [ ] 1판 플레이 사이클과 게임오버 → 1초 리트라이 흐름이 끊김 없이 연결되는가?

## 2. 아키텍처 & 테스트 (Pure C# Core)
- [ ] 핵심 도메인 로직(원근 투영, 충돌 수학, 피버/콤보, 확률/텐션, 세이브 인코딩)이 `UnityEngine`과 분리되어 있는가(Core asmdef `noEngineReferences`)?
- [ ] 경계값(0m, 500m 기지 전환, 피버 동시 충돌, 하트 0, 코인 부족, 세이브 데이터 손상 등) 단위 테스트가 포함되어 있는가?

## 3. Unity iOS 성능 & 안정성
- [ ] `Update()`/`LateUpdate()` 프레임 루프 내에서 매 프레임 `Instantiate`·`GetComponent`·LINQ·문자열 포매팅 등 불필요한 GC 할당이 없는가(오브젝트 풀 사용)?
- [ ] 씬 재시작(리트라이) 시 타이머, 액션, 노티피케이션 옵저버가 정상 해제되어 메모리 누수가 없는가?
- [ ] 햅틱 네이티브 플러그인이 에디터·미지원 기기에서 안전하게 폴백하고, 백그라운드 전환(`OnApplicationPause`) 시 크래시 없이 처리되는가?
- [ ] 세로 화면(Portrait)에서 Dynamic Island 및 하단 Home Indicator Safe Area가 HUD/터치 영역과 겹치지 않는가?

## 4. 보안 & 저장소 위생
- [ ] 인증서(`.p12`, `.mobileprovision`), API 키, 개인 경로, 빌드 산출물(`Library/`, `Builds/`, `DerivedData/`, `.ipa`)이 커밋에 포함되지 않았는가? 바이너리 애셋은 Git LFS로, `Assets/`의 `.meta`는 빠짐없이 커밋되었는가?
- [ ] 브랜치 네이밍 및 커밋 단위가 `AGENTS.md` 규칙을 준수하는가?
