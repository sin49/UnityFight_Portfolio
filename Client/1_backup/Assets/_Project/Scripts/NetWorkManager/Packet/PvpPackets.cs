// 비동기 PvP 패킷 8종 — 서버(Server/script/Packet/)와 클라이언트(NetWorkManager/Packet/) 양쪽에 같은 파일로 넣는다.
// 기존 패킷 ID·형식은 건드리지 않고 12번부터 추가. 2026-11-29 Claude 작성, 11/30 적용 (docs/drafts/pvp-phase1에서 옮김).
// 형식: [size:ushort][id:ushort][본문...]  문자열 = [byteLen:ushort][UTF-16LE], 목록 = [count:ushort][항목...]
using System;
using System.Collections.Generic;
using System.Text;
using ServerCore;   // SendBufferHelper (서버·클라이언트 모두), PlayerData (서버). 클라이언트 PlayerData는 전역

public static class PvpPacketId
{
    // 기존 PacketID enum 끝(C_SaveShop = 11) 다음 번호. enum에 같은 이름으로 추가해도 됨 (APPLY.md 참고)
    public const ushort C_SavePvpDefense     = 12;
    public const ushort S_PvpDefenseSaved    = 13;
    public const ushort C_RequestPvpOpponent = 14;
    public const ushort S_PvpOpponent        = 15;
    public const ushort C_ReportPvpResult    = 16;
    public const ushort S_PvpRecord          = 17;
    public const ushort C_RequestPvpLobby    = 18;   // 2026-12-18 로비: 내 방어 덱·점수 + 상대 목록
    public const ushort S_PvpLobby           = 19;
}

// 기존 패킷들이 매번 반복하던 문자열/정수 쓰기·읽기를 한곳에 모은 도우미
public static class PvpPacketIO
{
    public static void WriteString(ArraySegment<byte> s, ref ushort count, string value)
    {
        value ??= "";
        ushort len = (ushort)Encoding.Unicode.GetByteCount(value);
        Array.Copy(BitConverter.GetBytes(len), 0, s.Array, s.Offset + count, sizeof(ushort));
        count += sizeof(ushort);
        Encoding.Unicode.GetBytes(value, 0, value.Length, s.Array, s.Offset + count);
        count += len;
    }
    public static string ReadString(ArraySegment<byte> s, ref ushort count)
    {
        ushort len = BitConverter.ToUInt16(s.Array, s.Offset + count);
        count += sizeof(ushort);
        string value = Encoding.Unicode.GetString(s.Array, s.Offset + count, len);
        count += len;
        return value;
    }
    public static void WriteInt(ArraySegment<byte> s, ref ushort count, int value)
    {
        Array.Copy(BitConverter.GetBytes(value), 0, s.Array, s.Offset + count, sizeof(int));
        count += sizeof(int);
    }
    public static int ReadInt(ArraySegment<byte> s, ref ushort count)
    {
        int value = BitConverter.ToInt32(s.Array, s.Offset + count);
        count += sizeof(int);
        return value;
    }
    public static void WriteBool(ArraySegment<byte> s, ref ushort count, bool value)
    {
        s.Array[s.Offset + count] = (byte)(value ? 1 : 0);
        count += 1;
    }
    public static bool ReadBool(ArraySegment<byte> s, ref ushort count)
    {
        bool value = s.Array[s.Offset + count] != 0;
        count += 1;
        return value;
    }
    public static void WriteDeck(ArraySegment<byte> s, ref ushort count, List<PlayerData> deck)
    {
        deck ??= new List<PlayerData>();
        Array.Copy(BitConverter.GetBytes((ushort)deck.Count), 0, s.Array, s.Offset + count, sizeof(ushort));
        count += sizeof(ushort);
        foreach (PlayerData p in deck)
            count = p.Write(s, count).Item2;          // 계정 패킷과 같은 PlayerData 직렬화 재사용
    }
    public static List<PlayerData> ReadDeck(ArraySegment<byte> s, ref ushort count)
    {
        ushort n = BitConverter.ToUInt16(s.Array, s.Offset + count);
        count += sizeof(ushort);
        var deck = new List<PlayerData>(n);
        for (int i = 0; i < n; i++)
        {
            var p = new PlayerData();
            count = p.Read(s, count);
            deck.Add(p);
        }
        return deck;
    }
    public static ArraySegment<byte> Begin(ushort protocol, out ushort count)
    {
        ArraySegment<byte> s = SendBufferHelper.Open(4096);
        count = 2;                                   // [0..1]은 마지막에 전체 크기
        Array.Copy(BitConverter.GetBytes(protocol), 0, s.Array, s.Offset + count, sizeof(ushort));
        count += sizeof(ushort);
        return s;
    }
    public static ArraySegment<byte> End(ArraySegment<byte> s, ushort count)
    {
        Array.Copy(BitConverter.GetBytes(count), 0, s.Array, s.Offset, sizeof(ushort));
        return SendBufferHelper.Close(count);
    }
}

