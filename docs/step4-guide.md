# STEP 4 가이드: 스테이지 흐름 분리 (`BattleFlow` + `BattleSetup`)

> 11/30 저녁 작성. `redesign-guide.md` STEP 4보다 **이 문서가 우선**이에요. 오늘 시간에 맞춰 범위를 3단으로 나눴어요.
> 줄 번호는 12/4 기준 `Manager/Stage.cs` (STEP 2 연결 커밋 `805ffed5` 반영).
>
> | 단 | 내용 | 시간 | 얻는 것 |
> |---|---|---|---|
> | **A (필수)** | `BattleFlow`(Core, 테스트 8개) → `Stage`의 `StagePlaying` 코루틴을 대체 | 1시간 | 시간 초과=승리 버그 수정, 승패 규칙 단위 테스트, HUD 매 프레임 갱신 제거 |
> | **B (PvP용)** | `BattleSetup` → 전투 입구 3개(`setStage` 2개, `ResetStage`)를 `Begin(setup)` 하나로 | 1시간 | 웨이브당 적 한 종류 버그 수정, PvP가 같은 입구로 시작 |
> | C (선택) | `Stage`에서 `CharacterSpawner`/`BattleHud` 떼어내기, 테스트 씬 | 1.5시간+ | 시간 남으면. 못 하면 면접에서 "다음 단계"로 설명 |
>
> PvP는 **B까지만 끝나면** 붙일 수 있어요.

---

## 지금 `Stage.cs`에서 확인한 것
| 무엇 | 어디 | 문제 |
|---|---|---|
| `StagePlaying` 코루틴 | 258~312줄 | 시간 초과로 `break` → 맨 끝 `StageClear()` = **시간 초과가 승리** |
| `create_enemy_List` | 442~459줄 | `break` 때문에 **한 웨이브에 적 한 종류**만 나옴 |
| 전투 입구 | `setStage` 2개(161, 183줄), `ResetStage`(149줄) | 같은 일을 3번 따로 함. 지형 있는 버전/없는 버전/재시도 |
| `LeftTimeText.Update` | `UI/Game/LeftTimeText.cs` 17줄 | **매 프레임 문자열 4개 + 이어 붙이기**로 할당 |
| `StageClear` 미션 | 375줄 | `a[n].Clear = true;`로 **모든 미션을 무조건 클리어** 처리. 위에 만들어 둔 `stagemisionClear()`는 아무 데서도 안 불림 |
| `StageClear` 보상 | 346줄 | `Random.Range(0, 1)`은 **정수 버전이라 항상 0** → 보상 확률과 상관없이 **모든 보상이 항상 나옴**. `Random.Range(0f, 1f)`여야 함 |

미션·보상 두 개는 **11/30 Claude가 고침 (`06f2c1d0`)**. README "찾은 버그"에 넣을 거리예요.

---

# A단: `BattleFlow`

## A-1. `Battle/Core/BattleFlow.cs` 만들기 (테스트 8개)
```powershell
dotnet run --project D:\GIthub\UnityFight_Portfolio\tests\BattleCore.Tests\BattleCore.Tests.csproj -- Flow
```
API (테스트가 이 이름을 씀):
```csharp
using System;

public enum BattleResult { None, Win, Lose, TimeOver }

public sealed class BattleFlow
{
    public BattleFlow(int waveCount, float timeLimit, float waveInterval);
    public int CurrentWave { get; private set; }
    public float TimeLeft { get; private set; }
    public BattleResult Result { get; private set; }
    public event Action<int> WaveRequested;        // 웨이브 n을 만들어 달라 (1부터)
    public event Action<int> WaveCleared;          // 마지막이 아닌 웨이브 n을 다 잡음 (다음 웨이브 대기 시작, 한 번만)
    public event Action<int> SecondsLeftChanged;   // 화면에 보이는 정수 초가 바뀔 때만
    public event Action<BattleResult> Ended;       // 딱 한 번
    public void Start();
    public void Tick(float dt, int playersAlive, int enemiesAlive);
}
```

