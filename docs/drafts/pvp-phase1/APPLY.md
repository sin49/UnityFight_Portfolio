# PvP 1단계 초안 적용 가이드 (DB 교체 1단계: PvP는 v2 테이블에)

> 초안 작성·검증: Claude (2026-11-29). **11/30 Claude가 서버·클라이언트에 적용함** (파일 복사 + 등록 6줄씩). file 모드 왕복 8/8, 클라이언트 전송 스모크 PASS. 남은 것: 클라이언트 보내기 메서드·UI·전투 연결 (본인), mysql 모드 재확인.

## 검증된 것 (서버 복사본에 초안을 넣어서)
- 서버 빌드 오류 0, 클라이언트 초안은 실제 게임 어셈블리(`Assembly-CSharp.dll`) 기준 컴파일 오류 0
- `docs/online-recovery/test_pvp_roundtrip.py` — mysql·file 모드 둘 다 **8/8 통과**
  - 빈 방어덱 거절 / B 방어덱 저장 / A가 B를 상대로 찾음(자기 자신 제외) / 덱 스냅샷(id·레벨) 유지 / 승→1-0, 패→1-1 / 진짜 덱이 없으면 봇 / 서버 오류 0
  - 테스트 계정은 끝나면 자동 삭제 (v1 `accountinfojson` + v2 `account` → CASCADE로 `pvp_defense`)
- **Unity Play·클라이언트 UI는 미검증** (UI는 아직 없음)

## 파일

| 초안 | 넣을 위치 | 내용 |
|---|---|---|
| `PvpPackets.cs` | 서버 `Server/script/Packet/` **와** 클라이언트 `NetWorkManager/Packet/` (같은 파일 두 곳) | 패킷 6종(ID 12~17) + 직렬화 도우미 `PvpPacketIO`. 캐릭터는 기존 `PlayerData.Write/Read` 재사용 |
| `Server/PvpStore.cs` | 서버 `Server/script/` | `IPvpStore` + mysql(v2 테이블) / file 구현 + 봇 덱 |
| `Server/PvpPacketHandler.cs` | 서버 `Server/script/Packet/` | 요청 3종 처리 |
| `Client/PvpClientHandler.cs` | 클라이언트 `NetWorkManager/` | 응답 3종 → 이벤트(`DefenseSaved`, `OpponentFound`, `RecordUpdated`) |

## 등록 (각 1곳)

서버 `ServerPacketManager.Register()` 끝에:
```csharp
_makeFunc.Add(PvpPacketId.C_SavePvpDefense, MakePacket<C_SavePvpDefense>);
_handler.Add(PvpPacketId.C_SavePvpDefense, PvpPacketHandler.C_SavePvpDefenseHandler);
_makeFunc.Add(PvpPacketId.C_RequestPvpOpponent, MakePacket<C_RequestPvpOpponent>);
_handler.Add(PvpPacketId.C_RequestPvpOpponent, PvpPacketHandler.C_RequestPvpOpponentHandler);
_makeFunc.Add(PvpPacketId.C_ReportPvpResult, MakePacket<C_ReportPvpResult>);
_handler.Add(PvpPacketId.C_ReportPvpResult, PvpPacketHandler.C_ReportPvpResultHandler);
```
클라이언트 `ClientPacketManager.Register()` 끝에:
```csharp
_makeFunc.Add(PvpPacketId.S_PvpDefenseSaved, MakePacket<S_PvpDefenseSaved>);
_handler.Add(PvpPacketId.S_PvpDefenseSaved, PvpClientHandler.S_PvpDefenseSavedHandler);
_makeFunc.Add(PvpPacketId.S_PvpOpponent, MakePacket<S_PvpOpponent>);
_handler.Add(PvpPacketId.S_PvpOpponent, PvpClientHandler.S_PvpOpponentHandler);
_makeFunc.Add(PvpPacketId.S_PvpRecord, MakePacket<S_PvpRecord>);
_handler.Add(PvpPacketId.S_PvpRecord, PvpClientHandler.S_PvpRecordHandler);
```
- 번호는 `PvpPacketId` 상수(12~17). 기존 `PacketID` enum에 같은 이름을 이어 붙여 `(ushort)PacketID.C_SavePvpDefense`로 써도 됨 — 그 경우 enum 순서가 12부터 맞는지 확인 (현재 마지막 `C_SaveShop` = 11)

## 보내기 (클라이언트)
```csharp
NetworkManager.network.Send(PvpClientHandler.SaveDefense(uid, deck).Write());          // 방어덱 저장 (1~5명)
NetworkManager.network.Send(PvpClientHandler.RequestOpponent(uid).Write());            // 상대 찾기
NetworkManager.network.Send(PvpClientHandler.ReportResult(uid, oppUid, win).Write()); // 결과 보고
```
(실제로는 `GameManager`가 가진 `UnityNetWorkHandler`에 보내기 메서드를 추가하는 방식 — `UNITY-A-PATH.md` "보내기는 어디서?" 참고)
응답은 `PvpClientHandler`의 이벤트로 옴. 클라이언트는 `PacketQueue` → `NetworkManager.Update`(메인 스레드)에서 처리하므로 이벤트에서 UI를 바로 바꿔도 됨.
`OpponentFound`의 `Deck`(`List<PlayerData>`) → 재설계 STEP 4의 `BattleSetup.EnemyTypes`로.

## mysql 모드 주의
- PvP 테이블은 v2(`pvp_defense`, `account`). 계정 원본은 아직 v1이라, 방어덱 저장 시 그 uid의 `account` 행을 v1에서 자동으로 맞춤 (`EnsureAccountRow`)
- `SqlPvpStore`는 기존 `SqlTask`(공유 연결 + 전역 lock)와 달리 **호출마다 새 연결**을 씀 → DB 작업 A2(연결 풀링)를 먼저 보여주는 예. 면접 설명 포인트

## 테스트
```powershell
# 서버에 적용·빌드한 뒤 (기본 Server.dll 경로 사용)
$env:UNITYFIGHT_DB_PASSWORD = [System.Net.NetworkCredential]::new('', (Read-Host 'MariaDB password' -AsSecureString)).Password
try { python docs\online-recovery\test_pvp_roundtrip.py --storage mysql } finally { Remove-Item Env:UNITYFIGHT_DB_PASSWORD }
python docs\online-recovery\test_pvp_roundtrip.py --storage file --port 17881
```

## 이 초안에서 일부러 안 한 것
- 결과 검증(서버 시뮬레이션·리플레이): 클라이언트 보고를 신뢰. 면접에서 "실서비스라면"으로 설명
- 레이팅·매칭 범위: 무작위 1명. 전적만 기록
- 방어덱 캐릭터가 실제 보유 캐릭터인지 검증: 2단계(v2 `account_character`를 서버가 쓰기 시작한 뒤) 가능
