# DB v1 → v2 단계적 교체

기존 테이블(v1)은 **완전히 교체할 때까지 그대로** 두고, 옆에 만든 v2 테이블로 조금씩 옮긴다.
각 단계는 되돌릴 수 있고, 단계마다 `check_v2_matches_v1.sql`로 두 쪽이 같은지 확인한다.

## 테이블 대응

| v1 | v2 | 바뀐 점 |
|---|---|---|
| `accountinfojson` (계정 전체 JSON 1칸) | `account` | 레벨·경험치·스태미나·이름 등이 컬럼 → 이름 검색 인덱스, 부분 수정 가능 |
| ″ `Characterlist` | `account_character` | 캐릭터 1개 = 1행. PvP 방어덱 검증, 캐릭터 하나만 저장 가능 |
| ″ `Itemlist` | `account_item` | `amount BIGINT CHECK >= 0` → 재화를 DB가 안전하게 보관 |
| ″ `Stagelist` | `account_stage` | 미션 3개 클리어를 비트(`mission_mask`)로. 스테이지 이름(마스터 데이터)은 저장 안 함 |
| `dailyshopdb` | `shop_item` | 컬럼 이름 정리 |
| `accountdailyshopdb` | `account_daily_shop` | `shop_date`로 "오늘 것인지" 판단 → DB 이벤트 스케줄러 의존 제거 |
| (없음) | `pvp_defense` | 비동기 PvP 방어덱 스냅샷(JSON) + 전적 |

원칙: **서버가 판단·조회·부분 수정하는 데이터는 행/컬럼, 통째로 읽고 쓰는 스냅샷은 JSON** (스킬 레벨 배열, 상점 목록, PvP 덱).
모든 하위 테이블은 `account.uid`에 외래 키 + `ON DELETE CASCADE` → 계정을 지우면 하위 데이터도 함께 정리.

## 파일

| 파일 | 내용 | 실행 |
|---|---|---|
| `001_v2_tables.sql` | v2 테이블 생성 (`IF NOT EXISTS`) | 처음 한 번 (2026-11-29 적용 완료) |
| `002_backfill_from_v1.sql` | v1 → v2 동기화. 계정은 upsert, v1에서 파생되는 하위 테이블은 다시 채움. `pvp_defense`는 보존 | 1단계 동안 필요할 때마다. **2단계부터는 실행 금지** |
| `check_v2_matches_v1.sql` | 두 쪽 비교. 모든 열이 0이면 일치 | 단계마다 |

```powershell
Get-Content DB\migrations\002_backfill_from_v1.sql -Raw -Encoding utf8 | D:\mariadb\bin\mysql.exe -u root -p --default-character-set=utf8mb4
Get-Content DB\migrations\check_v2_matches_v1.sql  -Raw -Encoding utf8 | D:\mariadb\bin\mysql.exe -u root -p -t
```

## 교체 단계

| 단계 | 서버가 읽는 곳 | 서버가 쓰는 곳 | 할 일 | 되돌리기 |
|---|---|---|---|---|
| **0** ✅ | v1 | v1 | v2 테이블 생성 + 동기화 + 비교 (11/29 완료: 계정 12, 캐릭터 48, 아이템 3, 스테이지 6, 클리어 미션 9 모두 일치) | v2 테이블 삭제 |
| **1** | v1 (+ PvP는 v2) | v1 (+ PvP는 v2) | 새 기능은 처음부터 v2에: PvP 방어덱 저장·상대 찾기는 `pvp_defense` + `account`. 계정 데이터는 아직 v1이 원본이라 PvP 전에 `002` 동기화 | PvP 기능만 끔 |
| **2** | v1 | **v1 + v2 동시** | 계정 저장(`UpdateDBUID2`, `insertDBsql`) 때 같은 트랜잭션 안에서 v2에도 씀. 일일 상점은 `shop_date` 비교 방식으로 v2에 | v2 쓰기 코드 제거 |
| **3** | **v2** | v1 + v2 | 로그인(`LoadDBsql`)을 v2 테이블에서 `UserAccountData`로 조립. 문제가 생기면 읽기만 v1로 되돌림 | 읽기 경로만 v1로 |
| **4** | v2 | v2 | v1 쓰기 중단, v1 테이블 이름을 `*_v1_archive`로 변경 (바로 삭제하지 않음) | 이름 되돌리고 3단계로 |

- 클라이언트 패킷 형식은 어느 단계에서도 바뀌지 않음. 서버 안에서 저장 방식만 바뀐다
- 재화 16비트 패킷 문제(D5)는 별개. v2가 BIGINT로 저장해도 패킷에서 잘린 값이 들어오면 그대로 저장됨 → 패킷 수정은 따로

## 누가
- 테이블 설계·SQL·동기화·비교 스크립트: Claude (이 폴더)
- 서버 코드 변경 (1~4단계의 `SqlTask` 수정): 면접에서 설명할 부분이라 본인 추천. 단계별 코드 초안은 요청 시 준비