필드 (생성자에서 받는 3개 + 상태 3개)
| 필드 | 용도 |
|---|---|
| `waveCount`, `timeLimit`, `waveInterval` | `readonly` |
| `bool waitingNextWave` | 웨이브를 다 잡고 다음 웨이브를 기다리는 중 |
| `float intervalLeft` | 다음 웨이브까지 남은 시간 |
| `int shownSecond` | 마지막으로 알린 정수 초 (같으면 이벤트 안 보냄) |

`Start()`
1. `Result = None`, `TimeLeft = timeLimit`, `CurrentWave = 1`, `waitingNextWave = false`, `shownSecond = -1`
2. `WaveRequested?.Invoke(1);`

`Tick(dt, players, enemies)`: **순서가 중요해요.** 위에서부터 하나라도 걸리면 `return`.
1. `if (Result != BattleResult.None) return;` → 결과가 난 뒤에는 아무 이벤트도 안 나감 (`Last_wave_cleared_is_win_once`)
2. 시간: `TimeLeft -= dt;` `TimeLeft <= 0`이면 `TimeLeft = 0;` → `Finish(BattleResult.TimeOver); return;`
3. 초 표시: `int sec = (int)TimeLeft;` (양수라 버림 = 내림) `sec != shownSecond`일 때만 `shownSecond = sec; SecondsLeftChanged?.Invoke(sec);`
4. 패배: `players == 0` → `Finish(Lose); return;` (적도 0이어도 패배가 먼저)
5. 다음 웨이브 대기 중이면:
   - `intervalLeft -= dt;` 0 이하가 되면 `waitingNextWave = false; CurrentWave++; WaveRequested?.Invoke(CurrentWave);`
   - `return;` (기다리는 동안은 적 0명이어도 아래 검사를 안 함 → 웨이브가 두 번 요청되지 않음)
6. `enemies == 0`이면:
   - `CurrentWave >= waveCount` → `Finish(Win);`
   - 아니면 `waitingNextWave = true; intervalLeft = waveInterval; WaveCleared?.Invoke(CurrentWave);` (대기로 바뀌는 순간 한 번만 → 테스트 `Wave_cleared_fires_once_before_next_wave`)

`Finish(BattleResult r)` (private): `Result = r; Ended?.Invoke(r);`

면접 포인트: 기존 코루틴은 "while 루프 + break + 루프 밖 StageClear"라서 **빠져나온 이유(시간 초과/승리)를 구분하지 못했어요.** 지금은 결과가 `enum` 하나로 명시되고, 테스트 `Time_over_is_not_a_win`이 고정해요.

## A-2. `Stage`가 `BattleFlow`로 돌게 하기
필드 추가:
```csharp
BattleFlow flow;
bool battleRunning;
public event System.Action<int> SecondsLeftChanged;   // HUD용 (A-3)
```

`left_time`을 **읽기 전용 속성**으로 바꾸기 (119줄 `public float left_time;` 대체). `BattleMetricsRecorder`, 미션 계산이 계속 읽어서 이름은 유지:
```csharp
public float left_time => flow != null ? flow.TimeLeft : MaxLeftTime;
```
→ `initializeStage()`의 `left_time = MaxLeftTime;` 줄은 지우기.

`StageStarter()` (228줄)를 이렇게:
```csharp
IEnumerator StageStarter()
{
    yield return create_player();
    flow = new BattleFlow(info.waveNumber, MaxLeftTime, WaveChangeWaitTIme);   // B단에서 setup 값으로 바뀜
    flow.WaveRequested += OnWaveRequested;
    flow.WaveCleared += OnWaveCleared;
    flow.SecondsLeftChanged += s => SecondsLeftChanged?.Invoke(s);
    flow.Ended += OnBattleEnded;
    flow.Start();                       // → OnWaveRequested(1)이 바로 불려서 적 생성
    UICanvas.SetActive(true);
    StartText.gameObject.SetActive(true);
    yield return new WaitForSeconds(0.25f);
    notifyObserver();
    yield return new WaitForSeconds(0.75f);
    active_player();
    active_enemy();
    battleRunning = true;
}
```

