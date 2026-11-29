# UnityFight 전투·스테이지 재설계 가이드 (2026-11-28)

> 구현: 본인 / 가이드·테스트·측정·작업 기록: Claude
> 기존 계획(`combat-refactor-plan.md`)의 "1일 재설계 범위"를 실제 순서와 API로 구체화한 문서. 이 문서가 우선.
> 표기: **[나]** = 직접 해야 다음 단계가 시작됨, **[Claude]** = 내가 준비/검증, ⛔ = 여기서 막히면 다음 단계로 못 감

---

## 11/30 갱신 (아래 내용보다 우선)

STEP 0은 끝났어요 (태그 `submission-original`, 기준선 측정 `docs/measure/`). 11/29에 PvP 초안과 코드 정리가 들어오면서 바뀐 점은 아래와 같아요.

| 바뀐 곳 | 내용 | 이유 |
|---|---|---|
| STEP 4 `BattleSetup` | `Stage` (StageInformation)를 직접 들고 있지 않고, **웨이브 목록과 지형 이름**을 가짐 (아래 코드) | PvP가 가짜 `StageInformation` 없이 바로 전투를 시작할 수 있음. A 경로가 필요 없어짐 |
| STEP 4 `CharacterSpawner` | 웨이브의 적을 **전부** 생성 | 지금 `Stage.create_enemy_List`는 `break` 때문에 한 웨이브에 적이 한 종류만 나옴 (버그) |
| STEP 4 재시도 | `session.Begin(마지막 setup)`을 그대로 다시 호출 | 지형 이름이 setup 안에 있어서 "다시 하기" 지형 버그가 같이 해결됨 |
| STEP 4 시간 초과 | `BattleFlow`는 `TimeOver`만 알림. 이걸 패배로 볼지는 구독하는 쪽이 정함 | 스테이지: 패배 화면. PvP: 공격 실패로 서버에 보고 |
| STEP 1 연결 | `WindupStarted` → `animation.active_action_animation(a)` | 11/29에 `Character_Animation`에 행동 이름 → 상태 이름 표(`PlayState`)를 넣었음. 그대로 사용 |
| STEP 1 연결 | `Executed`에서 `AudioPlayer.PlayHitClip` 호출 | 지금 `AudioPlayer`는 값을 넣는 곳이 없어 항상 null. 생성할 때 `TryGetComponent(out AudioPlayer)` |
| 파일 이름 | `01Packet.cs` → `Packet/*Packets.cs`, `dataclass.cs` → `CacheData/CharacterData/ItemData/StageData.cs` | 11/29 파일 분리 |

```csharp
// Battle/Runtime/BattleSetup.cs (STEP 4의 2번을 이걸로 대체)
public sealed class BattleUnit { public GameObject Prefab; public CharacterInformation Info; public CharacterData Data; public RuntimeAnimatorController Animator; }
public sealed class BattleWave { public List<int> Enemies = new(); }   // EnemyTypes 인덱스. 같은 값이 여러 번 = 여러 마리
public sealed class BattleSetup
{
    public List<BattleUnit> Players = new();
    public List<BattleUnit> EnemyTypes = new();
    public List<BattleWave> Waves = new();      // BattleFlow(waveCount: Waves.Count, ...)
    public string TerrainName;                   // 재시도 때 같은 지형
    public float TimeLimit = 180f;
}
```

setup을 만드는 곳은 두 군데예요. `BattleSession`은 이 둘을 구분하지 않아요.
- **스테이지**: `StageInformation.spawn`을 `round`별로 모아 `Waves`를 만듦 (`round == r`인 항목을 전부 넣고 `number`만큼 반복). `TerrainName = info.TerrainDataName`
- **PvP**: 상대 방어 덱(캐릭터 최대 5개) → `EnemyTypes`, 웨이브 1개(`Enemies = 0..덱 크기-1`). 지형은 고정 (`"Main0"`)

**PvP에서 확인할 것** (Unity에서만 알 수 있음)
- 아군 캐릭터 프리팹을 적 팀으로 생성했을 때 바라보는 방향, 체력바, 아이콘이 맞는지
- 상대 덱 캐릭터의 프리팹과 애니메이터가 로딩돼 있는지 (`LoadManager`는 내 캐릭터 기준으로 불러옴)

