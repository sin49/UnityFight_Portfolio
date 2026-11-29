# 서버·DB 점검 + 월요일까지 할 일 목록 (2026-11-29)

> 작성: Claude. 실행 확인한 것과 코드만 읽고 판단한 것을 구분해 표시.

## 1. 실행 확인 결과

| 항목 | 결과 |
|---|---|
| 서버 빌드, file 모드 TCP 왕복 (실제 클라이언트 네트워크 코드: 생성·저장·재조회·재접속) | **통과** (`run_smoke.ps1 -Storage file -Transport`) |
| MariaDB 서비스 | 실행 중 |
| mysql 모드 TCP 왕복 (11/29 재시도) | **통과** — 생성·저장·재조회·재접속. 테스트 계정 `client_transport_probe`(UID 3ac3291a19f7) 1개가 DB에 생성됨 |
| DB 직접 조회 (읽기 전용) | MariaDB 11.1.2, 테이블 3개. 계정 5,611개 중 **5,596개가 부하 테스트용 `servertest`**, JSON 손상 0건. `dailyshopdb` 상품 4개, 개인 상점 6행. **`event_scheduler` = OFF** |

mysql 확인 방법 (본인이 직접 비밀번호 입력):
```powershell
$env:UNITYFIGHT_DB_PASSWORD = [System.Net.NetworkCredential]::new('', (Read-Host 'MariaDB password' -AsSecureString)).Password
try { .\docs\online-recovery\run_smoke.ps1 -Storage mysql -Transport } finally { Remove-Item Env:UNITYFIGHT_DB_PASSWORD -ErrorAction SilentlyContinue }
```
비밀번호를 모르면 HeidiSQL(스키마 덤프를 만든 도구)에 저장된 접속 정보로 들어가거나, MariaDB 관리자 계정으로 테스트 전용 계정을 새로 만드는 쪽을 추천 (`root` 대신 `unityfight` 사용자, `01database`에만 권한).

## 2. DB·쿼리 점검 (코드 읽기 기준, 실행 미확인)

| # | 심각도 | 위치 | 문제 | 고치는 방향 |
|---|---|---|---|---|
| D1 | 중간 (**11/29 실행으로 판단 수정**) | `ServerSetting.sqlSetting.conn` + 모든 `SqlTask` | 연결 객체 하나를 모든 세션이 공유. 패킷 핸들러는 소켓 수신 스레드에서 바로 실행됨. **계정 쿼리는 10월 복구 때 들어간 전역 `_lock`으로 보호돼 있어 동시 32명 × 20회 저장·조회에서 실패 0건** (`test_concurrent_save.py`). 대신 모든 DB 작업이 한 줄로 서서 처리되는 구조(동시 접속이 늘면 대기 증가). 상점 쿼리는 `Open`이 lock 밖에 있어 경쟁 가능했음 → 11/29 lock 안으로 정리 | 🎯 작업마다 `using var conn = new MySqlConnection(connString)` + 전역 lock 제거 (MySqlConnector 풀링). 전후로 `test_concurrent_save.py` 처리 시간 비교 |
| D2 | ✅ 11/29 수정 (AI) | `SqlTask.updateDailyshopplayerdb` | SQL 문법 오류: `SET ShopListjson='{1}; WHERE …` 닫는 따옴표 누락 → **상점 구매 후 상점 목록 저장이 항상 실패** | 매개변수화 쿼리로 다시 쓰면 같이 해결 |
| D3 | ✅ 11/29 수정 (AI) | 상점 관련 4개 (`getshopdb`, `insertDailyshopplayerdb`, `LoadDailyshopplayerdb`, `updateDailyshopplayerdb`) | `string.Format`으로 uid·JSON을 SQL에 직접 이어붙임 → SQL 인젝션, JSON에 `'`가 들어가면 깨짐. 계정 쿼리(10월 복구분)는 이미 매개변수화됨 | 계정 쿼리와 같은 `@param` 방식으로 통일 |
| D4 | ✅ 11/29 수정 (AI) | `SqlTask.DeleteDBsql` | 컬럼명 오타 `iod` → 항상 실패 (현재 호출하는 곳 없음) | 고치거나 삭제 |
| D5 | 중간 | 클라이언트 `item` 직렬화 (`dataclass.cs`) + 서버 `GameData.Item` | `int Amount`를 16비트로 전송 → 65535 초과 재화가 저장 시 잘림 | 양쪽 모두 `int`(4바이트)로. 패킷 형식 변경이라 클라이언트·서버 같이 배포 |
| D6 | 중간 | `MainMenuUI.cs:61` | 메뉴 진입마다 `SetMoney(9999999)` 테스트 지급 → D5와 겹쳐 재접속 시 이상한 금액 | 테스트 지급 삭제 또는 개발 빌드 전용 디버그 메뉴로 |
| D7 | 낮음 | `schema.sql` | `accountinfojson.UID varchar(12)` vs `accountdailyshopdb.UID varchar(15)` 길이 불일치, 계정 전체를 JSON 한 칸에 저장 | 포트폴리오 범위에선 유지. 면접에서 "정규화 대신 JSON 문서 저장을 택한 이유와 한계"로 설명 |
| D8 | 실행 중에만 켬 (11/29 `SET GLOBAL`, MariaDB 재시작 시 꺼짐) | 이벤트 `InitializeDailyShopDB` | 이벤트는 ENABLED인데 서버의 `event_scheduler`가 **OFF** → 일일 상점이 한 번도 초기화되지 않음. 개인 상점 6행이 처음 만든 그대로 남아 있음 | `my.ini`에 `event_scheduler=ON` (재시작 필요) 또는 `SET GLOBAL event_scheduler=ON`. 서버 코드에서 날짜 비교로 초기화하는 방식도 가능 |
| D9 | 낮음 | `accountinfojson` | 부하 테스트 계정 5,596개(`servertest`) + 11/29 테스트로 생긴 `concurrent_*` 56개·`client_transport_*` 2개, 상점 테스트 행 `shopchk212620` 1개가 실제 테스트 계정과 섞여 있음 | 시연 전 정리 여부 결정. 지우지 말고 남긴다면 "더미 클라이언트로 동시 접속 부하 테스트를 했던 흔적"으로 설명 가능 |