웨이브 요청 처리:
```csharp
void OnWaveRequested(int wave)
{
    current_round_number = wave;      // LeftRoundText, 미션이 읽음
    create_enemy_List(wave);
    create_enemy();
    if (wave > 1)
        active_enemy();
}

void OnWaveCleared(int wave)          // 웨이브를 잡은 즉시 (예전과 같은 시점)
{
    current_round_number = wave + 1;
    notifyObserver();
    RoundText.text = "Round " + (wave + 1) + "/" + info.waveNumber;
    RoundText.gameObject.SetActive(true);
}
```
- 기존 `SpawnEnemyByRound`는 `bool` 함수 두 개를 `yield return`한 것뿐이라 실제로는 바로 실행됐어요. 그래서 그냥 호출해도 같아요. `SpawnEnemyByRound`는 지우세요.
- "Round 2/3" 글자는 `WaveCleared`에서 띄워요. 기존처럼 웨이브를 잡자마자 글자가 뜨고, 3.5초 뒤 `WaveRequested`로 적이 나와요 (11/30 결정).

매 프레임 (`Update` 추가):
```csharp
void Update()
{
    if (!battleRunning) return;
    flow.Tick(Time.deltaTime, Roster.Get(Team.Player).Count, Roster.Get(Team.Enemy).Count);
    TerrainGenerate();
}
```
- STEP 2 6단계에서 `Roster`를 같이 관리하게 해 둔 걸 여기서 써요. (아직 안 했으면 `PlayerCreated.Count`, `EnemyCreated.Count`로 넣어도 돼요. 둘은 같은 시점에 바뀌어요.)
- `Ended`가 불리면 `battleRunning = false`가 돼서 그다음 프레임부터 `Tick`을 안 불러요.

결과 처리:
```csharp
void OnBattleEnded(BattleResult result)
{
    battleRunning = false;
    DeActiveCharacter();
    UICanvas.SetActive(false);
    font_Canvas.gameObject.SetActive(false);
    slider_Canvas.gameObject.SetActive(false);
    Pause_Canvas.gameObject.SetActive(false);
    if (result == BattleResult.Win)
        StageClear();
    else
        LoseCanvas.SetActive(true);   // Lose, TimeOver 둘 다 (기존 버그: TimeOver가 StageClear)
}
```
지우기: `StagePlaying()` 전체 (258~312줄), `WaveCleared` 필드 (`cameraMove`의 사용처는 이미 주석이라 괜찮아요. 혹시 컴파일 오류가 나면 그 줄도 지우기).

## A-3. HUD: `LeftTimeText`를 이벤트로
```csharp
public class LeftTimeText : MonoBehaviour
{
    TextMeshProUGUI s;
    void Awake() { s = GetComponent<TextMeshProUGUI>(); }
    void Start() { Stage._stage.SecondsLeftChanged += Show; }      // Awake 순서 문제를 피하려고 Start
    void OnDestroy() { if (Stage._stage != null) Stage._stage.SecondsLeftChanged -= Show; }
    void Show(int sec) { s.SetText("{0}:{1:00}", sec / 60, sec % 60); }
}
```
- `Update`를 지워요 → 매 프레임 할당 4개가 **1초에 한 번, 할당 0**이 돼요. TextMeshPro의 `SetText(format, 숫자...)`는 문자열을 새로 만들지 않아요.
- `{1:00}`이 두 자리 맞춤이라 기존 `/10`, `%10` 계산이 필요 없어요.

## A-4. 확인
- [ ] 테스트 `-- Flow` 8/8
- [ ] Play: 웨이브 넘어감, 승리 화면, 패배 화면 (디버그 메뉴 `allPlayerKill`/`allEnemyKill`로 빨리 확인 가능)
- [ ] 시간 초과 → **패배 화면** (확인하려면 `MaxLeftTime`을 잠깐 10으로)
- [ ] 남은 시간 표시가 1초마다 바뀌는지
- [ ] 커밋