**최적화 포인트** (측정으로 전/후를 비교할 곳)
| 어디 | 지금 | 바꾼 뒤 |
|---|---|---|
| 타깃 검색 (STEP 2) | 행동마다 새 리스트 만들고 정렬, 로그 문자열 조립 | 버퍼 재사용, `sqrMagnitude`, 로그는 `BATTLE_LOG`일 때만 |
| 행동 진행 (STEP 1) | 행동마다 코루틴과 `WaitUntil` 할당 | `Tick`으로 처리해서 할당 없음 |
| HUD (STEP 4) | 매 프레임 텍스트 갱신 | 정수 초가 바뀔 때만 갱신 |
| 애니메이션 | 없는 상태를 재생하면 경고 로그 | 11/29에 수정함 (로그 비용 제거) |

---

## 0. 왜 이렇게 나누나 (면접에서 할 설명)

| 지금 문제 | 원인 | 재설계 후 |
|---|---|---|
| 준비 중 취소되면 다시 공격 안 함 (고침) | 행동 상태 5개 필드를 코루틴·람다·초기화 4곳에서 따로 바꿈 | 상태는 `CharacterActionController` 하나만 바꿈. 코루틴 없음 |
| 재활성화마다 필살기 중복 (고침) | `List<Action>` 핸들러를 OnEnable마다 다시 등록 | 생성 시 C# event 한 번 구독 |
| **시간 초과가 승리로 처리됨 (새로 발견)** | `StagePlaying` 루프가 시간 초과로 `break`하면 끝에서 `StageClear()` 호출 | `BattleFlow`가 결과를 `Win / Lose / TimeOver`로 명시, 단위 테스트로 고정 |
| **"다시 하기"가 다른 지형으로 시작 (11/28 발견)** | `ReTryStage → ReLoadGame → ResetStage`가 지형 프리팹을 안 넘김 → 새 씬 기본 지형 사용 | 재시도도 같은 `BattleSetup`(지형 포함)으로 `Begin()` |
| 테스트 씬을 못 만듦 | 전투를 시작하려면 타이틀→계정→메뉴→Addressables 로딩→`Stage`(UI 캔버스·계정·배경음 싱글턴 참조)가 다 필요 | 전투 = `BattleSetup` 데이터 하나만 받으면 시작. 메뉴 경로와 테스트 씬이 같은 입구 사용 |
| 타깃 검색이 매 행동 할당 + 정렬, 로그 | `Character_Priority`가 `Stage._stage` 목록을 직접 읽고 매번 새 리스트 | `TargetSelector` + `CharacterRoster`, 결과 버퍼 재사용 |

## 1. 목표 구조

```mermaid
flowchart LR
  subgraph Core["Battle/Core — 일반 C#, Unity 없이 테스트"]
    AC[CharacterActionController]
    CS[CharacterCombatState]
    TS[TargetSelector]
    RO[CharacterRoster]
    BF[BattleFlow]
  end
  subgraph Runtime["Battle/Runtime — MonoBehaviour"]
    GC[GameCharacter<br/>얇은 어댑터]
    BS[BattleSession]
    SP[CharacterSpawner]
    HUD[BattleHud]
  end
  Setup[BattleSetup] --> BS
  LM[LoadManager<br/>메뉴 경로] --> Setup
  TB[BattleTestBootstrap<br/>테스트 씬] --> Setup
  BS --> BF
  BS --> SP --> GC
  BS --> RO
  GC --> AC & CS
  GC --> TS --> RO
  BS -. events .-> HUD
  Stage[Stage<br/>보상·결과 화면만] -. Ended .-> BS
```

**Core 규칙** (테스트를 위해 꼭 지킬 것)
- `MonoBehaviour`, `GameObject`, `Transform`, `Time`, `Debug`, 코루틴 사용 금지
- 허용: `UnityEngine.Vector3`, `Mathf`, 기존 `Enums.cs`의 enum (`Team`, `Priority`, `PrioritySort`, `AttackType`)
- 시간은 `Tick(float dt)`로 받는다

폴더: `Assets/_Project/Scripts/Battle/Core/`, `Assets/_Project/Scripts/Battle/Runtime/`

---

## 2. 작업 순서

### STEP 0 — 시작 전 고정 (15분) ⛔
1. **[나]** Unity에서 인코딩 변환된 상태로 컴파일 에러 없는지 확인 (파일 54개 UTF-8로 바뀜, 코드 내용은 그대로)
2. **[나]** 커밋 두 개로 나누기
   - `encoding: CP949 → UTF-8, 깨진 주석 정리` (인코딩 변경 + `.editorconfig`)
   - `docs/README 정리 + 측정 도구` (README.md, docs/, `Development/BattleMetricsRecorder.cs`, `GameCharacter.cs` 취소 수정)
