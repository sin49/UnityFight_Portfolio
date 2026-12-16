using menu;
using System;
using System.Collections.Generic;
using UnityEngine;

public class PvpMenuUI : MonoBehaviour
{
    public CharactersSelectUI selectUI;

    public GameObject PVPUI;
    PlayerData[] attackDeck;
    private void OnEnable()
    {
        PvpClientHandler.OpponentFound += OnOpponent;
        PvpClientHandler.DefenseSaved += Onsaved;
    }
    private void OnDisable()
    {
        PvpClientHandler.OpponentFound -= OnOpponent;
        PvpClientHandler.DefenseSaved -= Onsaved;
    }
    public void OpenButton()
    {
        if (GameManager.instance.singlemode || !GameManager.instance.OnServerConnect)
        {
            GameManager.instance.ActiveWarning("서버 연결 실패");
            return;
        }
        Menu.instance.ActiveUI(PVPUI);
    }

    void OpenDeck(string title, Action<PlayerData[]> confirm)
    {
        Menu.instance.ActiveUI(selectUI.gameObject); 
        selectUI.ActiveSelectUI(title, confirm);
    }
  
    void OnOpponent(S_PvpOpponent o)
    {
        if (attackDeck == null || !o.Found) return;

        var deck = attackDeck;
        attackDeck = null;
        LoadManager.instance.LoadPvP(o, deck);
    }
    public void FindOpponentButton() => OpenDeck("PvP 공격 덱", deck =>
    {
        attackDeck = deck;
        GameManager.instance.SendPacket(PvpClientHandler.RequestOpponent(GameManager.instance.UID));
    });
    public void SaveDefenseButton() => OpenDeck("PvP 방어 덱", deck =>
    {
        GameManager.instance.SendPacket(
            PvpClientHandler.SaveDefense(GameManager.instance.UID, new List<PlayerData>(deck)));
        Menu.instance.BackButttonInput();           
    });
    void Onsaved(bool ok, string msg) => GameManager.instance.ActiveWarning(
        ok ? "방어 덱 저장됨" : "방어 덱 저장 실패");
}