---

# B단: `BattleSetup`, 입구 하나로

## B-1. `Battle/Runtime/BattleSetup.cs` (새 폴더 `Runtime`)
`redesign-guide`에서는 `BattleUnit`(프리팹·정보·애니메이터 묶음)을 만들자고 했는데, 실제 코드를 보니 **`LoadManager`가 `set_Character`, `setAnimation`까지 끝낸 GameObject를 넘겨줘요.** 그래서 GameObject 리스트로 충분해요.
```csharp
using System.Collections.Generic;
using UnityEngine;

public sealed class BattleWave
{
    public readonly List<int> Enemies = new List<int>();   // EnemyTypes 인덱스. 같은 값 여러 번 = 여러 마리
}

public sealed class BattleSetup
{
    public readonly List<GameObject> Players = new List<GameObject>();
    public readonly List<GameObject> EnemyTypes = new List<GameObject>();
    public readonly List<BattleWave> Waves = new List<BattleWave>();
    public GameObject Terrain;              // null이면 씬 기본 지형
    public float TimeLimit = 180f;
    public PlayerData[] PlayerDatas;        // 경험치 지급용
    public StageInformation Stage;          // 보상·미션용. PvP는 null
    public System.Action<BattleResult> Finished;   // 설정돼 있으면 Stage 결과 화면 대신 이걸 부름 (PvP)

    public static BattleSetup FromStage(StageInformation info, List<GameObject> players, List<GameObject> enemyTypes,
                                        PlayerData[] playerDatas, GameObject terrain)
    {
        var s = new BattleSetup { Stage = info, PlayerDatas = playerDatas, Terrain = terrain };
        s.Players.AddRange(players);
        s.EnemyTypes.AddRange(enemyTypes);
        for (int round = 1; round <= info.waveNumber; round++)
        {
            var wave = new BattleWave();
            foreach (var spawn in info.spawn)
            {
                if (spawn.round != round) continue;
                for (int k = 0; k < spawn.number; k++)
                    wave.Enemies.Add(spawn.index);
            }
            s.Waves.Add(wave);          // break 없음 → 같은 라운드의 모든 종류
        }
        return s;
    }
}
```
- 여기 `foreach`, `new`는 괜찮아요. 전투 시작 때 한 번만 실행돼요 (Core 규칙은 `Battle/Core`에만 해당).

## B-2. `Stage.Begin(BattleSetup)` 하나로
```csharp
BattleSetup setup;
public void Begin(BattleSetup s)
{
    setup = s;
    info = s.Stage;
    Players = s.Players;
    Enemies = s.EnemyTypes;
    PlayerDatas = s.PlayerDatas;
    if (s.Terrain != null) Terrain = s.Terrain;
    initializeStage();
    StartCoroutine(StageStarter());
}
```
기존 입구 3개는 setup을 만들어 `Begin`을 부르는 **한 줄짜리**로:
- `setStage(info, charcters, playerdata, playernumber, Terrain)` → 앞 `playernumber`개가 플레이어, 나머지가 적:
  `Begin(BattleSetup.FromStage(info, charcters.GetRange(0, playernumber), charcters.GetRange(playernumber, charcters.Count - playernumber), playerdata, Terrain));`
- 지형 없는 `setStage(...)`도 같은 줄에 `Terrain` 자리 `null`. (12/4 확인: 지형 없는 4개짜리 `setStage`는 아무 데서도 안 불려요. `LoadManager` 455줄은 지형 있는 5개짜리를 불러요. 그래서 4개짜리는 지워도 돼요)
- `ResetStage(info, characters, Players, playerdata, Terrain)` → `Begin(BattleSetup.FromStage(info, Players, characters, playerdata, Terrain));`
  - **"다시 하기 지형 버그"는 이미 해결돼 있었어요**: 지금 `ReTryStage`가 `Terrain`을 넘기고 있어요. 이 문서에서는 `redesign-guide`의 그 줄을 지워도 돼요.

