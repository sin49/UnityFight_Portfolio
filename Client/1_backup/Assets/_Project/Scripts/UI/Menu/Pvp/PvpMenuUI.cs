using menu;
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class PvpMenuUI : MonoBehaviour
{
    public CharactersSelectUI selectUI;

    public GameObject PVPUI;

    public TextMeshProUGUI ScoreText;
    public PvPDeckView MyDeck;
    public PvPOpponentRow[] Rows;

    private void OnEnable()
    {
        PvpClientHandler.DefenseSaved += Onsaved;
        PvpClientHandler.LobbyLoaded += OnLobby;
    }
    private void OnDisable()
    {
        PvpClientHandler.DefenseSaved -= Onsaved;
        PvpClientHandler.LobbyLoaded -= OnLobby;
    }
    public void OpenButton()
    {
        if (GameManager.instance.singlemode || !GameManager.instance.OnServerConnect)
        {
            GameManager.instance.ActiveWarning("PvP는 온라인에서만 이용할 수 있습니다.");
            return;
        }
        Menu.instance.ActiveUI(PVPUI);
        RefreshLobby();
    }
    public void RefreshLobby() => GameManager.instance.SendPacket(
    PvpClientHandler.RequestLobby(GameManager.instance.UID));

    void OpenDeck(string key, string title, string button, Action<PlayerData[]> confirm)
    {
        Menu.instance.ActiveUI(selectUI.gameObject);
        selectUI.ActiveSelectUI(key, title, button, confirm);
    }
    void Challenge(S_PvpOpponent o)
    {
        OpenDeck("attack", "PvP 공격 덱", "도전", deck => LoadManager.instance.LoadPvP(o, deck));
        if (selectUI.Opponent != null) selectUI.ShowOpponent(o);
    }
    void OnLobby(S_PvpLobby l)
    {
        if (!l.Success) { 
            GameManager.instance.ActiveWarning("PvP 정보를 불러오지 못했습니다"); return;
    }

        ScoreText.text = l.Score.ToString();
        MyDeck.Show(l.DefenseDeck);
        CharactersSelectUI.Remember("defense", l.DefenseDeck);   // 방어 덱 편성은 지금 덱에서 시작

        for (int i = 0; i < Rows.Length; i++)
            Rows[i].Show(l.Opponents[i], Challenge);

        TutorialRunner.StartPvpIfNew();   // 처음 들어온 계정이면 PvP 소개

           
    }

    public void SaveDefenseButton() => OpenDeck("defense", "PvP 방어 덱", "저장", deck =>
    {
        GameManager.instance.SendPacket(
            PvpClientHandler.SaveDefense(GameManager.instance.UID, new List<PlayerData>(deck)));
        Menu.instance.BackButttonInput();           
    });
    void Onsaved(bool ok, string msg)
    {
        if (ok) RefreshLobby();   // 바뀐 덱이 바로 보이므로 성공 팝업은 생략
        else GameManager.instance.ActiveWarning("방어 덱 저장 실패");
    }
}
