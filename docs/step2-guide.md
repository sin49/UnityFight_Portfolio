# STEP 2 가이드: `CharacterRoster` + `TargetSelector`

> 앞부분(1~4단계)은 테스트로 확인하는 Core 클래스 만들기, 뒷부분(5~8단계)은 게임에 연결하기.
> 줄 번호는 11/30 기준. 테스트 10개:
> ```powershell
> dotnet run --project D:\GIthub\UnityFight_Portfolio\tests\BattleCore.Tests\BattleCore.Tests.csproj -- Target
> ```
> 파일 3개를 `Scripts/Battle/Core/`에 만들면 테스트가 켜져요 (`TargetSelector.cs`가 있어야 켜짐). **`using Unity.VisualScripting;`이 자동으로 들어가지 않았는지** 꼭 확인하세요.

## 왜 바꾸나 (면접 설명용, 기존 `Priority/Character_Priority.cs`에서 확인한 것)
| 기존 | 문제 |
|---|---|
| `set_target`이 매 프레임 `get_Character_by_distance_nearest` 호출 → 적마다 `new Distance_Member` + `Sort` | 대상이 없을 때마다 할당과 정렬. 가장 가까운 1명만 필요한데 전체 정렬 |
| `get_Characters`가 행동마다 `new List` 2~3개 + `Debug.Log` 문자열 조립 | 행동당 할당 (기준선 측정의 주요 항목) |
| `Target = Stage._stage.EnemyCreated` | 타깃 계산이 `Stage` 싱글턴에 묶여 있어 테스트 불가 |
| `Lowest`가 `highest`와 코드가 똑같음 | 버그: 먼/HP 높은 대상을 못 고름 |
| `All` + focused 대상: `List.Count`(원본)로 `tmp2`(focused만)를 순회 | 버그: IndexOutOfRange |
| `secondHighest`: 후보가 적으면 `tmp2[i + 1]` | 버그: IndexOutOfRange |
| `SecondLowest`: `List.Reverse()` | 버그: focused 목록이 아니라 원본 공유 리스트를 뒤집음 |
| `Random...`: count > 후보 수 | 버그: 예외 |
| `Circlerange`: 범위 밖 대상이 하나 나오면 `break` | 버그: 그 뒤에 있는 범위 안 대상을 놓침 |

실제 JSON 데이터는 거의 `highest`만 써서 게임에서는 드러나지 않았던 버그들이에요. README "찾은 버그"에 넣을 거리예요.

---

## 1단계: `ITargetable.cs`
```csharp
using UnityEngine;

public interface ITargetable
{
    Vector3 Position { get; }
    bool IsAlive { get; }
    int CurrentHp { get; }
    bool Focused { get; }
}
```
Core에서 `UnityEngine.Vector3`는 써도 돼요 (규칙상 허용).

## 2단계: `CharacterRoster.cs`
**통과할 테스트**: `Roster_add_remove_by_team`

팀별로 리스트 2개를 들고 있는 단순한 클래스예요.
```csharp
using System.Collections.Generic;

public sealed class CharacterRoster
{
    readonly List<ITargetable> players = new List<ITargetable>();
    readonly List<ITargetable> enemies = new List<ITargetable>();

    List<ITargetable> ListOf(Team team) => team == Team.Player ? players : enemies;

    public IReadOnlyList<ITargetable> Get(Team team) => ListOf(team);
    public void Add(ITargetable unit, Team team) { /* 이미 있으면 넣지 않기 (Contains) */ }
    public void Remove(ITargetable unit, Team team) { /* ListOf(team).Remove(unit) */ }
    public void Clear() { /* 둘 다 Clear */ }
}
```
- `Get`이 `IReadOnlyList`를 돌려주는 이유: 밖에서 `Add`/`Remove`를 못 하게 막아요. 기존에는 `Character_Priority`가 `Stage`의 리스트를 직접 받아서 `Reverse()`로 바꿔 버렸어요 (위 표의 `SecondLowest` 버그).
- `Add`에서 중복을 막아 두면 풀에서 같은 적을 다시 쓸 때 안전해요.

