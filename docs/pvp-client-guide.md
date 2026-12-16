# PvP 클라이언트 가이드: 한 판이 결과 화면까지 (12/14)

> 서버 패킷 6개, 봇 덱, `PvpClientHandler` 이벤트, `LoadManager.LoadPvP` 로딩은 이미 있음. 남은 건 **메뉴 → 덱 고르기 → 전투 → 결과 보고 → 결과 화면**.
> 🎯 = 본인, 🤖 = Claude (체크·테스트).

## 먼저 알아 둘 숨은 연결
| 무엇 | 어디 | 왜 신경 써야 하나 |
|---|---|---|
| 싱글 모드 | `GameManager.singlemode` (`TitleScreen`에서 서버 연결 실패 시 true) | `NetworkManager.Send`가 **예외를 던짐** (12/17 정정: "조용히 무시"는 틀린 설명이었음). 싱글 모드뿐 아니라 연결이 끊긴 경우도 같음 → PvP 입구에서 `singlemode \|\| !OnServerConnect`로 막고 "서버 연결 필요" 안내 |
| 정적 이벤트 | `PvpClientHandler.OpponentFound`/`RecordUpdated`/`DefenseSaved` (static) | 메뉴 UI가 `+=` 하고 씬을 떠나면 파괴된 오브젝트가 계속 구독 → 다음 응답 때 `MissingReferenceException`. **`OnEnable`에서 `+=`, `OnDisable`에서 `-=`** |
| 응답 스레드 | `NetworkManager.Update`가 큐를 메인 스레드에서 처리 | 이벤트 안에서 UI·씬을 바로 만져도 됨 |
| `LoadManager` 수명 | Title 씬의 `GameManager` 오브젝트(`DontDestroyOnLoad`) | 전투 씬에서도 살아 있음 → 결과 보고·응답 대기를 `LoadManager`가 맡아도 됨 |
| 전투 끝 처리 | `Stage.OnBattleEnded`: `Setup.Finished`가 있으면 **`UICanvas` 등을 끄고 바로 넘김** (`WinCanvas`/`LoseCanvas` 안 씀) | PvP 결과 UI는 `UICanvas` **밖**의 별도 캔버스에 둬야 보임 |
| 덱 고르기 UI | `CharactersSelectUI.StartButtonInput` → `LoadManager.loadgame(selectStage, info, …)` | 스테이지 전용. `ActiveSelectUI(StageData, StageInformation)`도 `selectStage.name`을 씀 → PvP 모드 분기 필요 |
| 봇 | 서버 `PvpStores.RandomBot` (p01~p04 중 3명, LV5) | 방어 덱을 저장한 사람이 없어도 상대가 나옴 → **방어 덱 저장은 마지막에 해도 시연 가능** |

## P-1. 보내기 입구 (작음)
`GameManager.network`(`UnityNetWorkHandler`)가 private이라 PvP 패킷을 보낼 길이 없음.
```csharp
// UnityNetWorkHandler
public void Send(IPacket packet) => network.Send(packet.Write());
// GameManager (partial 아무 데나)
public void SendPacket(IPacket packet) => network.Send(packet);
public string UID => Account.uid;
```

## P-2. 덱 고르기 화면을 PvP에서도 쓰기
`CharactersSelectUI`에 "확인을 누르면 무엇을 할지"를 밖에서 넘기는 모드 하나:
```csharp
System.Action<PlayerData[]> onConfirm;   // null이면 기존 스테이지 동작
public void ActiveSelectUI(string title, System.Action<PlayerData[]> confirm)
{
    selectStage = null; info = null; onConfirm = confirm;
    staginfoText.text = title;
    if (!gameObject.activeSelf) gameObject.SetActive(true);
    sortNCreateCharacterList();
}
// 기존 ActiveSelectUI(StageData, StageInformation) 첫 줄에 onConfirm = null;
// StartButtonInput 마지막:
if (onConfirm != null) onConfirm((PlayerData[])list.Clone());
else LoadManager.instance.loadgame(selectStage, info, (PlayerData[])list.Clone());
```
- 기존 오버로드에서 `onConfirm = null`을 꼭 넣기. 안 넣으면 PvP 한 번 연 뒤 스테이지 시작 버튼이 PvP로 감

