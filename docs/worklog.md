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

| 5 | **결과 화면 "다시 하기"(`Stage.ReTryStage`)가 다른 지형으로 시작**: `ReLoadGame → ResetStage`가 지형 프리팹을 넘기지 않아 새 씬의 기본 `current_Field`를 씀 → 메뉴로 들어간 전투와 지형·카메라·스폰 위치가 어긋남. 재시도 버튼(`StageTest.unity`)에 연결된 실제 게임 버그. AI 이전 코드부터 같은 구조였고, 11/03 Addressables 작업 보고서에도 "기존 구조 유지"로만 적혀 있었음 | 본인 (측정 도구가 재시도를 쓰면서 화면에서 발견, 11/28) + AI (원인 추적) | **본인** (11/28): 재시도 경로 3곳에 지형 전달. 재설계 STEP 4에서 `BattleSetup` 재사용으로 대체 예정 | Play 확인 예정 |

| 6 | 적 스폰 위치 겹침: `spawn_point.spawn`의 x 오프셋 `-1 * index % 2`가 연산자 우선순위 때문에 0 또는 -1 → 짝수 번째 적(0, 2, 4…)이 **같은 자리**에 생성 → 콜라이더가 겹쳐 물리 엔진이 밀어내며 위로 튕김 | 본인 (플레이 중 "위로 튕겨나감") + AI (원인 추적) | **본인** (11/28): 짝수는 +, 홀수는 - 방향으로 번갈아 배치 | Play 확인 예정 |
| 7 | 적 스폰 인덱스 미초기화: `reset_spawn_index()`를 아무 데서도 호출 안 함 → 웨이브가 넘어갈수록 적이 점점 멀리(±18m 이상) 생성, 지형 밖으로 나갈 수 있음 | AI (코드 추적) | **본인** (11/28): `create_enemy` 시작에서 초기화 | Play 확인 예정 |
| 8 | 스턴 중 화면 밖 보정(`snap_to_viewport`)이 `ViewportToWorldPoint`로 **높이까지 바꿔** 순간이동 → 공중이나 땅속에 놓여 튕김 | AI (코드 추적) | **본인** (11/28): 화면 경계 지점의 광선과 캐릭터 높이의 수평면 교차점에서 x/z만 보정. 같은 파일의 `go_to_viewport`는 이미 화면 y → 월드 z로 3D 원근 카메라를 고려하고 있었고, `snap`만 2D 시절 `ViewportToWorldPoint` 방식이 남아 있었음 | Play 확인 예정 |

| 9 | 일시정지 메뉴에서 "다시 하기"/나가기를 누르면 `Time.timeScale = 0`이 그대로 남아 새 전투가 멈춘 채 시작 | 본인 (플레이, 11/28) + AI (원인: `Pause_UI`만 0/1을 바꾸고 씬 이동 경로는 복구 안 함) | `ReTryStage`/`BackStage`에서 `Time.timeScale = 1` (재설계 시 BattleTime 정지 권한으로 대체 후보) | Play 확인 예정 |
| 10 | 캐릭터 모델과 실제 몸체(콜라이더·Rigidbody) 위치가 어긋남: P01·P02·P03·E00 프리팹의 자식 모델 Animator에 **Apply Root Motion이 켜져 있어** 애니메이션이 자식 모델만 이동시킴. P04는 꺼져 있음. `Character_Animation.resetmodeltransform`은 Idle 클립일 때만 되돌려서 이동·공격 중에는 어긋난 채 유지 (파일 끝에 본인이 남긴 TODO "각도,포지션 무조건 0이 되도록 고치기"와 같은 문제) | 본인 (플레이) + AI (프리팹 설정 확인, 원인: `returntransformBuffer`가 모델을 (0,0,0)으로 되돌림 — 정상 위치는 (0,-1,0) / `e00`만 하드코딩으로 -1) | **본인**: Apply Root Motion 끄기, `modelOffset` 필드 + `LateUpdate` 고정 작성 (`e00` 하드코딩 제거). **AI** (본인 요청): `LateUpdate`가 `FixedUpdate` 안 지역 함수로 들어가 호출되지 않던 것을 클래스 메서드로 이동, `Character_Animation`의 `returntransformBuffer`·`resetmodeltransform`·`timer`·`PosBuffer`/`rotationBuffer` 삭제와 등록 줄 삭제 | Play 확인 예정 |
| 11 | 카메라가 따라오지 않음: `cameraMove.CameraMoveOnStage`가 첫 프레임(플레이어 생성 전)에 대상을 못 찾으면 `break`로 추적 코루틴 종료 | 본인 (플레이) + AI (원인) | AI (본인 요청 범위에 포함해 적용): `break` → `continue`, 매 프레임 로그 제거 | Play 확인 예정 |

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
원본 CSV: `docs/measure/battle_metrics_v2.csv` (v2부터 로그 수·로드 경로 열 추가)

