// 아이템 데이터: ItemData(정의), item(보유 수량) + 패킷 직렬화
// 2026-11-29: 기능별로 파일을 나눔. 코드 내용은 그대로 옮김
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

[Serializable]
public class ItemData
{
    public string id;
    public string Name;
    public string desc;
    public Sprite itemSprite;

}
[Serializable]
public class item
{
    public string itemid;
    public ItemData data { get; set; }
    public int Amount;
    public virtual ushort Read(ArraySegment<byte> segment, ushort count)
    {
        ushort IDLen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
        count += sizeof(ushort);
        this.itemid = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, IDLen);
        count += IDLen;

        Amount = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
        count += sizeof(ushort);

        return count;
    }

    public virtual Tuple<ArraySegment<byte>, ushort> Write(ArraySegment<byte> segment, ushort count)
    {

        ushort IDLen = (ushort)Encoding.Unicode.GetByteCount(this.itemid);
        Array.Copy(BitConverter.GetBytes(IDLen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
        count += sizeof(ushort);
        Array.Copy(Encoding.Unicode.GetBytes(this.itemid), 0, segment.Array, segment.Offset + count, IDLen);
        count += IDLen;
        Array.Copy(BitConverter.GetBytes(this.Amount), 0, segment.Array, segment.Offset + count, sizeof(ushort));
        count += sizeof(ushort);

        return new Tuple<ArraySegment<byte>, ushort>(segment, count);

    }
}
