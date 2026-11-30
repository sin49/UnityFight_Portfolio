# 계정 데이터 구조 (2026-11-30 정리, Claude)

게임 밖(로그인·저장·상점·보상)에서 가장 중요한 클래스. 같은 계정이 **4가지 모양**으로 존재해요.

```mermaid
flowchart LR
  subgraph Client["클라이언트 (Unity)"]
    UAD["UserAccountData<br/>런타임 모델<br/>Dictionary 3개 + 규칙(경험치·스태미나·아이템)"]
    NM["UserAccountDataNetworkMember<br/>전송·파일용 DTO<br/>List 3개 + 바이트 Read/Write"]
    TPL["Data/Json/AccountTemplet.json<br/>새 계정 템플릿 (에디터 도구가 씀)"]
  end
  subgraph Server["서버"]
    SAD["ServerCore.UserAccountData<br/>NM과 같은 필드·같은 바이트 순서"]
    STPL["DBprototype/DataTemplet/AccountTemplet.json<br/>서버용 템플릿 사본"]
    DB[("file: {uid}.json<br/>mysql v1: JSON 한 칸<br/>v2: 행 단위 (이전 중)")]
  end
  UAD -- "ReturnNetworkMember()" --> NM
  NM -- "GetNetworkMember()" --> UAD
  NM <-- "패킷 바이트<br/>(C_SaveAccount / S_LoadAccount 등)" --> SAD
  SAD <--> DB
  STPL -- "새 계정 생성" --> SAD
  TPL -. "오프라인 모드 새 계정" .-> NM
```

## 역할 나누기
| 클래스 | 하는 일 | 자료구조 | 이유 |
|---|---|---|---|
| `UserAccountData` (`Object/UserAccountData.cs`) | 게임 중 계정 상태 + 규칙: `getAccountEXP`, `AccountUpdate`(스태미나), `set_item`, `set_Character`, `set_Stage` | `Dictionary<string, …>` 3개 (아이템·캐릭터·스테이지) | id로 바로 찾기 |
| `UserAccountDataNetworkMember` (`Object/UserAccountDataNetworkMember.cs`) | 직렬화만: 패킷 바이트 `Read`/`Write`, JsonUtility 파일 | `List<…>` 3개 | JsonUtility와 패킷이 Dictionary를 못 다룸 |
| 서버 `ServerCore.UserAccountData` (`Server/01Server/ServerCore/AccountData.cs`) | 서버 쪽 같은 DTO + JSON 저장 | List | 클라 NM과 **필드 순서가 바이트 단위로 같아야 함** |

**좋은 점 (면접에서 말할 것)**: 런타임 모델과 전송 모델을 나눠서, 게임 로직은 Dictionary로 빠르게 다루고 직렬화 형식은 한 곳(`Read`/`Write`)에만 있음.
**약한 점**: 변환 함수 2개(`ReturnNetworkMember`/`GetNetworkMember`)를 필드가 늘 때마다 손으로 맞춰야 함. 클라·서버 `Read`/`Write`도 손으로 맞춤 → 필드 하나 빠지면 그 뒤 바이트가 전부 밀림 (11/29 `StageMission` 2바이트/4바이트 불일치가 이 종류).

## 패킷 안 필드 순서 (`Write` 기준)
`uid` → `username` → `accountlv` → `Max_Exp` → `Exp` → `MaxStamina` → `Stamina` → `StaminaTimer` → `StarChracter` → `MaxStageClearData` → `LastestConnect` → `TutorialClear1` → `TutorialClear2` → 캐릭터 목록 → 아이템 목록 → 스테이지 목록
(문자열 = `[길이 u16][UTF-16LE]`, 목록 = `[개수 u16][항목...]`)

## 11/30 고친 것 (`1e1e7ddc`)
- `set_item`: `foreach` 도중 `Remove` → 잘못된 아이템이 하나라도 있으면 `InvalidOperationException`. 지울 키를 먼저 모은 뒤 삭제
- `LastestConnect`: `hh`(12시간) → `HH`. 오후 3시와 새벽 3시가 같은 값이었음 (클라 4곳·서버 1곳)
- `Write` 안의 `Console.WriteLine` (Unity에서는 출력도 안 됨) 삭제
- 안 쓰는 `using NUnit.Framework;` 삭제 (`UserAccountData`, `CharacterUI`, `CharactersSelectUI`). NUnit은 테스트 패키지라 **실제 플레이어 빌드에서 깨질 수 있는** 참조
- 템플릿 갱신(`UpdateUserAccountTemplet`): `Contains`가 참조 비교라 같은 캐릭터·스테이지가 **누를 때마다 중복 추가**됐음 → id로 비교