### v1 (11/28 02:07, 버림) — 재시도 경로 버그로 장면이 비정상
`battle_metrics_v1_retry-broken.csv`. Editor, Main0-0, 3회. 평균 프레임 약 50.5ms (vsync 60Hz 기준 3~4칸), 프레임당 GC 할당 약 213KB / 약 1,720회, 모든 프레임에서 할당.
- 이 규모는 HUD 문자열(프레임당 7개 정도)로는 설명 안 됨 → 후보: 비정상 장면에서 매 프레임 에러 로그, Editor 자체 할당(Inspector·Console 다시 그리기). v2에서 로그 수를 같이 기록해 구분
- `avg_main_thread_ms`가 프레임 시간과 같음 → vsync 대기까지 포함된 값. CPU 비용 비교에는 GC 할당과 할당 횟수를 우선 사용

### v2 (11/28 02:13~02:50) — 버그 수정하는 동안 측정된 기록, 모두 label `baseline`
`battle_metrics_v2.csv`. 라벨이 같아 코드 상태를 시간으로만 구분 가능. Editor, Main0-0.
| 시각 | 그 시점 코드 상태 (추정) | GC 할당 B/프레임 | 할당 횟수/프레임 | 중앙값 프레임 ms |
|---|---|---|---|---|
| 02:13~02:15 | 재시도 지형 수정 전후, 스폰 겹침·화면 보정 수정 **전** | 약 218,000 | 약 1,800 | 50.4 |
| 02:32 | 스폰·보정 수정 후 | 약 34,000 | 약 625 | 49.3 |
| 02:49 | 같음 (모델 위치 수정 전: "Buffer return" 로그 남아 있음) | 약 22,600 | 약 450 | 33.9 |

- 측정 중 로그는 프레임당 0.3~0.7개 → **210KB의 원인은 로그가 아님**. 버그 수정 전후로 할당이 약 90% 줄었음. 겹쳐 생성된 콜라이더가 서로 밀어내던 물리 처리·매 프레임 화면 보정 순간이동이 유력하지만, 수정 여러 개가 한 번에 들어가 개별 기여는 확인 안 됨
- 일부 행의 `max_frame_ms`가 2만~4만 ms → Editor가 멈춘 구간(창 전환 등). 평균 대신 중앙값·p95 사용
- 로그 상위: 행동마다 `액션 실행 중0`, `AudioPlayier is null,` (오디오 플레이어 없는 캐릭터가 매 행동 로그), `Animator.GotoState: State could not be found` 경고(애니메이터에 없는 상태 이름 재생 시도) → 최적화 후보 2번과 별개로 확인할 거리
- **기준선으로는 모든 수정이 끝난 지금 코드로 label `baseline-fixed` 1회 측정 필요**

### 기준선 확정 (11/28 03:33, 버그 #5~#16 수정 후) — CSV label은 `baseline`으로 들어갔지만 이 3행이 기준선
Editor, Main0-0, 메뉴 진입 후 자동 재시도 3회, 각 약 190프레임(승리 시점에서 종료).
| 회차 | 평균 프레임 ms | p95 ms | GC 할당 B/프레임 | 할당 횟수/프레임 | B/행동 | 로그/프레임 |
|---|---|---|---|---|---|---|
| 1 | 42.8 | 66.6 | 26,470 | 512 | 104,778 | 0.52 |
| 2 | 42.2 | 66.2 | 25,368 | 506 | 101,473 | 0.52 |
| 3 | 41.6 | 51.5 | 25,118 | 501 | 99,948 | 0.52 |
| **평균** | **42.2** | | **25,652** | **506** | **102,066** | |
- 회차 간 편차 5% 이내 → 비교 기준으로 쓸 만함
- 행동 1회당 약 100KB 할당 — 행동 처리 경로(대상 검색·로그·효과)가 무겁다는 신호. STEP 2(TargetSelector·BattleLog) 후 이 값이 가장 크게 줄 것으로 예상

