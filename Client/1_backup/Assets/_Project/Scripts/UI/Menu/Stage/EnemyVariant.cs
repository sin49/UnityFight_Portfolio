using System;
using UnityEngine;

// 같은 캐릭터(같은 프리팹·행동)를 색·크기·능력치만 바꿔 다른 적처럼 쓰기 위한 데이터 (팔레트 스왑, 12/5)
// JSON에 값이 없으면 0이 들어오므로, 0은 "기본값"으로 읽는다
[Serializable]
public class EnemyVariant
{
    public static readonly EnemyVariant Default = new EnemyVariant();   // 공유 인스턴스: 값을 바꾸지 말 것

    public Color tint;          // a가 0이면 색을 바꾸지 않음
    public float scale;         // 0이면 1
    public float hpRate;        // 최대 체력 배율, 0이면 1
    public float atkRate;       // 공격력 배율, 0이면 1
    public bool boss;           // 상단 보스 HP 바, 등장 연출
    public string displayName;  // 보스 HP 바에 쓸 이름. 비어 있으면 캐릭터 이름

    public bool HasTint => tint.a > 0f;
    public float Scale => scale > 0f ? scale : 1f;
    public float HpRate => hpRate > 0f ? hpRate : 1f;
    public float AtkRate => atkRate > 0f ? atkRate : 1f;
    // 기본 적과 다른 점이 하나라도 있으면 변종 (스테이지 설명에 표시)
    public bool IsVariant => boss || HasTint || Scale != 1f || HpRate != 1f || AtkRate != 1f;
}
