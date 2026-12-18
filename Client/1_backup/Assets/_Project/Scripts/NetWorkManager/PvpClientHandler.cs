// 클라이언트 PvP 응답 처리. 화면(UI)은 이벤트만 구독한다. 2026-11-29 Claude 작성, 11/30 적용 (docs/drafts/pvp-phase1에서 옮김).
// 클라이언트는 ServerSession이 받은 패킷을 PacketQueue에 넣고 NetworkManager.Update(메인 스레드)에서 처리함
// → 아래 이벤트도 메인 스레드에서 불리므로 UI·씬을 바로 만져도 됨
using System;
using System.Collections.Generic;
using ServerCore;

public static class PvpClientHandler
{
    public static event Action<bool, string> DefenseSaved;                           // (성공, 메시지)
    public static event Action<S_PvpOpponent> OpponentFound;                         // 상대 덱 → BattleSetup의 적 팀
    public static event Action<int, int> RecordUpdated;                              // (승, 패)
    public static event Action<int, int, int> ScoreUpdated;                          // (내 점수, 이번에 바뀐 값, 상대 점수. -1 = 안 바뀜). RecordUpdated 바로 앞에 옴
    public static event Action<S_PvpLobby> LobbyLoaded;                              // 내 방어 덱·점수 + 상대 3명

    public static void S_PvpDefenseSavedHandler(PacketSession session, IPacket packet)
    {
        var p = (S_PvpDefenseSaved)packet;
        DefenseSaved?.Invoke(p.Success, p.Message);
    }

    public static void S_PvpOpponentHandler(PacketSession session, IPacket packet)
    {
        OpponentFound?.Invoke((S_PvpOpponent)packet);
    }

    public static void S_PvpRecordHandler(PacketSession session, IPacket packet)
    {
        var p = (S_PvpRecord)packet;
        ScoreUpdated?.Invoke(p.Score, p.ScoreChange, p.OpponentScore);
        RecordUpdated?.Invoke(p.Win, p.Lose);
    }

    public static void S_PvpLobbyHandler(PacketSession session, IPacket packet)
    {
        LobbyLoaded?.Invoke((S_PvpLobby)packet);
    }

    // 보내기 도우미 (NetworkManager의 기존 Send 경로 사용)
    public static C_SavePvpDefense SaveDefense(string uid, List<PlayerData> deck) => new C_SavePvpDefense { UID = uid, Deck = deck };
    public static C_RequestPvpOpponent RequestOpponent(string uid) => new C_RequestPvpOpponent { UID = uid };
    public static C_RequestPvpLobby RequestLobby(string uid) => new C_RequestPvpLobby { UID = uid };
    public static C_ReportPvpResult ReportResult(string uid, string opponentUid, bool win) =>
        new C_ReportPvpResult { UID = uid, OpponentUID = opponentUid, Win = win };
}
