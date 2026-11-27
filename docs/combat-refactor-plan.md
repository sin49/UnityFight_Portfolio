# 전투 코드 개선 계획 — 구조 분리 + 측정 기반 최적화

> 작성 2026-11-27 (Claude 분석·제안). 구현 전 계획이며 코드 변경은 아직 없음.
> 목표: 기어세컨드 공고의 핵심 문장 "구조 설계와 성능 최적화"에 **코드와 숫자로** 답하는 작업 1개.
> 범위: 일반 행동(전투 큐)과 타깃 검색만. 11/03 설계 가이드의 필살기 Director·BattleTime·Stage 분리는 **이번 범위 밖**.

## 업데이트 (2026-11-27 세부 검증 후)

**가장 빨리 해볼 최적화 1개: 전투 HUD 텍스트의 매 프레임 문자열 생성 제거** (타깃 검색이 아님)
- `UI/Game/LeftTimeText.Update()`: 매 프레임 `ToString()` 3번 + 이어붙이기 → 표시값(초)이 바뀌지 않아도 문자열 4개 할당
- `UI/Game/LeftRoundText.Update()`: 매 프레임 `ToString()` 2번 + 이어붙이기. 이미 `StageObserver`(`UpdateInformation`)를 구현해놓고 Update에서 매번 다시 그리고 있음
- 수정: 남은 초(int)가 바뀔 때만 텍스트 갱신 / 라운드는 `UpdateInformation`에서만 갱신. 10분 내 작업
- 왜 이걸 먼저: 전투와 무관하게 **매 프레임** 할당이 생기므로 `GC Allocated In Frame` 그래프에서 전/후가 가장 분명하게 보임. "옵저버를 만들어놓고 폴링하고 있었다"는 설명도 짧고 명확함
- 두 번째: 전투 로그(P1, P2). 행동마다 생기는 스파이크라 프레임 평균보다는 최대값과 GC 횟수로 보일 것으로 예상

**검증하며 고친 내용**
- 정책 변경(사용자 결정): 준비 중 취소된 행동은 **다시 시도**한다. 11/03 규칙("차례를 소비")은 폐기. 현재 수정 코드(`_current_action` 유지)가 이 정책과 맞음
- `use_LB()`는 이미 `CancelAction_handler`를 먼저 실행한 뒤 필살기를 시작함 → 2단계의 "필살기 입구에서 Cancel"은 새로 만들 필요 없이 `controller.Cancel()` 호출로 바꾸기만 하면 됨
- P3 보정: `Distance_Member` 할당 + `Sort()`는 타깃을 잃을 때뿐 아니라 **행동마다**도 돎 (`get_Characters` → `get_Character_by_distance`)
- 규모: 스테이지당 아군 최대 5명 + 적 최대 8명, 행동 간격 약 1.2초(준비 0.2~0.25초 + 후딜 1초) → 초당 행동 약 10회
- `Camera.main`은 Unity 6에서 캐시되므로 후보에서 제외
- 측정 도구: `Scripts/Development/BattleMetricsRecorder.cs` (AI 작성, Editor·Development Build에서만 컴파일). Unity 6000.4.6f1 어셈블리 기준 컴파일 확인. 플레이 시작 시 자동 생성, 전투 감지 → 2초 워밍업 → 20초 기록 → `docs/measure/battle_metrics.csv`

## 1일 재설계 범위 (2026-11-28 작업용, 이 섹션이 아래 단계보다 우선)

C++ 포트폴리오처럼 하루 각 잡고 하는 버전. 목표 결과물: **책임이 나뉜 전투 구조 + 단위 테스트 + 전/후 측정표 + README 반영**.

### 시작 전 (30분)
- [ ] `git tag submission-original` — 버그만 고친 현재 원본을 고정. 직접 작성 코드 샘플은 이 태그로 링크할 수 있게
- [ ] **인코딩 정리**: Scripts 안 49개 파일이 CP949라 GitHub에서 한글 주석이 깨져 보임 → UTF-8로 일괄 변환(내용 변경 없음, 기계적 작업)
- [ ] `GameCharacter.cs`(33줄), `_GameOBj.cs`(14줄)의 한글 주석은 **저장소에 올리기 전부터 이미 깨져 있어 복구 불가** → 재설계하면서 주석을 새로 씀
- [ ] 기준선 측정: `BattleMetricsRecorder` label=`baseline`, 같은 스테이지 3회

