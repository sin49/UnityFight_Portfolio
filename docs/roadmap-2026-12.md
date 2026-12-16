# 12월 로드맵 (12/8 갱신: 지원용 완성과 리팩토링 완주를 나눔)

> 🎯 = 본인, 🤖 = Claude. [`todo-2026-11-30.md`](./todo-2026-11-30.md)를 대신함.
>
> **12/8 결정:** 12/5에는 "미뤄 둔 것까지 전부 끝내고 지원"으로 정했지만, **지원용 완성**과 **리팩토링 완주**를 나눔.
> - 지원 전: 시연에 보이는 것 (변종·보스, PvP 한 판, 필살기 최소 연출, 리소스) + 측정·README·영상
> - 지원 후: 남은 구조 분리. README에는 "설계해 둔 다음 단계"로 쓰고, 한 것과 계획을 섞지 않음
> - 필살기·C단 분리는 **시연을 실제로 막는 부분만** 먼저 손봄. 전체 완료를 지원 조건으로 걸지 않음
> - 이유: 면접 이야깃거리(아래 "이미 한 것")는 충분하고, 지원 직전에 큰 분리를 반쯤 하다 멈추는 게 더 위험함
>
> 빼는 것: 가챠, 출시용 콘텐츠 추가. 끝나면 새 Unity 게임 (주사위 보스 러시).

## 이미 한 것 (면접 이야깃거리)
- STEP 0~2: `Battle/Core` 분리 (`CharacterActionController`, `CharacterRoster`, `TargetSelector`), Core 테스트 31개, 엔진 없이 진짜 `GameCharacter`를 돌리는 Probe 13개
- STEP 4 A: `BattleFlow` (웨이브·시간·승패), 시간 초과가 승리로 처리되던 버그
- STEP 4 B: `BattleSetup` + `Stage.Begin` 입구 하나, 웨이브에 적 한 종류만 나오던 `break` 버그, PvP 로딩 경로, 스테이지·PvP 공통 로딩
- B-5-1·2: 적 변종 데이터, 풀 재사용을 적 번호 기준으로 (풀 절반만 검사하던 버그와 할당 제거)
- 측정: baseline → struct-target 비교 (`tools/measure/compare.py`)
- PvP 서버·패킷 (왕복 테스트 8/8), 서버·테스트 .NET 10
- 정리: `DevLog`/`BattleLog`, 측정기 기본 끄기, 테스트용 전체 해금 스위치, Legacy·`Priority/`·옛 `Player1/` 필살기 클래스 삭제

---

## 지원 전

> **12/15 범위 결정:** 범위는 줄이지 않음. 이야깃거리가 안 되는 건 방식을 미리 정해 두고 빨리 넘김.
> - **제대로 할 것 (README·면접에서 이야기할 것)**
>   - PvP 한 판 전체 흐름: 덱 → 매칭 → 전투 → 결과 보고 → DB 전적. 타임아웃·연결 끊김 처리 포함
>   - 공유 프리팹 덮어쓰기 버그 수정
>   - 필살기를 `Time.timeScale` 없이 표현한 이유
>   - 최종 측정 수치
> - **정해 두고 빨리**
>   - PvP UI: 메뉴 버튼 2개와 전적 글자, 결과 화면은 LoseCanvas 복사. 랭킹·상대 목록은 만들지 않음 (여유 있으면 그때)
>   - `LeftRoundText`: 웨이브 바뀔 때만 갱신
>   - 영상 전 정리: 체크리스트만
>   - 영상: 보스 스테이지·PvP·필살기 장면 이어 붙이기
> - **풀 재사용 옵저버·체력바 중복:** 고침 (미루지 않음)
> - **튜토리얼:** 지금 제대로 동작하지 않음. 다시 만듦 (6-1)

### 1. 적 변종·보스 마무리 ([`step4-guide.md` B-5](./step4-guide.md))
- [x] 🤖 `EnemyVariant` 데이터, 스테이지 에디터 칸, 예시 `Main0-1`
- [x] 🎯 B-5-1 `BattleSetup.Variants`, B-5-2 풀 재사용 기준 (12/8 `6bb22d33`)
- [x] 🎯 B-5-3 `ApplyVariant` (12/13 `7e10fc6c`, Probe 17/17)
- [x] 🎯 B-5-4 상단 보스 HP 바 (`f35a7881`), B-5-5 경고 배너 + 바 차오르기 (`4bc7fcbd`)

