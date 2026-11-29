# STEP 1 연결 가이드: `CharacterActionController` → `GameCharacter`

> 파일: `Scripts/Object/Character/basic/GameCharacter.cs` (줄 번호는 11/30 커밋 `f0c6dd97` 기준)
> 이 단계는 테스트가 확인해 주지 않아요. **Play로 확인**해야 해요. 단계마다 Unity 컴파일 오류가 없는지만 보면서 진행하세요.
> 시작 전 커밋 완료(`f0c6dd97`). 꼬이면 `git checkout -- Client/1_backup/Assets/_Project/Scripts/Object/Character/basic/GameCharacter.cs`로 되돌릴 수 있어요.

## 바꾸기 전에 알아둘 것 (기존 코드에서 확인한 점)
| 기존 | 어디 | 새 구조에서 |
|---|---|---|
| `checker()`가 false면(공중, 화면 밖, 스턴) `FixedUpdate`가 바로 끝남 → 필살기 코루틴만 따로 계속 돎 | 20줄 | `checker()`가 false여도 살아 있으면 `Tick(dt, canAct: false, ...)` 호출. 그래야 필살기는 진행하고 일반 행동은 멈춤 |
| `Character_Act()`는 사거리 안일 때만 호출 | 43줄 | `Tick`은 매 프레임 **한 번** 호출, 사거리는 `targetInRange`로 넘김 |
| 행동 시작 때 `transform.LookAt(대상)` | 330줄 | `WindupStarted` 구독 함수에서 |
| `Act()`가 효과 후에 하던 일: 타격음, 파티클, LB 게이지, `notifyObserver()` | 344~367줄 | `Executed` 구독 함수에서 |
| 취소 = `CancelAction_handler` (코루틴 정지 + `C_ani.stop_current_animation`) | 166, 183, 233, 407줄 | `action.Cancel()` + 애니메이션 정지 |
| `OnEnable`마다 `Initialized()` → `initialize_action()` | `_GameOBj` 56줄 | 컨트롤러는 **처음 한 번만** 만들고, 그 뒤로는 `Reset()`만 |
| `Legacy/Unused/Character/Player1.cs`가 `action_queue`를 씀 (프리팹에서는 안 씀) | Player1 26줄 | `action_queue`를 지우면 컴파일 오류. Player1의 `OnDisable` 함수를 지우세요 |

---

## 1. 필드 추가, 컨트롤러 만들기
`#region 행동`에 필드 추가:
```csharp
CharacterActionController action;
readonly List<IBattleAction> rotationBuffer = new List<IBattleAction>();
```

`initialize_action()` (287줄)을 이렇게 바꾸세요. 기존 `actionset` 해석 로직은 그대로 두고, 담는 곳만 `action_queue` → `rotationBuffer`로 바꿔요.
```csharp
void initialize_action()
{
    LimitBurst = information.LB;
    if (action != null)          // 풀 재사용·재활성화: 상태만 처음으로
    {
        action.Reset();
        return;
    }
    rotationBuffer.Clear();
    foreach (string s in information.actionset)
    {
        if (s.Contains("skill"))
            rotationBuffer.Add(information.skills[int.Parse(s.Substring(5)) - 1]);
        else
            rotationBuffer.Add(information.normalattack);
    }
    action = new CharacterActionController(rotationBuffer, action_delay);
    action.WindupStarted += OnWindupStarted;          // 구독은 여기서 딱 한 번
    action.Executed += OnActionExecuted;
    action.UltimateExecuted += OnUltimateExecuted;
}
```
- **구독을 `if (action != null) return;` 뒤에 둔 게 핵심이에요.** 기존 버그(OnEnable마다 핸들러를 다시 등록해서 필살기가 여러 번 나감)가 구조적으로 생길 수 없어요.
- 람다(`a => ...`) 대신 함수 이름을 쓰면 나중에 `-=`로 해제할 수도 있고 읽기도 쉬워요.
- `actionset`이 비어 있으면(`rotationBuffer.Count == 0`) 컨트롤러가 `% 0`에서 오류가 나요. 기존에는 `action_queue.Count == 0`이면 `return`했어요. 같은 보호가 필요하면 `Tick`을 부르기 전에 `rotationBuffer.Count > 0`인지 확인하세요.

## 2. 구독 함수 3개 (`Act()`, `Act_LB()` 내용을 옮김)
```csharp
void OnWindupStarted(IBattleAction a)
{
    transform.LookAt(new Vector3(chasing_target.transform.position.x, transform.position.y, chasing_target.transform.position.z));
    if (is_animation)
        C_ani.active_action_animation((Character_action)a);
    BattleMetricsRecorder.CountAction();
}

void OnActionExecuted(IBattleAction a)
{
    var act = (Character_action)a;
    act.Invoke(current_atk, this);
    if (AudioPlayer != null)
        AudioPlayer.PlayHitClip(act);
    if (chasing_target != null)       // 준비 중에 대상이 사라졌을 수 있음
        particle_System.CreateHitEffect(transform.position + (transform.position - chasing_target.transform.position) / 2 * -1);
    gain_LBgauge();
    notifyObserver();
}

void OnUltimateExecuted(IBattleAction a)
{
    ((Character_action)a).Invoke(current_atk, this);
    notifyObserver();
}
```
- `chasing_target`은 `OnWindupStarted`에서는 null이 아니에요 (사거리 안 = 대상 있음). `OnActionExecuted`에서는 null일 수 있어요. 스턴 때 `CantHandle_handler`가 대상을 지워요.
- `AudioPlayer`는 `?.` 말고 `!= null`로 쓰세요. Unity 오브젝트는 `?.`이 "파괴된 오브젝트"를 못 걸러요.
- **측정 주의:** 기존에는 `CountAction()`이 `Action_handler` 반복문 안에 있어서 **행동 한 번에 2번** 셌어요 (핸들러가 2개). 이제는 1번 세요. 전/후 비교할 때 Claude가 맞춰서 계산할게요.

