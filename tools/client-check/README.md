# 클라이언트 컴파일 확인 (Unity 없이)

Unity를 열지 않고 `Assembly-CSharp`(게임 스크립트 전체)를 컴파일해서 오류를 확인한다. AI 작성 개발 도구 (2026-11-29).

```powershell
powershell -File tools\client-check\run.ps1
```

| 결과 | 의미 |
|---|---|
| `Editor : OK` | Unity 에디터와 같은 정의·참조로 컴파일 성공 |
| `Player : OK` | `UNITY_EDITOR` 정의와 `UnityEditor` 어셈블리를 빼고 컴파일 성공 → 실제 빌드에서 에디터 전용 코드 때문에 깨질 가능성 확인용 (근사치: 패키지의 에디터 전용 어셈블리까지 빼지는 않음) |

- 필요: Unity 6000.4.6f1 설치, Unity가 한 번 만들어 둔 `Client/1_backup/Assembly-CSharp.csproj`, Git for Windows(perl), .NET SDK
- Unity가 만든 csproj의 파일 목록이 오래됐어도 `sync.pl`이 디스크 기준으로 없어진 파일은 빼고 새 파일은 넣음 (`Assets/_Project` 아래 전체. `Editor` 폴더는 에디터 어셈블리로 따로 검사)
- 결과물은 `.online-recovery/client-check/` (git 제외)
- `Editor` 폴더 스크립트(`Assembly-CSharp-Editor`)도 `Editor-only scripts`로 같이 검사
