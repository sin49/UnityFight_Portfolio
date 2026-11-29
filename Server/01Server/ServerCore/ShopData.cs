// 상점 데이터: ShopItem, 목록·캐시·DB 행, Shopid
// 2026-11-29: 기능별로 파일을 나눔. 코드 내용은 그대로 옮김
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ServerCore
{
    [Serializable]
    public class ShopItem : Item
    {

        public String NeedItemid;

        public int price;
        public override ushort Read(ArraySegment<byte> segment, ushort count)
        {
            ushort IDLen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
            count += sizeof(ushort);
            this.Itemid = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, IDLen);
            count += IDLen;

            Amount = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
            count += sizeof(ushort);

            ushort NeedItemidLen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
            count += sizeof(ushort);
            this.NeedItemid = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, NeedItemidLen);
            count += NeedItemidLen;

            price = BitConverter.ToInt32(segment.Array, segment.Offset + count);
            count += sizeof(int);

            return count;
        }
        public override Tuple<ArraySegment<byte>, ushort> Write(ArraySegment<byte> segment, ushort count)
        {
            ushort IDLen = (ushort)Encoding.Unicode.GetByteCount(this.Itemid);
            Array.Copy(BitConverter.GetBytes(IDLen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
            count += sizeof(ushort);

            Array.Copy(Encoding.Unicode.GetBytes(this.Itemid), 0, segment.Array, segment.Offset + count, IDLen);
            count += IDLen;

            Array.Copy(BitConverter.GetBytes(this.Amount), 0, segment.Array, segment.Offset + count, sizeof(ushort));
            count += sizeof(ushort);

            ushort NeedItemidLen = (ushort)Encoding.Unicode.GetByteCount(this.NeedItemid);
            Array.Copy(BitConverter.GetBytes(NeedItemidLen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
            count += sizeof(ushort);

            Array.Copy(Encoding.Unicode.GetBytes(this.NeedItemid), 0, segment.Array, segment.Offset + count, NeedItemidLen);
            count += NeedItemidLen;

            Array.Copy(BitConverter.GetBytes(this.price), 0, segment.Array, segment.Offset + count, sizeof(int));
            count += sizeof(int);

            return new Tuple<ArraySegment<byte>, ushort>(segment, count);
        }
    }
    [Serializable]
    public class ShopItemList
    {
        public List<ShopItem> List;
    }
    [Serializable]
    public class ShopItemDictionary
    {

        public string id;
        public string desc;
        public int ItemCount;

        public List<ShopItemList> ItemDictionary;

    }
    [Serializable]
    public class ShopListCache
    {
      public  int rerollCount;
        public List<ShopItem> shoplist;
    }
    [Serializable]
    public class ShopItemListforsql
    {
        public ShopItem Item;
        public SByte weight;
    }
    public enum Shopid { Daily }
}
