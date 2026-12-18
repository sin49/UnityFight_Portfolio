# 사용한 외부 리소스

2026-12-19 리소스 투입 때 새로 연결한 것만 적음. 나머지 ThirdParty 폴더 에셋은 Unity Asset Store 무료 에셋.

| 용도 | 리소스 | 라이선스 | 위치 |
|---|---|---|---|
| BGM (타이틀, 메뉴, 스테이지, 보스전·PvP) | Melodic Autumn - Blue Lava Music Pack | CC0 | `_Project/Audio/Bgm/` |
| UI·이벤트 효과음 (클릭, 승리, 패배, 레벨업, 구매, 점수, 보스 경고, 필살기 시전) | Pocket Blips SFX - Sheetwise Studio | CC0 | `Resources/Audio/Sfx/` |
| 타격음 (일반, 스킬, 필살기) | Deadly Kombat Free version (Asset Store) | Asset Store 무료 에셋 | `Resources/Audio/Sfx/hit_*` |
| 스킬·필살기 이펙트, 보스 오라(Lightning aura) | Hovl Studio Magic effects pack, Travis Game Assets Hit Impact Effects (Asset Store) | Asset Store 무료 에셋 | `Resources/Fx/` |

## 코드에서 쓰는 법
- 효과음: `Sfx.Play("victory")` → `Resources/Audio/Sfx/victory/` 폴더의 소리 중 하나를 무작위로 재생 (SE 믹서 그룹)
- 이펙트: `Fx.Spawn("HitSkill", 위치)`, 캐릭터별은 `Fx.SpawnFor("Ultimate", "p01", 위치)` → `Resources/Fx/Ultimate_p01`이 없으면 `Ultimate`
- 소리나 이펙트를 바꾸려면 코드 수정 없이 해당 폴더의 파일만 바꾸면 됨
