// 일일 상점: 목록 요청·응답, 구매 후 저장
// (client) 2026-11-29: 01Packet.cs 한 파일에 있던 패킷을 기능별로 나눔. 코드 내용은 그대로 옮김
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ServerCore;

public class C_RequestShopList : IPacket
{
    public string UID;
    public int shopid;
    public ushort Protocol { get { return (ushort)PacketID.C_RequestShopList; } }

    public ushort Read(ArraySegment<byte> segment, ushort count = 4)
    {


        ushort UIDLen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
        count += sizeof(ushort);
        this.UID = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, UIDLen);
        count += UIDLen;
        this.shopid = BitConverter.ToInt32(segment.Array, segment.Offset + count);
        count += sizeof(int);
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
        Array.Copy(BitConverter.GetBytes(shopid), 0, segment.Array, segment.Offset + count, sizeof(int));
        count += sizeof(int);
        Array.Copy(BitConverter.GetBytes(count), 0, segment.Array, segment.Offset, sizeof(ushort));
        return SendBufferHelper.Close(count);
    }
}

public class S_LoadShopList : IPacket
{
    public string message;
    public int shopid;
    public int rerollcount;
    public List<ShopItem> itemlist;
    public ushort Protocol { get { return (ushort)PacketID.S_LoadShopList; } }

    public ushort Read(ArraySegment<byte> segment, ushort count = 4)
    {
        ushort messageLen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
        count += sizeof(ushort);
        this.message = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, messageLen);
        count += messageLen;
        this.shopid = BitConverter.ToInt32(segment.Array, segment.Offset + count);
        count += sizeof(int);
        this.rerollcount = BitConverter.ToInt32(segment.Array, segment.Offset + count);
        count += sizeof(int);
        ushort itemListLen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
        count += sizeof(ushort);
        itemlist = new List<ShopItem>();
        for (int n = 0; n < itemListLen; n++)
        {
            itemlist.Add(new ShopItem());
            count = itemlist[n].Read(segment, count);
        }
        return count;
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

        Array.Copy(BitConverter.GetBytes(shopid), 0, segment.Array, segment.Offset + count, sizeof(int));
        count += sizeof(int);
        Array.Copy(BitConverter.GetBytes(rerollcount), 0, segment.Array, segment.Offset + count, sizeof(int));
        count += sizeof(int);
        Array.Copy(BitConverter.GetBytes(itemlist.Count), 0, segment.Array, segment.Offset + count, sizeof(ushort));
        count += sizeof(ushort);
        for (int n = 0; n < itemlist.Count; n++)
        {
            var a = itemlist[n].Write(segment, count);
            segment = a.Item1;
            count = a.Item2;
        }
        Array.Copy(BitConverter.GetBytes(count), 0, segment.Array, segment.Offset, sizeof(ushort));
        return SendBufferHelper.Close(count);
    }

}

public class C_SaveShopPacket : IPacket
{

    public string UID;
    public int shopid;
    public int rerollcount;
    public List<ShopItem> itemlist;
    public UserAccountDataNetworkMember account;
    public ushort Protocol { get { return (ushort)PacketID.C_SaveShop; } }

    public ushort Read(ArraySegment<byte> segment, ushort count = 4)
    {
        ushort UIDLen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
        count += sizeof(ushort);
        this.UID = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, UIDLen);
        count += UIDLen;
        this.shopid = BitConverter.ToInt32(segment.Array, segment.Offset + count);
        count += sizeof(int);
        this.rerollcount = BitConverter.ToInt32(segment.Array, segment.Offset + count);
        count += sizeof(int);
        ushort itemListLen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
        count += sizeof(ushort);
        itemlist = new List<ShopItem>();
        for (int n = 0; n < itemListLen; n++)
        {
            itemlist.Add(new ShopItem());
            count = itemlist[n].Read(segment, count);
        }
        account= new UserAccountDataNetworkMember();
       count+= account.Read(segment, count);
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
        Array.Copy(BitConverter.GetBytes(shopid), 0, segment.Array, segment.Offset + count, sizeof(int));
        count += sizeof(int);
        Array.Copy(BitConverter.GetBytes(rerollcount), 0, segment.Array, segment.Offset + count, sizeof(int));
        count += sizeof(int);
        Array.Copy(BitConverter.GetBytes(itemlist.Count), 0, segment.Array, segment.Offset + count, sizeof(ushort));
        count += sizeof(ushort);
        for (int n = 0; n < itemlist.Count; n++)
        {
            var a = itemlist[n].Write(segment, count);
            segment = a.Item1;
            count = a.Item2;
        }
        var tuple1 = account.Write(segment, count);
        segment = tuple1.Item1;
        count = tuple1.Item2;
        Array.Copy(BitConverter.GetBytes(count), 0, segment.Array, segment.Offset, sizeof(ushort));
      
        
        return SendBufferHelper.Close(count);
    }

}

