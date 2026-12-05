using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
public class spawncharactericonUI : MonoBehaviour
{
    public Image portrait;
    public Button btn;
    public CharacterData data;
    public TextMeshProUGUI LVText;
    EnemyVariant variant = EnemyVariant.Default;
    protected virtual void buttoninput()
    {
        // 변종에 이름이 있으면 그 이름 (정예·보스), 없으면 캐릭터 이름
        string name = string.IsNullOrEmpty(variant.displayName) ? data.Name : variant.displayName;
        GameManager.instance.ActiveChrPopUp(name, this.transform);
    }
    protected virtual void Awake()
    {
        btn.onClick.AddListener(buttoninput);
    }
    public void SetData(CharacterData data, EnemyVariant v)
    {
        this.data = data;
        variant = v ?? EnemyVariant.Default;
        // 아이콘을 풀에서 다시 쓰므로 색이 없는 변종도 흰색으로 되돌림
        portrait.color = variant.HasTint ? variant.tint : Color.white;
        data.charactersprite = LoadManager.instance.getcharactersprite(data.id);

        updateUI();
    }
    void updateUI()
    {
        LVText.text = variant.boss ? "BOSS LV" + data.LV : "LV" + data.LV;
        portrait.sprite = data.charactersprite;
    }

}