`Stage` 안에서 setup을 쓰게 바꾸기:
- `StageStarter`: `new BattleFlow(setup.Waves.Count, setup.TimeLimit, WaveChangeWaitTIme)`
- `create_enemy_List(int round)` (442줄) 내용을:
  ```csharp
  EnemySpawn.Clear();   // (null 검사는 그대로)
  foreach (int index in setup.Waves[round - 1].Enemies)
      EnemySpawn.Add(Enemies[index]);
  ```
  → **`break` 버그가 여기서 사라져요** (웨이브 목록을 만들 때 이미 전부 모아 둠).
- `OnWaveRequested`의 `info.waveNumber` → `setup.Waves.Count` (PvP는 `info`가 없음)
- `OnBattleEnded` 맨 아래:
  ```csharp
  if (setup.Finished != null) { setup.Finished(result); return; }   // PvP
  if (result == BattleResult.Win) StageClear(); else LoseCanvas.SetActive(true);
  ```
- `left_time` 속성의 `MaxLeftTime` → `setup != null ? setup.TimeLimit : MaxLeftTime`

## B-3. PvP가 이 입구를 쓰는 방법 (미리보기)
`LoadManager`에 PvP용 로딩 함수를 하나 만들어서 (기존 `loadingGamesceneAsync`를 복사하고 적 ID 목록만 상대 덱으로):
```csharp
var s = new BattleSetup { PlayerDatas = players, TimeLimit = 90f };
s.Players.AddRange(내 캐릭터);
s.EnemyTypes.AddRange(상대 덱 캐릭터);
var wave = new BattleWave();
for (int i = 0; i < s.EnemyTypes.Count; i++) wave.Enemies.Add(i);
s.Waves.Add(wave);
s.Finished = result => PvpSession.Report(result == BattleResult.Win);   // TimeOver = 공격 실패
Stage._stage.Begin(s);
```
- 가짜 `StageInformation`을 만드는 A 경로(`UNITY-A-PATH.md`)가 필요 없어져요.
- `OnBattleEnded`에서 PvP일 때는 `StageClear`를 안 타니까 **스태미나·경험치·스테이지 잠금 해제가 PvP에 섞이지 않아요.**
- PvP 결과 화면·서버 보고는 STEP 4가 끝난 뒤 별도 가이드로 드릴게요.

## B-4. 확인
- [ ] 컴파일 오류 0
- [ ] Play: 스테이지 2개 이상 (적 종류가 여럿인 웨이브가 있는 스테이지에서 **여러 종류가 같이 나오는지**)
- [ ] "다시 하기" → 같은 지형, 같은 적
- [ ] 승리 → 보상 화면, 패배·시간 초과 → 패배 화면
- [ ] 커밋 → 측정 label=`stage-split` (3회)

## B-5. 적 변종·보스 (12/5 추가, B-4 다음, PvP 전)
같은 `e00`(같은 프리팹·같은 행동)을 **색·크기·능력치만 바꿔** 다른 적처럼 쓰는 방식(팔레트 스왑). 보스는 크기·상단 HP 바·등장 연출로 구분.