3. **[나]** `git tag submission-original` — 재설계 전, 버그만 고친 본인 코드 스냅샷
4. **[나]** 기준선 측정 ⛔ (이걸 해야 [Claude]가 전/후 비교를 할 수 있음)
   - (11/28 변경) 재시도 버그 때문에 자동 재시도는 끔. 측정이 끝나면 스테이지 선택으로 자동 복귀 → **같은 스테이지·같은 파티로 3번 직접 시작** → 3회째 끝나면 Play 자동 종료
   - 측정 전: Console 비우기(Clear), Hierarchy에서 `[BattleMetricsRecorder]` 선택 해제, Game 뷰 "Play Maximized" (Editor 다시 그리기 할당 줄이기)
   - Inspector `[BattleMetricsRecorder]`의 label = `baseline` (기본값)
   - 결과: `docs/measure/battle_metrics.csv`
   - 측정하는 동안 시간을 아끼려면, 측정 전에 `Act()`의 `a.Invoke(current_atk, this);` 다음 줄에 `BattleMetricsRecorder.CountAction();` 한 줄 추가 (행동당 할당 계산용)

### STEP 1 — `CharacterActionController` (1.5시간)
**[Claude] 준비 완료**: 테스트 `tests/BattleCore.Tests` (아래 API로 작성됨). 클래스를 만들면 바로 돌릴 수 있음.

1. **[나]** `Battle/Core/IBattleAction.cs`
   ```csharp
   public interface IBattleAction { float WindupTime { get; } }
   ```
   `Character_action`에 `: IBattleAction` 추가하고 `public float WindupTime => init_time;`
2. **[나]** `Battle/Core/CharacterActionController.cs` — 이 API 그대로 (테스트가 이 이름을 씀)
   ```csharp
   public enum ActionPhase { Waiting, Windup, Recovery, Ultimate }

   public sealed class CharacterActionController
   {
       public CharacterActionController(IReadOnlyList<IBattleAction> rotation, float recoveryTime);
       public ActionPhase Phase { get; }
       public IBattleAction Current { get; }        // 준비 중이거나 재시도 대기 중인 행동
       public event Action<IBattleAction> WindupStarted;    // 애니메이션 시작
       public event Action<IBattleAction> Executed;         // 효과 적용 (Character_action.Invoke)
       public event Action<IBattleAction> UltimateExecuted;

       public void Tick(float dt, bool canAct, bool targetInRange);
       public void Cancel();                               // 넉백 등
       public bool TryStartUltimate(IBattleAction ultimate);
       public void Reset();                                // 활성화·풀 재사용·사망
   }
   ```
   동작 규칙 (테스트가 확인함)
   | 상황 | 규칙 |
   |---|---|
   | Waiting | `canAct && targetInRange`면 `Current ??= 다음 행동(큐 회전)` → Windup, 타이머 0, `WindupStarted` |
   | Windup | `canAct`일 때만 타이머 증가. `WindupTime` 도달 → `Executed(Current)`, `Current = null`, Recovery(타이머 = recoveryTime) |
   | Recovery | `canAct`일 때만 감소 (스턴 중 남은 후딜 보존). 0 이하 → Waiting |
   | 사거리 밖 | **의도적 변경**: 지금은 사거리 밖이면 `Character_Act()`가 아예 안 불려서 준비·후딜 타이머가 멈춤(이동 중엔 후딜이 안 줄어듦). 재설계에서는 새 행동 *시작*만 사거리를 요구하고, 진행 중인 준비·후딜은 계속 흐름. 면접에서 "규칙을 명시하면서 정리한 부분"으로 설명 가능 |
   | `Cancel()` | Windup이면 Waiting으로, **`Current` 유지 = 다시 시도** (11/27 결정). Recovery·Ultimate에서는 아무것도 안 함 |
   | Ultimate | `TryStartUltimate`: 이미 Ultimate면 false. Windup이면 취소 후 시작. 스턴과 무관하게 진행(지금처럼 `WaitForSeconds`와 같음). 끝나면 `UltimateExecuted` → Recovery |
   | `Reset()` | 큐를 처음 순서로, Waiting, `Current = null` |