## P-3. PvP 메뉴 (최소)
메인 메뉴에 PvP 버튼 → 작은 패널 `PvpMenuUI`: **상대 찾기**, **방어 덱 저장**, 전적 글자.
```csharp
public class PvpMenuUI : MonoBehaviour
{
    public CharactersSelectUI SelectUI;
    public TextMeshProUGUI RecordText;
    PlayerData[] attackDeck;

    void OnEnable()  { PvpClientHandler.OpponentFound += OnOpponent; PvpClientHandler.DefenseSaved += OnSaved; }
    void OnDisable() { PvpClientHandler.OpponentFound -= OnOpponent; PvpClientHandler.DefenseSaved -= OnSaved; }

    public void FindOpponentButton()   // 공격 덱 고르고 → 상대 요청
    {
        if (GameManager.instance.singlemode) { GameManager.instance.ActiveWarning("PvP는 서버 연결이 필요합니다."); return; }
        SelectUI.ActiveSelectUI("PvP 공격 덱", deck =>
        {
            attackDeck = deck;
            GameManager.instance.SendPacket(PvpClientHandler.RequestOpponent(GameManager.instance.UID));
        });
    }
    void OnOpponent(S_PvpOpponent o)
    {
        if (attackDeck == null || o.Deck.Count == 0) return;
        LoadManager.instance.LoadPvP(o, attackDeck);
    }
    public void SaveDefenseButton() =>
        SelectUI.ActiveSelectUI("PvP 방어 덱", deck =>
            GameManager.instance.SendPacket(PvpClientHandler.SaveDefense(GameManager.instance.UID, new List<PlayerData>(deck))));
    void OnSaved(bool ok, string msg) => GameManager.instance.ActiveWarning(ok ? "방어 덱 저장 완료" : msg);
}
```
- 상대 찾기를 두 번 누르면 응답이 두 번 와서 로딩이 두 번 걸릴 수 있음 → 요청 중 플래그 하나(`OnOpponent`에서 `attackDeck = null`로 소비)
- `ActiveWarning(string, Action a = null)`이라 두 번째 인자는 생략 가능

## P-4. 결과 보고 + 결과 화면
`LoadManager.OnPvPFinished`(지금은 바로 메뉴로 감):
```csharp
public PvpResultUI PvpResultPrefab;   // 또는 StageTest 씬에 미리 배치하고 찾아 쓰기
void OnPvPFinished(string opponentUid, bool win)
{
    var ui = Stage._stage.PvpResult;                 // StageTest에 배치한 결과 캔버스 (UICanvas 밖)
    ui.Show(win);                                    // "승리"/"패배", 전적은 "갱신 중..."
    PvpClientHandler.RecordUpdated += OnRecord;
    GameManager.instance.SendPacket(PvpClientHandler.ReportResult(GameManager.instance.UID, opponentUid, win));
    void OnRecord(int w, int l) { PvpClientHandler.RecordUpdated -= OnRecord; ui.ShowRecord(w, l); }
}
```
- `PvpResultUI`: 승패 글자, 전적 글자, **메뉴로** 버튼(`LoadManager.instance.BackMainMenu(null)`)
- 결과 캔버스는 `LoseCanvas`를 복제해서 글자·버튼만 바꾸면 빠름. `UICanvas` 밖에 둘 것 (전투 끝에 꺼짐)
- 응답이 안 오면(서버 끊김) "전적 갱신 실패"를 띄우고 메뉴 버튼은 그대로 쓰게. 메뉴로 나갈 때 `RecordUpdated -= OnRecord` 남아 있으면 해제
- `BackMainMenusceneAsync`가 `selectstage.Contains("Main")`으로 분기함 → PvP는 `selectstage = "PvP"`라 스테이지 화면으로 안 감. 메뉴에서 PvP 패널을 다시 열지는 선택

## P-4.5. P-5 전에 고칠 것 2개 (12/15 점검)

