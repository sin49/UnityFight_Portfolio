using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
namespace menu
{
    public class MainMenuUI : MonoBehaviour
    {

        public Transform Character_Standing;
        public float CharacterRotateSpeed = 0;
        public void MakeStarCharacterModeling(GameObject Character)
        {

            if (Character == null)
                return;
            StarCharacterStanding s = Character_Standing.GetComponent<StarCharacterStanding>();
            s.createstarcharacter(Character, CharacterRotateSpeed);

        }

        public TextMeshProUGUI AccountNameText;
        public TextMeshProUGUI PlvText;
        public TextMeshProUGUI Stamina;
        public TextMeshProUGUI UID;
        public Image StaminaSlider;

        public Image ExpSlider;
        public TextMeshProUGUI Exp;

        private void Awake()
        {

            if (GameManager.instance.Account.StarCharacterModel != null)
                MakeStarCharacterModeling(GameManager.instance.Account.StarCharacterModel) ;

        }
        private void FixedUpdate()
        {
            StaminaSlider.fillAmount = (float)GameManager.instance.Account.Stamina / GameManager.instance.Account.MaxStamina;   // int/int는 0 또는 1만 나왔음

            ExpSlider.fillAmount = (float)GameManager.instance.Account.Exp / GameManager.instance.Account.Max_Exp;   // int/int는 0 또는 1만 나왔음

            AccountNameText.text = GameManager.instance.Account.username;
            PlvText.text = GameManager.instance.Account.accountlv.ToString();
            Stamina.text = GameManager.instance.Account.Stamina.ToString() + "/" + GameManager.instance.Account.MaxStamina.ToString();

            UID.text ="UID:" +GameManager.instance.Account.uid;

        }

    }
}
