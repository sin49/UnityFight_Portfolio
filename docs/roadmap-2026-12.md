# 12월 로드맵 (12/5 갱신: 미뤄 둔 것까지 전부 끝냄)

> 🎯 = 본인, 🤖 = Claude. [`todo-2026-11-30.md`](./todo-2026-11-30.md)를 대신함.
>
> **12/5 결정:** 크니브 지원이 있어서 UnityFighter를 **빡세게 한 번에 끝냄.** 예전에 "나중에", "다음 단계로 설명"이라고 미뤄 둔 것까지 전부 하고, 그다음 최종 측정·영상·지원. 끝나면 새 Unity 게임.
> 빼는 것은 두 가지뿐: 가챠, 출시용 콘텐츠 추가 (포트폴리오에서 얻는 게 적음).
> 순서는 11/03 설계 가이드 14장 기준 (캐릭터 상태 → 시간 → 필살기 → 표현 → 스테이지 쪽 분리).

## 지금 상태 (12/5)
- 끝남: STEP 0, 1, 2 (게임 연결까지), STEP 4 A-1 `BattleFlow` (`3b0b5237`). Core 테스트 31/31, GameCharacter 통합 테스트 13/13
- 정리 끝남: 서버·테스트 프로젝트 파일 추적, .NET 10, `DevLog`/`BattleLog`, Legacy·`Priority/` 삭제
- Unity Play 확인은 대충 함 (12/4). `struct-target` 측정은 아직 없음

---

## 순서

### 1. 측정 `struct-target` (Stage를 바꾸기 전에)
- [x] 🎯 3회 → 🤖 `tools/measure/compare.py baseline struct-target` (12/5, `worklog.md`)

### 2. STEP 4 A·B ([`step4-guide.md`](./step4-guide.md))
- [x] A-1 `BattleFlow`
- [x] 🎯 A-2 `Stage`가 `BattleFlow`로 → A-3 HUD 이벤트 (`LeftTimeText`)
- [x] 🎯 B단 `BattleSetup` + `Stage.Begin(setup)` 입구 하나로 (12/7 커밋, **Play 확인은 나중에 한꺼번에**)
  - 같이 함: PvP 로딩 `LoadPvP`/`loadingPvPsceneAsync`, 스테이지·PvP 공통 로딩 `LoadBattleCharacters`
- 같이 해결되는 버그: 시간 초과가 승리, 웨이브에 적 한 종류, "다시 하기" 지형

### 2-1. 적 변종·보스 (B단 바로 다음, [`step4-guide.md` B-5](./step4-guide.md))
- [x] 🤖 `EnemyVariant` 데이터(색·크기·체력/공격 배율·보스), 스테이지 에디터 칸, 예시 `Main0-1` (일반·빨간 정예·보라 보스)
- [x] 🎯 B-5-1 `BattleSetup.Variants`, B-5-2 풀 재사용 기준을 id → 적 번호로 (12/8 `6bb22d33`)
- [ ] 🎯 B-5-3 `ApplyVariant` → B-5-4 상단 보스 HP 바 → B-5-5 보스 등장 연출 → B-5-6 확인 (B단 Play 확인도 같이)
- 방식 결정 (12/5): 새 캐릭터 id 대신 데이터 변종(팔레트 스왑). 보스만 크기·HP 바·등장 연출로 강화

### 3. PvP 클라이언트
- [ ] 🎯 방어 덱 저장 UI, 상대 찾기 → `BattleSetup` → `Begin()`, 결과 보고 (서버·패킷은 완료, 왕복 테스트 8/8)

### 4. STEP 3 `CharacterCombatState`
- [ ] 🤖 지금 코드 기준 가이드 → 🎯 구현 (테스트 5개 준비됨, `-- Combat`)
- 체력·공격력·스턴·**필살기 게이지**를 `GameCharacter`에서 떼어냄

### 5. `BattleTime` + 필살기 구조 (11/03 가이드 5~11장)
원본: `D:\GIthub\authorship-audit-2026-11-03\캐릭터-스테이지-책임분리-설계가이드.md`
- [ ] 🤖 지금 코드 기준 가이드·테스트 → 🎯 구현
- `BattleTime`: 전투 시간 정지의 단일 소유자 (필살기 연출, 메뉴 Pause, 튜토리얼)
- `UltimateDirector`: 요청 받기, 게이지 소비 승인, 연출 순서 큐
- `UltimatePresentation`: 한 캐릭터의 사전 연출
- 남은 정책 (가이드 16장): A를 몇 틱 먼저 진행할지, 연출 중 메뉴 Pause, 행동 불가인 맨 앞 요청을 기다릴지

### 6. 캐릭터 표현·효과 분리 + UI·전투 연출 보강
- [ ] 🎯 `CharacterPresentation`: 애니메이션·오디오·파티클·머티리얼을 `GameCharacter`에서 떼어냄
- [ ] 🎯 버프·디버프 수명: `frame_handelr`에 섞인 버프 시간·발광 복원·타깃 확인을 나눔
- [ ] 🎯 UI·전투 연출 보강

### 7. 스테이지 쪽 분리 (11/03 가이드 4·12·13장)
- [ ] 🎯 `CharacterSpawner` / `BattleHud` (STEP 4 C단): 생성·풀, 체력바·아이콘·데미지 숫자
- [ ] 🎯 생성·풀 수명: 생성 경로 하나 (풀 → 데이터·팀 → 초기화 → UI·Roster 등록 → 활성화), observer·체력바는 한 번 연결·반환 때 해제, 사망은 "Roster에서 빠짐"과 "풀 반환"을 나눔
- [ ] 🎯 `BattleResultProcessor`: `StageClear`의 보상·성장·해금·저장을 전투 종료와 분리
- [ ] 🎯 세션 종료 입구: 다시 하기·나가기·결과를 한 번만, 늦게 온 저장 응답은 세션 번호로 무시
- [ ] 🎯 지형(`TerrainGenerate`)·디버그 도구 분리
- [ ] 🤖 테스트 씬 `BattleTestBootstrap`

### 8. 작은 것들
- [ ] 🎯 UI 매 프레임 할당 (`todo-2026-11-30.md` 맨 아래 7곳 중 2~7에서 안 없어진 것)
- [ ] 오프라인 스태미나 계산 연결 (`GameManager.calculatebydate`가 아무 데서도 안 불림)
- [ ] `UserAccountData`에서 인벤토리 떼어내기
- [ ] 🎯 DB 연결 풀 (A2)
- [ ] 🎯 재화 32비트 (A4): DB·패킷·클라이언트를 같이 바꿈

### 9. 리소스 넣기
- [ ] 🎯 UI·이펙트·배경 등 → 🤖 컴파일·Addressables 경로·missing reference 검사

### 10. 마무리 → 지원
- [ ] 🎯 최종 측정 label=`final` (측정기는 기본 꺼짐: `Tools > Battle Metrics`에서 켜고 label 입력 → Play → `Main0-0` → 끝나면 끄기) → 🤖 README 측정표·구조도·버그 표·작업 기록
- [ ] 🎯 영상 촬영 ([`submission/video-plan.md`](./submission/video-plan.md))
- [ ] 🎯 README 검토 → 푸시 → 태그 → **크니브**, 기어세컨드 지원

### 끝 → 새 Unity 게임