public class C_SavePvpDefense : IPacket
{
    public string UID;
    public List<PlayerData> Deck = new List<PlayerData>();   // 최대 5명
    public ushort Protocol => PvpPacketId.C_SavePvpDefense;
    public ushort Read(ArraySegment<byte> s, ushort count = 4)
    {
        UID = PvpPacketIO.ReadString(s, ref count);
        Deck = PvpPacketIO.ReadDeck(s, ref count);
        return count;
    }
    public ArraySegment<byte> Write()
    {
        var s = PvpPacketIO.Begin(Protocol, out ushort count);
        PvpPacketIO.WriteString(s, ref count, UID);
        PvpPacketIO.WriteDeck(s, ref count, Deck);
        return PvpPacketIO.End(s, count);
    }
}

public class S_PvpDefenseSaved : IPacket
{
    public bool Success;
    public string Message;
    public ushort Protocol => PvpPacketId.S_PvpDefenseSaved;
    public ushort Read(ArraySegment<byte> s, ushort count = 4)
    {
        Success = PvpPacketIO.ReadBool(s, ref count);
        Message = PvpPacketIO.ReadString(s, ref count);
        return count;
    }
    public ArraySegment<byte> Write()
    {
        var s = PvpPacketIO.Begin(Protocol, out ushort count);
        PvpPacketIO.WriteBool(s, ref count, Success);
        PvpPacketIO.WriteString(s, ref count, Message);
        return PvpPacketIO.End(s, count);
    }
}

public class C_RequestPvpOpponent : IPacket
{
    public string UID;
    public ushort Protocol => PvpPacketId.C_RequestPvpOpponent;
    public ushort Read(ArraySegment<byte> s, ushort count = 4)
    {
        UID = PvpPacketIO.ReadString(s, ref count);
        return count;
    }
    public ArraySegment<byte> Write()
    {
        var s = PvpPacketIO.Begin(Protocol, out ushort count);
        PvpPacketIO.WriteString(s, ref count, UID);
        return PvpPacketIO.End(s, count);
    }
}

public class S_PvpOpponent : IPacket
{
    public bool Found;                 // false면 상대 없음 (서버에 봇 덱이 있어 보통 true)
    public bool IsBot;
    public string OpponentUID;
    public string OpponentName;
    public List<PlayerData> Deck = new List<PlayerData>();
    public int Score;
    public ushort Protocol => PvpPacketId.S_PvpOpponent;
    public ushort Read(ArraySegment<byte> s, ushort count = 4)
    {
        ReadBody(s, ref count);
        return count;
    }
    public ArraySegment<byte> Write()
    {
        var s = PvpPacketIO.Begin(Protocol, out ushort count);
        WriteBody(s, ref count);
        return PvpPacketIO.End(s, count);
    }
    // 로비 목록(S_PvpLobby)에서도 같은 형식으로 씀
    public void ReadBody(ArraySegment<byte> s, ref ushort count)
    {
        Found = PvpPacketIO.ReadBool(s, ref count);
        IsBot = PvpPacketIO.ReadBool(s, ref count);
        OpponentUID = PvpPacketIO.ReadString(s, ref count);
        OpponentName = PvpPacketIO.ReadString(s, ref count);
        Deck = PvpPacketIO.ReadDeck(s, ref count);
        Score = PvpPacketIO.ReadInt(s, ref count);
    }
    public void WriteBody(ArraySegment<byte> s, ref ushort count)
    {
        PvpPacketIO.WriteBool(s, ref count, Found);
        PvpPacketIO.WriteBool(s, ref count, IsBot);
        PvpPacketIO.WriteString(s, ref count, OpponentUID);
        PvpPacketIO.WriteString(s, ref count, OpponentName);
        PvpPacketIO.WriteDeck(s, ref count, Deck);
        PvpPacketIO.WriteInt(s, ref count, Score);
    }
}