**🤖 이미 해 둔 것 (12/5)**
- `StageInformation.enemyVariants`: `SpawnCharacterList`와 같은 번호끼리 짝인 목록. `VariantOf(i)`는 값이 없으면 `EnemyVariant.Default`를 줘서 **예전 스테이지 파일도 그대로 동작**
- `EnemyVariant`: `tint`(a가 0이면 색 안 바꿈), `Scale`, `HpRate`, `AtkRate`(0이면 1로 읽음), `boss`, `displayName`
- 스테이지 에디터: 적마다 "색 바꾸기·색·크기·체력·공격력 배율·보스·보스 이름" 칸. 적을 지우면 변종 목록도 같이 지움
- 예시 데이터 `Main0-1` (이미 열려 있는 두 번째 스테이지를 바꿈): 0번 일반, 1번 빨간 정예(크기 1.15, 체력 x2, 공격 x1.5), 2번 보스(보라, 크기 1.8, 체력 x12, 공격 x2.5). 웨이브 1: 일반 2 / 웨이브 2: 일반 2 + 정예 1 / 웨이브 3: 일반 1 + 정예 1 + 보스 1
- `Main0-0`은 **측정용이라 그대로** 둠 (바꾸면 기준선과 비교가 안 됨)
- B단 전에는 `break` 버그 때문에 웨이브마다 첫 규칙만 나와서 보스가 안 나와요. B-2까지 하면 나와요

### B-5-1. `BattleSetup`에 변종 목록
```csharp
public readonly List<EnemyVariant> Variants = new List<EnemyVariant>();   // EnemyTypes와 같은 번호
```
`FromStage`에서 `EnemyTypes`를 넣은 다음: `for (int i = 0; i < enemyTypes.Count; i++) s.Variants.Add(info.VariantOf(i));`
- PvP는 `Variants`를 비워 둬요. 쓰는 쪽에서 `i < Variants.Count ? Variants[i] : EnemyVariant.Default`

### B-5-2. ⚠️ 풀 재사용 기준을 id → 적 번호로
지금 `GetCharacterFromPullingList(information.id)`는 **id로** 꺼내요. 같은 `e00`이 일반·정예·보스로 섞이면 **죽은 보스가 일반 적 자리에 그대로(보라색·1.8배·체력 x12) 다시 나와요.**
- `GameCharacter`에 `public int SpawnType = -1;` (어느 적 번호로 만들어졌는지)
- `create_enemy`에서 `EnemySpawn`에 GameObject 대신 **적 번호**를 담고(`List<int>`), 꺼낼 때 `GetCharacterFromPullingList(type)`이 `a.SpawnType == type`으로 비교
- 새로 `Instantiate`할 때만 `chr.SpawnType = type; chr.ApplyVariant(setup.Variants[type]);` → 풀에서 꺼낸 건 이미 그 변종이라 다시 적용할 필요 없음
- 플레이어는 풀을 안 쓰니(`set_pulling`은 적만) 그대로

### B-5-3. `GameCharacter.ApplyVariant(EnemyVariant v)` (12/13 고침: 실제로 한 방식)
> ⚠️ 처음 쓴 안(`ColorShaderManager.SetBaseColor`로 색 바꾸기, `ApplyVariant`에서 현재 체력에 곱하기)은 **틀렸어요** (Claude가 코드를 덜 보고 씀).
> - 모든 캐릭터 프리팹이 `isShader: 0`이라 `chr_shader`가 null → `SetBaseColor` 호출 시 NRE
> - 켜더라도 `ColorShaderManager`는 첫 자식 렌더러 하나의 `_Color`만 바꿈. 모델은 렌더러 여러 개 + Unity Toon Shader(`_BaseColor`, `_1st_ShadeColor`)
> - 현재 값에 곱하면 두 번 불릴 때 배율이 누적됨