### 2. Unity Play 확인 (한꺼번에)
- [x] `Main0-0` 정상 진행, `Main0-1` 정예·보스 색·크기, 보스 경고·상단 HP 바 (12/17, GPT 원격 조작으로 확인. 최대 HP 수치 비교는 안 함)
- [ ] 풀에서 다시 나온 뒤에도 변종 색·크기 유지, 체력바 하나만 (맞은 뒤 색 유지는 12/17 확인)
- [x] 일시정지 → 다시 하기 (같은 지형·같은 적) (12/17, GPT 확인)
- [ ] 필살기가 지금 동작하는지: 게이지 → 아이콘 클릭 → `Special` 애니메이션 → 데미지·기절/디버프 (캐릭터 3명, 머리 위 글자 포함)
- [x] 스테이지 설명 화면 변종 색, `BOSS LV` (12/17, GPT 확인)
- [ ] 온라인: 저장된 UID가 `singlemode`면 새 계정 만들기로 넘어가는지 (12/17 수정, 확인 전) → PvP 패널 이후 전부

### 3. PvP 한 판이 결과 화면까지 (서버·로딩은 완료)
> 가이드: [`pvp-client-guide.md`](./pvp-client-guide.md) P-1 보내기 입구 → P-2 덱 고르기 재사용 → P-3 메뉴 → P-4 결과. 봇 덱이 있어 방어 덱 저장은 마지막에 해도 됨
- [x] 🎯 방어 덱 저장 (최소 UI) — 12/17 코드·씬 연결, Play 확인 전
- [x] 🎯 상대 찾기 버튼 → `LoadManager.LoadPvP` — 12/17 코드·씬 연결, Play 확인 전
- [x] 🎯 `OnPvPFinished`: 결과 보고 `C_ReportPvpResult` + 결과 화면 (승패, 전적 `S_PvpRecord`)
- [x] 🎯 P-4.5: PvP 레벨 덮어쓰기(복제 직전에 자리별 값 다시 넣기), 라운드 글자 (12/17, Play 확인 전)
- [x] 🎯 전투에 강화한 스킬 레벨 적용 — `set_Character`에서 `getSkillLV` 호출 (12/17 발견·수정, 데미지 체감 확인 필요)

### 4. 필살기 최소 연출 (시간은 멈추지 않음)
- [x] 🎯 모션은 일반 공격 애니메이션을 다시 씀 (`Special` 상태가 이미 같은 클립)
- [x] 🎯 캐릭터 머리 위에 "필살기!" 글자 (데미지 글자 풀 재사용, 12/17, Play 확인 전)
- [x] 🎯 `use_LB`에서 `TryStartUltimate` 성공 직후 이벤트 하나
- `Time.timeScale` 금지: 일시정지 메뉴와 서로 덮어씀. 시간 정지는 지원 후 `BattleTime`으로

### 5. 리소스
- 모델·UI는 **지금 있는 것을 응용**. 새로 찾는 건 **사운드와 이펙트만**
- [ ] 🎯 사운드·이펙트 찾아서 적용 → 🤖 컴파일·Addressables 경로·missing reference 검사
- [ ] (있으면) 보스 등장 파티클 → 보스 등장 크기 연출 (`localScale` 0.6배 → 목표 크기로 튕기듯, 파티클과 같이). 12/14 B-5-5에서 파티클이 없어 미룸

### 6. 영상 전 정리
- [ ] 메뉴 `LeftItemUI` 아이콘 클릭 시 재화 1만 지급하는 디버그 버튼 처리 (삭제 또는 `DevSettings`로)
- [ ] `Tools > Dev > Unlock All Stages` 끄고 잠금 정상 확인, 측정기 꺼져 있는지 확인
- [ ] 시연을 막는 버그만 수정 (다시 하기·나가기, 필살기 등)
- [x] 🎯 (12/17) 풀에서 다시 나온 적에게 `AddObserver(this)`·`create_slider`가 또 붙는 문제 (`Stage.create_enemy`)
  - 새로 만든 적에게만 붙임
  - 재사용한 적은 지금 안 쓰이는 `pulling_HPbar`로 기존 바를 다시 켬
- [ ] 🎯 PvP: 공유 프리팹에 `set_Character`를 해서, 상대 덱(p01~p04)이 내 캐릭터의 LV·정보를 덮어씀
  - 슬롯별 데이터를 들고 있다가 `Instantiate`한 뒤 복제본에 적용
  - P-5 전에 🤖가 방법 정리
- [ ] 🎯 `LeftRoundText`: PvP에서는 `Stage._stage.info`가 null이라 매 프레임 NRE
  - 웨이브가 바뀔 때만 `Setup.Waves.Count`로 갱신