3. **[나]** `GameCharacter`에 연결
   - 필드 `CharacterActionController action;` → `Initialized()`에서 `information.actionset`으로 rotation 만들어 생성 (기존 `initialize_action` 로직 재사용)
   - `FixedUpdate`의 `Character_Act()` 호출 → `action.Tick(Time.fixedDeltaTime, canAct, targetInRange)`
   - `action.Executed += a => { ((Character_action)a).Invoke(current_atk, this); /* 사운드·파티클·게이지 */ };`
   - `forced()`의 취소 → `action.Cancel()` / `use_LB()` → `action.TryStartUltimate(LimitBurst)`
   - 삭제: `Act()`, `Act_LB()`, `Character_Act()`, `on_action`, `init_timer`, `delay_time`, `act_corutine`, `_current_action`, `Action_handler`, `CancelAction_handler`, `LB_handler`
4. **[나]** Play로 전투 1회 확인 → 커밋
5. **[Claude]** 테스트 실행, 결과를 작업 기록에 정리

### STEP 2 — `CharacterRoster` + `TargetSelector` (1시간)
**[Claude] 준비 완료**: 테스트 (아래 API).

1. **[나]** `Battle/Core/ITargetable.cs`
   ```csharp
   public interface ITargetable
   {
       Vector3 Position { get; }
       bool IsAlive { get; }
       int CurrentHp { get; }
       bool Focused { get; }
   }
   ```
   `GameCharacter : ITargetable` (각각 `transform.position`, `object_activasion && current_hp > 0`, `current_hp`, `focused`)
2. **[나]** `Battle/Core/CharacterRoster.cs`
   ```csharp
   public sealed class CharacterRoster
   {
       public IReadOnlyList<ITargetable> Get(Team team);
       public void Add(ITargetable unit, Team team);
       public void Remove(ITargetable unit, Team team);
       public void Clear();
   }
   ```
3. **[나]** `Battle/Core/TargetSelector.cs`
   ```csharp
   public sealed class TargetSelector
   {
       public TargetSelector(CharacterRoster roster);
       public ITargetable FindNearest(Team team, Vector3 from);   // 할당 0, sqrMagnitude, 죽은 대상 제외
       public void Select(Team team, Vector3 from, Priority priority, PrioritySort sort, int count, List<ITargetable> results);
       public void AddInRange(Team team, Vector3 center, float radius, List<ITargetable> results); // 범위 공격
   }
   ```
   - 생성자: `TargetSelector(CharacterRoster roster, System.Random random = null)` — `UnityEngine.Random` 대신 주입 (테스트 재현성)
   - `results.Clear()` 후 채움 (새 리스트 만들지 않음). 죽은 대상 제외
   - focused 대상이 있으면 그 대상들만 후보 (기존 규칙)
   - 정렬: 내부 재사용 버퍼(`struct {ITargetable, float score}` 리스트) + `List.Sort(Comparison)` (Comparison은 static 필드에 캐시)
   - **정렬 규칙 — 기존 코드 버그를 정리함** (점수 = 거리 또는 현재 HP, 오름차순)
     | sort | 기존 동작 | 새 규칙 |
     |---|---|---|
     | `highest` | 오름차순 앞 N | 그대로 (가까운/HP 낮은 순) |
     | `Lowest` | **`highest`와 완전히 같음** (버그) | 내림차순 앞 N |
     | `secondHighest` | 1칸 건너뛰고 N. 후보가 N+1개 이하면 **IndexOutOfRange** | 1칸 건너뜀, 후보가 1개면 그 1개 |
     | `SecondLowest` | focused 목록이 아닌 원본 리스트를 **뒤집고(공유 리스트 변경)** 위와 같은 버그 | 내림차순에서 1칸 건너뜀 |
     | `All` | focused가 있으면 `List.Count`로 순회해 **IndexOutOfRange** | 후보 전부 |
     | `RandomAndNotMultiple` | count > 후보 수면 예외 | 후보 수로 제한, 중복 없음 |
     | `RandomAndMultiple` | — | count만큼, 중복 허용 |
     | count > 후보 수 | 예외 | 후보 수로 제한 |
   - 실제 데이터(JSON)는 대부분 `highest`(0)만 써서 게임에서 드러나지 않았던 버그들. README "찾은 버그"에 추가할 거리
