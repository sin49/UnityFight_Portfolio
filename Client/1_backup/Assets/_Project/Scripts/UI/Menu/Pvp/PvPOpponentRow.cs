using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PvPOpponentRow : MonoBehaviour
{
    public TextMeshProUGUI NameText, ScoreText;
    public PvPDeckView Deck;
    public Button ChallengeButton;
    public void Show(S_PvpOpponent o, Action<S_PvpOpponent> challenge)
    {
        NameText.text = o.OpponentName;
        ScoreText.text = o.Score.ToString();
        Deck.Show(o.Deck);
        if (ChallengeButton == null) return;   // 편성 화면의 상대 표시에는 도전 버튼이 없음
        ChallengeButton.onClick.RemoveAllListeners();
        ChallengeButton.onClick.AddListener(() => challenge(o));
    }
}
