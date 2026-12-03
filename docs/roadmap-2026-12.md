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

### 7. 11/03 설계 가이드의 나머지 (필살기 외)
같은 가이드 4장(구조), 12장(Stage 연결), 13장(옮길 곳 대응표)에서 아직 안 한 것.

| 묶음 | 내용 | 가이드 | 지금 |
|---|---|---|---|
| `CharacterPresentation` | 애니메이션·오디오·파티클·머티리얼을 `GameCharacter`에서 떼어낸 표현 담당. 연출 중 unscaled 시간 설정 저장·복원 | 4장 캐릭터 측 | `Character_Animation`만 따로 있음 |
| 효과(버프·디버프) 수명 | `frame_handelr` 하나에 섞인 버프 시간, 발광 복원, 타깃 확인을 각자 담당으로 | 13장 | 그대로 |
| 생성·풀 수명 | 생성 경로 하나가 순서를 정함 (풀 → 데이터·팀 설정 → 초기화 → UI·Roster 등록 → 활성화). observer·체력바 연결은 한 번 연결, 반환 때 해제. 사망은 "Roster에서 빠짐"과 "풀 반환"을 나눔 | 12장 | `spawn_point`·`Stage`·`OnEnable`에 흩어져 있음 |
| `CharacterSpawner` / `BattleHud` | 생성·풀, 체력바·아이콘·데미지 숫자 | 4장 스테이지 측 | STEP 4 C단과 같음 |
| `BattleResultProcessor` | `StageClear` 안의 보상·성장·해금·저장을 전투 종료와 분리 | 4장, 13장 | `Stage`에 있음 |
| 세션 종료 입구 | 다시 하기·나가기·결과를 한 번만 처리. 늦게 도착한 저장 응답이 새 전투를 바꾸지 않게 세션 번호 사용 | 12장 | STEP 4 B단에서 일부 |
| 지형·디버그 도구 분리 | `TerrainGenerate`, 개발용 전멸·회복 명령 | 4장 | `Stage`에 있음 |

순서는 가이드 14장 기준: (STEP 3) → `BattleTime` → 필살기 → 표현·효과 → 스테이지 쪽 생성·HUD·결과.

### UnityFighter 종료 기준 (12/4 결정)
- **2부 범위:** STEP 3 + `BattleTime` + 필살기 구조 + UI·전투 연출 보강 + 표현·효과 분리까지. 여기까지 하면 끝냄
- 그 밖의 스테이지 쪽 분리(결과 처리, 지형·디버그 도구 등)와 아래 8번은 하지 않고, 면접에서 "다음 단계"로 설명
- **하지 않는 것:** 가챠, 출시용 리소스·콘텐츠 추가. 그 이상은 포트폴리오가 아니라 출시용 개발이라 시간 대비 얻는 게 적음
- 다음은 다른 프로젝트 (지원 결과·면접 반응을 보고 주제 결정. 후보: 대량 유닛 성능 최적화, 실시간 동기화 멀티플레이)

### 8. 그 밖 후보 (작은 것부터, 위 결정으로 보류)
| 후보 | 비고 |
|---|---|
| UI 매 프레임 할당 7곳 | 목록: `todo-2026-11-30.md` 맨 아래. 일부는 STEP 4 이벤트로 해결됨 |
| 오프라인 스태미나 계산 연결 | `GameManager.calculatebydate`가 아무 데서도 안 불림 |
| `UserAccountData`에서 인벤토리 떼어내기 | 데이터 클래스 책임 나누기 |
| STEP 4 C단 | 1부에서 못 했으면 |
| DB 연결 풀(A2), 재화 32비트(A4) | |
