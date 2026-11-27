# PacketQueue 실효성 및 성능 비교

2026-10-19. **최종 판단: 실제 서버는 기존 직접 처리 구조를 유지합니다. 제품 코드 변경 없음.**
공용 PacketQueue는 다중 클라이언트 성능을 악화시켰으며, 세션별 큐는 일관된 개선을 입증하지 못했습니다.
실험 코드는 이 문서 디렉터리에만 보관하고 실행 파일/복제 ClientSession은 gitignore된 .online-recovery/packetqueue에 생성합니다.

## 1. 기존 실제 실행 흐름

1. ServerCore/Listener.cs `Init`(14): 기본 pending accept 10개, backlog 100으로 Listen. `OnAcceptCompleted`(53)에서 SessionManager.Generate → Session.Start → OnConnected → 다음 RegisterAccept.
2. ServerCore/Session.cs `Start`(72), `RegisterRecv`(173): SocketAsyncEventArgs ReceiveAsync 등록. 동기 완료면 OnRecvCompleted가 현재 스레드에서 직접 실행될 수도 있습니다.
3. `OnRecvCompleted`(194) → PacketSession.OnRecv(15): size 헤더로 완성된 packet을 순서대로 분리합니다.
4. Server/script/ClientSession.cs `OnRecvPacket`(22) → PacketManager.OnRecvPacket(this, buffer).
5. Server/script/Packet/ServerPacketManager.cs `OnRecvPacket`(40): ID lookup → MakePacket.Read로 DTO 파싱 → callback이 없으므로 `HandlePacket`(67)을 즉시 호출.
6. PacketHandler의 생성(127)/UID 조회(263)/저장(317)이 LocalTask 파일 I/O 또는 SqlTask를 동기 실행하고 Session.Send로 응답을 보냅니다.
7. handler가 반환된 다음에야 OnRecvCompleted가 버퍼 커서를 진행하고 다음 RegisterRecv를 호출합니다. Send는 별도의 기존 송신 queue/SendAsync를 사용합니다.

따라서 이 서버에 별도 packet worker/main-loop dispatch가 존재하는 것은 아닙니다. 일반적으로 socket 완료 스레드에서 handler가 실행되며 동기 완료 경로에서는 현재 호출 스레드에서 실행됩니다.
같은 session은 한 번의 수신 등록 및 packet 분리 루프를 통해 순서대로 처리하고, 서로 다른 session의 handler는 동시에 실행될 수 있습니다.

## 2. PacketQueue / JobQueue가 현재 안 쓰이는 이유

- Server/script/PacketQueue.cs(10)는 선언과 내부 JobQueue 생성만 있습니다. 제품 코드에는 이 클래스 생성·Push·Enter·Broadcast·Flush 호출부가 없습니다.
- `Push`(15)는 JobQueue.Push에 위임합니다. 나머지 Enter/Broadcast/Flush는 session 목록과 송신 segment 목록을 관리합니다. 완성된 수신 packet을 저장하는 API가 아닙니다.
- `Flush`(19)는 모은 segment를 각 session에 보내고 해당 session들을 목록에서 제거한 뒤 segment를 비웁니다. 지속적인 수신 처리 loop로 그대로 사용할 수 없습니다.
- JobQueue.Push(18)는 lock으로 enqueue하고, 첫 호출자가 곧바로 Flush(33)를 실행합니다. 전용 worker/thread/timer가 없으며 Program.Main은 listen 후 sleep합니다.
- 따라서 큐를 단순 연결해도 DB 작업을 수신 스레드에서 분리하지 못합니다. 사용되지 않은 과거 의도는 이력/코드만으로 확정할 수 없습니다. 학습용 송신 batching/직렬 실행 뼈대가 연결되지 않은 상태로 보는 것은 추정입니다.
- Unity Client의 NetworkManager.Update → Client PacketQueue.PopAll은 별도 클래스이며 실제로 쓰입니다. 이번 서버 실험 대상과 혼동하지 않았고 변경하지 않았습니다.

연결 후보는 이미 제공되는 PacketManager.OnRecvPacket의 `onRecvCallback`입니다.
DTO 파싱을 수신 callback 안에서 끝낸 다음 `(session, packet)` 작업을 enqueue하고 큐 안에서 HandlePacket을 호출하는 위치가 적절합니다.
raw ArraySegment를 나중에 사용하도록 그대로 캡처하면 RecvBuffer.Clean(33)의 버퍼 재사용/복사 후 잘못된 데이터를 읽을 수 있습니다.

## 3. 비교한 세 방식

