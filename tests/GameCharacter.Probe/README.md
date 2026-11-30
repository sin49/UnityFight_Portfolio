# GameCharacter 통합 확인 (Unity 없이)

AI 작성 테스트 도구 (2026-11-30). 실제 `GameCharacter.cs`, `_GameOBj.cs`, `Character_action.cs`, `Battle/Core/*`를 그대로 컴파일하고,
Unity 엔진 부분만 `EngineDoubles.cs`의 작은 대역(GameObject, Transform, 코루틴 등)으로 바꿔서 `FixedUpdate`를 직접 돌려요.

```powershell
dotnet run --project D:\GIthub\UnityFight_Portfolio\tests\GameCharacter.Probe\GameCharacter.Probe.csproj
```

| 확인 | 내용 |
|---|---|
| rotation | `actionset`대로 normal → skill1 → normal 순서 |
| knockback | 준비 중 넉백 → 스턴 후 다시 공격 (원래 버그: 0회) |
| LB once | 1/3/6번 재활성화해도 필살기 버튼 1번 = 1번 (원래 버그: 활성화 횟수만큼) |
| LB during stun | 스턴 중에도 필살기는 나가고 일반 공격은 안 나감 |
| LB guard | 게이지 부족이면 막힘, 두 번 눌러도 1번 |
| gauge | 공격으로 게이지가 차고, 필살기 쓰면 0 |
| no target | 대상이 없으면 행동 없음, 예외 없음 |

**확인하지 않는 것**: 물리 이동, 애니메이션 재생, 화면, 실제 타깃 선택·데미지 계산 (대역이 기록만 함). 이건 Unity Play로 봐야 해요.

STEP 2 연결 후(`Character_Priority` 삭제, `Stage.Targets` 사용)에는 `EngineDoubles.cs`의 `Stage`/`PrioritySystem` 대역을 바꿔야 해요 → Claude가 맞춤.
기반: `D:\GIthub\authorship-audit-2026-11-03\fix-verification` (11/27 버그 재현 하네스).
