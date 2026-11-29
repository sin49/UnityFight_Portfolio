# STEP 1 채우기 가이드: `CharacterActionController`

> 파일: `Client/1_backup/Assets/_Project/Scripts/Battle/Core/CharacterActionController.cs`
> 빈 함수 상태에서 테스트는 3/13 통과 (11/30 확인). 아래 순서대로 채우면서 매번 테스트를 돌리면 통과 개수가 늘어나요.
>
> ```powershell
> dotnet run --project D:\GIthub\UnityFight_Portfolio\tests\BattleCore.Tests\BattleCore.Tests.csproj -- Action
> ```

## 이 클래스가 하는 일 (한 줄)
"지금 어느 단계인지(`Phase`)"와 "남은 시간(`timer`)"만 들고, 매 프레임 `Tick`에서 시간을 흘려 단계를 넘기고, 넘어갈 때 이벤트로 알린다.
기존 `GameCharacter`에서 코루틴, `on_action`, `init_timer`, `delay_time`, `act_corutine`, `_current_action`으로 흩어져 있던 상태를 이 클래스 하나로 모으는 거예요.

```
            canAct && 사거리 안
 Waiting ─────────────────────────▶ Windup ── timer ≥ WindupTime ──▶ Recovery ── timer ≤ 0 ──▶ Waiting
    ▲                                  │      (Executed 호출)              (canAct일 때만 줄어듦)
    └───────── Cancel() ───────────────┘  (Current 유지 → 같은 행동 다시 시도)

 TryStartUltimate() ──▶ Ultimate ── timer ≥ 필살기 WindupTime ──▶ Recovery
                     (스턴·Cancel 무시)   (UltimateExecuted 호출)
```

---

## 1단계: 필드 + 생성자 + `Reset()`
**통과할 테스트**: `Starts_in_waiting` (이미 통과), `Reset_restores_initial_state`의 일부

필드 (클래스 안 맨 위, 전부 `private`, `readonly`가 붙는 건 생성자에서만 넣는 값)

| 필드 | 타입 | 용도 |
|---|---|---|
| `rotation` | `readonly IReadOnlyList<IBattleAction>` | 받은 행동 목록. 순서대로 돌림 |
| `recoveryTime` | `readonly float` | 행동 후 쉬는 시간 |
| `nextIndex` | `int` | 다음에 꺼낼 행동 위치 |
| `timer` | `float` | Windup·Ultimate에서는 **지난 시간**(늘어남), Recovery에서는 **남은 시간**(줄어듦) |
| `ultimate` | `IBattleAction` | 진행 중인 필살기. `Current`와 따로 둠 (이유는 6단계) |

생성자
1. 매개변수 두 개를 필드에 저장
2. `Reset()` 호출 (초기 상태를 한 곳에서만 정하기 위해)

`Reset()`
- `Phase = ActionPhase.Waiting`
- `Current = null`, `ultimate = null`
- `nextIndex = 0`, `timer = 0f`
- **이벤트 구독은 지우지 않음.** 풀에서 다시 쓸 때도 구독은 그대로 두는 게 핵심이에요 (기존 버그: OnEnable마다 핸들러를 다시 등록해서 필살기가 여러 번 나감). `Ultimate_events_fire_once_after_many_resets`가 이걸 확인해요.

---

## 2단계: `Tick`의 뼈대 + Waiting
**통과할 테스트**: `Does_not_start_without_target_or_while_stunned` (유지), `Windup_then_execute_then_recovery` 첫 부분

```csharp
public void Tick(float dt, bool canAct, bool targetInRange)
{
    switch (Phase)
    {
        case ActionPhase.Waiting:  TickWaiting(canAct, targetInRange); break;
        case ActionPhase.Windup:   TickWindup(dt, canAct); break;
        case ActionPhase.Recovery: TickRecovery(dt, canAct); break;
        case ActionPhase.Ultimate: TickUltimate(dt); break;
    }
}
```
(private 함수로 나누는 건 선택. `switch` 안에 바로 써도 돼요.)

`TickWaiting`
1. `canAct && targetInRange`가 아니면 바로 `return`. **두 조건이 모두 필요**해요 (스턴 중이거나 사거리 밖이면 새 행동을 시작하지 않음).
2. `Current`가 `null`일 때만 다음 행동을 꺼내요.
   - `Current = rotation[nextIndex];`
   - `nextIndex = (nextIndex + 1) % rotation.Count;`
   - `Current`가 이미 있으면(취소된 행동) 꺼내지 않고 그걸 다시 써요. 이게 "취소 후 같은 행동 재시도" 규칙이에요.
3. `Phase = ActionPhase.Windup;` `timer = 0f;`
4. `WindupStarted?.Invoke(Current);` (`?.`는 구독자가 없을 때 null 오류 방지)

---

## 3단계: Windup
**통과할 테스트**: `Windup_then_execute_then_recovery`, `Rotation_order_A_B_A`(4단계 후), `Stun_freezes_windup_and_recovery` 앞부분

`TickWindup(dt, canAct)`
1. `canAct`가 false면 `return`. **스턴 중에는 타이머가 멈춰요** (취소가 아니라 일시정지).
2. **사거리는 보지 않아요.** 이미 시작한 준비는 대상이 멀어져도 계속 진행 (가이드의 "의도적 변경").
3. `timer += dt;`
4. `if (timer >= Current.WindupTime)`이면
   - 실행할 행동을 지역 변수에 잡아 두기: `var done = Current;`
   - `Current = null;`
   - `Phase = ActionPhase.Recovery;` `timer = recoveryTime;`
   - `Executed?.Invoke(done);`

   **순서 주의**: 상태를 먼저 바꾸고 이벤트를 마지막에 부르세요. 이벤트를 받은 쪽(`GameCharacter`)이 그 안에서 `Cancel()`이나 `TryStartUltimate()`를 부를 수 있는데, 상태가 아직 Windup이면 엉뚱하게 처리돼요.

