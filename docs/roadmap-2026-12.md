# 12월 로드맵 (12/5 갱신: 중간에 끊지 않고 한 번에 끝냄)

> 🎯 = 본인, 🤖 = Claude. [`todo-2026-11-30.md`](./todo-2026-11-30.md)를 대신함.
>
> **12/5 결정:** 크니브 지원이 있어서, UnityFighter는 "영상 먼저 찍고 나중에 이어서"가 아니라 **아래 범위를 전부 끝낸 뒤** 최종 측정·영상·지원을 한 번에 함. 그다음은 새 Unity 게임을 빠르게 만듦.

## 지금 상태 (12/5)
- 끝남: STEP 0, 1, 2 (게임 연결까지), STEP 4 A-1 `BattleFlow` (`3b0b5237`). Core 테스트 31/31, GameCharacter 통합 테스트 13/13
- 정리 끝남: 서버·테스트 프로젝트 파일 추적, .NET 10, `DevLog`/`BattleLog`, Legacy·`Priority/` 삭제
- Unity Play 확인은 대충 함 (12/4). `struct-target` 측정은 아직 없음

---

## 순서 (위에서부터, 중간에 끊지 않음)

### 1. 측정 `struct-target` (Stage를 바꾸기 전에, 짧게)
- [ ] 🎯 3회 → 🤖 `tools/measure/compare.py baseline struct-target`
- STEP 2 효과를 따로 보여 주려면 지금이 마지막 기회. 건너뛰면 `final` 하나로 기준선과 비교

### 2. STEP 4 스테이지 분리 ([`step4-guide.md`](./step4-guide.md))
- [x] A-1 `BattleFlow`
- [ ] 🎯 A-2 `Stage`가 `BattleFlow`로 → A-3 HUD 이벤트 (`LeftTimeText`, `LeftRoundText`)
- [ ] 🎯 B단 `BattleSetup` + `Stage.Begin(setup)` 입구 하나로
- 같이 해결되는 버그: 시간 초과가 승리, 웨이브에 적 한 종류, "다시 하기" 지형

### 3. PvP 클라이언트
- [ ] 🎯 방어 덱 저장 UI, 상대 찾기 → `BattleSetup` → `Begin()`, 결과 보고 (서버·패킷은 완료, 왕복 테스트 8/8)

### 4. STEP 3 `CharacterCombatState` ([`redesign-guide.md`](./redesign-guide.md) STEP 3)
- [ ] 🤖 지금 코드 기준 가이드 → 🎯 구현 (테스트 5개 준비됨, `-- Combat`)
- 체력·공격력·스턴·**필살기 게이지**를 `GameCharacter`에서 떼어냄. 필살기 작업의 전제

### 5. 필살기 구조 + `BattleTime` (11/03 설계 가이드 5~11장)
원본: `D:\GIthub\authorship-audit-2026-11-03\캐릭터-스테이지-책임분리-설계가이드.md`
- [ ] 🤖 지금 코드 기준 가이드·테스트 준비 → 🎯 구현
- `BattleTime`: 전투 시간 정지의 단일 소유자 (필살기 연출, 메뉴 Pause, 튜토리얼)
- `UltimateDirector` (스테이지에 하나): 요청 받기, 게이지 소비 승인, 연출 순서 큐
- `UltimatePresentation`: 한 캐릭터의 사전 연출
- 남은 정책 (가이드 16장): A를 몇 틱 먼저 진행할지, 연출 중 메뉴 Pause, 행동 불가인 맨 앞 요청을 기다릴지

### 6. 표현·효과 분리 + UI·전투 연출 보강
- [ ] 🎯 `CharacterPresentation`: 애니메이션·오디오·파티클·머티리얼을 `GameCharacter`에서 떼어냄
- [ ] 🎯 버프·디버프 수명: `frame_handelr`에 섞인 버프 시간·발광 복원·타깃 확인을 나눔
- [ ] 🎯 UI·전투 연출 보강 (필살기 연출과 같이)

### 7. 리소스 넣기
- [ ] 🎯 UI·이펙트·배경 등
- [ ] 🤖 컴파일·Addressables 경로·missing reference 검사

### 8. STEP 5 마무리 → 지원
- [ ] 🎯 최종 측정 label=`final` → 🤖 README 측정표·구조도·버그 표·작업 기록 갱신
- [ ] 🎯 영상 촬영 ([`submission/video-plan.md`](./submission/video-plan.md))
- [ ] 🎯 README 검토 → 푸시 → 태그 → **크니브**, 기어세컨드 지원

### 끝 → 새 Unity 게임

---

## 하지 않는 것 (면접에서 "다음 단계"로 설명)
- 스테이지 쪽 추가 분리: `CharacterSpawner`/`BattleHud`(STEP 4 C단), 생성·풀 수명 정리, `BattleResultProcessor`, 세션 종료 입구 전체, 지형·디버그 도구 분리
- 가챠, 출시용 리소스·콘텐츠
- 작은 후보: UI 매 프레임 할당 7곳(`todo-2026-11-30.md` 맨 아래, 일부는 STEP 4 이벤트로 해결), 오프라인 스태미나 계산 연결, 인벤토리 분리, DB 연결 풀(A2), 재화 32비트(A4)