| 방식 | 실험 내용 |
| --- | --- |
| direct | 제품 ClientSession 원본 그대로 직접 dispatch |
| global | static PacketQueue 하나, 파싱된 DTO 처리 작업을 기존 Push에 전달 |
| session | ClientSession마다 PacketQueue 하나, 동일한 Push 처리 |

기존 PacketQueue.Push/JobQueue 자체를 그대로 사용했습니다. Enter/Broadcast/Flush 송신 batching은 사용하지 않았습니다.
새 worker, async DB, protocol, connection pool 정책, SQL/schema, Listener, Client UI는 변경하지 않았습니다.
실험 큐 작업 안에는 기존 ClientSession과 같은 오류 응답 처리를 넣었습니다. 작업이 지연 실행되면 원래 OnRecvPacket 외부 try/catch만으로는 handler 예외를 잡을 수 없기 때문입니다.

## 4. 측정 조건과 결과

- Windows 11, 논리 CPU 16개, net7.0, 현재 설치된 SDK 10.0.401/compiler. 상세 환경과 source SHA256은 environment.json.
- 실제 서버 소스와 원래 Program.Main을 사용한 별도 실행 파일. 세 방식 모두 Console.SetOut(TextWriter.Null)로 콘솔 출력만 억제했습니다. 실제 콘솔 출력 비용을 포함한 운영 성능은 아닙니다.
- localhost의 실제 TCP, packet ID 0 UID 조회 → ID 3 계정 응답. File과 MariaDB를 별도 순차 측정했습니다.
- 각 조건 0.6초 warmup 후 3초 부하 × 3회. 세 방식·조건을 고정 seed로 섞어 순차 실행했습니다. 합계 54회.
- 단일 client/미완료 요청 1개, 8 clients/각 1개, 8 clients/각 8개 burst 전송. 기존 테스트 UID 두 개를 교차 조회하며 응답 UID 순서를 확인했습니다.
- warmup 제외 **정상 응답 633,889건, 오류/검출된 순서 불일치 0건**. 같은 UID끼리의 요청은 protocol상 별도 correlation ID가 없어 서로 구별할 수 없습니다.
- 응답 지연은 Client send 직전부터 전체 response 수신/UID 확인까지입니다. nearest-rank p95를 사용합니다.
- 아래 수치는 3회 시행의 중앙값입니다. 평균 열은 각 시행의 평균 지연 중앙값, p95 열은 각 시행 p95의 중앙값이며 전체 표본을 합친 p95가 아닙니다. 원본 및 처리량 min/max는 *-raw.json과 summary.json에 보관합니다.
- CPU는 Windows GetProcessTimes의 서버 프로세스 user+kernel 시간입니다. 표에서는 전체 16 logical CPU 기준으로 정규화했습니다. DB 프로세스·부하 client CPU는 미측정입니다.

| 저장 | Client / 동시 요청 | 방식 | 요청/초 | 평균 ms | p95 ms | 서버 CPU % |
| --- | --- | --- | ---: | ---: | ---: | ---: |
| file | 1 / 1 | direct | 1,975 | 0.502 | 0.765 | 6.41 |
| file | 1 / 1 | global | 2,022 | 0.491 | 0.733 | 6.69 |
| file | 1 / 1 | session | 1,933 | 0.515 | 0.756 | 6.61 |
| file | 8 / 1 | direct | 10,599 | 0.752 | 1.179 | 38.11 |
| file | 8 / 1 | global | 2,849 | 2.785 | 3.180 | 8.39 |
| file | 8 / 1 | session | 10,781 | 0.739 | 1.133 | 37.69 |
| file | 8 / 8 | direct | 11,863 | 2.893 | 5.302 | 38.99 |
| file | 8 / 8 | global | 2,873 | 20.317 | 23.146 | 7.79 |
| file | 8 / 8 | session | 11,604 | 2.972 | 5.515 | 37.72 |
| mysql | 1 / 1 | direct | 1,299 | 0.767 | 1.059 | 4.30 |
| mysql | 1 / 1 | global | 1,332 | 0.742 | 1.023 | 4.07 |
| mysql | 1 / 1 | session | 1,327 | 0.751 | 1.036 | 4.20 |
| mysql | 8 / 1 | direct | 1,804 | 4.428 | 5.481 | 5.88 |
| mysql | 8 / 1 | global | 1,576 | 5.035 | 5.801 | 5.14 |
| mysql | 8 / 1 | session | 1,792 | 4.431 | 5.498 | 5.59 |
| mysql | 8 / 8 | direct | 1,733 | 20.570 | 37.357 | 4.62 |
| mysql | 8 / 8 | global | 1,611 | 36.407 | 39.819 | 4.63 |
| mysql | 8 / 8 | session | 1,727 | 20.678 | 37.208 | 5.12 |

