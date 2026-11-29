// 계정: 접속(UID 조회), 계정 생성, 저장, 계정 데이터 응답
// (client) 2026-11-29: 01Packet.cs 한 파일에 있던 패킷을 기능별로 나눔. 코드 내용은 그대로 옮김
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ServerCore;

public class C_ConnectRequest : IPacket//연결 패킷 uid만 
{
    public string UID;
    public ushort Protocol { get { return (ushort)PacketID.C_ConnectRequest; } }

    public ushort Read(ArraySegment<byte> segment, ushort count = 4)
    {


        ushort UIDLen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
        count += sizeof(ushort);
        this.UID = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, UIDLen);
        count += UIDLen;
        Console.WriteLine($"UIDLEN{UIDLen}UID{UID}");
        return count;
    }

    public ArraySegment<byte> Write()
    {
        ArraySegment<byte> segment = SendBufferHelper.Open(4096);
        ushort count = 2;



        Array.Copy(BitConverter.GetBytes(Protocol), 0, segment.Array, segment.Offset + count, sizeof(ushort));
        count += sizeof(ushort);

        ushort UIDLen = (ushort)Encoding.Unicode.GetByteCount(this.UID);
        Array.Copy(BitConverter.GetBytes(UIDLen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
        count += sizeof(ushort);
        Array.Copy(Encoding.Unicode.GetBytes(this.UID), 0, segment.Array, segment.Offset + count, UIDLen);
        count += UIDLen;
        Console.WriteLine($"UIDLEN{UIDLen}UID{UID}");
        Array.Copy(BitConverter.GetBytes(count), 0, segment.Array, segment.Offset, sizeof(ushort));

        return SendBufferHelper.Close(count);
    }
}

//스테미나 1 회복 =5분(300초)
public class S_LoadAccount : IPacket
{
    public S_LoadAccount()
    {
        d = new UserAccountDataNetworkMember();
    }
    public UserAccountDataNetworkMember d;

    public string ServerMessage;


    public ushort Protocol { get { return (ushort)PacketID.S_LoadAccount; } }

    public ushort Read(ArraySegment<byte> segment, ushort count = 4)
    {

        ushort ServerMessageLen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
        count += sizeof(ushort);

        this.ServerMessage = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, ServerMessageLen);
        count += ServerMessageLen;

        d = new UserAccountDataNetworkMember();
        count = d.Read(segment, count);
        Console.WriteLine("종료인덱스:" + count);
        return count;
    }

    public ArraySegment<byte> Write()
    {



        Console.WriteLine("전송 준비");
        ArraySegment<byte> segment = SendBufferHelper.Open(4096);
        ushort count = 2;


        Array.Copy(BitConverter.GetBytes(Protocol), 0, segment.Array, segment.Offset + count, sizeof(ushort));

        count += sizeof(ushort);
        ushort Messagelen = (ushort)(ushort)Encoding.Unicode.GetByteCount(this.ServerMessage);
        Array.Copy(BitConverter.GetBytes(Messagelen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
        count += sizeof(ushort);


        Array.Copy(Encoding.Unicode.GetBytes(ServerMessage), 0, segment.Array, segment.Offset + count, Messagelen);

        count += Messagelen;

        var a = d.Write(segment, count);

        segment = a.Item1;
        count = a.Item2;
        Array.Copy(BitConverter.GetBytes(count), 0, segment.Array, segment.Offset, sizeof(ushort));
        Console.WriteLine($"작성 패킷 id{Protocol} 바이트{count}");
        return SendBufferHelper.Close(count);
    }

}

public class C_SaveAccountData : IPacket
{
    public C_SaveAccountData()
    {
        d = new UserAccountDataNetworkMember();
    }
    public UserAccountDataNetworkMember d;

    public ushort Protocol { get { return (ushort)PacketID.C_SaveUserAccountData; } }

    public ushort Read(ArraySegment<byte> segment, ushort count = 4)
    {
        d.Read(segment, count);
        return count;
    }

    public ArraySegment<byte> Write()
    {

        Console.WriteLine("전송 준비");
        ArraySegment<byte> segment = SendBufferHelper.Open(4096);
        ushort count = 2;


        Array.Copy(BitConverter.GetBytes(Protocol), 0, segment.Array, segment.Offset + count, sizeof(ushort));
        count += sizeof(ushort);

        var a = d.Write(segment, count);
        segment = a.Item1;
        count = a.Item2;
        Console.WriteLine($"작성 패킷 id{Protocol} 바이트{count} ");
        Array.Copy(BitConverter.GetBytes(count), 0, segment.Array, segment.Offset, sizeof(ushort));
        return SendBufferHelper.Close(count);
    }

}

public class C_CreateAccountData : IPacket
{

    public string name;

    public ushort Protocol { get { return (ushort)PacketID.C_CreateAccount; } }

    public ushort Read(ArraySegment<byte> segment, ushort count = 4)
    {
        ushort nameLen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
        count += sizeof(ushort);
        this.name = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, nameLen);
        count += nameLen;

        return 0;
    }

    public ArraySegment<byte> Write()
    {
        ArraySegment<byte> segment = SendBufferHelper.Open(4096);
        ushort count = 2;
        Array.Copy(BitConverter.GetBytes(Protocol), 0, segment.Array, segment.Offset + count, sizeof(ushort));
        count += sizeof(ushort);
        ushort nameLen = (ushort)Encoding.Unicode.GetByteCount(this.name);
        Array.Copy(BitConverter.GetBytes(nameLen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
        count += sizeof(ushort);
        Array.Copy(Encoding.Unicode.GetBytes(name), 0, segment.Array, segment.Offset + count, nameLen);
        count += nameLen;
        Array.Copy(BitConverter.GetBytes(count), 0, segment.Array, segment.Offset, sizeof(ushort));
        return SendBufferHelper.Close(count);
    }
}

