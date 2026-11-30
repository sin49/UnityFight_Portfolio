# 실제 Unity Online Play 검증 — 2026-10-20

**실제 Unity Editor Play + C# TCP Server + MariaDB로 데모 한 사이클과 저장·새 연결 재로그인을 확인했습니다.**
과거 비Unity 테스트를 재표현한 결과가 아니라 Windows Computer Use로 실제 Editor 화면을 조작한 결과입니다.

## 서버 실행이 막혔던 원인

현재 Server 프로젝트 복원 정보에는 NU1105 오류가 저장돼 있었고 ServerCore/obj/project.assets.json의 projectPath는 예전 D:/project/01Server 경로였습니다.
ServerCore.csproj와 Server.csproj 소스는 존재하며 참조도 맞습니다. 두 프로젝트의 복원 메타데이터가 맞지 않는 상태였습니다.
이 저장소에는 bin/obj 산출물이 tracked 상태로 남아 있어 과거 산출물 복원/checkout으로 옛 메타데이터를 다시 사용하는 문제가 생길 수 있습니다.
이전 TCP/DB 검증은 실제 실행으로 통과했으나, 그 사실만으로 이후의 Visual Studio 복원 상태까지 보장되지는 않습니다.

실행한 조치:

```powershell
dotnet restore Server/01Server/Server/Server.csproj --source C:/Users/ngo53/.nuget/packages --ignore-failed-sources -p:NuGetAudit=false
dotnet build Server/01Server/Server/Server.csproj --no-restore
```

기존 로컬 패키지 cache만 사용했습니다. package 버전 집합 변경 없음, csproj/서버 소스/DB schema/권한 변경 없음입니다.
최종 일반 bin 경로 build도 오류 0으로 통과했습니다. 기존 net7.0 지원 종료 경고는 남습니다.
이번에는 정상 복원 정보를 유지했습니다. 옛 HEAD의 obj 캐시로 되돌리지 않았습니다.
NuGetAudit=false는 이 오프라인 복원 명령에만 적용한 옵션이며 전역 설정 파일은 변경하지 않았습니다.

## 직접 실행한 범위

테스트 계정: **uitest20 / UID 6ad914fb551f**. 신규 테스트 계정 하나만 생성했고 기존 계정/테스트 계정을 삭제하지 않았습니다.

| 항목 | 실제 결과 |
| --- | --- |
| 서버 실행 | mysql 모드, 127.0.0.1:7777 listen |
| Title 온라인 선택 | 모드 선택 창 닫힘, TCP 연결 성공 |
| 계정 생성 | Unity 이름 입력 → packet 4 → MariaDB 생성 → packet 3 응답 |
| MainMenu | 서버 이름/UID, 대표 캐릭터, 스태미나 표시 |
| 캐릭터 | P01/P02/P03 Portrait·상세 Prefab·능력치 표시 |
| 인벤토리 | I01 Sprite와 설명 표시 |
| Stage JSON | Main0-0 상세/미션/적/보상 표시 |
| 편성 | P01/P02/P03 선택, batch 콘텐츠 로딩 |
| 전투 | StageTest에 Terrain·캐릭터·Animator 생성, 자동 전투 진행 |
| 결과 | Stage Clear, 3개 미션, 캐릭터 EXP/보상 표시 |
| 온라인 저장 | packet 1 → MariaDB 저장 → packet 5 account Save Complete |
| 메뉴 복귀 | MainMenu Scene의 스테이지 목록으로 복귀, 다음 스테이지 표시 |
| 새 연결 재로그인 | Play 종료/재시작 → 새 TCP 연결 → packet 0 UID 조회 → packet 3 응답 |
| 진행 유지 | P01 상세에서 EXP 100/120 확인 |
| DB 직접 확인 | 별도 읽기 전용 SELECT로 아래 저장값 확인 |

MariaDB 저장값:
- P01/P02/P03 EXP=100
- 계정 EXP=5, 저장 시 Stamina=25 (재접속 화면에서는 경과 시간 회복 후 26/30)
- Main0-0 미션 세 개 Clear=true
- Main0-1 잠금 해제
- I01 Amount=38529: 아래 수량 손실 문제에 해당하며 정상적인 대량 재화 보존이라고 판단하지 않습니다.

서버/TCP/Unity 이벤트 및 DB 직접 조회 로그는 이 폴더의 *.log, 전체 상태는 verification.json에 보관합니다.
read_saved_account.cs / read_saved_account.ps1는 새 테스트 계정의 저장값을 읽기 전용으로 확인하는 보조 도구이며 제품 Assets에는 넣지 않았습니다.

## 발견한 기존 문제 — 승인 전 수정하지 않음

### 1. 재화 수량 손실 및 메뉴마다 테스트 재화 추가

