// 캐릭터 데이터: CharacterData(공통), PlayerData(보유 캐릭터) + 패킷 직렬화
// 2026-11-29: 기능별로 파일을 나눔. 코드 내용은 그대로 옮김
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

[Serializable]
public class CharacterData
{
    public string id;
    string _name;
    public string Name { get {
            if (_name == null)
            {
                return _name=LoadManager.instance.ReturnChrDataName(this);
            }
            else
                return _name;
        } set { 
        Name = value;
        } }
    public int LV;
    public int Grade;
    public Sprite charactersprite;
  
    public virtual void setData(CharacterInformation info)
    {
        id = CharacterContentMapping.Canonicalize(info.id);
        Name = info.name;
        LV = 1;
    }
    public virtual Tuple<ArraySegment<byte>, ushort> Write(ArraySegment<byte> segment, ushort count)
    {

        this.id = CharacterContentMapping.Canonicalize(this.id);
        ushort UIDLen = (ushort)Encoding.Unicode.GetByteCount(this.id);
        Array.Copy(BitConverter.GetBytes(UIDLen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
        count += sizeof(ushort);
        Console.WriteLine($" IDLen{UIDLen} ID{id}");
        Array.Copy(Encoding.Unicode.GetBytes(this.id), 0, segment.Array, segment.Offset + count, UIDLen);
        count += UIDLen;
        //ushort nameLen = (ushort)Encoding.Unicode.GetByteCount(this.Name);
        //Array.Copy(BitConverter.GetBytes(nameLen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
        //count += sizeof(ushort);
        //Array.Copy(Encoding.Unicode.GetBytes(this.Name), 0, segment.Array, segment.Offset + count, nameLen);
        //count += nameLen;

        Array.Copy(BitConverter.GetBytes(this.LV), 0, segment.Array, segment.Offset + count, sizeof(int));
        count += sizeof(int);

        Array.Copy(BitConverter.GetBytes(this.Grade), 0, segment.Array, segment.Offset + count, sizeof(int));
        count += sizeof(int);

        return new Tuple<ArraySegment<byte>, ushort>(segment, count);

    }

    public virtual ushort Read(ArraySegment<byte> segment, ushort count)
    {

        ushort IDLen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
        count += sizeof(ushort);

        this.id = CharacterContentMapping.Canonicalize(Encoding.Unicode.GetString(segment.Array, segment.Offset + count, IDLen));
        count += IDLen;

        //ushort nameLen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
        //count += sizeof(ushort);

        //this.Name = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, nameLen);
        //count += nameLen;

        this.LV = BitConverter.ToInt32(segment.Array, segment.Offset + count);
        count += sizeof(int);

        this.Grade = BitConverter.ToInt32(segment.Array, segment.Offset + count);
        count += sizeof(int);

        return count;
    }

}
[Serializable]
public class PlayerData : CharacterData
{
    public PlayerData()
    {
        if (skillLV != null)
        {
            for (int n = 0; n < skillLV.Length; n++)
            {
                if (skillLV[n] == 0)
                    skillLV[n] = 1;
            }
        }
        if (SpecialLV == 0)
            SpecialLV = 1;
    }
    public int EXP;

    public int[] skillLV;
    public int SpecialLV;
    public void getEXP(int n)
    {
        EXP += n;
        while (EXP >= getmaxexp(LV))
        {
            EXP -= getmaxexp(LV);
            LV++;

        }
    }
    public int getmaxexp(int lv)
    {
        int exp = 100;
        for (int n = 0; n < lv; n++)
        {
            if (exp > 5000)
                break;
            else
                exp += exp / 5;
        }

        return exp;
    }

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