File 8 clients/각 1개에서 공용 큐는 10,599 → 2,849 req/s, p95 1.179 → 3.180ms였습니다.
각 8개 burst에서는 p95 5.302 → 23.146ms였습니다. 독립적인 File handler까지 하나씩 실행시키는 공용 큐의 head-of-line 지연과 일치하는 결과입니다.

MariaDB 8 clients/각 1개에서도 1,804 → 1,576 req/s, p95 5.481 → 5.801ms로 개선되지 않았습니다.
SqlTask.LoadDBsql(18), UpdateDBUID2(149), insertDBsql(166)은 static _lock 안에서 Open/Execute/Close를 수행하여 계정 DB 작업을 직렬화합니다. 큐를 더한다고 DB 동시 실행이 늘어나지 않습니다.
동기 DB 작업과 lock 대기가 수신 callback을 점유하는 것은 코드상 확정이며, 이 측정은 SQL 실행시간과 lock 대기시간을 따로 분해하지는 않았습니다.

세션별 큐의 File 8 clients/각 1개 처리량은 10,781 req/s였지만 원본 3회 범위 9,457~10,806과 겹칩니다. 단일 client 및 burst에서는 중앙값이 오히려 낮았습니다.
원래 같은 session의 수신 handler가 직렬 실행되므로 큐가 할 일을 거의 추가하지 않고 lock/closure 비용만 추가할 수 있습니다. 현재 자료로 안정적인 이득을 주장하지 않습니다.
공용 큐의 낮은 CPU 수치에는 처리량 감소가 동반됩니다. CPU 감소만으로 효율 개선이라고 해석하지 않습니다.

## 5. 지연 / 락 / 안전성 / 순서 검토

| 항목 | 확인 내용 |
| --- | --- |
| 큐 지연 | global은 모든 session이 하나의 drainer를 기다립니다. 느린 DB/파일 작업이 다른 client까지 지연시킵니다. 무제한 입력을 감당하는 backpressure는 없습니다. |
| 락 경합 | 기존 SqlTask static lock에 더해 JobQueue enqueue/dequeue lock이 추가됩니다. action은 queue lock 밖에서 실행되지만 작업 자체는 직렬입니다. 개별 lock 대기시간은 미계측입니다. |
| 실행 스레드 | 첫 Push 호출자가 drain합니다. 수신과 DB 작업의 실행 스레드 분리를 보장하지 않습니다. per-session 큐는 현재 수신 흐름에서 대체로 즉시 inline 실행입니다. |
| 메모리 수명 | 파싱된 DTO를 enqueue해야 합니다. 재사용되는 수신 버퍼의 segment를 복사 없이 보관하면 안 됩니다. |
| 리스트 안전성 | PacketQueue의 Enter/Broadcast/Flush는 자체 lock이 없습니다. 사용한다면 동일 직렬 실행 경로로 호출하도록 소유권 규칙이 필요합니다. |
| 예외 | JobQueue.Flush의 action.Invoke(41)에서 예외가 탈출하면 _flush가 true로 남아 다음 Push도 drain하지 않습니다. 실제 probe로 재현했습니다. queue 작업 내부 catch가 필요합니다. 제품의 미사용 JobQueue는 이번에 수정하지 않았습니다. |
| 순서 | Queue enqueue 순서는 유지되지만 TCP가 다른 session 간 순서를 정의하지는 않습니다. 각 session의 교차 UID burst 응답은 검사에 통과했습니다. 다른 session이 같은 계정을 저장하는 순서/소유권까지 해결하는 큐는 아닙니다. |
| 연결 종료 | 대기 작업이 disconnect 이후 실행될 수 있습니다. 도입 시 폐기/취소 정책을 별도로 정해야 합니다. 이번 실험은 장시간 disconnect storm을 검증하지 않았습니다. |
| 현재 공유 상태 | sqlSetting/conn의 lock 없는 최초 lazy 생성, 계정 밖 SQL 등 기존 문제를 큐 도입만으로 해결했다고 볼 수 없습니다. 이번 benchmark는 단일 warmup으로 초기 DB 연결을 준비했습니다. |

예외 probe: jobqueue-exception-probe.log.
수신 길이 검사/비정상 packet, 공유 계정 동시 쓰기, 자동 재접속/취소, queue 길이 제한은 후속 검토 대상이며 이번에 기능을 바꾸지 않았습니다.

## 6. Listener 접속 큐와의 구분