## 3단계: `TargetSelector.cs` — `FindNearest`
**통과할 테스트**: `FindNearest_skips_dead_and_handles_empty`, `FindNearest_does_not_allocate`

```csharp
public sealed class TargetSelector
{
    readonly CharacterRoster roster;
    readonly System.Random random;

    public TargetSelector(CharacterRoster roster, System.Random random = null)
    {
        this.roster = roster;
        this.random = random ?? new System.Random();
    }

    public ITargetable FindNearest(Team team, Vector3 from) { ... }
}
```
`FindNearest` 채우기
1. `var list = roster.Get(team);`
2. `ITargetable best = null; float bestSqr = float.MaxValue;`
3. **`for`문으로** 돌기 (`foreach`를 `IReadOnlyList`에 쓰면 할당이 생겨요)
   - `if (!u.IsAlive) continue;`
   - `float d = (u.Position - from).sqrMagnitude;` (`magnitude`는 제곱근 계산이 들어가요. 크기 비교만 하면 되니까 제곱 거리로 충분해요)
   - `d < bestSqr`면 `best`, `bestSqr`를 바꾸기
4. `return best;` (아무도 없으면 null)

전체 정렬(`O(n log n)` + 할당) → 한 번 훑기(`O(n)`, 할당 0). 측정표에서 비교할 핵심이에요.

## 4단계: `TargetSelector` — `Select`, `AddInRange`
**통과할 테스트**: 나머지 7개

### 4-1. 점수 버퍼 (할당 없이 정렬하기)
클래스 안에:
```csharp
struct Scored { public ITargetable Unit; public float Score; }
readonly List<Scored> buffer = new List<Scored>();
static readonly Comparison<Scored> Ascending = (a, b) => a.Score.CompareTo(b.Score);
```
- `struct` 리스트라서 `Add`할 때 객체를 새로 만들지 않아요 (기존 `new Distance_Member`와 비교).
- `Comparison`을 `static readonly` 필드에 한 번만 만들어 두는 이유: `buffer.Sort((a, b) => ...)`처럼 그 자리에서 람다를 쓰면 호출할 때마다 할당이 생길 수 있어요.
- `using System;`이 필요해요 (`Comparison`).

### 4-2. `Select(Team team, Vector3 from, Priority priority, PrioritySort sort, int count, List<ITargetable> results)`
순서대로:
1. `results.Clear(); buffer.Clear();`
2. **후보 모으기**: 살아 있는 대상을 `buffer`에 넣기. 점수는
   - `Priority.Distance` → `(u.Position - from).sqrMagnitude`
   - `Priority.HP` → `u.CurrentHp`
   - (`self`는 Selector가 아니라 호출하는 쪽에서 처리, 7단계)
3. **focused 규칙**: 후보 중 `Focused`가 하나라도 있으면 focused가 아닌 후보는 `buffer`에서 빼기.
   - 할당 없이 빼는 방법: 뒤에서부터 `for (int i = buffer.Count - 1; i >= 0; i--)` 돌면서 `RemoveAt(i)`.
4. 후보가 0명이면 `return`.
5. `buffer.Sort(Ascending);` (오름차순 = 가까운/HP 낮은 순)
6. **sort별로 `results` 채우기**. `n = 후보 수`, `take = Math.Min(count, n)`

| sort | 채우는 방법 |
|---|---|
| `highest` | `buffer[0] ~ buffer[take-1]` |
| `Lowest` | 뒤에서부터: `buffer[n-1], buffer[n-2], ...` take개 |
| `secondHighest` | `n == 1`이면 `buffer[0]` 하나. 아니면 `buffer[1]`부터 `Math.Min(count, n-1)`개 |
| `SecondLowest` | `n == 1`이면 `buffer[0]` 하나. 아니면 `buffer[n-2]`부터 거꾸로 `Math.Min(count, n-1)`개 |
| `All` | 전부 |
| `RandomAndNotMultiple` | 아래 |
| `RandomAndMultiple` | `count`번 `buffer[random.Next(n)]` (중복 허용, **개수 제한 없음**) |

