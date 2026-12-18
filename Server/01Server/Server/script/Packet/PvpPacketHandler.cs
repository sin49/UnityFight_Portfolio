// 서버 PvP 패킷 처리. 기존 PacketHandler와 같은 시그니처 (PacketSession, IPacket). 2026-11-29 Claude 작성, 11/30 적용 (docs/drafts/pvp-phase1에서 옮김).
using System;
using ServerCore;
using Server.script;

static class PvpPacketHandler
{
    const int MaxDeckSize = 5;
    const int LobbySize = 3;                              // PvpStores의 봇 수와 같아야 함
    [ThreadStatic] static Random _random;                 // 핸들러가 소켓 스레드마다 돌기 때문에 스레드별 Random
    static Random Rng => _random ??= new Random();

    public static void C_SavePvpDefenseHandler(PacketSession session, IPacket packet)
    {
        var pkt = (C_SavePvpDefense)packet;
        var reply = new S_PvpDefenseSaved();
        if (pkt.Deck == null || pkt.Deck.Count == 0 || pkt.Deck.Count > MaxDeckSize)
        {
            reply.Success = false;
            reply.Message = $"방어덱은 1~{MaxDeckSize}명이어야 합니다.";
        }
        else
        {
            try
            {
                PvpStores.Current.SaveDefense(pkt.UID, pkt.Deck);
                reply.Success = true;
                reply.Message = "방어덱 저장 완료";
                Console.WriteLine($"[PvP] {pkt.UID} 방어덱 저장 ({pkt.Deck.Count}명)");
            }
            catch (Exception e)
            {
                Console.WriteLine($"[PvP] 방어덱 저장 실패 {pkt.UID}: {e.GetType().Name} {e.Message}");
                reply.Success = false;
                reply.Message = "방어덱 저장 실패";
            }
        }
        session.Send(reply.Write());
    }

    public static void C_RequestPvpOpponentHandler(PacketSession session, IPacket packet)
    {
        var pkt = (C_RequestPvpOpponent)packet;
        PvpOpponent opp = null;
        try
        {
            var found = PvpStores.Current.FindOpponents(pkt.UID, 1, Rng);
            if (found.Count > 0) opp = found[0];
        }
        catch (Exception e)
        {
            Console.WriteLine($"[PvP] 상대 찾기 실패 {pkt.UID}: {e.GetType().Name} {e.Message}");
        }
        opp ??= PvpStores.RandomBot(Rng);                   // 저장된 덱이 없거나 실패하면 봇
        var reply = ToPacket(opp);
        Console.WriteLine($"[PvP] {pkt.UID} 상대: {opp.Name}{(opp.IsBot ? " (봇)" : "")}");
        session.Send(reply.Write());
    }

    static S_PvpOpponent ToPacket(PvpOpponent o) => new S_PvpOpponent
    {
        Found = true,
        IsBot = o.IsBot,
        OpponentUID = o.Uid,
        OpponentName = o.Name,
        Deck = o.Deck,
        Score = o.Score,
    };

    public static void C_RequestPvpLobbyHandler(PacketSession session, IPacket packet)
    {
        var pkt = (C_RequestPvpLobby)packet;
        var reply = new S_PvpLobby();
        try
        {
            (reply.DefenseDeck, reply.Score) = PvpStores.Current.GetMine(pkt.UID);
            var list = PvpStores.Current.FindOpponents(pkt.UID, LobbySize, Rng);
            for (int i = 0; list.Count < LobbySize; i++)
                list.Add(PvpStores.Bot(i));              // 유저가 모자라면 쉬운 봇부터 채움
            foreach (PvpOpponent o in list)
                reply.Opponents.Add(ToPacket(o));
            reply.Success = true;
            Console.WriteLine($"[PvP] {pkt.UID} 로비: 점수 {reply.Score}, 상대 {string.Join(", ", list.ConvertAll(o => o.Name))}");
        }
        catch (Exception e)
        {
            Console.WriteLine($"[PvP] 로비 실패 {pkt.UID}: {e.GetType().Name} {e.Message}");
            reply = new S_PvpLobby { Success = false };
        }
        session.Send(reply.Write());
    }

    // 결과는 이미 저장된 뒤라서, 표시용 조회가 실패해도 결과 응답은 보낸다 (-1 = 봇이거나 모름)
    static int OpponentScoreOf(string uid)
    {
        if (uid.StartsWith("bot")) return -1;
        try { return PvpStores.Current.GetMine(uid).score; }
        catch (Exception e) { Console.WriteLine($"[PvP] 상대 점수 조회 실패: {e.GetType().Name}"); return -1; }
    }

    public static void C_ReportPvpResultHandler(PacketSession session, IPacket packet)
    {
        var pkt = (C_ReportPvpResult)packet;
        var reply = new S_PvpRecord();
        try
        {
            // 포트폴리오 범위: 결과는 클라이언트 보고를 신뢰. 실서비스라면 서버 시뮬레이션/리플레이 검증 필요
            (reply.Win, reply.Lose) = PvpStores.Current.AddResult(pkt.UID, pkt.OpponentUID, pkt.Win);
            reply.Score = PvpScore.Of(reply.Win, reply.Lose);
            reply.ScoreChange = reply.Score - PvpScore.Before(reply.Win, reply.Lose, pkt.Win);
            reply.OpponentScore = OpponentScoreOf(pkt.OpponentUID);
            Console.WriteLine($"[PvP] {pkt.UID} vs {pkt.OpponentUID}: {(pkt.Win ? "승" : "패")} → {reply.Win}승 {reply.Lose}패, 점수 {reply.Score} ({reply.ScoreChange:+0;-0;0})");
        }
        catch (Exception e)
        {
            Console.WriteLine($"[PvP] 결과 저장 실패 {pkt.UID}: {e.GetType().Name} {e.Message}");
            return;   // 답을 보내지 않음 → 클라이언트가 5초 뒤 "전송 실패"를 표시 (0승 0패로 답하면 저장된 것처럼 보임)
        }
        session.Send(reply.Write());
    }
}