public class C_ReportPvpResult : IPacket
{
    public string UID;
    public string OpponentUID;
    public bool Win;
    public ushort Protocol => PvpPacketId.C_ReportPvpResult;
    public ushort Read(ArraySegment<byte> s, ushort count = 4)
    {
        UID = PvpPacketIO.ReadString(s, ref count);
        OpponentUID = PvpPacketIO.ReadString(s, ref count);
        Win = PvpPacketIO.ReadBool(s, ref count);
        return count;
    }
    public ArraySegment<byte> Write()
    {
        var s = PvpPacketIO.Begin(Protocol, out ushort count);
        PvpPacketIO.WriteString(s, ref count, UID);
        PvpPacketIO.WriteString(s, ref count, OpponentUID);
        PvpPacketIO.WriteBool(s, ref count, Win);
        return PvpPacketIO.End(s, count);
    }
}

public class S_PvpRecord : IPacket
{
    public int Win;
    public int Lose;
    public int Score;         // 반영된 뒤의 내 점수
    public int ScoreChange;   // 이번 전투로 바뀐 값 (+20 / -10)
    public int OpponentScore; // 반영된 뒤의 상대 점수. -1 = 봇이라 바뀌지 않음
    public ushort Protocol => PvpPacketId.S_PvpRecord;
    public ushort Read(ArraySegment<byte> s, ushort count = 4)
    {
        Win = PvpPacketIO.ReadInt(s, ref count);
        Lose = PvpPacketIO.ReadInt(s, ref count);
        Score = PvpPacketIO.ReadInt(s, ref count);
        ScoreChange = PvpPacketIO.ReadInt(s, ref count);
        OpponentScore = PvpPacketIO.ReadInt(s, ref count);
        return count;
    }
    public ArraySegment<byte> Write()
    {
        var s = PvpPacketIO.Begin(Protocol, out ushort count);
        PvpPacketIO.WriteInt(s, ref count, Win);
        PvpPacketIO.WriteInt(s, ref count, Lose);
        PvpPacketIO.WriteInt(s, ref count, Score);
        PvpPacketIO.WriteInt(s, ref count, ScoreChange);
        PvpPacketIO.WriteInt(s, ref count, OpponentScore);
        return PvpPacketIO.End(s, count);
    }
}

public class C_RequestPvpLobby : IPacket
{
    public string UID;
    public ushort Protocol => PvpPacketId.C_RequestPvpLobby;
    public ushort Read(ArraySegment<byte> s, ushort count = 4)
    {
        UID = PvpPacketIO.ReadString(s, ref count);
        return count;
    }
    public ArraySegment<byte> Write()
    {
        var s = PvpPacketIO.Begin(Protocol, out ushort count);
        PvpPacketIO.WriteString(s, ref count, UID);
        return PvpPacketIO.End(s, count);
    }
}

public class S_PvpLobby : IPacket
{
    public bool Success;
    public int Score;
    public List<PlayerData> DefenseDeck = new List<PlayerData>();          // 아직 저장한 적 없으면 비어 있음
    public List<S_PvpOpponent> Opponents = new List<S_PvpOpponent>();      // 3명. 유저가 모자라면 봇으로 채움
    public ushort Protocol => PvpPacketId.S_PvpLobby;
    public ushort Read(ArraySegment<byte> s, ushort count = 4)
    {
        Success = PvpPacketIO.ReadBool(s, ref count);
        Score = PvpPacketIO.ReadInt(s, ref count);
        DefenseDeck = PvpPacketIO.ReadDeck(s, ref count);
        int n = PvpPacketIO.ReadInt(s, ref count);
        Opponents = new List<S_PvpOpponent>(n);
        for (int i = 0; i < n; i++)
        {
            var o = new S_PvpOpponent();
            o.ReadBody(s, ref count);
            Opponents.Add(o);
        }
        return count;
    }
    public ArraySegment<byte> Write()
    {
        var s = PvpPacketIO.Begin(Protocol, out ushort count);
        PvpPacketIO.WriteBool(s, ref count, Success);
        PvpPacketIO.WriteInt(s, ref count, Score);
        PvpPacketIO.WriteDeck(s, ref count, DefenseDeck);
        PvpPacketIO.WriteInt(s, ref count, Opponents.Count);
        foreach (S_PvpOpponent o in Opponents)
            o.WriteBody(s, ref count);
        return PvpPacketIO.End(s, count);
    }
}