`RandomAndNotMultiple` (중복 없이 take개): 부분 셔플을 쓰면 할당이 없어요.
```
for i = 0 .. take-1:
    j = random.Next(i, n)       // i 이상 n 미만
    buffer[i]와 buffer[j] 자리 바꾸기 (struct라 var tmp = buffer[i]; buffer[i] = buffer[j]; buffer[j] = tmp;)
    results.Add(buffer[i].Unit)
```
테스트 확인용 값 (적 e1~e4: x=1,3,5,7 / HP=50,10,80,30):
- Distance highest 2 → `e1,e2`, Lowest 2 → `e4,e3`
- HP highest 1 → `e2`, secondHighest 1 → `e4`, SecondLowest 1 → `e1`

### 4-3. `AddInRange(Team team, Vector3 center, float radius, List<ITargetable> results)`
- **`results.Clear()`를 하지 않아요** (이름이 Add인 이유. 범위 공격에서 여러 번 이어 붙일 수 있게).
- 살아 있고 `(u.Position - center).sqrMagnitude <= radius * radius`인 대상을 `results.Add`.
- `break` 없이 끝까지 (기존 버그).

---

## 5단계: `GameCharacter : ITargetable`
클래스 선언 `public class GameCharacter : _GameOBj, Character` 뒤에 `, ITargetable`를 추가하고 4줄:
```csharp
public Vector3 Position => transform.position;
public bool IsAlive => object_activasion && current_hp > 0;
public int CurrentHp => current_hp;
public bool Focused => focused;
```

## 6단계: `Stage`가 Roster와 Selector를 가짐
STEP 4에서 `BattleSession`으로 옮길 거라, 지금은 **기존 리스트(`PlayerCreated`/`EnemyCreated`)를 그대로 두고 옆에서 같이 관리**해요. 카메라(`cameraMove`), 튜토리얼, `Stage` 승패 판정이 아직 기존 리스트를 읽기 때문이에요.

`Stage.cs`:
```csharp
public readonly CharacterRoster Roster = new CharacterRoster();
public TargetSelector Targets { get; private set; }
```
- `Awake()` (43줄)에서 `Targets = new TargetSelector(Roster);`
- `PlayerCreated.Add(chr);` (425줄) 옆에 `Roster.Add(chr, Team.Player);`
- `EnemyCreated.Add(chr);` (477줄) 옆에 `Roster.Add(chr, Team.Enemy);`
- `PlayerCreated.Remove(character);` (570줄) 옆에 `Roster.Remove(character, Team.Player);`
- `EnemyCreated.Remove(character);` (576줄) 옆에 `Roster.Remove(character, Team.Enemy);`

## 7단계: 타깃을 찾는 두 곳 바꾸기
### 7-1. `GameCharacter.set_target()` (539줄)
```csharp
Team opponent = T == Team.Player ? Team.Enemy : Team.Player;
chasing_target = Stage._stage.Targets.FindNearest(opponent, transform.position) as GameCharacter;
if (chasing_target != null) { ... 기존 if 안 내용 ... }
```
(`if ((chasing_target = ...))` 한 줄로 쓴 걸 두 줄로 나누면 읽기 쉬워요)

### 7-2. `ActionClass.Target(c)` (`Character_action.cs` 179줄)
결과를 받을 리스트를 밖에서 넘기게 바꿔요.
```csharp
static readonly List<ITargetable> selectBuffer = new List<ITargetable>();

public void Target(GameCharacter c, List<GameCharacter> results)
{
    results.Clear();
    if (priority == Priority.self) { results.Add(c); return; }

    // target_team: Player = 우리 팀, Enemy = 상대 팀 (기존 규칙)
    Team team = target_team == Team.Player ? c.T : (c.T == Team.Player ? Team.Enemy : Team.Player);
    var targets = Stage._stage.Targets;

    targets.Select(team, c.transform.position, priority, PrioritySort, TargetMemberNumber, selectBuffer);
    if (attacktype == AttackType.Circlerange)
    {
        // 고른 대상마다 주변 attacksize 안의 같은 팀을 더함 (고른 대상 자신도 거리 0이라 포함됨)
        int picked = selectBuffer.Count;
        for (int i = 0; i < picked; i++)
            targets.AddInRange(team, selectBuffer[i].Position, attacksize, selectBuffer);
        selectBuffer.RemoveRange(0, picked);   // 처음 고른 것은 AddInRange로 다시 들어갔으니 앞부분 제거
    }
    for (int i = 0; i < selectBuffer.Count; i++)
        results.Add((GameCharacter)selectBuffer[i]);
}
```
- `selectBuffer`가 `static`인 이유: 행동은 메인 스레드에서 하나씩 실행되니까 하나를 같이 써도 돼요.
- 대상이 여러 명인 범위 공격은 겹치는 대상이 두 번 들어갈 수 있어요 (기존도 같음). 신경 쓰이면 `results.Contains`로 걸러요.