### 최종 기준선 (11/28 03:41~03:42, 카메라 추적·화면 판정 #17까지 수정 후) — **재설계 전/후 비교는 이 값 기준**
| 회차 | 평균 프레임 ms | GC 할당 B/프레임 | 할당 횟수/프레임 | B/행동 |
|---|---|---|---|---|
| 1 | 42.3 | 25,550 | 500 | 114,464 |
| 2 | 41.1 | 24,184 | 491 | 111,730 |
| 3 | 41.8 | 24,377 | 497 | 111,644 |
| **평균** | **41.7** | **24,704** | **496** | **112,613** |

| label | 실행 | 평균 프레임 ms | p95 ms | GC 할당 B/프레임 | 할당 있는 프레임 % | GC 횟수 | B/행동 |
|---|---|---|---|---|---|---|---|
| baseline | | | | | | | |

---

## 2026-11-29 — 동작이 바뀌지 않는 정리 (AI, 본인 요청)
기준: 동작·책임은 그대로, 보기 좋게만. 매번 원본과 줄 단위 비교 + 빌드 + 왕복/동시접속/전투 테스트로 확인.

| 커밋 | 내용 |
|---|---|
| `ddd4decb` | 패킷 `01Packet.cs`(서버·클라 각 650줄, 14종) → `PacketCommon`(+번호표 주석) / `AccountPackets` / `ShopPackets` / `VersionPackets` |
| `d612d7fc` | 커밋돼 있던 빌드 결과물 194개(`Server/**/bin`, `obj`, `Client/1_backup/obj`) 추적 해제 + `.gitignore` 보완 (기존 규칙은 저장소 루트의 `/Server/bin`만 걸러서 무효였음) |
| `e694b0f3` | 데이터 클래스 파일 분리: 클라 `dataclass.cs`(9종) → `CacheData` / `CharacterData` / `ItemData` / `StageData`, 서버 `GameData.cs`(14종) → `AccountData` / `CharacterData` / `ItemData` / `StageData` / `ShopData`, 서버 `PacketHandler.cs` 안의 파일 저장 클래스 → `LocalTask.cs` |
| `41f8a816` | 안 쓰는 import 제거 (`Unity.VisualScripting` 9곳, 런타임 `SettingUI.cs`의 `UnityEditor`), 연속 빈 줄 → 한 줄 (103개 파일, Legacy 폴더 제외) |
| (이 커밋) | `tools/client-check`: Unity 없이 클라이언트 전체 컴파일 (Editor / Player 조건) |