```csharp
float hpRate = 1f, atkRate = 1f;            // 저장만. 계산은 Initialized
public bool IsBoss { get; private set; }
string variantName;
public string DisplayName => string.IsNullOrEmpty(variantName) ? chr_name : variantName;

public void ApplyVariant(EnemyVariant v)
{
    hpRate = v.HpRate; atkRate = v.AtkRate; IsBoss = v.boss; variantName = v.displayName;
    transform.localScale = Vector3.one * v.Scale;      // 소문자 scale은 기본 적에서 0 → 안 보임
    if (v.HasTint) ApplyTint(v.tint);
}
void ApplyTint(Color tint)    // 렌더러 전부, 원본(sharedMaterials) × tint → 몇 번 불러도 같은 색
{
    foreach (var r in GetComponentsInChildren<Renderer>(true))
    {
        if (r is ParticleSystemRenderer) continue;
        var src = r.sharedMaterials; var mats = r.materials;   // 이 적 전용 사본 (처음 한 번)
        for (int i = 0; i < mats.Length; i++)
        {
            if (mats[i].HasProperty("_BaseColor")) mats[i].SetColor("_BaseColor", src[i].GetColor("_BaseColor") * tint);
            if (mats[i].HasProperty("_1st_ShadeColor")) mats[i].SetColor("_1st_ShadeColor", src[i].GetColor("_1st_ShadeColor") * tint);
        }
    }
}
```
- **`Initialized()`의 체력·공격력은 합계 전체에 배율:** `Mathf.RoundToInt((BaseHP + LV * HP_Grownth * grade) * hpRate)` (공격력도 같음). 성장분에만 곱하면 LV1 적은 거의 안 바뀜
- **왜 `Initialized`에서 곱해도 되나:** 새 적은 `Instantiate` → `ApplyVariant` → `spawn()`(껐다 켬) → `Initialized` 순서라 배율이 반영됨. 풀에서 나온 적도 `spawn()`을 거침. 이 순서 의존은 로드맵 "지원 후"의 `Setup`/`ResetForSpawn` 분리 때 없앰
- `create_enemy`에서 `ApplyVariant`는 **`Instantiate` 다음, 새로 만들 때만**
- 피격 깜빡임도 `isShader`가 꺼져 있어 지금은 안 돎 → "맞은 뒤 원래 색 복귀" 문제는 없음
- 색이 보기 좋은지(그림자 색까지 바꿀지)는 Unity에서 눈으로 확인
- 크기: 콜라이더·공격 사거리도 같이 커져요 (`distancenumber`는 그대로라 보스가 조금 멀리서 때리는 느낌이 날 수 있음. 플레이해 보고 조정)

### B-5-4. 보스 HP 바 (화면 상단) (12/13 고침: 기존 체력바 컴포넌트 재사용)
하단 플레이어 UI(`CharacterGameStatusUI : character_status_ui`)의 `HP_slider`가 이미 `status_slider`(Unity `Slider` + 매 프레임 `current/max`)라서, **슬라이더 오브젝트를 컴포넌트째 복제**하고 `character_status_ui`를 상속하면 갱신 로직을 다시 안 써도 돼요.
```csharp
public class BossHpBar : character_status_ui      // HP_slider 갱신은 부모가 함. LB_slider는 비워 둠
{
    public TextMeshProUGUI NameText;
    GameCharacter boss;
    public void Bind(GameCharacter chr)
    {
        if (boss != chr) { boss = chr; chr.AddObserver(this); }   // 풀에서 다시 나온 보스에 중복 연결 방지
        NameText.SetText(chr.DisplayName);
        gameObject.SetActive(true);
        update_information(chr.current_hp, chr);
    }
    public override void update_information(int hp, GameCharacter chr)
    {
        if (hp <= 0) { gameObject.SetActive(false); return; }
        base.update_information(hp, chr);
    }
}
```
- UI: `UICanvas` 아래 `BossHpBar`(비활성) → 자식으로 플레이어 HP 슬라이더 **오브젝트만** 복제 (부모의 Animator·아이콘은 복제하지 않음), 상단 중앙·가로만 넓힘, 이름용 TMP 하나
- `Stage`에 `public BossHpBar BossBar;`, `create_enemy`에서 `spawn` 다음 `if (chr.IsBoss) BossBar.Bind(chr);`, 보스는 머리 위 체력바 생략 `if (!chr.IsBoss) create_slider(chr);`
- 배치·연결은 에디터 스크립트로 자동화 가능 (12/13 코덱스가 `Tools > Unity Fighter > Create Boss HP Bar` 임시 스크립트 작성). 스크립트 실행 전에 `BossHpBar.cs`와 `Stage.BossBar`가 있어야 함

