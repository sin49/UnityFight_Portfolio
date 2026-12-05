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
      
        string name = !string.IsNullOrEmpty(variant.displayName) ? variant.displayName
            : variant.IsVariant ? data.Name + " (변종)" : data.Name;
        GameManager.instance.ActiveChrPopUp(name, this.transform);
    }
    protected virtual void Awake()
    {
        btn.onClick.AddListener(buttoninput);
        // 어두운 초상화(보라 보스)에서도 보이게 흰 글자 + 검은 외곽선 (글자색은 프리팹에서 흰색)
        LVText.outlineColor = Color.black;
        LVText.outlineWidth = 0.25f;
    }
    public void SetData(CharacterData data, EnemyVariant v)
    {
        this.data = data;
        variant = v ?? EnemyVariant.Default;

        portrait.color = variant.HasTint ? variant.tint : Color.white;
        data.charactersprite = LoadManager.instance.getcharactersprite(data.id);

        updateUI();
    }
    void updateUI()
    {
        LVText.text = variant.boss ? "BOSS LV" + data.LV
            : variant.IsVariant ? "변종 LV" + data.LV
            : "LV" + data.LV;
        portrait.sprite = data.charactersprite;
    }

}
