# 작업 기록 — 전투·스테이지 재설계

포트폴리오(README)와 면접에서 "무엇을 왜 했고, 누가 했고, 어떻게 확인했는지"를 설명하기 위한 기록.
작성: Claude (기록 담당). **누가** 열: 본인 / AI / 함께.

## 진행 현황
| 단계 | 상태 | 막힌 것 |
|---|---|---|
| STEP 0 커밋·태그·기준선 측정 | ⏳ 본인 차례 | 기준선 측정이 있어야 전/후 비교 가능 |
| STEP 1 CharacterActionController | ⏳ | — (테스트 준비 완료) |
| STEP 2 Roster + TargetSelector + BattleLog | ⏳ | — (테스트 준비 완료) |
| STEP 3 CharacterCombatState ✂ | ⏳ | — (테스트 준비 완료) |
| STEP 4 Stage 분리 + 테스트 씬 | ⏳ | 테스트 씬 부트스트랩은 STEP 4 커밋 후 Claude 작성 |
| STEP 5 측정·README | ⏳ | 각 단계 측정 CSV |

---

## 2026-11-27

### 버그 발견·수정 (기존 전투 코드)
| # | 내용 | 발견 | 수정 | 확인 |
|---|---|---|---|---|
| 1 | 공격 준비 중 넉백으로 취소되면 이후 공격하지 않음. 취소 핸들러가 `StopCoroutine`만 하고 `on_action`을 되돌리지 않음 | AI (정적 분석 → 원본 소스 그대로 컴파일한 .NET 재현 테스트) | **본인** (`battlefix.2` + 람다 안으로 위치 수정) | 재현 테스트: 취소 후 500틱 공격 0회 → 8회 |
| 2 | 풀 재활성화마다 `LB_handler`, `CantHandle_handler` 콜백 누적 → 필살기 N번 발동, 스턴 N배 빨리 감소 | AI (같은 방식) | **본인** (11/12, `Clear()` 추가) | 재현 테스트: 5회 활성화 시 필살기 5회 → 1회 |
| 3 | 시간 초과가 승리로 처리됨: `StagePlaying` 루프가 시간 0에서 `break` → 루프 뒤 `StageClear()` | AI (재설계 준비 중 코드 읽기) | 재설계 STEP 4 `BattleFlow`에서 | `BattleFlowTests.Time_over_is_not_a_win` |
| 4 | 타깃 정렬: `highest`와 `Lowest`가 같은 결과, `secondHighest`/`All`/count 초과 시 IndexOutOfRange, `SecondLowest`가 공유 리스트를 뒤집음 | AI (같음) | 재설계 STEP 2 `TargetSelector`에서 | `TargetSelectorTests` 10개 |

정책 결정 (본인): 준비 중 취소된 행동은 **다시 시도** (11/03 "차례 소비" 규칙 폐기).

### 소스 정리
| 작업 | 누가 | 내용 |
|---|---|---|
| 인코딩 변환 | AI | Scripts 등 C# 54개 CP949 → UTF-8(BOM). 변환 전후 바이트 왕복 비교로 내용 손실 0 확인. `.editorconfig`로 이후 UTF-8 BOM 고정 |
| 깨진 주석 정리 | AI | 저장소 최초 커밋 전부터 깨져 있던 한글 주석(복구 불가): `GameCharacter.cs` 줄 주석 14줄 삭제 + region 이름 16개 다시 붙임 + 로그 문자열 3개 복원, `_GameOBj.cs` 삭제 3·끝 주석 제거 5·region 6, `range_bullet.cs` 1. 정리 후 원본 컴파일 재현 테스트 ALL FIXED 유지 |
| README 정리 | AI 초안 / 본인 검토 | 근거 없는 최적화 문구 삭제, 직접 작성 범위·AI 범위 구분 |

### 어드레서블 작성 범위 (본인 확인 11/27)
| 본인 | AI |
|---|---|
| AssetBundle 파이프라인 (`AssetBundleMaker`, `VersionEditor`, `DownLoadManager`, `AssetBundleManager`) + 버전 확인·다운로드 패킷 | `LoadManager.*Addressables.cs` 9개 |
| `LoadManager` 로딩 큐 | `CharacterContentMapping`, `ItemContentMapping`, ID 정규화 |
| Addressables 그룹 설계·에디터 등록, 로딩 정책 결정(메뉴 전 준비, 실패 시 중단), 프로토타입 `AddresablesPortotypeTest.cs`, Unity 실행 검증 | |

### 측정·테스트 도구 (AI 작성, 제출 코드 아님)
| 도구 | 위치 | 확인 |
|---|---|---|
| `BattleMetricsRecorder` | `Scripts/Development/` | Unity 6000.4.6f1 어셈블리로 컴파일 0경고·0오류. 첫 진입 후 `ReTryStage()`로 같은 경로 3회 자동 측정. **Unity 실행은 아직 안 함** |
| 원본 재현 테스트 | `authorship-audit-2026-11-03/fix-verification` | 버그 1·2 수정 확인 |
| `BattleCore.Tests` | `tests/BattleCore.Tests` | 35개. 참고 구현(저장소 밖)으로 35/35 통과 확인 → 테스트 자체 검증 |

### 최적화 후보 (측정 전 예상)
1. 전투 HUD(`LeftTimeText`, `LeftRoundText`) 매 프레임 문자열 생성 → 가장 뚜렷한 프레임당 할당 예상
2. 행동마다 로그 문자열 조립 + `Debug.Log` 여러 번
3. 행동마다 `Distance_Member` N개 할당 + 정렬, `new List` 3~4개

---

## 측정 결과
(STEP 0 이후 채움. 원본 CSV: `docs/measure/battle_metrics.csv`)

| label | 실행 | 평균 프레임 ms | p95 ms | GC 할당 B/프레임 | 할당 있는 프레임 % | GC 횟수 | B/행동 |
|---|---|---|---|---|---|---|---|
| baseline | | | | | | | |
