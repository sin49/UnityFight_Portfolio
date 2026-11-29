// 스테이지 진행 데이터: StageData, StageMission
// 2026-11-29: 기능별로 파일을 나눔. 코드 내용은 그대로 옮김
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ServerCore
{
    [Serializable]
    public class StageData
    {
        public string ID;
        public string name;
        public List<StageMission> stagemission = new List<StageMission>();
        public bool stagelock;
        public ushort Read(ArraySegment<byte> segment, ushort count = 0)
        {
            ushort IDLen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
            count += sizeof(ushort);
            this.ID = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, IDLen);
            count += IDLen;

            ushort namelen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
            count += sizeof(ushort);
            this.name = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, namelen);
            count += namelen;

            ushort stagemissionLen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
            count += sizeof(ushort);

            for (int n = 0; n < stagemissionLen; n++)
            {
                StageMission a = new StageMission();
                count = a.Read(segment,count);
                stagemission.Add(a);
            }
            this.stagelock = BitConverter.ToBoolean(segment.Array, segment.Offset + count);
            count += sizeof(bool);

            return count;
        }

        public Tuple<ArraySegment<byte>, ushort> Write(ArraySegment<byte> segment, ushort count)
        {

            ushort UIDLen = (ushort)Encoding.Unicode.GetByteCount(this.ID);
            Array.Copy(BitConverter.GetBytes(UIDLen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
            count += sizeof(ushort);
            Array.Copy(Encoding.Unicode.GetBytes(this.ID), 0, segment.Array, segment.Offset + count, UIDLen);
            count += UIDLen;

            ushort nameLen = (ushort)Encoding.Unicode.GetByteCount(this.name);
            Array.Copy(BitConverter.GetBytes(nameLen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
            count += sizeof(ushort);
            Array.Copy(Encoding.Unicode.GetBytes(this.name), 0, segment.Array, segment.Offset + count, nameLen);
            count += nameLen;

            ushort stagemissionLen = (ushort)stagemission.Count;
            Array.Copy(BitConverter.GetBytes(stagemissionLen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
            count += sizeof(ushort);
            for (int n = 0; n < stagemission.Count; n++)
            {
                var a = stagemission[n].Write(segment, count);
                segment = a.Item1;
                count = a.Item2;

            }

            Array.Copy(BitConverter.GetBytes(stagelock), 0, segment.Array, segment.Offset + count, sizeof(bool));
            count += sizeof(bool);

            return new Tuple<ArraySegment<byte>, ushort>(segment, count);

        }
    }
    [Serializable]
    public class StageMission
    {
        public bool Clear = false;
        public int mission;
        public Tuple<ArraySegment<byte>, ushort> Write(ArraySegment<byte> segment, ushort count)
        {

            Array.Copy(BitConverter.GetBytes(this.Clear), 0, segment.Array, segment.Offset + count, sizeof(bool));
            count += sizeof(bool);
            Array.Copy(BitConverter.GetBytes(this.mission), 0, segment.Array, segment.Offset + count, sizeof(int));
            count += sizeof(int);
            return new Tuple<ArraySegment<byte>, ushort>(segment, count);
        }
        public virtual ushort Read(ArraySegment<byte> segment, ushort count = 2)
        {
            Clear = BitConverter.ToBoolean(segment.Array, segment.Offset + count);
            count += sizeof(bool);
            mission = BitConverter.ToInt32(segment.Array, segment.Offset + count);   // 쓰기(int, 4바이트)·클라이언트 읽기와 같은 폭
            count += sizeof(int);
            return count;
        }
}
}