### 구조 (핵심, 4~5시간)
`GameCharacter`의 region 16개(능력치, 피격·회복, 상태 효과, 행동, 필살기, 핸들러, 타게팅·이동, 셰이더, 애니메이션, 이펙트 등)를 아래 4개로 묶는다.

| 새 단위 | 형태 | 옮길 것 | 테스트 |
|---|---|---|---|
| `CharacterActionController` | 일반 C# | 행동 큐, `ActionPhase {Waiting, Windup, Recovery, Ultimate}`, `Tick(dt, canAct)`, `Cancel()`(다시 시도 정책), 필살기 시작 | .NET 단위 테스트: 준비 중 취소 → 재시도, 후딜 중 스턴, 큐 순환, 필살기 중 일반 행동 차단 |
| `CharacterCombatState` | 일반 C# | HP, 공격력, LB 게이지, 행동 불가 시간, 사망 판정, 상태 효과 목록 | 피해·회복·게이지 상한·스턴 감소 |
| `TargetSelector` | 일반 C# | `Character_Priority` 대체: 팀 목록에서 가장 가까운 대상(할당 0, `sqrMagnitude`), 우선순위/범위 선택은 결과 버퍼 재사용 | 거리·HP 우선순위, 범위 공격 대상 |
| `GameCharacter` | MonoBehaviour (얇게) | Unity 수명(OnEnable/FixedUpdate), 위 세 개 조립, 이동·연출 어댑터(애니메이션, 사운드, 파티클, 셰이더)에 이벤트 연결 | Play로 확인 |

- 핸들러: `List<Action>` 수동 등록 대신 **C# event를 생성 시 한 번 구독** → 재활성화 누적 버그가 구조상 사라짐
- 코루틴 `Act()` 제거 → `Tick` 기반. `StopCoroutine`이 사라지므로 이번 취소 버그 유형도 사라짐
- 손대지 않음: Stage, 필살기 연출 순서(Director), BattleTime, 네트워크, Addressables

### 최적화 (1시간)
- 전투 로그 → `[Conditional("BATTLE_LOG")]` 래퍼
- `TargetSelector`에서 할당 제거 (위 구조 작업에 포함)
- HUD 텍스트: 값이 바뀔 때만 갱신, 라운드는 기존 `StageObserver` 사용
- 각 항목 뒤 재측정 (label: `struct`, `log`, `hud`)

### 마무리 (1~2시간)
- README: 전/후 구조도(mermaid), 측정표, 버그 2개 → 구조로 해결된 과정, 테스트 실행 방법
- AI 협업 범위 표기 (아래 결정에 따라)

### 결정할 것
- **구현을 누가 하나**: C++ 때처럼 설계·검증은 본인, 구현은 AI로 갈지 / 직접 구현할지
  - AI 구현이면: 제출용 "직접 작성 코드"는 `submission-original` 태그로 링크하고, 재설계는 "AI 협업 + 측정 검증" 사례로 따로 표기
  - 직접 구현이면: 시간이 1.5~2배. 재설계 코드 자체를 제출 샘플로 쓸 수 있음

## 0. 한 줄 요약
`GameCharacter`에서 **행동 실행 책임을 일반 C# 클래스로 떼어내** 이번 취소 버그 같은 상태 오류가 구조적으로 생기지 않게 하고, **타깃 검색의 할당과 로그를 측정 → 수정 → 재측정**한다.

구조 분리 자체는 성능 개선이 아니다. 두 이야기를 섞지 말고 각각 근거를 댄다.
- 구조: 버그 원인(상태가 여러 곳에서 바뀜) → 상태 하나를 한 클래스가 소유 → Unity 없이 테스트 가능
- 성능: Profiler 숫자 전/후

---

## 1. 지금 구조에서 확인한 문제