### B-5-5. 보스 등장 연출 (강화)
> **12/14 결정:** 경고 배너 + 보스 HP 바 차오르기만. 카메라·등장 크기는 뺌 (크기 연출은 등장 파티클이 있어야 어울림).
> - 배너: 씬의 `RoundText`를 복제해 `BossWarningText` ("WARNING\nBOSS", 빨강). `TextAutoDisableByTransparent`가 붙어 있어 켜기만 하면 2초 뒤 사라짐 → 코드 불필요
> - 시점: `OnWaveCleared(wave)`가 다음 웨이브(`wave+1`) 대기 시간에 라운드 글자를 띄우는 자리. 다음 웨이브에 보스가 있으면 라운드 글자 대신 배너. `WaveCleared`는 마지막 웨이브에선 안 불리고, 1웨이브 보스는 `StageStarter`의 `StartText` 자리라 따로
> - 보스 판별: `BattleSetup.WaveHasBoss(int wave) => Waves[wave - 1].Enemies.Exists(t => VariantOf(t).boss)` (웨이브 번호는 1부터)
> - HP 바: `Bind`에서 코루틴으로 표시값을 0→현재 체력까지 0.6초. 도중에 맞으면 `Mathf.Min(채우는 값, 실제 hp)`

보스가 있는 웨이브에서만. `OnWaveRequested`에서 그 웨이브에 보스가 있는지 보고(`setup.Waves[wave-1].Enemies` 중 `Variants[i].boss`) 연출 코루틴을 돌려요. 후보 (골라서):
- **경고 배너:** 라운드 글자 대신 "WARNING / BOSS" 배너 (빨간 띠가 좌우로 들어왔다 나감). `RoundText`와 같은 방식이라 쉬움
- **보스 HP 바 등장:** 위에서 내려오거나 게이지가 0→가득 차오르는 애니메이션
- **카메라:** 보스 쪽으로 잠깐 당겼다가 복귀 (`cameraMove`가 따라가는 대상을 잠깐 보스로)
- **등장 크기 연출:** `localScale`을 0.6배 → 목표 크기로 튕기듯
- 전투 일시정지(`Time.timeScale`)는 **쓰지 마세요.** 필살기 작업 때 `BattleTime`이 시간 정지를 맡을 거라, 지금 `timeScale`로 만들면 나중에 다시 바꿔야 해요. 연출 동안 적을 잠깐 못 움직이게 하려면 `active_enemy()`를 연출이 끝난 뒤 부르는 쪽이 간단해요

### B-5-6. 확인
- [ ] `Main0-1`: 웨이브 2에 빨간 정예, 웨이브 3에 보라 보스 + 상단 HP 바
- [ ] 정예·보스가 맞은 뒤에도 색 유지 (피격 깜빡임 후)
- [ ] **다시 하기 / 같은 스테이지 반복에서 일반 적이 보스 모습으로 나오지 않는지** (풀 재사용)
- [ ] 보스를 잡으면 HP 바가 사라지고, 승리 판정 정상
- [ ] `Main0-0` 그대로 (측정 비교용)

---

# C단 (선택): 더 떼어내기
시간이 남을 때만. 남은 `Stage` 책임과 옮길 곳:
| 책임 | 옮길 곳 |
|---|---|
| `create_player`, `create_enemy`, 풀(`PullingChrList`), spawn point | `CharacterSpawner` (MonoBehaviour) |
| 체력바·아이콘·데미지 폰트 생성 | `BattleHud`가 `CharacterSpawned` 이벤트 구독 |
| 보상·미션·결과 화면 | `Stage`에 남김 (`OnBattleEnded`가 이미 입구 역할) |
| 테스트 씬 | `BattleTestBootstrap` → Claude가 준비 (C단 커밋 후) |

못 하면 면접에서: "전투 흐름(`BattleFlow`)과 입력(`BattleSetup`)은 분리했고, 생성·HUD는 이벤트로 떼어낼 다음 단계"라고 설명하면 돼요.