추가 정리 (2026-11-29, 본인 요청):
- `b7da86bc` 주석 처리된 옛 코드 790줄 삭제 (58개 파일, 설명 주석·TODO·#region 유지)
- 이름 오타: 폴더 `DeveolopEditor`→`DevelopEditor`, `FIle1`→`File1`, 클래스 `FIleIOManager`→`FileIOManager`, `ChracterGameIconUI`→`CharacterGameIconUI`, `*Creater`→`*Creator`, `AddresablesPortotypeTest`→`AddressablesPrototypeTest`, 프리팹·씬 이름 3개, 파일·클래스 이름이 달랐던 `CharacterListCreater.cs`→`CharacterListSort.cs`. .meta를 같이 옮겨 씬·프리팹 연결(GUID) 유지. **직렬화되는 필드 이름은 바꾸지 않음** (프리팹·씬에 저장된 값이 끊김)
- 서버 `StageMission.Read` 4바이트로 통일
- `tools/client-check`가 에디터 전용 스크립트까지 검사 (런타임·플레이어·에디터 3종 모두 오류 0)

## 2026-11-30 — 전투 재설계 STEP 1·2 (구현: 본인 / 가이드·테스트: Claude)

| 커밋 | 내용 | 확인 |
|---|---|---|
| `f0c6dd97` | STEP 1 `CharacterActionController` (Core, 코루틴 없음, 상태는 `Phase` 하나) | `BattleCore.Tests` 13/13 |
| `b39e1cf1` | `GameCharacter` 연결 (코루틴·행동 상태 필드 5개·핸들러 리스트 3개 삭제, 이벤트 구독은 생성 때 한 번) + STEP 2 `CharacterRoster`/`TargetSelector` (Core) | Core 23/23, 클라이언트 컴파일 3종 오류 0, `GameCharacter.Probe` 12/12 |

- **`tests/GameCharacter.Probe` (AI 작성)**: 실제 `GameCharacter`를 엔진 대역으로 돌려서 STEP 1 연결 확인. actionset 순서, 준비 중 넉백 후 재공격, 재활성화 1/3/6회 후 필살기 1회, 스턴 중 필살기, 게이지 가드, 대상 없음. 11/27 버그 재현 하네스(`authorship-audit-2026-11-03/fix-verification`)를 새 구조에 맞게 고침
- Unity Play 확인은 아직 안 함 (본인: STEP 2 연결까지 끝내고 한 번에)
- **동작 변경 (의도)**: 사거리 밖으로 이동 중에도 후딜레이가 줄어듦. 필살기 버튼을 필살기 중에 다시 누르면 무시
- **새로 찾은 버그 (기존 코드)**
  - `TargetSelector`로 대체되는 `Character_Priority`: `Lowest`=`highest` 동일, `All`/`secondHighest`/`Random` 범위 초과 예외, `SecondLowest`가 공유 리스트를 뒤집음, `Circlerange`가 범위 밖 대상 하나에서 `break`
  - `Stage.StageClear`: 모든 미션을 무조건 클리어 처리 (`stagemisionClear()` 미사용), 보상 확률 `Random.Range(0, 1)`이 정수라 항상 0 → 모든 보상 항상 지급 → **고침 `06f2c1d0`** (본인 요청)
- 가이드: `docs/step1-fill-guide.md`, `step1-connect-guide.md`, `step2-guide.md`, `step4-guide.md` (STEP 4는 A 필수/B PvP용/C 선택으로 범위 나눔)

### 11/30 저녁 (Claude, 본인 결정 반영)
- `06f2c1d0` 스테이지 미션·보상, `1e1e7ddc` 에디터 도구·데이터 저장·계정 데이터, `b0be2112` 최대 스태미나 조건, `123ad262`·`6d1c6673` 아이템 id 정규화·음수 거부·상점 결제 확인·템플릿 동기화·JSON 정리, `b7bbee38` 메뉴 바 `int/int`
- `be5c5e96` PvP 서버·패킷 초안 적용 (AI 작성). file·mysql 둘 다 8/8, 전송 스모크 PASS
- mysql: 계정 왕복 PASS, 동시 접속 40/40, v1·v2 일치 검사 전부 0 (`002` 재동기화 후). 계정 왕복 테스트가 만든 계정을 스스로 지우게 함 (`a9883fa9`)
- `tools/measure/compare.py` (label별 평균 표, 기준선 B/행동 x2 보정), README 갱신, `docs/submission/` 영상 계획·면접 질문 초안, `docs/account-data-structure.md`
- 파일 나누기 (동작 그대로, 본인 요청 A 묶음): `UserDataManager` → DataFiles / AccountTemplet / CryptoCache / Settings, `GameManager` → Shop / Popup / Settings / Account, 서버 `PacketHandler` → 버전 / Account / Shop. 원본과 줄 단위로 비교해 감싸는 줄 외 차이 없음. `LoadManager`의 안 쓰는 `loadingGamesceneAsync_T` 72줄 삭제, 캐릭터 에디터의 3번 반복 블록 → `DrawActionBody`. 클라이언트 3종·서버 빌드, Core 23/23, Probe, file·mysql·전송 스모크, PvP mysql 8/8 통과

### 11/30 밤 — 정리 묶음 (Claude, 본인 승인)
- `44635b35` **저장소에 서버·테스트 프로젝트 파일이 없었음**: Unity용 `*.csproj`/`*.sln` 무시 규칙이 서버·`tests/`까지 덮어서, 클론하면 서버 빌드와 README의 테스트 명령이 안 됐음. 규칙을 `Client/` 아래로 좁히고 `.csproj`·`.sln` 7개 추가, `*.csproj.user`는 무시. MySqlConnector 2.2.7 → 2.6.2 (보안 권고 GHSA-473q-m89c-ghf8)
- `4f7505cc` `Legacy/Unused` 스크립트 15개 삭제: 코드의 클래스 이름, 씬·프리팹·에셋의 GUID, 리플렉션 경로(`iAct`) 모두 사용 0. `Legacy/Referenced` 3개는 씬에 붙어 있어 유지
- `a01d45a4` `DevLog.Log` (`[Conditional]`, 에디터·Development Build에서만): 게임 코드의 `Debug.Log` 73곳 교체. 릴리스 빌드에서는 호출과 문자열 이어 붙이기가 같이 빠짐. 경고·오류 로그는 그대로. `ScriptMessageBox`의 깨진 주석 삭제
- `070accdf` 서버 net7.0(지원 종료) → net10.0, 쓰지 않는 `System.Security.Permissions` 제거. 테스트 스크립트는 SDK 설치 폴더의 .NET 10 참조 팩 사용
- 확인: 서버 솔루션 빌드 경고 0·오류 0, 클라이언트 3종 오류 0, Core 23/23, Probe ALL PASS, 계정 왕복 file·mysql, 전송 스모크, PvP file·mysql, 동시 접속 mysql, 서버 시작 검사 전부 PASS (테스트 계정 자동 삭제)

## 2026-12-01 — STEP 2 게임 연결 (연결: 본인 / 로그·정리·테스트: Claude)

| 커밋 | 내용 |
|---|---|
| `STEP 2 wiring` | 본인: `GameCharacter : ITargetable`, `Stage`가 `roster`·`Targets`를 가짐, `set_target` → `FindNearest`, `ActionClass.Target`이 결과 버퍼를 받음, `Invoke`의 대상 버퍼 재사용. 본인이 만든 `BattleLog`를 Claude가 `Battle/Core` 밖(`Battle/BattleLog.cs`)으로 옮김 (Core는 UnityEngine 없이 테스트로 컴파일됨). Claude: 전투 로그 2곳을 `BattleLog`로, 문자열을 만드는 반복문은 `#if BATTLE_LOG`. `Priority/` 폴더 삭제 |
| `Probe: real ...` | 엔진 대역의 `Stage`가 진짜 `CharacterRoster`/`TargetSelector`를 씀. 새 확인: 더 가까운 죽은 적을 건너뜀 (필터를 빼면 FAIL 나는 것까지 확인) |
| `.meta` | 11/30에 추가된 스크립트들의 `.meta` 12개 |

- 확인 과정에서 본 것 (본인이 고침): `Invoke`에 옛 `Target(c)` 반복문이 남아 컴파일 오류, `set_target`이 매번 대상을 다시 채워서 사거리 도착 핸들러가 등록되지 않던 문제
- 확인: 클라이언트 3종 오류 0, Core 23/23, Probe 13/13
- 남은 것 (본인): Unity Play 확인 (가이드 9단계 체크리스트), 측정 label=`struct-target` 3회

## 2026-12-05 — 측정 `struct-target` (STEP 1·2 후), 메뉴 null 오류

Editor, Main0-0, 자동 재시도 3회 (기준선과 같은 조건). `python tools/measure/compare.py --action-scale baseline=2 baseline struct-target`

| label | 평균 프레임 ms | p95 ms | GC 할당 B/프레임 | 할당 횟수/프레임 | B/행동 | 로그/프레임 |
|---|---|---|---|---|---|---|
| baseline (11/28) | 41.7 | 66.0 | 24,704 | 496 | 225,226 (x2 보정) | 0.45 |
| struct-target (12/5) | 39.7 (-5%) | 50.7 (-23%) | 20,616 (-17%) | 456 (-8%) | 170,941 (-24%) | 0.01 (-97%) |

- 할당 있는 프레임 비율 50% → 24~25%, 로그는 거의 0 (`BattleLog` 꺼짐)
- B/행동 보정: STEP 1 전에는 측정기의 `CountAction()`이 애니메이션 캐릭터에서 행동 1회에 2번 불렸음 → 기준선 값을 x2 해서 비교
- 아직 프레임당 약 20KB 할당이 남음. 남은 후보: HUD 글자 갱신(STEP 4 A-3에서 이벤트로), UI 매 프레임 할당 목록, 효과 실행 경로

메뉴 진입 시 `LeftItemUI.Update` NullReferenceException: 11/30 `6d1c6673`에서 Claude가 `set_item`을 고칠 때 **수량 0인 새 항목은 추가하지 않게** 바꾼 것이 원인. `LeftItemUI`는 재화가 없으면 0개짜리 항목을 만든 뒤 `get_item`으로 읽는데, 항목이 안 생겨 null이 됨 (11/30에 테스트 재화 지급 `SetMoney(9999999)`를 지워서 재화가 없는 계정에서 드러남). 원래 동작(0개도 추가)으로 되돌림

## 2026-12-05 — STEP 4 A단 완료 (구현: 본인)
| 커밋 | 내용 |
|---|---|
| `3b0b5237` | A-1 `BattleFlow` (Core, 테스트 8/8). Claude는 이름·들여쓰기만 정리 |
| `f891bec8` | A-2 `Stage`가 `BattleFlow`로 진행 (`StagePlaying` 코루틴, `SpawnEnemyByRound` 삭제, `left_time`은 읽기 전용) → **시간 초과가 패배로** |
| `dea3dc92` 외 | A-3 `LeftTimeText`가 `SecondsLeftChanged`로 1초에 한 번 `SetText` (할당 0), 첫 Tick 전에도 전체 시간 표시 |

- Unity Play 확인 (본인): 웨이브 전환·Round 글자, 승리·패배, 시간 초과 → 패배 (`MaxLeftTime` 3으로 확인 후 180 복구), 남은 시간 1초 갱신, 메뉴 null 오류 사라짐
- Play 확인 중 측정기가 label `baseline`으로 남긴 3초짜리 전투 1행은 기준선 평균에 섞이지 않게 버림

## 2026-12-05 — 측정기 기본 끄기, 적 변종·보스 준비 (Claude)
- `d3683cd1` `BattleMetricsRecorder`가 Play마다 생겨서 자동 재시도·Play 종료로 일반 플레이를 방해 → 기본 꺼짐, `Tools > Battle Metrics` 창에서 켜고 label 설정 (Development Build는 `BATTLE_METRICS` define)
- 적 변종·보스 (본인 결정: 데이터 변종 방식, 보스만 연출 강화): `EnemyVariant`(색·크기·체력/공격 배율·보스·이름)를 `StageInformation.enemyVariants`에 `SpawnCharacterList`와 번호를 맞춰 추가, 스테이지 에디터 칸, `Main0-3` 예시 데이터 (`Main0-0`은 측정용이라 그대로). 게임 쪽 적용은 `step4-guide.md` B-5 (본인)
- 찾은 것 (기존 코드):
  - 적 풀을 **id로** 재사용 → 같은 id의 변종을 섞으면 다른 변종 모습으로 재등장 (B-5-2에서 적 번호 기준으로 바꾸게 안내)
  - `GameCharacter.set_Character`가 `grade`를 정하기 전에 체력·공격력을 계산하고, 적은 `Grade` 0이라 첫 계산에서 레벨이 반영 안 됨 (`Initialized`에서 다시 계산할 때는 1로 바뀌어 반영). 변종은 레벨 대신 배율을 씀
- 예시 데이터를 `Main0-3` → **`Main0-1`로 옮김** (본인 요청: 바로 들어갈 수 있게). `Main0-3`은 매핑·Addressables·계정 스테이지 목록에 없고, 다음 스테이지 해금이 번호 +1이라 `Main0-2`가 없으면 열리지 않음. `Main0-1`은 이미 열려 있고 등록돼 있어서 웨이브·적 목록만 바꿈 (보상·미션·스태미나는 그대로). `Main0-1`에 없던 `TerrainDataName`도 `Main0`으로 채움

## 2026-12-06 — 스테이지 변종 아이콘, 테스트 중 전체 해금 (Claude)
- `54121aae` 스테이지 설명 적 아이콘에 변종 반영 (본인이 시작, 나머지 마무리): 초상화 색, 보스는 `BOSS LV`, 팝업 이름은 `displayName` 우선
- `DevSettings.UnlockAllStages`: 잠긴 스테이지 버튼도 보이게 함 (화면에서만, 계정의 `stagelock`은 그대로라 저장·서버 영향 없음). 에디터는 `Tools > Dev > Unlock All Stages` (기본 켜짐), Development Build는 켜짐, 릴리스는 항상 꺼짐. 영상 촬영 전에 끄고 확인할 것

## 2026-12-07 — STEP 4 B단 (본인), 정리 (Claude)
- 본인: `Battle/RunTime/BattleSetup.cs` (`BattleSetup`, `BattleWave`, `FromStage`), `Stage.Begin(BattleSetup)` 입구 하나로 (`setStage` 2개 삭제, `ResetStage`는 `Begin` 한 줄), 웨이브 적 목록을 setup에서 → **웨이브에 적 한 종류만 나오던 `break` 버그 해결**, `Finished` 콜백(PvP), `ReTryStage` PvP 가드
- 본인: `LoadManager.LoadPvP` / `loadingPvPsceneAsync` (상대 덱 → 웨이브 1개, 시간 초과 = 패배), 스테이지와 PvP의 같은 로딩 부분을 `LoadBattleCharacters`로 뺌 (`IReadOnlyList<CharacterData>`로 `List<PlayerData>`를 복사 없이 받음)
- 체크에서 찾은 것: 공통 함수에 캐릭터 prefab 요청(`loaded = list`)이 빠져 있었음 (컴파일은 되지만 시작하면 NRE) → 본인이 추가
- Claude: PvP 상수 `PvpTerrainName`/`PvpTimeLimit`, 지역 변수 이름, `BattleLoadResult`를 `LoadManager` 안으로. `.gitignore`에 `Assets/_Recovery`
- **Play 확인 안 함** (본인 결정: 나중에 한꺼번에). 볼 것: `Main0-0` 정상, `Main0-1` 정예·보스 같은 웨이브, 다시 하기
- PvP `OnPvPFinished`는 아직 메뉴 복귀만 (결과 보고는 PvP UI 단계)

## 2026-12-08 — B-5-1, B-5-2 (본인), 이름 정리 (Claude)
- B-5-1: `BattleSetup.Variants` + `VariantOf(type)` (PvP처럼 비어 있으면 기본값), `FromStage`에서 적 번호마다 채움
- B-5-2: 적 풀 재사용 기준을 id → 적 번호(`GameCharacter.SpawnType`). `EnemySpawn`은 `List<int>`, 새로 만들 때만 `SpawnType` 기록
  - 같이 고친 기존 버그: `GetCharacterFromPullingList`가 `Pop`하면서 `n < Count`로 돌아 **풀의 절반만 검사**했고, 부를 때마다 임시 List를 할당 → `Stack`을 `List`로 바꾸고 뒤에서부터 찾기 (할당 없음)
- 체크에서 찾은 것: `create_enemy`에서 `?? Instantiate`가 빠져 첫 적부터 NRE → 본인이 `if (chr == null)` 블록 추가
- 컴파일 3/3, Core 31/31, Probe 13/13. Play 확인은 B-5 끝나고 한꺼번에

## 2026-12-08 — 지원용 완성과 리팩토링 완주를 나눔 (본인 결정), 옛 필살기 클래스 삭제 (Claude)
- 12/5 "전부 끝내고 지원" → **지원 전: 시연에 보이는 것 + 측정·README·영상 / 지원 후: 남은 구조 분리**. 로드맵 전체를 이 기준으로 다시 씀
- 필살기 확인: 동작(게이지 → 아이콘 → Core `Ultimate` 단계 → 데미지)과 행동(플레이어 4명의 `LB` 데이터: 단일·3명·범위, 기절·디버프)은 이미 있음. 비어 있는 건 연출(`LimitBurst.on_LB_situaltion`). 지원 전에는 시간을 멈추지 않는 최소 연출만
- `Object/Character/Player1/` 삭제 (`Player1_LB.cs`, `Player1_Skill1.cs`): 캐릭터마다 클래스를 만들던 옛 방식으로, 코드·프리팹·JSON 어디서도 참조 없음 (JSON의 `action`은 전부 `attack_basic`). 컴파일 3/3

## 2026-12-13 — B-5-3 `ApplyVariant` (본인), 가이드 오류 수정·Probe (Claude)
- 본인: `ApplyVariant`는 배율·보스·이름 저장 + 크기 + `ApplyTint`, 체력·공격력은 `Initialized`에서 합계 × 배율 (활성화마다 다시 계산하는 구조에 기댐 → 로드맵 "지원 후" `Setup`/`ResetForSpawn`). `create_enemy`에서 `Instantiate` 다음에 호출
- **Claude 가이드 오류:** B-5-3에서 색을 `ColorShaderManager.SetBaseColor`로 바꾸라고 썼는데, 캐릭터 프리팹 전부 `isShader: 0`이라 `chr_shader`가 null (NRE), 켜더라도 첫 렌더러의 `_Color` 하나만 바뀜. 모델은 렌더러 여러 개 + Unity Toon Shader(`_BaseColor`, `_1st_ShadeColor`) → 렌더러 직접 순회(`sharedMaterials` 원본 × tint)로 바꿈. `ColorShaderManager`는 원래대로, 가이드 B-5-3 다시 씀
- 체크에서 찾은 것 (본인이 고침): `Instantiate` 전에 `ApplyVariant` 호출, 배율을 `set_Character`에 넣음, 성장분에만 곱함, 소문자 `scale`(기본 적 크기 0)
- Claude: 이름 정리 (`hpRate`, `atkRate`, `IsBoss`, `DisplayName` 속성), VS가 넣은 `using UnityEditor.Toolbars;` 삭제 (Player 빌드 깨짐), `EnemyVariant`를 자기 파일로 (Probe가 진짜 파일을 쓰게, `.meta`는 Unity 없이 만듦)
- Probe 검사 4개 추가: 재활성화 뒤 배율(두 번 불러도 누적 없음), 크기, 색(렌더러·누적 없음·파티클과 원본 머티리얼 안 바뀜), 기본 변종 크기 1. 17/17, Core 31/31, 컴파일 3/3
- Unity에서 볼 것: 정예·보스 색이 보기 좋은지 (그림자 색 포함)

## 2026-12-14 — B-5-4 보스 HP 바 (본인), 파일 분리·연결 확인 (Claude)
- 본인: `BossHpBar : character_status_ui` (`Bind`에서 중복 연결 방지, 0 이하면 숨김), `Stage.bossHpBar`, 보스는 `Bind`, 일반 적만 머리 위 체력바
- UI는 2023년에 만들어 두고 안 쓰던 `Boss_Ui.prefab`(슬라이더에 `status_slider` 이미 붙음)을 `StageTest`의 `UI_Canvas`에 배치. 슬라이더 Interactable 끔, `Handle Slide Area` 끔, 루트 비활성
- Claude: 클래스가 `character_status_ui.cs` 안에 있어 Unity가 컴포넌트로 못 붙이는 문제 → `BossHpBar.cs`로 분리, 이름 `BossHpBar`/`NameText`로 맞춤. 씬 YAML로 연결 확인 (`HP_slider` → `HP (1)`의 `status_slider`, `NameText` → `Text (TMP)`, `Stage.bossHpBar` → `Boss_Ui`)
- 구조 점검에서 찾은 것 (아직 안 고침): `LeftRoundText`가 PvP(`info` null)에서 매 프레임 NRE, 풀에서 다시 나온 적에 `AddObserver`/`create_slider` 중복 (`pulling_HPbar`는 미사용)
- 남은 확인: `Main0-1` Play에서 보스 바 이름·감소·사망 시 숨김

## 2026-12-14 — B-5-5 보스 등장 연출: 경고 배너 + HP 바 차오르기 (본인), 체크 (Claude)
- 범위 결정: 배너와 바 차오르기만. 카메라는 뺌, 등장 크기 연출은 파티클이 생기면 (로드맵 5. 리소스)
- 본인: `BattleSetup.WaveHasBoss(wave)`, `OnWaveCleared`에서 다음 웨이브(`wave+1`)에 보스가 있으면 `RoundText` 대신 `BossWarning`(`RoundText` 복제, `TextAutoDisableByTransparent`로 자동 소멸). `BossHpBar`는 `Bind` 때 0.7초 동안 0→최대 체력으로 차오르고, 끝나면 실제 체력으로 맞춤
- 체크에서 찾은 것 (본인이 고침): 채우기 플래그가 안 꺼짐(바가 멈춤), 프레임당 1씩(20초) → `MaxHp` 안 곱함(14분) → 시간 기준, 채우는 중 사망 시 안 숨김, 방금 깬 웨이브로 판별(`wave` → `wave+1`), PvP에서 null인 `Stage.VariantOf`, 배너가 켜진 채 저장·`Stage` 연결 빠짐
- Claude: VS가 넣은 `using UnityEditor.SceneManagement;` 삭제 (Player 빌드 깨짐, 이번이 두 번째)
- 남은 확인: `Main0-1` Play에서 배너 시점, 바 차오르기, 감소, 사망 시 숨김
