// 공통: 패킷 ID 목록, IPacket 인터페이스, 서버 메시지·오류 패킷
// (client) 2026-11-29: 01Packet.cs 한 파일에 있던 패킷을 기능별로 나눔. 코드 내용은 그대로 옮김
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ServerCore;

// 패킷 번호표 (PacketID 값 = enum 순서. 순서를 바꾸면 서버·클라이언트 통신이 깨지므로 새 패킷은 항상 끝에 추가)
//  ID  이름                         방향   파일              클래스
//   0  C_ConnectRequest             C→S   AccountPackets    C_ConnectRequest (UID로 계정 불러오기)
//   1  C_SaveUserAccountData        C→S   AccountPackets    C_SaveAccountData
//   2  S_ErrorPacket                S→C   PacketCommon      S_ErrorPacket
//   3  S_LoadAccount                S→C   AccountPackets    S_LoadAccount (계정 전체 데이터)
//   4  C_CreateAccount              C→S   AccountPackets    C_CreateAccountData
//   5  S_Message                    S→C   PacketCommon      S_Message
//   6  S_LoadShopList               S→C   ShopPackets       S_LoadShopList
//   7  C_RequestShopList            C→S   ShopPackets       C_RequestShopList
//   8  C_ApplicationVersionCheck    C→S   VersionPackets    C_ApplicationVersionCheck
//   9  S_DownLoadPacket             S→C   VersionPackets    S_DownLoadPacket
//  10  S_ApplicationDownLoadPacket  S→C   VersionPackets    S_ApplicationDownLoadPacket
//  11  C_SaveShop                   C→S   ShopPackets       C_SaveShopPacket
//  12~ (PvP 추가 예정: docs/drafts/pvp-phase1/PvpPackets.cs)
public enum PacketID
{
    C_ConnectRequest, C_SaveUserAccountData, S_ErrorPacket, S_LoadAccount, C_CreateAccount, S_Message, S_LoadShopList, C_RequestShopList, C_ApplicationVersionCheck, S_DownLoadPacket
        , S_ApplicationDownLoadPacket,C_SaveShop
}

public interface IPacket
{
    ushort Protocol { get; }
    ushort Read(ArraySegment<byte> segment, ushort count = 4);
    ArraySegment<byte> Write();
}

public class S_Message : IPacket
{
    public string message;

    public ushort Protocol { get { return (ushort)PacketID.S_Message; } }

    public ushort Read(ArraySegment<byte> segment, ushort count = 4)
    {
        ushort messageLen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
        count += sizeof(ushort);
        this.message = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, messageLen);
        count += messageLen;

        return 0;
    }

    public ArraySegment<byte> Write()
    {
        ArraySegment<byte> segment = SendBufferHelper.Open(4096);
        ushort count = 2;
        Array.Copy(BitConverter.GetBytes(Protocol), 0, segment.Array, segment.Offset + count, sizeof(ushort));
        count += sizeof(ushort);
        ushort messageLen = (ushort)Encoding.Unicode.GetByteCount(this.message);
        Array.Copy(BitConverter.GetBytes(messageLen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
        count += sizeof(ushort);
        Console.WriteLine(messageLen);
        Array.Copy(Encoding.Unicode.GetBytes(message), 0, segment.Array, segment.Offset + count, messageLen);
        count += messageLen;
        Array.Copy(BitConverter.GetBytes(count), 0, segment.Array, segment.Offset, sizeof(ushort));
        Console.WriteLine($"메시지 수신: {message}");
        return SendBufferHelper.Close(count);
    }

}

public class S_ErrorPacket : IPacket
{
    public string Error;
    public ushort Protocol { get { return (ushort)PacketID.S_ErrorPacket; } }

    public ushort Read(ArraySegment<byte> segment, ushort count = 4)
    {


        ushort ErrorLen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
        count += sizeof(ushort);
        this.Error = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, ErrorLen);
        count += ErrorLen;
        return count;
    }

    public ArraySegment<byte> Write()
    {
        ArraySegment<byte> segment = SendBufferHelper.Open(4096);
        ushort count = 2;



        Array.Copy(BitConverter.GetBytes(Protocol), 0, segment.Array, segment.Offset + count, sizeof(ushort));
        count += sizeof(ushort);

        ushort ErrorLen = (ushort)Encoding.Unicode.GetByteCount(this.Error);
        Array.Copy(BitConverter.GetBytes(ErrorLen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
        count += sizeof(ushort);
        Array.Copy(Encoding.Unicode.GetBytes(this.Error), 0, segment.Array, segment.Offset + count, ErrorLen);
        count += ErrorLen;

        Array.Copy(BitConverter.GetBytes(count), 0, segment.Array, segment.Offset, sizeof(ushort));
        return SendBufferHelper.Close(count);
    }
}

