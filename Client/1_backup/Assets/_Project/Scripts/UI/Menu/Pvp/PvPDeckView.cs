using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PvPDeckView : MonoBehaviour
{
    public Image[] Icons;
    public TextMeshProUGUI[] LVTexts;

    public void Show(List<PlayerData> deck)
    {
        for(int i = 0; i < Icons.Length; i++)
        {
            bool on = i < deck.Count;
            Icons[i].gameObject.SetActive(on);
            LVTexts[i].gameObject.SetActive(on);
            if (!on) continue;
            Icons[i].sprite = LoadManager.instance.getcharactersprite(deck[i].id);
            LVTexts[i].text = "LV" + deck[i].LV;
        }
    }
}
