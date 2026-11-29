// 버전 확인·리소스 다운로드 (구 AssetBundle 배포 흐름)
// (client) 2026-11-29: 01Packet.cs 한 파일에 있던 패킷을 기능별로 나눔. 코드 내용은 그대로 옮김
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ServerCore;

public class C_ApplicationVersionCheck : IPacket
{
    public string Version;

    public List<string> BundleVersionList;


    public ushort Protocol { get { return (ushort)PacketID.C_ApplicationVersionCheck; } }

    public ushort Read(ArraySegment<byte> segment, ushort count = 4)
    {
        ushort VersionLen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
        count += sizeof(ushort);
        this.Version = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, VersionLen);
        count += VersionLen;
        ushort bundleversioncount = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
        count += sizeof(ushort);
        BundleVersionList = new List<string>();
        for (int n = 0; n < bundleversioncount; n++)
        {
            ushort BundleVerLen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
            count += sizeof(ushort);

            string BundleVer = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, BundleVerLen);
            count += BundleVerLen;

            BundleVersionList.Add(BundleVer);
        }



        return count;
    }

    public ArraySegment<byte> Write()
    {
        ArraySegment<byte> segment = SendBufferHelper.Open(4096);
        ushort count = 2;
        Array.Copy(BitConverter.GetBytes(Protocol), 0, segment.Array, segment.Offset + count, sizeof(ushort));
        count += sizeof(ushort);


        ushort VersionLen = (ushort)Encoding.Unicode.GetByteCount(this.Version);
        Array.Copy(BitConverter.GetBytes(VersionLen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
        count += sizeof(ushort);
        Array.Copy(Encoding.Unicode.GetBytes(Version), 0, segment.Array, segment.Offset + count, VersionLen);
        count += VersionLen;

        Array.Copy(BitConverter.GetBytes(BundleVersionList.Count), 0, segment.Array, segment.Offset + count, sizeof(ushort));
        count += sizeof(ushort);
        for (int n = 0; n < BundleVersionList.Count; n++)
        {

            ushort BundleVerLen = (ushort)Encoding.Unicode.GetByteCount(this.BundleVersionList[n]);
            Array.Copy(BitConverter.GetBytes(BundleVerLen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
            count += sizeof(ushort);
            Array.Copy(Encoding.Unicode.GetBytes(BundleVersionList[n]), 0, segment.Array, segment.Offset + count, BundleVerLen);
            count += BundleVerLen;
        }
        Array.Copy(BitConverter.GetBytes(count), 0, segment.Array, segment.Offset, sizeof(ushort));

        return SendBufferHelper.Close(count);
    }

}

public class S_DownLoadPacket : IPacket
{

    public string[] URL;
    public string[] FileName;
    public int FileByte;
    public string message;
    public ushort Protocol { get { return (ushort)PacketID.S_DownLoadPacket; } }

    public ushort Read(ArraySegment<byte> segment, ushort count = 4)
    {

        ushort URLCount = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
        count += sizeof(ushort);
        ushort URLlen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
        count += sizeof(ushort);
        URL =new string[URLlen];
        FileName = new string[URLlen];

        for (int n = 0; n < URLCount; n++)
        {
            
            URL[n] = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, URLlen);
            count += URLlen;

            ushort FileNamelen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
            count += sizeof(ushort);
            FileName[n] = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, FileNamelen);
            count += FileNamelen;


        }
        FileByte = BitConverter.ToInt32(segment.Array, segment.Offset + count);
        count += sizeof(int);

        ushort messagelen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
        count += sizeof(ushort);
        message = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, messagelen);
        count += messagelen;

        return count;
    }

    public ArraySegment<byte> Write()
    {

        Console.WriteLine("전송 준비");
        ArraySegment<byte> segment = SendBufferHelper.Open(4096);
        ushort count = 2;


        Array.Copy(BitConverter.GetBytes(Protocol), 0, segment.Array, segment.Offset + count, sizeof(ushort));
        count += sizeof(ushort);

        Array.Copy(BitConverter.GetBytes(URL.Length), 0, segment.Array, segment.Offset + count, sizeof(ushort));
        count += sizeof(ushort);
        for (int n = 0; n < URL.Length; n++)
        {
            ushort URLlen = (ushort)Encoding.Unicode.GetByteCount(this.URL[n]);
            Console.WriteLine("URLLen:" + URLlen + "url:" + URL);
            Array.Copy(BitConverter.GetBytes(URLlen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
            count += sizeof(ushort);
            Array.Copy(Encoding.Unicode.GetBytes(URL[n]), 0, segment.Array, segment.Offset + count, URLlen);
            count += URLlen;

            ushort FileNamelen = (ushort)Encoding.Unicode.GetByteCount(this.FileName[n]);
            Array.Copy(BitConverter.GetBytes(FileNamelen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
            count += sizeof(ushort);
            Array.Copy(Encoding.Unicode.GetBytes(FileName[n]), 0, segment.Array, segment.Offset + count, FileNamelen);
            count += FileNamelen;

        }
        Array.Copy(BitConverter.GetBytes(FileByte), 0, segment.Array, segment.Offset + count, sizeof(int));
        count += sizeof(int);

        ushort messagelen = (ushort)Encoding.Unicode.GetByteCount(this.message);
        Array.Copy(BitConverter.GetBytes(messagelen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
        count += sizeof(ushort);
        Array.Copy(Encoding.Unicode.GetBytes(message), 0, segment.Array, segment.Offset + count, messagelen);
        count += messagelen;

        Array.Copy(BitConverter.GetBytes(count), 0, segment.Array, segment.Offset, sizeof(ushort));

        return SendBufferHelper.Close(count);
    }

}

public class S_ApplicationDownLoadPacket : IPacket
{
    public string ApplicationDownLoadLink;
    public string message;
    public ushort Protocol { get { return (ushort)PacketID.S_ApplicationDownLoadPacket; } }

    public ushort Read(ArraySegment<byte> segment, ushort count = 4)
    {

        ushort URLCount = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
        count += sizeof(ushort);



        ushort ApplicationDownLoadLinklen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
        count += sizeof(ushort);
        ApplicationDownLoadLink = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, ApplicationDownLoadLinklen);
        count += ApplicationDownLoadLinklen;

        ushort messagelen = BitConverter.ToUInt16(segment.Array, segment.Offset + count);
        count += sizeof(ushort);
        message = Encoding.Unicode.GetString(segment.Array, segment.Offset + count, messagelen);
        count += messagelen;

        return count;
    }

    public ArraySegment<byte> Write()
    {

        Console.WriteLine("전송 준비");
        ArraySegment<byte> segment = SendBufferHelper.Open(4096);
        ushort count = 2;


        Array.Copy(BitConverter.GetBytes(Protocol), 0, segment.Array, segment.Offset + count, sizeof(ushort));
        count += sizeof(ushort);


        ushort ApplicationDownLoadLinklen = (ushort)Encoding.Unicode.GetByteCount(this.ApplicationDownLoadLink);
        Array.Copy(BitConverter.GetBytes(ApplicationDownLoadLinklen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
        count += sizeof(ushort);
        Array.Copy(Encoding.Unicode.GetBytes(ApplicationDownLoadLink), 0, segment.Array, segment.Offset + count, ApplicationDownLoadLinklen);
        count += ApplicationDownLoadLinklen;



        ushort messagelen = (ushort)Encoding.Unicode.GetByteCount(this.message);
        Array.Copy(BitConverter.GetBytes(messagelen), 0, segment.Array, segment.Offset + count, sizeof(ushort));
        count += sizeof(ushort);
        Array.Copy(Encoding.Unicode.GetBytes(message), 0, segment.Array, segment.Offset + count, messagelen);
        count += messagelen;
        Array.Copy(BitConverter.GetBytes(count), 0, segment.Array, segment.Offset, sizeof(ushort));
        return SendBufferHelper.Close(count);
    }
}

