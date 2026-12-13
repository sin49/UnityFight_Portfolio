using System.Collections;
using TMPro;
using UnityEngine;

// 화면 상단 보스 체력바. HP_slider 갱신은 character_status_ui가 함 (LB_slider는 비워 둠)
public class BossHpBar : character_status_ui
{
    public TextMeshProUGUI NameText;
    GameCharacter Boss;

    bool OnFillEvent;
    public float HP_Bar_Fill_Time = 0.7f;
    IEnumerator warning_coroutine(int MaxHp)
    {
        OnFillEvent = true;
        HP_slider.current_vaule = 0;
        int Targethp = MaxHp;
        while (HP_slider.current_vaule < Targethp)
        {
            Targethp = Mathf.Min(Targethp, Boss.current_hp);
            HP_slider.current_vaule +=MaxHp* Time.deltaTime / HP_Bar_Fill_Time;
            yield return null;
        }
        HP_slider.current_vaule = Boss.current_hp;

        OnFillEvent = false;
       
    }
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
        StartCoroutine(warning_coroutine(character.MAX_hp));
    }
    public override void update_information(int a = 0, GameCharacter character = null)
    {
       
        if (a <= 0)
        {
            gameObject.SetActive(false);
            return;
        }
        if (OnFillEvent) return;
        base.update_information(a, character);
    }
}