## 고치지 않은 것 (본인 판단 필요)
| 무엇 | 어디 | 내용 |
|---|---|---|
| ~~최대 스태미나 증가 조건~~ | `getAccountEXP` | `> 100` → `< 100`으로 고침 (11/30, 본인 결정). 레벨업마다 100까지 1씩 증가 |
| 아이템 수량 음수 | `set_item` | 가진 것보다 많이 빼면 음수가 되고 남음 (`== 0`일 때만 삭제). 호출하는 쪽에서 미리 검사하는지 확인 필요 |
| 스테이지 목록 병합 | `GetNetworkMember` | 아이템·캐릭터는 `Clear` 후 채우는데 스테이지만 기존 값에 덮어씀 (템플릿 스테이지를 남기려는 의도로 보임) |
| `initializelist()` | 12줄 | id `"1"`짜리 빈 캐릭터를 넣음. 유일한 호출(`LoadManager` 289줄)이 바로 뒤 `GetNetworkMember`로 목록을 비워서 실제 영향은 없음. 정리 대상 |
| `AccountUpdate`가 `Time.deltaTime` 사용 | 293줄 | 데이터 클래스가 Unity 시간에 묶임 → 테스트 불가. 오프라인 동안 스태미나 회복도 안 됨 |
| 아이템 id 대문자 처리 | `get_item`, `set_item` | 첫 글자만 대문자로 바꾸는 임시 규칙. 캐릭터는 `CharacterContentMapping.Canonicalize`를 쓰니 같은 방식으로 통일하면 좋음 |
| 템플릿 두 벌 | 클라 `Data/Json/AccountTemplet.json`(1031B) vs 서버 `DBprototype/DataTemplet/AccountTemplet.json`(797B) | **내용이 다름.** 에디터 도구는 클라 쪽만 고침 → 서버 새 계정은 옛 템플릿 사용. 서버가 클라 파일을 읽게 하거나 빌드 때 복사 필요 |

## JSON 데이터 파일 형식 (에디터 도구가 만드는 것)
- **11/30부터 줄바꿈 포함으로 저장** (`DataTojson`). 기존 파일은 다음에 에디터에서 다시 저장할 때 바뀜. 읽는 쪽(JsonUtility, 서버 파서)은 공백과 무관
- enum이 숫자로 저장됨 (`"debufftype":4`). JsonUtility 한계 → 바꾸려면 Newtonsoft 필요 (이번엔 안 함)
- `ItemData.itemSprite`가 `{"instanceID":0}`으로 저장됨: 의미 없는 값 (스프라이트는 Addressables로 따로 불러옴). `[NonSerialized]`로 빼면 Inspector에서도 사라지므로 보류
- `Character_action`에 안 쓰는 필드(`AtkPercent`, `ATKUpgPer`, 행동 단위 `priority`/`PrioritySort`/`TargetMemberNumber`)가 같이 저장됨. 실제 대상 규칙은 `ActionDesc[]` 안의 값
- 파일 이름 대소문자가 섞임 (`p01`, `P02`, `p03`, `P04`). `CharacterContentMapping`이 흡수하고 있어서 동작은 정상. Addressables 주소와 연결돼 있어 이름 변경은 Unity에서 해야 안전

## 11/30 본인 결정 후 처리
| # | 결정 | 처리 |
|---|---|---|
| 템플릿 두 벌 | 클라 템플릿의 **캐릭터·스테이지 목록만** 서버 사본에 복사 | `UserDataManager.SyncServerTemplet`: 에디터에서 템플릿을 저장할 때마다 서버 사본의 두 목록을 갱신. uid·이름·스태미나는 서버 값 유지 (클라 템플릿은 싱글 모드용 999 스태미나). 지금 서버 사본에도 `Main0-0` 스테이지를 넣음 |
| 아이템 수량 음수 | 거부 | `set_item`이 `bool`을 돌려줌. 부족하면 `false` + 경고. 상점 구매는 값을 치렀을 때만 물건 지급 |
| 스테이지 병합 | 그대로 | 템플릿 스테이지를 유지하려는 의도 |
| 가짜 캐릭터 `"1"` | 삭제 | `initializelist()`는 빈 목록만 만듦 |
| 아이템 id | 정규화 | `Object/ItemId.cs`: `ItemId.Canonicalize`(공백 제거 + 대문자), `ItemId.Money = "I01"`. `UserAccountData`·`LoadManager`의 "첫 글자만 대문자" 처리를 모두 교체 |
| JSON 줄바꿈 | 지금 정리 | 데이터 JSON 17개 재정렬 (토큰은 그대로, 공백만. 정리 전후를 공백 빼고 비교해 같음을 확인) |
| `itemSprite` | 파일에서 뺌 | 기존 아이템 JSON 6개에서 삭제, `CreateItemData`도 저장할 때 뺌 |
| 테스트 지급 | 메인 메뉴 `SetMoney(9999999)` 삭제 | 메인 메뉴를 열 때마다 999만 골드가 쌓이고 온라인이면 서버에 저장됐음. 싱글 모드 시작 지급(`GameManager` 999999)은 시연용이라 유지 |

참고: 스테이지 템플릿 `Main0-0`의 미션 3개가 모두 `mission: 0`(클리어)라서, 미션 판정을 고쳐도 이 스테이지는 항상 별 3개예요. 다른 미션을 보이려면 스테이지 에디터에서 미션 종류를 바꾸세요. 템플릿 스테이지 목록에는 `Main0-0`만 있지만, 시작할 때 `LoadManager.PushStageDownLoadRequest`가 Addressables의 모든 스테이지를 잠긴 상태로 계정에 넣어서 다음 스테이지 잠금 해제는 정상이에요 (11/30 확인).