## 3. 월요일까지 할 일 — 담당 정하기용

표시: 🎯 = 포트폴리오에서 본인 성과로 설명할 부분이라 **본인 추천** / 🤖 = AI가 해도 설명에 지장 없음 (AI 작성 표기) / ⛔ = 다른 일의 전제

### A. 서버·DB (네트워크 어필)
| ID | 할 일 | 추천 | 시간 |
|---|---|---|---|
| A1 | ~~MariaDB 접속 정상화~~ 완료 (11/29) | — | — |
| A1-2 | D8 event_scheduler 켜기 + D9 테스트 계정 정리 여부 결정 | 본인 (DB 설정·데이터 판단) | 10분 |
| A2 | D1 전역 lock + 공유 연결 → 작업마다 새 연결(풀링), lock 제거 | 🎯 본인 (동시성 이해를 보여주는 핵심) | 30분 |
| A3 | ~~D2·D3 상점 쿼리 매개변수화~~ ✅ 11/29 (AI, 실제 DB로 확인) | — | — |
| A4 | D5·D6 재화 32비트 + 테스트 지급 제거 | 🎯 본인 (패킷 형식 이해) | 30분 |
| A5 | ~~동시 접속 테스트~~ ✅ 11/29 `test_concurrent_save.py` (AI). 현재 32명×20회 실패 0 — A2 전후 처리 시간 비교에 사용 | — | — |
| A6 | PvP 패킷 6개 + file 저장 + 봇 덱 (`pvp-design.md`) | 🎯 본인 추천 / 🤖 초안 가능 | 2~3시간 |
| A7 | PvP 스모크 테스트 (방어덱 저장 → 상대 찾기 → 결과 보고) | 🤖 Claude | 30분 |
| A8 | PvP mysql 테이블·쿼리 | 🤖 가능 (A6 뒤) | 40분 |

### B. 전투 재설계 (구조 어필)
| ID | 할 일 | 추천 | 시간 |
|---|---|---|---|
| B1 | STEP 1 `CharacterActionController` | 🎯 본인 | 1.5시간 |
| B2 | STEP 2 `TargetSelector` + `BattleLog` → 재측정 | 🎯 본인 | 1시간 |
| B3 ⛔ | STEP 4 `BattleSetup`/`BattleSession` (PvP 전투의 전제) | 🎯 본인 | 2.5시간 |
| B4 | 테스트 씬 부트스트랩 + 측정 자동화 | 🤖 Claude (B3 뒤) | 40분 |

### C. 게임처럼 보이게 (영상용)
| ID | 할 일 | 추천 | 시간 |
|---|---|---|---|
| C1 | 사운드: `AudioPlayier is null` 원인(오디오 컴포넌트 빠진 프리팹) 정리 + 타격음·BGM 연결 | 본인 (에셋 선택) / 🤖 원인 목록 | 1시간 |
| C2 | `Animator.GotoState` 경고: 행동 이름과 애니메이터 상태 이름 불일치 목록 | 🤖 Claude가 목록 작성 → 본인 수정 | 20분 |
| C3 | 캐릭터 스폰 높이 / 착지 판정 B안 | 본인 | 20분 |
| C4 | PvP 클라이언트 화면 (방어덱·상대 찾기·결과) | 🎯 본인 | 2시간 |

### D. 제출물
| ID | 할 일 | 추천 | 시간 |
|---|---|---|---|
| D-1 | README 최종: 구조도·측정표·버그 이야기·네트워크/PvP·AI 활용 범위 | 🤖 초안 → 본인 검토 | 1시간 |
| D-2 | `Server/bin`, `obj` 추적 해제 (이미 .gitignore에 있는데 커밋돼 있음) | 🤖 가능 | 10분 |
| D-3 | 영상: 배터리 + UnityFight (전투, PvP, 온라인 저장) | 본인 | — |

### 시간이 모자랄 때 자르는 순서
A8 → C3 → B4 → B1 (B2·B3는 유지: B3가 PvP 전제, B2가 측정 숫자)
