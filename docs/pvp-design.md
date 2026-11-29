# 비동기 PvP (방어덱 / 공격덱) 설계 — 2026-11-29

> 목표: 월요일 제출 전, 프리코네·블루아카식 비동기 PvP를 최소 기능으로. 네트워크 어필 포인트.
> 작성: Claude (설계 초안). 구현 담당은 아래 "역할" 참고.

## 1. 흐름

```text
[방어덱 저장]  PvP 메뉴 → 캐릭터 5명 선택 → C_SavePvpDefense(uid, 덱 스냅샷) → 서버 저장 → S_PvpDefenseSaved
[상대 찾기]    "상대 찾기" → C_RequestPvpOpponent(uid) → 서버: 내 것 제외한 방어덱 중 무작위 1개 → S_PvpOpponent(이름, 덱 스냅샷)
[전투]         내 공격덱(편성 UI 재사용) vs 상대 방어덱 → 기존 자동 전투 (양 팀 AI). 웨이브 1개
[결과]         C_ReportPvpResult(uid, 상대 uid, 승패) → 서버: 전적 갱신 → S_PvpRecord(승/패 수)
```

- **스냅샷 저장**: 방어덱을 저장하는 순간의 캐릭터 레벨·등급을 그대로 저장 (나중에 성장해도 저장한 덱은 그대로). 프리코네 방식과 같고 구현도 단순
- 상대 덱은 서버가 고르고, 전투는 클라이언트에서 진행 (결과는 클라이언트 보고를 신뢰 — 포트폴리오 범위. 면접에서 "실서비스면 서버 검증/리플레이 검증 필요"로 설명)

## 2. 패킷 (기존 ID·형식 변경 없이 뒤에 추가)

현재 `PacketID` 0~11 사용 중 (C_ConnectRequest … C_SaveShop). 새 ID는 12부터.

| ID | 패킷 | 내용 | 직렬화 |
|---|---|---|---|
| 12 | `C_SavePvpDefense` | uid, `PlayerData[]` (최대 5) | `PlayerData.Write` 재사용 (계정 패킷에 이미 있음) |
| 13 | `S_PvpDefenseSaved` | 성공 여부 | bool |
| 14 | `C_RequestPvpOpponent` | uid | 문자열 |
| 15 | `S_PvpOpponent` | 상대 이름, uid, `PlayerData[]`. 상대 없음이면 빈 배열 | `PlayerData.Read` 재사용 |
| 16 | `C_ReportPvpResult` | uid, 상대 uid, 승패 | 문자열 2 + bool |
| 17 | `S_PvpRecord` | 승, 패 | ushort 2 |

- 클라이언트 `ClientPacketManager`, 서버 `ServerPacketManager.Register()`에 각각 등록 (기존과 같은 수작업 방식)
- **주의**: 현재 `item.Amount`가 16비트로만 직렬화되는 기존 버그(재화 65535 초과 시 손실)가 있음. PvP 패킷은 캐릭터만 다루므로 영향 없지만, 같은 실수를 반복하지 않도록 새 숫자 필드는 크기를 명시

## 3. 서버 저장

기존 `--storage file|mysql` 구조를 그대로 따름.

| 모드 | 방어덱 | 전적 |
|---|---|---|
| file | `DBprototype/pvp/{uid}.json` (`{ name, deck: [...] , win, lose }`) | 같은 파일 |
| mysql | 테이블 `pvpdefense(uid PK, name, deckjson TEXT, win INT, lose INT, updated DATETIME)` | 같은 행 |

- 상대 찾기: file = 폴더의 파일 목록에서 무작위 / mysql = `SELECT … WHERE uid <> ? ORDER BY RAND() LIMIT 1`
- 매개변수화 쿼리 사용 (기존 sqltask 방식)
- 방어덱이 하나도 없을 때를 위해 **기본 봇 덱 2~3개**를 서버 시작 시 준비 (시연 때 상대가 없으면 안 되므로)

## 4. 클라이언트

- 메뉴: PvP 버튼 → PvP 화면 (방어덱 편집 / 상대 찾기 / 전적)
- 방어덱 편집: 기존 `CharactersSelectUI` 재사용, 시작 버튼 대신 "방어덱 저장"
- 전투 시작: **재설계 STEP 4의 `BattleSetup`을 그대로 사용** — `Players` = 내 공격덱, `EnemyTypes` = 상대 스냅샷, 웨이브 1개(전원 동시 등장). 메뉴 경로·테스트 씬·PvP가 같은 입구(`BattleSession.Begin`)로 들어감
  - 포트폴리오 문장: "전투 시작 입구를 데이터(`BattleSetup`) 하나로 통일했더니 PvP 모드가 새 전투 코드 없이 붙었다"
- 상대 캐릭터는 적 팀(`Team.Enemy`) + 왼쪽을 바라보게 생성. 기존 E00 대신 플레이어 캐릭터 프리팹 사용
- 결과 화면: 기존 승리/패배 화면 재사용, 보상 대신 전적 표시. 스태미나·보상 저장은 하지 않음
- Standalone 모드: 서버 없이 로컬 봇 덱으로만 대전 (시연 안전장치)

## 5. 순서 (재설계와의 관계)

1. 재설계 STEP 1·2 (행동·타깃) — 전투 품질
2. **STEP 4 (`BattleSetup`/`BattleSession`)** — PvP의 전제. 이게 끝나야 PvP 전투가 간단해짐
3. PvP 서버: 패킷 6개 + file 저장 + 봇 덱 → 스모크 테스트로 왕복 확인 (기존 `run_smoke.ps1`에 PvP 시나리오 추가)
4. PvP 클라이언트: 메뉴·방어덱 저장·상대 찾기·전투·결과
5. mysql 저장 (시간 남으면). file 모드만으로도 시연 가능

## 6. 역할 (결정 필요)
- 클라이언트 PvP 화면·전투 연결: 본인
- 서버 패킷·저장: 본인 또는 AI 초안(→ "AI 작성" 표기). 네트워크를 어필하려면 본인이 쓰는 쪽이 설명하기 좋음
- 스모크 테스트 시나리오·봇 덱 데이터: Claude
