# UnityFight Portfolio

캐릭터를 모아 편성하면 데이터에 정의된 행동 순서대로 자동 전투를 벌이는 **수집형 RPG**입니다.
클라이언트(Unity, C#)와 C# 소켓 서버, MariaDB를 함께 만들었고, 시연할 때 서버 없이도 돌아가도록 스탠드얼론 모드를 지원합니다.

- 개인 프로젝트 / Unity, C#
- 서버: C# TCP 소켓 서버 + MariaDB (계정·상점 데이터)

---

## 리뷰를 권하는 코드: 전투 행동 시스템

직접 설계하고 구현한 부분입니다. 아래 순서대로 읽으면 흐름이 이어집니다.

| 순서 | 파일 | 내용 |
| :---: | :--- | :--- |
| 1 | [`iAct.cs`](./Client/1_backup/Assets/_Project/Scripts/interface/iAct.cs), [`CharacterInformation.cs`](./Client/1_backup/Assets/_Project/Scripts/Object/Character/basic/CharacterInformation.cs) | 효과 실행 인터페이스, 캐릭터별 공격·스킬·필살기와 행동 순서(`actionset`) 데이터 |
| 2 | [`GameCharacter.cs`](./Client/1_backup/Assets/_Project/Scripts/Object/Character/basic/GameCharacter.cs) `initialize_action`, `action_pop` | `actionset`을 읽어 행동 큐를 만들고, 실행한 행동을 뒤로 돌려 순환 |
| 3 | 같은 파일 `Character_Act`, `Act` | 준비 시간 → 실행 → 후딜레이를 코루틴으로 처리, 실행 중 상태 관리 |
| 4 | [`Character_action.cs`](./Client/1_backup/Assets/_Project/Scripts/Object/Character/basic/Character_action.cs), [`attack_basic.cs`](./Client/1_backup/Assets/_Project/Scripts/Object/Character/basic/attack_basic.cs) | 행동 데이터 → 대상 선택 → `iAct` 효과(피해·회복·버프/디버프) 실행 |
| 5 | [`_GameOBj.cs`](./Client/1_backup/Assets/_Project/Scripts/Object/Character/_GameOBj.cs) + `GameCharacter.initialize_handler` / `register_Handler` | 활성화 시 이동·피격·행동·취소·필살기 핸들러(`Action` 리스트) 등록 |

캐릭터마다 if문을 추가하지 않고, 데이터의 행동 순서와 `iAct` 구현만으로 공격·스킬 조합을 바꿀 수 있게 하는 것이 목표였습니다.

### 다시 검토하며 찾아서 고친 버그

| 문제 | 원인 | 수정 |
| :--- | :--- | :--- |
| 공격 **준비 중**에 넉백으로 취소되면, 스턴이 끝나도 그 캐릭터가 다시 공격하지 않음 | 취소 핸들러가 `StopCoroutine`만 호출함. `Act()`가 끝까지 실행되지 않아 `on_action = true`가 남음 | 취소 시 `on_action`, `init_timer`, 코루틴 참조를 초기화 |
| 풀에서 같은 캐릭터를 재사용할수록 필살기가 여러 번 발동하고, 행동 불가 시간이 빨리 줄어듦 | `OnEnable`마다 핸들러를 다시 등록하는데 `LB_handler`, `CantHandle_handler`는 비우지 않음 | 재등록 전에 두 리스트도 `Clear()` |

두 문제 모두 원본 소스를 그대로 컴파일하는 .NET 테스트에서 재현했고, 수정 후 같은 테스트로 해결을 확인했습니다.

### 알고 있는 한계

- `GameCharacter`에 체력·이동·타깃·행동·연출 책임이 몰려 있어 분리가 필요합니다.
- 행동 타입을 문자열과 리플렉션(`Type.GetType`)으로 생성해서, 이름을 잘못 쓰면 실행 중에야 드러납니다.

---

## 그 밖의 구현

| 구분 | 파일 | 내용 |
| :--- | :--- | :--- |
| 네트워크 (패킷) | [`Packet/`](./Server/01Server/Server/script/Packet/) | `BitConverter` 기반 바이트 직렬화. 공통(`PacketCommon.cs`)·계정·상점·버전 패킷을 파일별로 분리 |
| 네트워크 (서버 엔진) | [`Session.cs`](./Server/01Server/ServerCore/Session.cs) | `SocketAsyncEventArgs` 비동기 TCP 세션. **강의에서 배운 구조를 바탕으로** 이 게임에 맞게 응용 |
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

mysql 모드는 실행 전에 `UNITYFIGHT_DB_PASSWORD`를 설정해야 합니다.

## AI 활용 범위

포트폴리오를 정리하면서 아래 작업에는 AI 도움을 받았습니다. 위 "리뷰를 권하는 코드"는 직접 작성한 코드입니다.

- 콘텐츠 로딩을 Addressables로 전환 (`LoadManager.*Addressables.cs`)
- 캐릭터·아이템 ID 정규화, DB 쿼리 매개변수화와 연결 정리
- 버그 재현용 테스트 도구 (테스트 결과를 확인한 뒤 수정 코드는 직접 작성)
- 서버 왕복·동시 접속 테스트, 클라이언트 컴파일 확인 도구, v2 DB 테이블과 이전 스크립트
- 패킷·데이터 클래스 파일 분리, 주석 처리된 옛 코드 삭제, 이름 오타 수정 (동작 변경 없음)