4. **[나]** 연결: `ActionClass.Target(c)` / `set_target()`이 `Character_Priority.instance` 대신 `TargetSelector` 사용. `Character_Priority.cs`는 삭제
5. **[나]** 전투 로그: `Battle/Core/BattleLog.cs`
   ```csharp
   public static class BattleLog
   {
       [System.Diagnostics.Conditional("BATTLE_LOG")]
       public static void Info(string message) => UnityEngine.Debug.Log(message);
   }
   ```
   (이 파일만 예외로 `Debug` 사용. 테스트에서는 `BATTLE_LOG`를 정의하지 않으니 호출 자체가 사라짐)
   `Character_action.Invoke`의 로그 문자열 조립 → `BattleLog.Info($"...")`로 감싸기
6. **[나]** Play 확인 → 커밋
7. **[나]** 측정 label=`struct-target` ⛔ ([Claude] 비교용)

### STEP 3 — `CharacterCombatState` (1시간, 시간 없으면 건너뜀 ✂)
```csharp
public sealed class CharacterCombatState
{
    public CharacterCombatState(int maxHp, int atk, float lbGaugeMax = 100f);
    public int MaxHp { get; } public int Hp { get; } public int Atk { get; }
    public bool IsDead { get; }
    public float StunRemaining { get; }
    public bool CanAct { get; }                 // !IsDead && StunRemaining <= 0
    public float LbGauge { get; } public bool LbReady { get; }
    public event Action<int, int> HpChanged;    // (현재 hp, 변화량)
    public event Action Died;
    public event Action<float> LbGaugeChanged;
    public void TakeDamage(int amount, float multiplier);   // 기존 hitted: RoundToInt(a * HitteDamageNumber)
    public void Heal(int amount);                           // MaxHp 상한
    public void ApplyStun(float seconds);                   // 기존 set_cant_handle_time: 더 긴 값 유지
    public void AddLbGauge(float gain);                     // 상한 고정
    public bool TryConsumeLb();                             // 가득 찼을 때만 0으로 + true
    public void Tick(float dt);                             // 스턴 감소
    public void Reset(int maxHp, int atk);
}
```
- `GameCharacter`의 `current_hp`, `LB_gauge`, `cant_handle_time` 읽기·쓰기를 이 클래스로
- 버프/디버프(`frame_handelr`)는 이번에 옮기지 않음

### STEP 4 — 스테이지 분리 + 테스트 씬 (2.5시간) ⛔ 테스트 씬은 이게 끝나야 가능
**목표**: 전투 시작 입구를 `BattleSession.Begin(BattleSetup)` 하나로.

1. **[나]** `Battle/Core/BattleFlow.cs` — 웨이브·시간·승패 (테스트 준비 완료)
   ```csharp
   public enum BattleResult { None, Win, Lose, TimeOver }

   public sealed class BattleFlow
   {
       public BattleFlow(int waveCount, float timeLimit, float waveInterval);
       public int CurrentWave { get; }
       public float TimeLeft { get; }
       public BattleResult Result { get; }
       public event Action<int> WaveRequested;        // 웨이브 n 생성 요청 (1부터)
       public event Action<int> SecondsLeftChanged;   // 표시용 정수 초가 바뀔 때만
       public event Action<BattleResult> Ended;       // 한 번만
       public void Start();                            // WaveRequested(1)
       public void Tick(float dt, int playersAlive, int enemiesAlive);
   }
   ```
   규칙: 결과가 나면 더 이상 이벤트 없음 / 플레이어 0 → Lose / 마지막 웨이브 적 0 → Win / 중간 웨이브 적 0 → `waveInterval` 후 다음 웨이브 / 시간 0 → **TimeOver** (기존 버그 수정)
2. **[나]** `Battle/Runtime/BattleSetup.cs` (데이터만)
   ```csharp
   public sealed class BattleUnit { public GameObject Prefab; public CharacterInformation Info; public CharacterData Data; public RuntimeAnimatorController Animator; }
   public sealed class BattleSetup
   {
       public StageInformation Stage;             // waveNumber, spawn 목록
       public List<BattleUnit> Players = new();
       public List<BattleUnit> EnemyTypes = new(); // Stage.spawn[i].index가 가리킴
       public float TimeLimit = 180f;
   }
   ```
