// 캐릭터 데이터: CharacterData(공통), PlayerData(보유 캐릭터)
// 2026-11-29: 기능별로 파일을 나눔. 코드 내용은 그대로 옮김
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ServerCore
{
        [Serializable]
    public class CharacterData
    {
        public string id;
        public string Name;
        public int LV;
        public int Grade;
        public virtual Tuple<ArraySegment<byte>, ushort> Write(ArraySegment<byte> segment, ushort count)
        {

            ushort UIDLen = (ushort)Encoding.Unicode.GetByteCount(this.id);
            Array.Copy(BitConverter.GetBytes(UIDLen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
            count += sizeof(ushort);

            Array.Copy(Encoding.Unicode.GetBytes(this.id), 0, segment.Array, segment.Offset + count, UIDLen);
            count += UIDLen;
         
            Array.Copy(BitConverter.GetBytes(this.LV), 0, segment.Array, segment.Offset + count, sizeof(int));
            count += sizeof(int);

            Array.Copy(BitConverter.GetBytes(this.Grade), 0, segment.Array, segment.Offset + count, sizeof(int));
            count += sizeof(int);

            return new Tuple<ArraySegment<byte>, ushort>(segment, count);

        }

        public virtual ushort Read(ArraySegment<byte> segment, ushort count = 2)
        {
            ushort IDLen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
            count += sizeof(ushort);
          
            this.id = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, IDLen);
            count += IDLen;

            this.LV = BitConverter.ToInt32(segment.Array, segment.Offset + count);
            count += sizeof(int);

            this.Grade = BitConverter.ToInt32(segment.Array, segment.Offset + count);
            count += sizeof(int);

            return count;
        }

    }
    [Serializable]
    public class PlayerData:CharacterData
    {

        public int EXP;

        public int[] skillLV;
        public int SpecialLV;

        public bool characterlock;
        public override ushort Read(ArraySegment<byte> segment, ushort count = 2)
        {
            count = base.Read(segment, count);

            this.EXP = BitConverter.ToInt32(segment.Array, segment.Offset + count);
            count += sizeof(int);

            ushort SkillListLen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
            count += sizeof(ushort);

            skillLV = new int[SkillListLen];

            for (int n = 0; n < SkillListLen; n++)
            {
                int tmp = BitConverter.ToInt32(segment.Array, segment.Offset + count);
                skillLV[n] = tmp;
                count += sizeof(int);
            }

            this.SpecialLV = BitConverter.ToInt32(segment.Array, segment.Offset + count);
            count += sizeof(int);

            this.characterlock = BitConverter.ToBoolean(segment.Array, segment.Offset + count);
            count += sizeof(bool);

            return count;
        }
        public override Tuple<ArraySegment<byte>, ushort> Write(ArraySegment<byte> segment, ushort count)
        {
            Tuple<ArraySegment<byte>, ushort> tuple = base.Write(segment, count);
            segment = tuple.Item1;
            count = tuple.Item2;

            Array.Copy(BitConverter.GetBytes(EXP), 0, segment.Array, segment.Offset + count, sizeof(int));
            count += sizeof(int);

            ushort SkillLVLen = (ushort)skillLV.Length;
            Array.Copy(BitConverter.GetBytes(SkillLVLen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
            count += sizeof(ushort);
            for (int n = 0; n < skillLV.Length; n++)
            {
                Array.Copy(BitConverter.GetBytes(this.skillLV[n]), 0, segment.Array, segment.Offset + count, sizeof(int));
                count += sizeof(int);

            }
            Array.Copy(BitConverter.GetBytes(SpecialLV), 0, segment.Array, segment.Offset + count, sizeof(int));
            count += sizeof(int);
            Array.Copy(BitConverter.GetBytes(characterlock), 0, segment.Array, segment.Offset + count, sizeof(bool));
            count += sizeof(bool);

            return new Tuple<ArraySegment<byte>, ushort>(segment, count);
        }
    }
}