- Assets/_Project/Scripts/UI/Menu/Main/MainMenuUI.cs:61, Start에서 Account.SetMoney(9999999)를 호출합니다.
- Assets/_Project/Scripts/Object/dataclass.cs의 item.Write는 int Amount의 바이트 중 sizeof(ushort)만 복사하고 Read도 UInt16입니다. 서버 GameData.Item도 같은 16비트 계약을 사용합니다.
- 이번 전투 저장 전 I01=9999999+2=10000001이었고, DB에는 하위 16비트인 38529가 저장됐습니다.
- 재로그인 후 MainMenu.Start가 다시 9999999를 추가하므로 화면에서는 10038528로 표시됐습니다.

최소 정리 후보는 강제 테스트 지급을 명시적 테스트 도구로 격리하는 것입니다. 정상 재화가 65535를 넘을 수 있다면 Client/Server 수량 wire format과 기존 저장/클라이언트 호환성을 함께 정해야 합니다.
이번에는 지급 코드·balance·packet 계약을 수정하지 않았습니다. 수정 범위와 정책 확인 후 진행해야 합니다.

### 2. 전투 SFX 연결

GameCharacter.Act, Assets/_Project/Scripts/Object/Character/basic/GameCharacter.cs:385에서 `AudioPlayier is null` 로그가 나왔습니다.
기존 Audio 필드/재생기 연결 문제이며 이번 실행의 전투·클리어는 진행됐습니다. 정상적인 타격음 재생까지 통과했다고 주장하지 않습니다.

### 3. 상세 모델 방향

P01은 앞을 향했지만 P02/P03 상세 모델은 뒤를 향해 표시됐습니다. Prefab 로드는 성공했으며 표시 방향 문제입니다.
캐릭터별 원본 asset이나 preview 회전값 확인이 필요합니다. Prefab/Animator/콘텐츠는 변경하지 않았습니다.

### 4. 기타 및 미검증

기존 missing-script 경고가 있습니다. 원인 오브젝트를 일괄 삭제/수정하지 않았습니다.
수동 궁극기·전체 스킬 조작, 강화/구매, I02~I05 소유 아이템 UI, 장시간 플레이/원격망은 미검증입니다.
Main0-1은 기존 조사상 TerrainDataName=null인 별도 이슈가 있어 이번에 해당 전투는 시작하지 않았습니다.
이번 자동 전투만으로 모든 콘텐츠/모든 Addressables asset을 검증했다고 표현하면 안 됩니다.

## 사용자가 서버를 켜는 방법

실행 대상은 `Server/01Server/Server/Server.csproj` 콘솔 프로젝트입니다. ServerCore는 참조 library이며 01dummyclient는 서버가 아닙니다.
솔루션을 연 경우 Server를 시작 프로젝트로 선택합니다. 기본 옵션은 file 모드이므로 MariaDB를 사용하려면 --storage mysql과 환경 변수가 필요합니다.

저장소 root PowerShell에서:

```powershell
dotnet build Server/01Server/Server/Server.csproj --no-restore
$env:UNITYFIGHT_DB_PASSWORD = [System.Net.NetworkCredential]::new('', (Read-Host 'MariaDB password' -AsSecureString)).Password
try {
    dotnet Server/01Server/Server/bin/Debug/net10.0/Server.dll --storage mysql --host 127.0.0.1 --port 7777
}
finally { Remove-Item Env:UNITYFIGHT_DB_PASSWORD -ErrorAction SilentlyContinue }
```

해당 터미널에서 실행해야 환경 변수가 전달됩니다. 비밀번호를 코드/문서에 적거나 Windows 전역 환경 변수를 바꿀 필요는 없습니다.
이번에 띄운 임시 서버와 Unity Play는 검증 후 종료했습니다.
원래 로컬 로그인 캐시는 byte 동일하게 복원했습니다. 새 테스트 계정은 MariaDB에 남아 있습니다. 원래 캐시가 Standalone UID이면 온라인에서 유효하지 않을 수 있으므로 테스트하려면 위 UID를 연결하거나 별도 신규 계정을 사용합니다.

## 변경 범위와 판단

- 제품 Server/Client C# 소스 197개: 테스트 시작 시 SHA256과 동일.
- 기존 콘텐츠·Scene·Prefab·Addressables Settings: 임의 편집 없음. 사용자 기존 수정은 유지했습니다.
- 작업용 read-only DB 검증 스크립트와 이 폴더의 보고서/로그만 추가.
- 서버 obj/bin은 현재 위치에 맞게 복원/빌드된 산출물을 유지했습니다. 소스 변경과 별개이며 이를 포트폴리오 소스 변경으로 설명하지 않습니다.

포트폴리오에는 “Unity Play에서 계정 생성·로그인·전투 결과 저장·재로그인 및 MariaDB 저장값 확인”이라고 표현할 수 있습니다.
재화 수량 손실과 강제 지급 등 발견한 문제가 있으므로 “모든 계정 데이터의 무손실 저장/전체 서비스 검증 완료”라고 표현하면 안 됩니다.
