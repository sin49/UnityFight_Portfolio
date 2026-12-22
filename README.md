# UnityFight Portfolio

캐릭터를 모아 편성하면 데이터에 정의된 행동 순서대로 자동 전투를 벌이는 **수집형 RPG**입니다.
클라이언트(Unity, C#)와 C# 소켓 서버, MariaDB를 함께 만들었고, 시연할 때 서버 없이도 돌아가도록 스탠드얼론 모드를 지원합니다.

**플레이 흐름:** 튜토리얼 → 스테이지 전투(웨이브·정예·보스) → 상점 구매 → 캐릭터 강화 → 다른 유저의 방어 덱에 도전하는 비동기 PvP

- 개인 프로젝트 / Unity 6 (6000.4), C#
- 서버: C# TCP 소켓 서버 (.NET 10) + MariaDB (계정·상점 재고·PvP 점수)
- 직접 작성한 코드와 AI 도움을 받은 코드는 [AI 활용 범위](#ai-활용-범위)에 나누어 적었습니다

---

## 리뷰를 권하는 코드: 전투 행동 시스템

직접 설계하고 구현한 부분입니다. 아래 순서대로 읽으면 흐름이 이어집니다.

| 순서 | 파일 | 내용 |
| :---: | :--- | :--- |
| 1 | [`iAct.cs`](./Client/1_backup/Assets/_Project/Scripts/interface/iAct.cs), [`CharacterInformation.cs`](./Client/1_backup/Assets/_Project/Scripts/Object/Character/basic/CharacterInformation.cs) | 효과 실행 인터페이스, 캐릭터별 공격·스킬·필살기와 행동 순서(`actionset`) 데이터 |
| 2 | [`CharacterActionController.cs`](./Client/1_backup/Assets/_Project/Scripts/Battle/Core/CharacterActionController.cs) | 행동 순환과 준비 → 실행 → 후딜레이 / 필살기 / 취소를 `Phase` 하나와 `Tick(dt)`로 관리 (코루틴 없음, Unity 없이 테스트) |
| 3 | [`GameCharacter.cs`](./Client/1_backup/Assets/_Project/Scripts/Object/Character/basic/GameCharacter.cs) `initialize_action`, `FixedUpdate`, `OnActionExecuted` | `actionset`으로 컨트롤러를 만들고 이벤트를 **한 번만** 구독, 매 프레임 `Tick`, 실행 이벤트에서 효과·사운드·파티클·게이지 처리 |
| 4 | [`Character_action.cs`](./Client/1_backup/Assets/_Project/Scripts/Object/Character/basic/Character_action.cs), [`attack_basic.cs`](./Client/1_backup/Assets/_Project/Scripts/Object/Character/basic/attack_basic.cs) | 행동 데이터 → 대상 선택 → `iAct` 효과(피해·회복·버프/디버프) 실행 |
| 5 | [`TargetSelector.cs`](./Client/1_backup/Assets/_Project/Scripts/Battle/Core/TargetSelector.cs), [`CharacterRoster.cs`](./Client/1_backup/Assets/_Project/Scripts/Battle/Core/CharacterRoster.cs) | 대상 선택: 할당 없는 최근접 검색, 정렬 버퍼 재사용, 우선순위 규칙 7종. `GameCharacter.set_target`, `ActionClass.Target`이 이걸로 대상을 찾음 |
| 6 | [`BattleFlow.cs`](./Client/1_backup/Assets/_Project/Scripts/Battle/Core/BattleFlow.cs) | 웨이브·남은 시간·승리/패배/시간 초과를 판정하고 이벤트로 알림 (Unity 없이 테스트) |
| 7 | [`BattleSetup.cs`](./Client/1_backup/Assets/_Project/Scripts/Battle/RunTime/BattleSetup.cs), [`LoadManager.cs`](./Client/1_backup/Assets/_Project/Scripts/Manager/LoadManager.cs) `LoadPvP` | 전투에 필요한 재료를 한곳에 모아 `Stage.Begin(BattleSetup)` 하나로 시작. 스테이지와 PvP가 같은 입구를 사용 |

캐릭터마다 if문을 추가하지 않고, 데이터의 행동 순서와 `iAct` 구현만으로 공격·스킬 조합을 바꿀 수 있게 하는 것이 목표였습니다.

### 재설계의 계기가 된 버그

| 문제 | 원인 | 수정 |
| :--- | :--- | :--- |
| 공격 **준비 중**에 넉백으로 취소되면, 스턴이 끝나도 그 캐릭터가 다시 공격하지 않음 | 취소 핸들러가 `StopCoroutine`만 호출함. `Act()`가 끝까지 실행되지 않아 `on_action = true`가 남음 | 취소 시 `on_action`, `init_timer`, 코루틴 참조를 초기화 |
| 풀에서 같은 캐릭터를 재사용할수록 필살기가 여러 번 발동하고, 행동 불가 시간이 빨리 줄어듦 | `OnEnable`마다 핸들러를 다시 등록하는데 `LB_handler`, `CantHandle_handler`는 비우지 않음 | 재등록 전에 두 리스트도 `Clear()` |

원인은 AI의 코드 분석으로 좁혔고, 원본 소스를 그대로 컴파일하는 .NET 테스트에서 재현한 뒤 직접 수정해 같은 테스트로 해결을 확인했습니다.

### 재설계: 왜 나눴나

위 두 버그는 같은 원인에서 나왔습니다. 행동 상태(`on_action`, `init_timer`, 코루틴 참조 등 5개)를 코루틴·람다·초기화 코드 여러 곳에서 따로 바꾸고, 핸들러를 `OnEnable`마다 리스트에 다시 등록하는 구조였습니다. 그래서 하나를 고쳐도 비슷한 버그가 다시 생길 수 있었습니다.

| 단계 | 내용 | 상태 |
| :--- | :--- | :--- |
| STEP 1 | `CharacterActionController`: 상태는 `Phase` 하나, 시간은 `Tick(dt)`로. 이벤트는 생성 때 한 번 구독 → 두 버그가 **구조적으로** 생길 수 없음 | 완료 (테스트 13개) |
| STEP 2 | `CharacterRoster` + `TargetSelector`: 매 행동 리스트 생성·전체 정렬·로그 문자열 → 버퍼 재사용·한 번 훑기 | 완료 (테스트 10개) |
| STEP 3 | `GameCharacter`에 남은 체력·게이지·연출 책임 분리 | 예정 |
| STEP 4 | `BattleFlow` + `BattleSetup`: 웨이브·시간·승패를 코루틴에서 분리, 전투 입구를 하나로 | 완료 (테스트 8개) |

실제 `GameCharacter`를 엔진 대역으로 돌리는 통합 확인 17개도 함께 통과합니다. STEP 4 위에 데이터로 색·크기·능력치 배율을 바꾸는 **정예·보스**(경고 배너, 상단 HP 바)와 **PvP 전투**를 붙였습니다.

### 재설계 전후 측정

같은 스테이지(`Main0-0`)를 Unity Editor에서 3회씩 측정한 평균입니다.

| 항목 | 이전 (11/28) | 이후 (12/5, STEP 2까지) | 변화 |
| :--- | ---: | ---: | ---: |
| 평균 프레임 | 41.7 ms | 39.7 ms | -5% |
| 느린 프레임 (p95) | 66.0 ms | 50.7 ms | -23% |
| GC 할당 / 프레임 | 24,704 B | 20,616 B | -17% |
| 할당 횟수 / 프레임 | 496 | 456 | -8% |
| GC 할당 / 행동 | 225,226 B * | 170,941 B | -24% |
| 로그 / 프레임 | 0.45 | 0.01 | -97% |

- 대상 선택뿐 아니라 행동 재설계와 로그 제거 효과가 함께 들어간 수치입니다. STEP 4와 이후 콘텐츠는 포함하지 않습니다.
- \* 이전 측정기가 행동 1회를 두 번 세던 오류를 보정한 값입니다. `compare.py`는 보정 전 원본(112,613 B)을 출력합니다.
- 원본 데이터: [`docs/measure/`](./docs/measure/)

재설계하며 확인한 기존 버그 (데이터가 대부분 기본값만 써서 플레이에서는 드러나지 않았던 것 포함)

| 문제 | 상태 |
| :--- | :--- |
| 시간 초과가 **승리**로 처리됨 (코루틴 `while` + `break` 뒤에 `StageClear`) | 수정: `BattleFlow`가 `BattleResult.TimeOver`로 구분 (테스트로 고정) |
| 한 웨이브에 적이 **한 종류만** 나옴 (`create_enemy_List`의 `break`) | 수정: 웨이브의 적 목록을 `BattleSetup`에서 받음 |
| 적 풀에서 재사용할 캐릭터를 찾을 때 **절반만 검사** (`Pop`하면서 `n < Count`로 반복) | 수정: 뒤에서부터 전부 검사 |
| 대상 정렬: `Lowest`가 `highest`와 같은 코드, `All`·`secondHighest`·`Random`이 범위를 넘으면 예외, `SecondLowest`가 공유 리스트를 뒤집음, 범위 공격이 범위 밖 대상 하나에서 멈춤 | `TargetSelector`로 대체 (테스트로 규칙 고정) |
| 스테이지 클리어 시 **모든 미션이 무조건 클리어**, 보상 확률이 정수 `Random.Range(0, 1)`이라 **항상 지급** | 수정 |
| 상점 재고가 서버에 저장되지 않아, 구매 후 다시 열면 원래 수량으로 돌아옴 | 수정: 파일·MariaDB 저장과 왕복 테스트 추가 |
| 상점: 재화가 부족해도 물건 지급, 아이템 수량이 음수로 남음 | 수정 |
| 메뉴의 스태미나·경험치 바, 캐릭터 경험치 바가 가득 찰 때까지 **항상 비어 보임** (`int / int` 나눗셈) | 수정 |

### 알고 있는 한계

- `GameCharacter`에 체력·이동·연출 책임이 아직 남아 있습니다 (행동·대상 선택은 분리).
- 행동 타입을 문자열과 리플렉션(`Type.GetType`)으로 생성해서, 이름을 잘못 쓰면 실행 중에야 드러납니다.
- 서버가 클라이언트가 보낸 전투 결과와 재화 값을 그대로 믿습니다. 비용 차감과 PvP 결과를 서버에서 다시 확인하는 구조가 필요합니다.

---

## 그 밖의 구현

| 구분 | 파일 | 내용 |
| :--- | :--- | :--- |
| 네트워크 (패킷) | [`Packet/`](./Server/01Server/Server/script/Packet/) | `BitConverter` 기반 바이트 직렬화. 공통(`PacketCommon.cs`)·계정·상점·버전 패킷을 파일별로 분리 |
| 네트워크 (서버 엔진) | [`Session.cs`](./Server/01Server/ServerCore/Session.cs) | `SocketAsyncEventArgs` 비동기 TCP 세션. **강의에서 배운 구조를 바탕으로** 이 게임에 맞게 응용 |
| 비동기 PvP | [`PvpStore.cs`](./Server/01Server/Server/script/PvpStore.cs), [`Menu/Pvp/`](./Client/1_backup/Assets/_Project/Scripts/UI/Menu/Pvp/) | 방어 덱(캐릭터·레벨) 스냅샷 저장 → 상대 3명 조회(부족하면 봇) → 자동 전투 → 점수 반영(승리 +20, 패배 -10) |
| UI 연동 | [`ItemBroadcaster.cs`](./Client/1_backup/Assets/_Project/Scripts/interface/ItemBroadcaster.cs) | 옵저버 방식으로 아이템 데이터 변경을 UI에 알림 |
| DB | [`schema.sql`](./DB/schema.sql) | MariaDB 계정·상점 테이블 설계 |

## 네트워크 구조

```
Unity 클라이언트 ──TCP──▶ C# 서버 (SocketAsyncEventArgs) ──▶ 저장소: 파일(JSON) 또는 MariaDB
   PacketQueue → 메인 스레드에서 처리        PacketManager: 패킷 ID → 생성 함수 / 핸들러
```

- 패킷 형식: `[크기 u16][ID u16][본문]`, 문자열은 `[길이 u16][UTF-16LE]`
- 클라이언트는 받은 패킷을 큐에 넣고 `NetworkManager.Update`(메인 스레드)에서 처리해 Unity API 호출 문제를 피함
- 서버 저장소는 `--storage file|mysql`로 선택. DB 비밀번호는 소스에 두지 않고 `UNITYFIGHT_DB_PASSWORD` 환경 변수로 받음
- 모든 DB 쿼리는 매개변수(`@param`)를 사용

### DB 개선 진행 중

기존 테이블은 계정 전체를 JSON 한 칸에 저장합니다. 이를 유지한 채 옆에 v2 테이블(캐릭터·아이템·스테이지·당일 상점을 행 단위로)을 만들고, 단계적으로 옮기는 중입니다.
→ [`DB/migrations/`](./DB/migrations/) (v1→v2 동기화 스크립트와 일치 검사 포함)

## 테스트 실행

| 대상 | 명령 | 확인 내용 |
| :--- | :--- | :--- |
| 서버 왕복 | `powershell -File docs\online-recovery\run_smoke.ps1` | 계정 생성·저장·불러오기 TCP 왕복 (file / mysql) |
| 동시 접속 | `python docs\online-recovery\test_concurrent_save.py` | 여러 클라이언트가 동시에 생성·저장·불러오기, 테스트 계정은 끝나면 삭제 |
| 클라이언트 컴파일 | `powershell -File tools\client-check\run.ps1` | Unity를 열지 않고 에디터·플레이어·에디터 전용 스크립트 컴파일 |
| 전투 Core | `dotnet run --project tests\BattleCore.Tests\BattleCore.Tests.csproj` | 행동 컨트롤러·대상 선택·전투 흐름 단위 테스트 (Unity 없이) |
| 전투 통합 | `dotnet run --project tests\GameCharacter.Probe\GameCharacter.Probe.csproj` | 실제 `GameCharacter`를 엔진 대역으로 돌려 행동 순서·넉백 재시도·필살기 1회 확인 |
| PvP 왕복 | `python docs\online-recovery\test_pvp_roundtrip.py --storage file` | 방어덱 저장·상대 찾기·전적 (서버 쪽 비동기 PvP) |
| 상점 왕복 | `python docs\online-recovery\test_shop_roundtrip.py --storage file` | 구매 후 재고 저장·다시 불러오기 |
| 성능 비교 | `python tools\measure\compare.py baseline struct-target` | 전투 측정 CSV를 label별로 평균 내서 기준선 대비 표 |

서버와 테스트는 .NET 10 SDK가 필요합니다. mysql 모드는 실행 전에 `UNITYFIGHT_DB_PASSWORD`를 설정해야 합니다.

## AI 활용 범위

포트폴리오를 정리하면서 아래 작업에는 AI 도움을 받았습니다. 위 "리뷰를 권하는 코드"의 전투 핵심은 AI와 설계를 검토한 뒤 직접 작성했습니다.

- 콘텐츠 로딩을 Addressables로 전환 (`LoadManager.*Addressables.cs`)
- 캐릭터·아이템 ID 정규화, DB 쿼리 매개변수화와 연결 정리
- 버그 원인 분석과 재현용 테스트 도구 (테스트 결과를 확인한 뒤 수정 코드는 직접 작성)
- 서버 왕복·동시 접속 테스트, 클라이언트 컴파일 확인 도구, v2 DB 테이블과 이전 스크립트
- 패킷·데이터 클래스 파일 분리, 주석 처리된 옛 코드 삭제, 이름 오타 수정 (동작 변경 없음)
- 재설계 가이드·단위 테스트·통합 테스트 작성 (Core 클래스와 `GameCharacter`·`Stage` 연결, `BattleSetup`, `LoadPvP`, 정예·보스 적용, 보스 HP 바와 경고 배너는 직접 작성)
- 전투 성능 측정 도구 (`BattleMetricsRecorder`, `tools/measure`)
- 비동기 PvP 서버·패킷 코드 (`PvpPackets`, `PvpStore`, `PvpPacketHandler`, `PvpClientHandler`), PvP 로비·결과 화면 구성과 점수 표시
- 튜토리얼, 상점 재고 서버 저장, 편성 기억, 사운드·이펙트 적용과 메뉴 화면 정리 (요구 사항 결정과 플레이 확인, 수정 지시는 본인). 외부 리소스 출처는 [`docs/credits.md`](./docs/credits.md)
- 위 표에서 "수정"으로 표시한 스테이지 미션·보상, 상점·아이템 버그 수정, 에디터 도구·계정 데이터 정리 (본인이 확인 후 요청)
- 저장소 정리: 서버·테스트 프로젝트 파일 추적, 안 쓰는 Legacy 스크립트 삭제, 개발용 로그(`DevLog`), 서버 .NET 10·패키지 보안 업데이트
