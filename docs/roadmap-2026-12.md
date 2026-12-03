# 12월 로드맵 (12/4 정리)

> 🎯 = 본인, 🤖 = Claude. [`todo-2026-11-30.md`](./todo-2026-11-30.md)를 대신함 (그 문서의 UI 할당 목록은 아래 2부에서 그대로 사용).

## 지금 상태 (12/4)
- 끝남: STEP 0, STEP 1, STEP 2 (게임 연결까지, 커밋 `805ffed5`). Core 테스트 23/23, GameCharacter 통합 테스트 13/13
- 정리 끝남: 서버·테스트 프로젝트 파일 추적, .NET 10, `DevLog`/`BattleLog`, Legacy·`Priority/` 삭제
- **Unity에서 아직 안 돌려 봄** (STEP 1·2 연결 후 첫 Play가 남음)

---

## 1부: 지원까지

### 0. Play 확인 + 측정 (STEP 4 전에, 문제의 원인을 STEP 2/4로 나눠 보기 위해)
- [ ] 🎯 [`step2-guide.md` 9단계](./step2-guide.md) 체크리스트 + Console 오류·missing script, 미션 별, `GotoState` 경고
- [ ] 🎯 측정 label=`struct-target` 3회 → 🤖 `tools/measure/compare.py baseline struct-target`

### 1. STEP 4 스테이지 분리 ([`step4-guide.md`](./step4-guide.md))
- [ ] 🎯 A단 `BattleFlow` (테스트 8개 준비됨) → `Stage` 연결 → HUD 이벤트
- [ ] 🎯 B단 `BattleSetup` + `Stage.Begin(setup)` 입구 하나로
- [ ] ✂ C단 (생성·HUD 분리): 시간 남을 때만
- 같이 해결되는 버그: 시간 초과가 승리로 처리됨, 웨이브에 적 한 종류만 나옴, "다시 하기" 지형

### 2. PvP 클라이언트 (영상에 넣을 경우)
- [ ] 🎯 방어 덱 저장 UI, 상대 찾기 → `BattleSetup` → `Begin()`, 결과 보고 (서버·패킷은 완료, 왕복 테스트 8/8)
- 영상에서 빼기로 하면 2부로 옮김

### 3. 보기 좋게 (리소스)
- [ ] 🎯 리소스 넣기 (UI·이펙트·배경 등)
- [ ] 🤖 리소스 넣은 뒤 컴파일·Addressables 경로 확인, missing reference 검사

### 4. STEP 5 마무리
- [ ] 🎯 최종 측정 label=`final` → 🤖 README 측정표·구조도·버그 표 갱신
- [ ] 🎯 영상 촬영 ([`submission/video-plan.md`](./submission/video-plan.md))
- [ ] 🎯 README 검토 → 푸시 → 공고 지원

### — 여기서 한 번 끊고 정리 —
- 🤖 작업 기록·README·태그(`submission-v1` 같은) 정리, 남은 후보 다시 우선순위 매기기

---

## 2부: 지원 후 이어서 (리팩토링 기획의 나머지)

### 5. STEP 3 `CharacterCombatState` ([`redesign-guide.md`](./redesign-guide.md) STEP 3)
- 체력·공격력·스턴·**필살기 게이지**를 `GameCharacter`에서 떼어냄. 테스트 5개 준비됨 (`-- Combat`)
- 필살기 작업의 전제: 게이지를 이 클래스 하나만 가짐

### 6. 필살기 구조 (11/03 설계 가이드 5~11장)
원본: `D:\GIthub\authorship-audit-2026-11-03\캐릭터-스테이지-책임분리-설계가이드.md`
- `UltimateDirector` (스테이지에 하나): 요청 받기, 게이지 소비 승인, 연출 순서 큐
- `UltimatePresentation`: 한 캐릭터의 사전 연출
- `BattleTime`: 전투 시간 정지의 단일 소유자 (필살기 연출, 메뉴 Pause, 튜토리얼이 같이 씀)
- 전제: STEP 3 (게이지 소유), STEP 4 (`BattleFlow`가 시간을 받음)
- 🤖 시작할 때 지금 코드 기준으로 가이드를 다시 짜고 테스트 준비

### 7. 그 밖 후보 (작은 것부터)
| 후보 | 비고 |
|---|---|
| UI 매 프레임 할당 7곳 | 목록: `todo-2026-11-30.md` 맨 아래. 일부는 STEP 4 이벤트로 해결됨 |
| 오프라인 스태미나 계산 연결 | `GameManager.calculatebydate`가 아무 데서도 안 불림 |
| `UserAccountData`에서 인벤토리 떼어내기 | 데이터 클래스 책임 나누기 |
| STEP 4 C단 | 1부에서 못 했으면 |
| DB 연결 풀(A2), 재화 32비트(A4) | |