3. **[나]** `Battle/Runtime/CharacterSpawner.cs` — 지금 `Stage`의 `create_player`, `create_enemy_List`, `create_enemy`, 풀(`PullingChrList`), `spawn_point` 사용을 옮김. `Spawn(BattleUnit, Team) → GameCharacter`
4. **[나]** `Battle/Runtime/BattleSession.cs` (MonoBehaviour)
   - `Begin(BattleSetup)`: Roster 초기화 → 플레이어 생성 → `BattleFlow.Start()`
   - `Update`: `flow.Tick(Time.deltaTime, roster.Get(Player).Count, roster.Get(Enemy).Count)`
   - 이벤트를 밖으로: `WaveStarted`, `SecondsLeftChanged`, `Ended`, `CharacterSpawned`
   - 참조 금지: 캔버스, 계정(`GameManager`), 배경음, 지형 → 전부 이벤트 구독자로
5. **[나]** `Battle/Runtime/BattleHud.cs` — `create_slider`, 아이콘, 데미지 폰트, `LeftTimeText`/`LeftRoundText` 갱신을 이벤트 구독으로. **HUD 최적화가 여기서 같이 끝남** (초가 바뀔 때만 텍스트 갱신)
6. **[나]** `Stage.cs`를 줄이기: `setStage(...)`는 `BattleSetup`을 만들어 `session.Begin()` 호출하는 어댑터로. `Ended` 구독해서 보상·미션·결과 화면(`StageClear`, `LoseCanvas`)만 처리. 지형 생성은 그대로 `Stage`에 둠
7. **[나]** `Stage._stage.PlayerCreated/EnemyCreated`를 읽던 곳 → `CharacterRoster`
8. **[나]** 메뉴 경로로 Play 확인 → 커밋 → 측정 label=`stage-split`
9. **[Claude]** STEP 4 커밋을 받으면 테스트 씬 준비:
   - `Development/BattleTestBootstrap.cs`: Inspector에서 프리팹 + `Data/Json/Character/*.json`(TextAsset) + 스테이지 JSON 지정 → `BattleSetup` 만들어 `Begin()`. 계정·Addressables·메뉴 불필요
   - `BattleMetricsRecorder`를 테스트 씬 기준으로 바꿔 **Play 한 번에 전/후 측정 자동 실행** (C++ `--bench`처럼)
10. **[나]** `Scenes/BattleTest.unity` 만들기: 빈 씬에 `BattleSession`, `CharacterSpawner`, spawn point 2개, 카메라, `BattleTestBootstrap` 배치 (씬 파일은 Unity에서 만들어야 함)

### STEP 5 — 마무리 (1시간)
1. **[나]** 최종 측정 label=`final` (테스트 씬에서)
2. **[Claude]** 측정표·구조도·버그 3개 → README 반영 초안, 작업 기록 정리
3. **[나]** README 검토 → 커밋 → 푸시

---

## 2-1. 테스트 실행 (STEP마다)

```powershell
dotnet run --project D:\GIthub\UnityFight_Portfolio\tests\BattleCore.Tests\BattleCore.Tests.csproj
```
- `Battle/Core`에 파일이 생기는 만큼 테스트가 자동으로 켜짐 (`CharacterActionController.cs` → 행동 테스트 13개, `TargetSelector.cs` → 10개, `BattleFlow.cs` → 7개, `CharacterCombatState.cs` → 5개)
- 특정 그룹만: 끝에 `-- Action` / `-- Target` / `-- Flow` / `-- Combat`
- Unity 6 설치 경로의 `UnityEngine.CoreModule.dll`을 참조함 (`Vector3`, `Mathf`용). 설치 경로가 다르면 `-p:UnityManaged=경로/`
- 테스트가 맞는지는 Claude가 별도 참고 구현으로 35/35 통과를 확인함 (참고 구현은 저장소에 넣지 않음)

## 3. 시간이 부족할 때 자르는 선 ✂
1. STEP 3 (CombatState) — 먼저 자름. 구조 이야기는 STEP 1·2·4로 충분
2. STEP 4의 HUD 분리 — `LeftTimeText`, `LeftRoundText`만 고치고 나머지는 `Stage`에 남김
3. 테스트 씬 — STEP 4의 1~4까지만 해도 `BattleFlow` 단위 테스트로 "테스트 가능해짐"을 보여줄 수 있음

## 4. 체크포인트마다 확인할 것
- [ ] 메뉴 경로로 전투 시작 → 웨이브 넘어감 → 승리/패배 화면
- [ ] 넉백 맞은 캐릭터가 스턴 후 다시 공격
- [ ] 필살기 버튼 1번 = 필살기 1번 (재시도 후에도)
- [ ] 시간 초과 시 패배(또는 정한 결과) 화면
- [ ] `tests/BattleCore.Tests` 전부 통과