### 6-1. 튜토리얼 다시 만들기
- [ ] 🎯 지금 튜토리얼은 제대로 동작하지 않아서 다시 만듦
  - 문제: 자동 전투라 설명하려면 멈출 수밖에 없음
  - 꼭 입력이 필요한 순간만 멈추고, 나머지는 멈추지 않는 안내로 바꿈
  - 멈추는 동안 일시정지 버튼을 숨김 (`timeScale` 겹침 방지)
  - 구조 정리(`BattleTime`)는 지원 후

### 7. 마무리 → 지원
- [ ] 🎯 최종 측정 label=`final` (`Tools > Battle Metrics`에서 켜고 label 입력 → Play → `Main0-0` → 끝나면 끄기) → 🤖 README 측정표·구조도·버그 표·작업 기록
- [ ] 🤖 README: **한 것 / 설계만 한 다음 단계**를 나눠서
- [ ] 🎯 영상 촬영 ([`submission/video-plan.md`](./submission/video-plan.md))
- [ ] 🎯 README 검토 → 푸시 → 태그 → **크니브**, 기어세컨드 지원

---

## 지원 후 (README "다음 단계"에 적음)
설계 원본: `D:\GIthub\authorship-audit-2026-11-03\캐릭터-스테이지-책임분리-설계가이드.md`

- STEP 3 `CharacterCombatState`: 체력·공격력·스턴·필살기 게이지를 `GameCharacter`에서 떼어냄 (테스트 5개 준비됨, `-- Combat`)
- `BattleTime`(전투 시간 정지의 단일 소유자) + `UltimateDirector`(요청 큐·게이지 승인) + `UltimatePresentation`. 남은 정책은 가이드 16장
- 캐릭터 표현·효과 분리: `CharacterPresentation`, 버프·디버프 수명 (`frame_handelr`)
- 스테이지 쪽 분리 (STEP 4 C단): `CharacterSpawner`/`BattleHud`, 생성·풀 수명, `BattleResultProcessor`, 세션 종료 입구, 지형·디버그 분리, 테스트 씬 `BattleTestBootstrap`
- **캐릭터 초기화를 "한 번만"과 "등장할 때마다"로 나누기** (12/13 논의): 지금은 `OnEnable` → `Initialized`가 활성화마다 돌고, `spawn()`이 껐다 켜서 적 하나에 2~3번 돎. B-5-3은 이 구조에 기대서 `ApplyVariant`는 배율을 저장만 하고 `Initialized`가 곱함 (본인 결정)
  - 한 번만 `Setup`: ID·데이터 정규화, 모델 자식 찾기, 셰이더 객체 생성, 핸들러 등록
  - 등장마다 `ResetForSpawn`: 스탯(배율 포함) → `RecalculateStats()`, 상태 플래그, 셰이더 색 복원, 필살기 게이지, 위치 띄우기
  - 그다음 `spawn()`의 껐다 켜기 제거. ⚠️ 이걸 먼저 없애면 새 적의 변종 배율이 조용히 1로 돌아감
  - 핸들러 등록 위치를 옮길 때 11/12의 "다시 켤 때마다 핸들러가 쌓이는" 버그 재발 주의
- 작은 것들: UI 매 프레임 할당 (`todo-2026-11-30.md` 맨 아래), 오프라인 스태미나 (`GameManager.calculatebydate`가 안 불림), `UserAccountData` 인벤토리 분리, DB 연결 풀 (A2), 재화 32비트 (A4)
- 메인 메뉴·타이틀 (12/17 점검, 초기 코드 그대로)
  - 화면 전환: `Menu`의 `currentUI`와 `LastestUI` 스택을 바깥(`LoadManager`)에서도 직접 건드림 → 전환 입구를 하나로
  - 서버 요청 완료를 문자열(`ServerMessage`) 비교로 판단함 → 패킷 종류나 요청 번호로
- PvP 서버: UID·덱 LV·승패를 클라이언트가 보낸 값 그대로 믿음 → 세션에 로그인 UID를 묶고, 덱은 서버 계정과 대조
- 계정 저장: `C_SaveAccountData`가 클라이언트의 계정 전체(재화·LV·아이템)를 그대로 저장함 → 클라이언트는 "강화 요청"만 보내고 서버가 비용 확인·차감 후 결과를 돌려주는 방식으로
- 적 필살기 (지금은 플레이어 아이콘 클릭으로만 발동, `E00`의 `LB`는 비어 있음)

## 끝 → 새 Unity 게임 (주사위 보스 러시, 헤드리스 테스트 구조부터)
