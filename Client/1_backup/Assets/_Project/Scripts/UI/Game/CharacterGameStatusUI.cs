using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.UIElements;
using static TMPro.SpriteAssetUtilities.TexturePacker_JsonArray;

public class CharacterGameStatusUI : character_status_ui
{
    public CharacterGameIconUI iconUI;
    public GameObject sprite_mask;
    Animator ani;
    private void Awake()
    {
       
        HP_slider.gameObject.SetActive(false);
        ani =this.GetComponent<Animator>();
    }
    public override void update_information(int a, GameCharacter character)
    {
        if (a < 0)
        {
            sprite_mask.SetActive(true);
           
            return;
        }
       
        base.update_information(a, character);
        // 게이지가 다 차면 필살기 버튼을 누를 수 있게 (정리하다 주석과 함께 빠졌던 부분)
        iconUI.btn.interactable = character.LB_gauge >= character.LB_gauge_max;

    }
    public void enable_icon_ui(GameCharacter chr)
    {
       iconUI.set_sprite_button(chr);
        active_icon_UI();
        ani.Play("chr_icon_On");
    }
   
    void active_icon_UI()
    {
        HP_slider.gameObject.SetActive(true);
    }
   
}