## 3. `FixedUpdate` (17줄)
```csharp
protected void FixedUpdate()
{
    float dt = Time.fixedDeltaTime;
    if (!checker())
    {
        // 공중·화면 밖·스턴: 일반 행동은 멈추고, 필살기만 계속
        if (object_activasion && !isDie && action != null)
            action.Tick(dt, false, false);
        return;
    }

    execute_frame_handler();
    set_target();

    bool inRange = false;
    if (chasing_target != null)
    {
        if (target_distance > information.distancenumber)
        {
            execute_Handler(Move_handler);
        }
        else
        {
            inRange = true;
            is_target_on_distance = true;
            rgd.linearVelocity = new Vector3(0, rgd.linearVelocity.y, 0);
            if (is_animation)
                C_ani.stop_move_animation();
        }
    }
    action.Tick(dt, true, inRange);
}
```
- `Tick`은 두 갈래 중 어디로 가든 **딱 한 번** 불려요.
- **동작이 하나 달라져요 (의도한 변경):** 이동 중에도 후딜이 줄어들어요. 기존에는 사거리 밖이면 후딜 타이머도 멈췄어요. 가이드 STEP 1 표의 "사거리 밖" 줄이 이거예요.

## 4. 취소 4군데 (166, 183, 233, 407줄)
`execute_handler(CancelAction_handler);`를 지우고 아래로 바꾸세요. 반복되니까 함수 하나로 만드세요.
```csharp
void CancelAction()
{
    if (action != null)
        action.Cancel();
    if (is_animation)
        C_ani.stop_current_animation();
}
```
| 줄 | 함수 | 바꿀 것 |
|---|---|---|
| 166 | `deactive_chr` | `action.Reset();` + 애니메이션 정지 (비활성화 = 처음 상태로) |
| 183 | `Die` | `action.Reset();` (죽으면 필살기도 취소) |
| 233 | `forced` (넉백) | `CancelAction();` |
| 407 | `use_LB` | 지우기 (`TryStartUltimate`가 알아서 취소함, 아래 5번) |

## 5. 필살기 버튼 `use_LB()` (399줄)
```csharp
public void use_LB()
{
    if (LB_gauge < LB_gauge_max || LimitBurst == null || LimitBurst.action == null)
        return;
    if (!action.TryStartUltimate(LimitBurst))
        return;                     // 이미 필살기 중
    if (is_animation)
        C_ani.stop_current_animation();
    LB_gauge = 0;
    notifyObserver();
}
```
- 기존 `Act_LB` 맨 앞의 `LimitBurst.action == null` 검사를 여기로 옮겼어요.
- 기존에는 필살기 중에 버튼을 또 누르면 코루틴이 하나 더 돌았어요. 이제는 `TryStartUltimate`가 false를 돌려줘서 막혀요.
- `Debug.Log` 두 줄은 지워도 돼요.

## 6. 지울 것
| 무엇 | 줄 |
|---|---|
| 필드 `delay_time`, `_current_action`, `act_corutine`, `on_action`, `init_timer` | 272~279 |
| `action_queue`, `action_pop()` | 308~314 |
| `Character_Act()`, `Act()` | 315~367 |
| `Act_LB()` | 411~423 |
| `CancelAction_handler`, `Action_handler`, `LB_handler` 필드와 `execute_LB_handler()` | 431~433, 452~459 |
| `initialize_handler()` 안의 세 `Clear()` | 493, 495, 496 |
| `register_animation_handler()` 안 `CancelAction_handler.Add`, `Action_handler.Add` | 506, 507 |
| `register_Handler()` 안 `Action_handler.Add`, `CancelAction_handler.Add(...)` 블록, `LB_handler.Add` 두 줄 | 518~525 |
| `Legacy/Unused/Character/Player1.cs`의 `OnDisable()` | 22~25 |

남기는 것: `action_delay` (후딜 시간으로 씀), `LimitBurst`, `gain_LBgauge`, `on_LB`·`start_lb` (안 쓰지만 이번 범위 밖)

## 7. 확인 순서
1. Unity 컴파일 오류 0 (안 되면 에러 메시지를 붙여 주세요)
2. Play: 메뉴 → 스테이지 하나
   - [ ] 공격 순서가 `actionset`대로 도는지 (스킬이 있는 캐릭터로)
   - [ ] 넉백 맞은 캐릭터가 스턴이 끝난 뒤 다시 공격하는지
   - [ ] 필살기 버튼 1번 = 필살기 1번. "다시 하기"를 한 뒤에도 1번인지
   - [ ] 스턴 중에 필살기를 눌러도 나가는지
   - [ ] 타격음이 나는지 (`AudioPlayer`를 채웠다면. 아래 참고)
   - [ ] Console에 `GotoState` 경고나 NullReference가 없는지
3. 커밋 → Claude에게 알려주면 테스트 재실행, 클라이언트 컴파일 확인, 작업 기록

## 참고: 타격음 (같이 하면 좋음)
`Initialized()`의 `particle_System = this.GetComponent<Character_Particle_System>();` 아래에 한 줄:
```csharp
TryGetComponent(out AudioPlayer);
```
지금은 `AudioPlayer`에 값을 넣는 곳이 없어서 항상 null이에요.
