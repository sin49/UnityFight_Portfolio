// 아이템 id 정규화 (2026-11-30). 캐릭터 id의 CharacterContentMapping.Canonicalize와 같은 역할.
// 예전에는 get_item / set_item / LoadManager.getitem이 각자 "첫 글자만 대문자"로 바꿔서 비교했음.
public static class ItemId
{
    public const string Money = "I01";

    // 아이템 id는 "I01" 형식: 앞뒤 공백 제거 + 전부 대문자
    public static string Canonicalize(string id)
    {
        return string.IsNullOrEmpty(id) ? id : id.Trim().ToUpperInvariant();
    }
}
