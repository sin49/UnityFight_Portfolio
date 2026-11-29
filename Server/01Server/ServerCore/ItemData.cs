// 아이템 데이터: Item(보유 수량), ItemData(정의)
// 2026-11-29: 기능별로 파일을 나눔. 코드 내용은 그대로 옮김
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ServerCore
{
    [Serializable]
    public class Item
    {
        public string Itemid;
        public ItemData data { get; set; }
        public int Amount;
        public virtual ushort Read(ArraySegment<byte> segment, ushort count)
        {
            ushort IDLen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
            count += sizeof(ushort);
            this.Itemid = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, IDLen);
            count += IDLen;

            Amount = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
            count += sizeof(ushort);

            return count;
        }

        public virtual Tuple<ArraySegment<byte>, ushort> Write(ArraySegment<byte> segment, ushort count)
        {

            ushort IDLen = (ushort)Encoding.Unicode.GetByteCount(this.Itemid);
            Array.Copy(BitConverter.GetBytes(IDLen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
            count += sizeof(ushort);
            Array.Copy(Encoding.Unicode.GetBytes(this.Itemid), 0, segment.Array, segment.Offset + count, IDLen);
            count += IDLen;
            Array.Copy(BitConverter.GetBytes(this.Amount), 0, segment.Array, segment.Offset + count, sizeof(ushort));
            count += sizeof(ushort);

            return new Tuple<ArraySegment<byte>, ushort>(segment, count);

        }
    }
    [Serializable]
    public class ItemData
    {
        public string id;
        public string Name;
        public string desc;
        public Tuple<ArraySegment<byte>, ushort> Write(ArraySegment<byte> segment, ushort count)
        {

            ushort UIDLen = (ushort)Encoding.Unicode.GetByteCount(this.id);
            Array.Copy(BitConverter.GetBytes(UIDLen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
            count += sizeof(ushort);

            Array.Copy(Encoding.Unicode.GetBytes(this.id), 0, segment.Array, segment.Offset + count, UIDLen);
            count += UIDLen;
            ushort nameLen = (ushort)Encoding.Unicode.GetByteCount(this.Name);
            Array.Copy(BitConverter.GetBytes(nameLen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
            count += sizeof(ushort);
            Array.Copy(Encoding.Unicode.GetBytes(this.Name), 0, segment.Array, segment.Offset + count, nameLen);
            count += nameLen;

            ushort descLen = (ushort)Encoding.Unicode.GetByteCount(this.desc);
            Array.Copy(BitConverter.GetBytes(descLen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
            count += sizeof(ushort);
            Array.Copy(Encoding.Unicode.GetBytes(this.desc), 0, segment.Array, segment.Offset + count, descLen);
            count += descLen;

            return new Tuple<ArraySegment<byte>, ushort>(segment, count);

        }

        public ushort Read(ArraySegment<byte> segment, ushort count = 2)
        {
            ushort IDLen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
            count += sizeof(ushort);
            this.id = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, IDLen);
            count += IDLen;

            ushort nameLen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
            count += sizeof(ushort);
            this.Name = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, nameLen);
            count += nameLen;

            ushort descLen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
            count += sizeof(ushort);
            this.desc = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, descLen);
            count += descLen;

            return count;
        }

    }
}