`Character_action.Invoke` (114줄 주변):
```csharp
// 필드로 (행동마다 new 하지 않게)
List<GameCharacter>[] targetBuffer;

// Invoke 안에서
if (targetBuffer == null || targetBuffer.Length != ActionDesc.Count)
{
    targetBuffer = new List<GameCharacter>[ActionDesc.Count];
    for (int i = 0; i < targetBuffer.Length; i++) targetBuffer[i] = new List<GameCharacter>();
}
for (int i = 0; i < ActionDesc.Count; i++)
    ActionDesc[i].Target(c, targetBuffer[i]);
```
그 아래 `Targets[i]`를 `targetBuffer[i]`로 바꾸세요.

## 8단계: 로그 끄기 (`BattleLog`)
`Scripts/Battle/Core/BattleLog.cs`:
```csharp
public static class BattleLog
{
    [System.Diagnostics.Conditional("BATTLE_LOG")]
    public static void Info(string message) => UnityEngine.Debug.Log(message);
}
```
- `Conditional`은 `BATTLE_LOG`가 정의되지 않으면 **호출 줄 자체를 컴파일에서 지워요.** 인자로 넘긴 `$"..."` 문자열 조립도 같이 사라져요.
- (12/1) 11/30 밤 정리에서 게임 코드의 `Debug.Log`는 전부 `DevLog.Log`(에디터·Development Build에서만 찍힘)로 바뀌었어요. 전투 로그는 에디터에서도 끄려는 거라 `BattleLog`는 그대로 필요해요.
- `Invoke`의 `string n = ...; foreach ... n += ...; DevLog.Log(n);` 블록(127줄)은 반복문이라 `Conditional`로 못 지워요. 블록 전체를 `#if BATTLE_LOG` ... `#endif`로 감싸세요.
- `DevLog.Log("액션 실행 중" + i);` (132줄) → `BattleLog.Info("액션 실행 중" + i);`
- `Character_Priority.cs` 27줄의 우선순위 로그는 9단계에서 파일째 지워져요.
- 로그를 보고 싶을 때: Unity `Project Settings > Player > Scripting Define Symbols`에 `BATTLE_LOG` 추가

## 9단계: 정리와 확인
1. `Priority/` 폴더 전체 삭제 (`Character_Priority.cs`, `Priority_Member/`, 빈 `LIstSort/`). Unity 안에서 지우면 `.meta`도 같이 지워져요. (12/1) `Priority_Member`를 쓰던 `Legacy/Unused/.../Distance_priority.cs`는 11/30 밤에 지워져서, 이제 `Priority_Member`를 쓰는 곳은 `Character_Priority.cs`뿐이에요
2. Unity 컴파일 오류 0
3. Play 확인
   - [ ] 캐릭터가 가장 가까운 적을 쫓아가는지
   - [ ] 회복 스킬(우리 팀 대상)이 아군에게 들어가는지
   - [ ] 범위 공격이 주변 적에게도 들어가는지 (있는 캐릭터로)
   - [ ] 웨이브가 넘어가고 승리/패배 판정이 그대로인지
   - [ ] Console에 전투 로그가 안 찍히는지
4. 커밋 → 측정 label=`struct-target` (3회) → Claude가 기준선과 비교