Listener가 처리하는 것은 새 연결 accept이고, PacketQueue 후보가 처리하는 것은 연결 후 packet handler입니다.
주석 처리된 SocketQueue/PlustSocket을 복원해도 DB handler 자체의 동기 실행/직렬 lock 문제가 해결되지는 않습니다.
이번에는 접속 폭주, accept 처리량, backlog 포화는 측정하지 않았습니다. 과거 Listener 확장 실패 원인은 이번 측정으로 소급 확정하지 않습니다.

## 7. 기능 회귀 검사

- 제품 Server/ServerCore build --no-restore PASS, 오류 0. 기존 NETSDK1138 경고가 있습니다.
- 실험 3개 compile PASS. 기존 Newtonsoft/System.Runtime 참조 관련 CS1701 경고가 있습니다.
- direct/global/session 모두 File 및 MariaDB 계정 생성 → 저장(EXP37) → 재조회 → 새 연결 후 조회 PASS.
- File 테스트 JSON의 실제 저장값도 기존 자동 검사로 확인했습니다.
- 원본 서버에서 실제 Client NetworkManager/packet/queue 소스를 링크한 기존 transport smoke PASS: 생성·저장(EXP41)·조회·재접속·중복 종료·Standalone no-connect.
- 이 transport smoke는 Unity API/GameManager/계정 컨테이너를 test double로 대체합니다. Unity Play 전체 검증은 아닙니다.
- DB/schema/권한 변경, 기존 계정 삭제 없음. 새 테스트 UID는 file-regressions.json / mysql-regressions.json에 기록했습니다. 기존 조회용 MariaDB UID는 변경하지 않았습니다.
- 테스트 서버 프로세스는 종료됐습니다. tracked bin/obj의 테스트 빌드 변경은 복원하여 최종 제품 diff에서 제외합니다.

## 8. 적용 판단 및 변경 파일

**서버 PacketQueue는 도입하지 않습니다. 기존 ClientSession → PacketManager → PacketHandler 직접 처리와 미사용 학습 코드 모두 보존합니다.**
공용 큐는 다중 client에서 느렸고 세션별 큐는 개선을 입증하지 못했습니다. 실험한 계정 왕복은 모두 유지됐지만 기존 JobQueue의 예외 정지 문제 등 추가 계약이 필요하므로 안정성 개선도 입증되지 않았습니다.

최종 추가 파일은 docs/packetqueue-analysis 안의 README, build_variants.ps1, BenchmarkEntry.cs, benchmark.py, regressions.py, summarize.py, environment/summary/raw/regression JSON, table.md 및 실행 로그뿐입니다.
제품 Server/Client/DB 설정·프로토콜·Addressables·Standalone 경로의 소스 변경은 없습니다.

## 9. 재현과 미검증 범위

프로젝트 root PowerShell에서 (기존 SDK/reference/package cache 필요):

```powershell
dotnet build Server/01Server/Server/Server.csproj --no-restore
./docs/packetqueue-analysis/build_variants.ps1
python docs/packetqueue-analysis/benchmark.py --backend file
# MariaDB용 환경 변수는 서버 실행과 같은 프로세스에 안전하게 입력합니다.
$env:UNITYFIGHT_DB_PASSWORD = [System.Net.NetworkCredential]::new('', (Read-Host 'MariaDB password' -AsSecureString)).Password
try {
    python docs/packetqueue-analysis/benchmark.py --backend mysql
    python docs/packetqueue-analysis/regressions.py --backend mysql
}
finally { Remove-Item Env:UNITYFIGHT_DB_PASSWORD -ErrorAction SilentlyContinue }
python docs/packetqueue-analysis/regressions.py --backend file
python docs/packetqueue-analysis/summarize.py
dotnet .online-recovery/packetqueue/direct/Benchmark.dll --probe-jobqueue
```

MariaDB benchmark는 environment.json의 기존 테스트 UID 두 개가 존재해야 합니다. 다른 환경에서는 파일의 UID 목록을 자신의 테스트 계정에 맞춰야 합니다. 비밀번호는 문서/스크립트에 저장하지 않습니다.
장시간 부하, 실제 원격망, 수백/수천 client, 혼합 조회/쓰기 부하, DB CPU/IO, GC/할당량/개별 lock wait, 전용 worker queue/async DB, 비정상 packet/접속 폭주는 미검증입니다.
로컬 Python 부하 발생기의 성능과 GIL, 짧은 warmup/측정 구간 및 노트북 상태에 영향을 받는 결과이며 운영 용량이나 보편적인 성능 배수로 일반화하지 않습니다.
Unity에서 Online 계정 생성/UID 로그인·저장·재접속 및 Standalone 무접속 동작의 직접 확인은 별도로 필요합니다. 이번에 Unity Editor/Scene을 실행하거나 모드 UI를 수정하지 않았습니다.
