using TMPro;
using UnityEngine;

// 화면 상단 보스 체력바. HP_slider 갱신은 character_status_ui가 함 (LB_slider는 비워 둠)
public class BossHpBar : character_status_ui
{
    public TextMeshProUGUI NameText;
    GameCharacter Boss;
    public void Bind(GameCharacter character)
    {
        if (Boss != character)   // 풀에서 다시 나온 보스에 중복 연결 방지
        {
            Boss = character;
            character.AddObserver(this);
        }
        NameText.SetText(character.DisplayName);
        gameObject.SetActive(true);
        update_information(character.current_hp, character);
    }
    public override void update_information(int a = 0, GameCharacter character = null)
    {
        if (a <= 0)
        {
            gameObject.SetActive(false);
            return;
        }

        base.update_information(a, character);
    }
}