---

## 4단계: Recovery
**통과할 테스트**: `Rotation_order_A_B_A`, `Recovery_continues_out_of_range`, `Stun_freezes_windup_and_recovery` 뒷부분

`TickRecovery(dt, canAct)`
1. `canAct`가 false면 `return` (스턴 중 남은 후딜 보존)
2. `timer -= dt;`
3. `if (timer <= 0f)` → `Phase = ActionPhase.Waiting;`
   - 여기서 바로 다음 행동을 시작하지 않아요. 다음 `Tick`의 Waiting에서 시작해요 (한 프레임 늦는 건 괜찮음).
4. 사거리는 보지 않아요 (이동 중에도 후딜이 줄어듦).

---

## 5단계: `Cancel()`
**통과할 테스트**: `Cancel_during_windup_retries_same_action`, `Cancel_does_not_leave_character_stuck`, `Cancel_outside_windup_does_nothing`

1. `if (Phase != ActionPhase.Windup) return;` (Recovery·Ultimate·Waiting에서는 아무것도 안 함)
2. `Phase = ActionPhase.Waiting;` `timer = 0f;`
3. **`Current`는 그대로 둬요.** 2단계의 "`Current`가 null일 때만 꺼냄" 덕분에 다음에 같은 행동을 다시 시작해요.

기존 버그와 비교 (면접 설명용): 예전에는 `StopCoroutine`만 해서 `on_action = true`가 남았고, 그래서 스턴이 끝나도 다시 공격하지 않았어요. 지금은 상태가 `Phase` 하나뿐이라 "멈춘 채로 남는" 경우가 없어요.

---

## 6단계: 필살기
**통과할 테스트**: `Ultimate_interrupts_windup_and_ignores_stun_and_cancel`, `Ultimate_events_fire_once_after_many_resets`

`TryStartUltimate(IBattleAction ult)`
1. `if (Phase == ActionPhase.Ultimate) return false;` (필살기 중 또 누름 → 거절)
2. `if (Phase == ActionPhase.Windup) Cancel();` → 준비 중이던 일반 행동은 취소되고, `Current`에 남아 필살기 후 다시 시도돼요.
3. `ultimate = ult;` `Phase = ActionPhase.Ultimate;` `timer = 0f;`
4. `return true;`
- Recovery 중에도 쓸 수 있어요 (막지 않음).

`TickUltimate(dt)`
1. **`canAct`를 보지 않아요.** 스턴 중에도 진행 (기존 `WaitForSeconds`와 같은 동작)
2. `timer += dt;`
3. `if (timer >= ultimate.WindupTime)`이면
   - `var done = ultimate;` `ultimate = null;`
   - `Phase = ActionPhase.Recovery;` `timer = recoveryTime;`
   - `UltimateExecuted?.Invoke(done);`

왜 `Current`와 따로 두나: 필살기를 `Current`에 넣으면, 취소된 일반 행동(재시도할 것)을 잃어버려요.

---

## 7단계: 할당 확인
**통과할 테스트**: `Tick_does_not_allocate` (지금도 통과, 계속 통과해야 함)

`Tick` 안에서 하면 안 되는 것: `new`, LINQ(`.First()`, `.Where()` 등), 람다 만들기, 문자열 조립(`$"..."`), `Debug.Log`, `foreach`로 인터페이스 목록 순회. 위 순서대로 쓰면 자연스럽게 할당이 없어요. 기존 코드는 행동마다 코루틴과 `WaitUntil`을 새로 만들었어요 (측정표의 "행동당 할당" 비교 대상).

---

## 다 통과한 뒤: `GameCharacter`에 연결 (redesign-guide STEP 1의 3번)
1. 필드 `CharacterActionController action;`
2. 생성: 기존 `initialize_action`이 만드는 행동 목록을 `List<IBattleAction>`에 담아 `new CharacterActionController(list, 후딜레이)`. **한 번만** 만들고 이벤트도 그때 한 번 구독
   - `action.WindupStarted += a => animation.active_action_animation((Character_action)a);`
   - `action.Executed += a => { ((Character_action)a).Invoke(current_atk, this); /* 사운드, 파티클, 게이지 */ };`
   - `action.UltimateExecuted += a => { /* 기존 Act_LB의 효과 부분 */ };`
3. `OnEnable`/풀 재사용: `action.Reset()`만 (구독 다시 하지 않음)
4. `FixedUpdate`: `action.Tick(Time.fixedDeltaTime, canAct, targetInRange);`
   - `canAct` = 살아 있음 && 행동 불가 시간 0 이하 (기존 `cant_handle_time` 검사)
   - `targetInRange` = 기존에 `Character_Act()`를 부르던 조건 (대상이 있고 사거리 안)
5. 넉백: `action.Cancel()`, 필살기 버튼: `action.TryStartUltimate(LimitBurst)`
6. 지우기: `Act()`, `Act_LB()`, `Character_Act()`, `on_action`, `init_timer`, `delay_time`, `act_corutine`, `_current_action`, `Action_handler`, `CancelAction_handler`, `LB_handler`
7. Play로 확인 → 커밋 → Claude가 테스트 실행과 기록