### 1-1. 구조
| 문제 | 위치 | 영향 |
|---|---|---|
| 행동 상태가 `on_action`, `_current_action`, `init_timer`, `delay_time`, `act_corutine` 5개 필드에 흩어짐 | `GameCharacter` 300~400줄 | 취소 경로가 이 중 일부만 정리 → 이번 버그. 상태 조합이 맞는지 코드로 보장되지 않음 |
| 상태를 바꾸는 곳이 여러 곳 | `Act()` 끝, 취소 람다, `initialize_action`, `Act_LB` | 새 경로가 생길 때마다 같은 실수가 반복될 수 있음 |
| 핸들러 목록(`Action` 리스트) 등록과 해제가 짝이 맞지 않음 | `register_Handler` / `initialize_handler` | 누적 버그. `Clear()` 위치로만 막고 있음 |
| `GameCharacter` 하나에 체력, 이동, 타깃, 행동, 필살기, 연출, observer가 다 있음 | 745줄 | 행동 로직만 테스트하려 해도 Unity 객체 전체가 필요함 |

### 1-2. 성능 — 측정 전 후보 (예상)
| # | 후보 | 위치 | 빈도 | 무엇이 생기나 |
|---|---|---|---|---|
| P1 | 행동마다 `Debug.Log` 여러 번 + 문자열 이어붙이기(`n += target.name`) | `Character_action.Invoke` | 행동 1회마다 1 + 효과 수만큼 로그 | 문자열 할당, 로그 스택 트레이스 수집 |
| P2 | 타깃 검색마다 보간 문자열 `Debug.Log` | `Character_Priority.get_Characters` | 행동 1회 × `ActionDesc` 수 | 위와 같음 |
| P3 | 가장 가까운 적을 찾으려고 후보마다 `new Distance_Member` + 전체 `Sort()` | `get_Character_by_distance_nearest` | 타깃을 잃을 때마다 | 객체 N개 할당 + O(N log N). 최솟값만 필요하므로 O(N) 순회 한 번이면 충분함 |
| P4 | 행동마다 `new List` 3~4개, `List<GameCharacter>[]` 배열 | `GetTargetMemberList`, `getCharacterByRange`, `Invoke` | 행동 1회마다 | 리스트 할당 → GC |
| P5 | `catch { }`가 예외를 삼키고 로그만 남김 | `Character_action.Invoke` | 오류 시 | 성능보다는 디버깅 문제. 잘못된 행동 이름이 조용히 무시됨 |

**측정 전 예상** (C++ 때처럼 먼저 적어두고 맞았는지도 기록):
- 프레임당 GC 할당의 대부분은 P1, P2의 문자열과 로그가 차지할 것이다.
- P3은 타깃을 잃을 때만 돌기 때문에 평소 프레임 시간에는 거의 안 보이고, 웨이브 시작이나 적이 한꺼번에 죽을 때 튈 것이다.
- 캐릭터 수가 많지 않은 장르라 평균 FPS 차이는 작을 것이다. 그래서 **평균 FPS가 아니라 "행동 1회당 할당 바이트"와 "GC 발생 횟수"로 보여주는 게** 맞다.

---

## 2. 단계별 작업

### 1단계 — 기준선 측정 (수정 전)
- 측정 도구: `BattleMetricsRecorder` (MonoBehaviour 하나, 개발용)
  - `ProfilerRecorder`로 `GC Allocated In Frame`, `Main Thread` 시간, GC 횟수를 매 프레임 기록
  - 전투 시작 후 N초 구간 평균/최대, 그 동안의 행동 실행 수 → **행동 1회당 할당** 계산
  - 결과를 CSV로 저장 (`docs/measure/`에 보관)
- 장면: 기존 스테이지 하나, 파티·스테이지 고정 (재현성 확보)
- 빌드: Editor 수치와 Development Build 수치를 둘 다 기록. Editor는 로그 비용이 과장된다는 점을 표에 적는다.
- 측정은 직접 실행해서 CSV를 남긴다.

### 2단계 — 구조 분리: `CharacterActionController`
**일반 C# 클래스**(MonoBehaviour 아님)로 다음을 옮긴다.

