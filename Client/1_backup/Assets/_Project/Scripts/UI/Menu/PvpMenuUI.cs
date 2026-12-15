using menu;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class PvpMenuUI : MonoBehaviour
{
    public CharactersSelectUI selectUI;
    public TextMeshProUGUI RecordText;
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
    public void FindOpponentButton()
    {
        if (GameManager.instance.singlemode)
        {
            GameManager.instance.ActiveWarning("싱글모드는 PVP 실행 불가능");
            return;
        }
        selectUI.ActiveSelectUI("PvP 공격 덱", deck =>
        {
            attackDeck = deck;
            GameManager.instance.SendPacket(
                PvpClientHandler.RequestOpponent(GameManager.instance.UID)
                );
        });
    }
    void OnOpponent(S_PvpOpponent o)
    {
        if (attackDeck == null || !o.Found) return;

        var deck = attackDeck;
        attackDeck = null;
        LoadManager.instance.LoadPvP(o, deck);
    }
    public void SaveDefenseButton() =>
        selectUI.ActiveSelectUI("PvP 방어 덱", deck =>
        GameManager.instance.SendPacket(PvpClientHandler.SaveDefense
            (GameManager.instance.UID, new List<PlayerData>(deck))));
    void Onsaved(bool ok, string msg) => GameManager.instance.ActiveWarning(
        ok ? "방어 덱 저장됨" : "방어 덱 저장 실패");
}