### ① 상대 덱이 내 캐릭터 프리팹을 덮어씀 (중요)
- **원인:** `LoadBattleCharacters`는 Addressables로 불러온 **프리팹 에셋 자체**에 `set_Character`를 함. 같은 주소를 두 번 불러오면 **같은 에셋 객체**가 나옴
  - 봇 덱은 p01~p04 중 3명이라 내 덱과 겹침 → 겹친 캐릭터는 나중에 실행되는 적 쪽 `set_Character`가 이김. 내 캐릭터가 상대의 LV·정보로 덮어써짐
  - 덮어쓰는 필드(`LV`, `_information` 등)는 직렬화 필드라 `Instantiate`가 그대로 복사함
  - 스테이지에서는 플레이어(p..)와 적(E..)이 겹치지 않아서 지금까지 드러나지 않았음
- **고치는 방법:** 프리팹에 넣는 건 그대로 두고, 슬롯마다 데이터를 따로 들고 가서 **복제본에 한 번 더** `set_Character`
  - 이렇게 하면 스테이지·다시 하기 경로는 안 바뀜
  - 복제본은 `spawn()`이 껐다 켜면서 `Initialized`가 다시 도니까 새 LV로 체력·공격력이 다시 계산됨. `ApplyVariant`와 같은 방식
```csharp
// LoadManager.BattleLoadResult
public List<CharacterInformation> Infos;   // loaded와 같은 순서
public List<CharacterData> Datas;
// LoadBattleCharacters의 PushCharacterdbsLoadRequest 콜백: 기존 set_Character 두 줄은 두고
result.Infos = list;
result.Datas = 플레이어 PlayerData들 + enemies 를 이어 붙인 리스트;   // PlayerData는 CharacterData라서 그대로 들어감

// BattleSetup: null이면 지금처럼 프리팹 값 사용 (스테이지)
public List<(CharacterInformation Info, CharacterData Data)> PlayerStats, EnemyStats;

// loadingPvPsceneAsync에서만 채움 (앞 PlayerCount개 = 내 편, 나머지 = 상대)

// Stage.create_player: Instantiate 바로 다음, spawn 전에
if (Setup.PlayerStats != null) chr.set_Character(Setup.PlayerStats[n].Info, Setup.PlayerStats[n].Data);
// Stage.create_enemy: 새로 만든 경우(ApplyVariant 옆)에만
if (Setup.EnemyStats != null) chr.set_Character(Setup.EnemyStats[type].Info, Setup.EnemyStats[type].Data);
```
- 확인: PvP에서 내 캐릭터 LV가 덱 선택 화면의 LV와 같고, 상대는 LV5 (봇)

### ② `LeftRoundText` PvP에서 매 프레임 NRE
- **원인:** `Update`가 매 프레임 `Stage._stage.info.waveNumber`를 읽는데, PvP는 `info`가 null. 매 프레임 문자열을 만드는 것도 측정에서 잡힌 할당
- `Stage`는 시작할 때와 웨이브 넘어갈 때 이미 `notifyObserver()`를 부름 → 글자 갱신을 `UpdateInformation(int n)`으로 옮기고 `Update`는 지움
```csharp
// Stage (Setup은 private이라 하나 열기)
public int WaveCount => Setup.Waves.Count;
// LeftRoundText
public void UpdateInformation(int n)
{
    s.text = n + "/" + Stage._stage.WaveCount;
    StartCoroutine(RoundTextColorChanged());
}
```

## P-5. 확인 (Unity, 서버 켜고)
1. 서버 실행 → 로그인 → PvP → 상대 찾기 → 공격 덱 → 봇 상대로 전투 (적이 플레이어 캐릭터 3명, 한 웨이브)
2. 이기기/지기/시간 초과(90초 = 패배) 각각 결과 화면, 서버 콘솔 `[PvP] … → N승 M패`
3. 메뉴로 → 다시 상대 찾기 (정적 이벤트 해제 확인: 콘솔 에러 없음)
4. 방어 덱 저장 → 다른 계정에서 상대 찾기 → 내 덱이 나오는지
5. 싱글 모드에서 PvP 버튼 → 안내만 뜨는지
6. 내 캐릭터 LV가 덱 선택 화면과 같은지 (P-4.5 ①), 라운드 글자 `1/1`이 나오고 콘솔에 NRE가 없는지 (②)
- 🤖: 컴파일, 서버 왕복 테스트(8/8, 결과 보고 포함) 다시 돌리기