```text
enum ActionPhase { Waiting, Windup, Recovery }

class CharacterActionController
    Queue<Character_action> queue      // initialize_action, action_pop
    ActionPhase phase
    Character_action current
    float timer                        // 준비 시간 / 후딜 공용

    Tick(float dt, bool canAct)        // Character_Act + Act의 대기 부분을 코루틴 없이 처리
    Cancel(CancelReason reason)        // 취소는 이 한 곳에서만. 모든 필드 정리
    event Action<Character_action> Executed   // GameCharacter가 받아서 효과·사운드·파티클 실행
```

- `GameCharacter`는 Unity 쪽 연결(코루틴 대신 `Tick` 호출, 연출 연결)만 담당한다.
- 코루틴과 `StopCoroutine`이 사라지므로 "멈췄는데 상태는 안 돌아오는" 버그가 생길 자리가 없어진다.
- `Cancel`은 한 번만 정의하므로 핸들러 누적과 무관하게 동작한다.
- **Unity 없이 테스트 가능**: 지금 있는 .NET 검증 도구에 `CharacterActionController` 단위 테스트를 추가한다(준비 중 취소, 후딜 중 스턴, 큐 순서).
- 정책(확정): 준비 중 취소된 행동은 **다시 시도**한다 → `Cancel`은 `current`를 유지하고 `phase`와 `timer`만 정리

필살기(`Act_LB`)는 이번에 옮기지 않고 기존 코루틴을 유지한다. `use_LB()`가 이미 취소 핸들러를 먼저 부르므로 그 호출을 `controller.Cancel()`로 바꾸기만 한다.

### 3단계 — 타깃 검색 최적화 (측정한 순서대로)
1. P1, P2: 로그는 `[Conditional("BATTLE_LOG")]` 래퍼로 감싸서 빌드와 평소 플레이에서는 호출 자체가 사라지게 한다. 문자열 조립도 그 안으로 옮긴다.
2. P3: `get_Character_by_distance_nearest` → 한 번 순회하며 `sqrMagnitude` 최솟값을 찾는다(할당 0, 제곱근 없음).
3. P4: 결과 리스트는 호출자가 넘겨주는 재사용 버퍼(`List<GameCharacter> results`)로 바꾼다.
4. P5: `catch`는 행동 이름과 예외 메시지를 `Debug.LogError`로 남기고, 타입은 초기화 때 한 번만 검증한다.

각 항목을 고친 뒤 1단계와 같은 조건으로 재측정한다. 효과가 없으면 "효과 없음"도 그대로 기록한다.

### 4단계 — 포트폴리오 정리
- README "다시 검토하며 찾아서 고친 버그" 아래에 **구조 개선**과 **측정 결과** 표를 추가한다.
- 문장 틀: "행동 상태가 5개 필드와 4개 경로에 흩어져 취소 버그가 생김 → 상태를 한 클래스로 모으고 취소 입구를 하나로 만듦 → Unity 없이 단위 테스트. 행동 1회당 할당 X KB → Y KB, GC N회 → M회 (스테이지 ○, ○초)"
- 숫자는 측정한 값만 쓴다.

---

## 3. 역할 나누기
| 작업 | 담당 |
|---|---|
| `CharacterActionController` 작성, `GameCharacter` 연결, 3단계 수정 코드 | **직접** (제출 코드가 본인 코드로 남도록) |
| 측정 도구 `BattleMetricsRecorder`, .NET 단위 테스트 | Claude 작성 → README에 "도구는 AI 작성"으로 표기 |
| 기준선/재측정 실행, Unity 플레이 확인 | 직접 |
| 설계 리뷰, 테스트 실행, 결과 표 정리 | Claude |

## 4. 하지 않는 것
- 필살기 Director, BattleTime, Stage 분리 (11/03 가이드) — 지원 일정에 비해 너무 큼. 면접에서 "다음 단계"로 설명하는 소재로 남긴다.
- 스트레스 테스트용 대량 소환 — 이 장르의 실제 병목이 아니다. 고정 스테이지 측정으로 충분하다.
- Addressables·네트워크 쪽 변경.
