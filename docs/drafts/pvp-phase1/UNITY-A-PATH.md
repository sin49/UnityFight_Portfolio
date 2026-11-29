# PvP 전투를 Unity에 붙이기 — A 경로 (재설계 전, 가짜 스테이지 데이터)

> 2026-11-29 Claude 정리. 코드 위치를 읽고 쓴 가이드이며 **Unity Play 미검증**. 구현은 본인.
> 목표: 받은 상대 덱(`S_PvpOpponent.Deck`)으로 기존 전투를 그대로 돌린다. 이후 재설계 STEP 4(B 경로)에서 `BattleSetup`으로 대체.

## 전체 흐름

```text
PvP 화면 "상대 찾기" → C_RequestPvpOpponent
  → PvpClientHandler.OpponentFound(S_PvpOpponent)
  → PvpSession.Begin(상대 uid, 이름)                         ← PvP 중인지 기억
  → 가짜 StageInformation 만들기 (적 = 상대 덱)
  → LoadManager.instance.loadgame(가짜 StageData, 가짜 info, 내 공격덱)   ← 기존 경로 그대로
전투 종료
  → 승리: Stage.StageClear 안에서 PvP면 보상·저장 건너뛰고 C_ReportPvpResult(win)
  → 패배: StagePlaying의 패배 분기에서 PvP면 C_ReportPvpResult(lose)
  → S_PvpRecord → 결과 화면에 전적 표시
```

## 1. PvP 상태 하나 (새 파일, 예: `Battle/PvpSession.cs`)
```csharp
public static class PvpSession
{
    public static bool Active { get; private set; }
    public static string OpponentUid { get; private set; }
    public static string OpponentName { get; private set; }
    public static void Begin(string uid, string name) { Active = true; OpponentUid = uid; OpponentName = name; }
    public static void End() { Active = false; OpponentUid = OpponentName = null; }
}
```
전투 코드가 "지금 PvP인가"를 알 수 있는 유일한 입구. 메뉴로 돌아갈 때(`BackStage`) `End()`.

## 2. 가짜 스테이지 데이터 (PvP 화면 쪽)
`StageInformation`(`UI/Menu/Stage/StageInformation.cs`)의 필드를 이렇게 채움:
```csharp
StageInformation MakePvpStage(List<PlayerData> enemyDeck)
{
    var info = new StageInformation
    {
        ID = "Pvp",
        name = "PvP",
        waveNumber = 1,
        SpawnCharacterList = new List<CharacterData>(enemyDeck),   // PlayerData는 CharacterData를 상속 → 레벨·등급 그대로
        spawn = new List<spawnInformation>(),
        StaminaNeed = 0,
        rewardlist = new List<StageReward>(),
        TerrainDataName = "Main0",                                   // 비우면 Main0-1처럼 발판이 안 생김
    };
    for (int i = 0; i < enemyDeck.Count; i++)
        info.spawn.Add(new spawnInformation(i));                     // index i, 1마리, 1라운드
    return info;
}
// loadgame의 첫 인자: new StageData { ID = "Pvp", name = "PvP" }
```
- `LoadManager.loadingGamesceneAsync`가 `SpawnCharacterList`의 id로 프리팹·JSON·애니메이터를 불러오고 `set_Character(정보, 상대 PlayerData)`로 **상대 레벨 그대로** 적 캐릭터를 만듦
- 적 팀 설정·방향·풀링은 기존 `create_enemy`가 처리

## 3. ⚠ 기존 코드에서 고쳐야 할 1곳 — 한 웨이브에 적 종류 1개만 나옴
`Stage.create_enemy_List(int roundnumber)` (`Manager/Stage.cs`):
```csharp
for (int i = 0; i < info.spawn.Count; i++)
{
    if (info.spawn[i].round != roundnumber) continue;
    for (int n = 0; n < info.spawn[i].number; n++)
        EnemySpawn.Add(Enemies[info.spawn[i].index]);
    break;      // ← 이 라운드의 첫 항목만 쓰고 끝냄
}
```
- 지금 스테이지 JSON은 라운드마다 항목이 1개라 드러나지 않았음. PvP는 1라운드에 3~5종이라 **`break` 때문에 상대 덱의 첫 캐릭터만 나옴**
- `break`를 지우면 해결. 기존 스테이지는 라운드당 항목이 1개라 동작 변화 없음 → 작업 기록 버그 #18 후보

## 4. 결과 처리
**승리** — `Stage.StageClear()` 맨 앞:
```csharp
if (PvpSession.Active)
{
    GameManager.instance.SendPvpResult(PvpSession.OpponentUid, true);   // 아래 "보내기" 참고
    // WinCanvas에 보상 대신 "승리" + 전적(PvpClientHandler.RecordUpdated에서 받음) 표시
    // 보상·EXP·스태미나 차감·계정 저장(saveAccountcorutine)은 하지 않음
    return;
}
```
**패배** — `Stage.StagePlaying()`의 `PlayerCreated.Count == 0` 분기, `LoseCanvas.SetActive(true)` 옆에서 같은 보고(`false`).
**시간 초과** — 지금은 시간 초과가 `StageClear()`로 가서 **승리로 처리됨**(버그 #3). PvP에서는 패배로 보고하도록 `StagePlaying` 루프 뒤 `StageClear()` 호출 전에 `PvpSession.Active`면 패배 처리. (재설계 `BattleFlow`가 TimeOver로 정식 해결)

## 5. 서버 없이 (Standalone 모드)
`S_PvpOpponent`를 기다리는 대신 클라이언트에서 봇 덱(서버 `PvpStore.RandomBot`과 같은 구성: p01~p04 중 3명, LV 5)을 만들어 같은 흐름으로 시작. 결과 보고는 생략하고 로컬 전적만 표시.

## 6. PvP 화면 (최소)
- 메인 메뉴 PvP 버튼 → 패널: [방어덱 편집] [상대 찾기] [전적 n승 m패]
- 방어덱 편집: `CharactersSelectUI` 재사용, 시작 버튼 대신 `SaveDefense(uid, 선택한 PlayerData 목록)`
- 상대 찾기 → 상대 이름·덱 미리보기 → [공격덱 선택] → [전투 시작]
- 이벤트 구독은 패널 `OnEnable`, 해제는 `OnDisable` (오늘 고친 핸들러 누적과 같은 실수 방지)

## 확인 순서 (Play)
1. 서버 file 모드로 계정 2개 → B 방어덱 저장 → A 상대 찾기에 B가 나오는지
2. A 전투: 상대 캐릭터 **전원**이 오른쪽 밖에서 들어오는지(3번 수정 확인), 레벨이 상대 저장값인지
3. 승리/패배/시간 초과 각각 전적이 맞게 오르고, 보상·스태미나가 바뀌지 않는지
4. 결과 화면 → 메뉴 복귀 후 일반 스테이지가 평소처럼 보상을 주는지 (`PvpSession.End()` 확인)

## 보내기는 어디서?
클라이언트는 `GameManager`가 가진 `UnityNetWorkHandler network`(private)를 통해 `NetworkManager.Send`로 보냄 (`NetworkManager.cs`의 `UnityNetWorkHandler` 클래스에 계정 저장 등 기존 `Try…` 메서드가 있음).
같은 방식으로 `UnityNetWorkHandler`에 PvP 보내기 3개를 추가하고, `GameManager`에 얇은 공개 메서드(`SendPvpDefense`, `RequestPvpOpponent`, `SendPvpResult`)를 두는 것을 추천. UID는 `GameManager.instance.Account`에서.
