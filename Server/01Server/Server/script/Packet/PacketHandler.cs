// 패킷 처리. 버전 확인은 이 파일, 계정은 PacketHandler.Account.cs, 상점은 PacketHandler.Shop.cs, PvP는 PvpPacketHandler.cs
using System;
using System.Collections.Generic;

using ServerCore;
using Newtonsoft.Json;

using System.IO;

using MySqlConnector;
using System.Data;

using Server.script;

partial class PacketHandler
    {

    #region handler

    public static void C_ApplicationVersionCheckHandler(PacketSession session, IPacket packet)
    {
        C_ApplicationVersionCheck d = packet as C_ApplicationVersionCheck;

        string directory = Directory.GetCurrentDirectory();
        int n = directory.IndexOf("\\Server\\");
        directory = directory.Substring(0, n);
        string s = File.ReadAllText(directory + "\\ApplicationVersion.txt");
        s = s.Replace("\n", "");
        string s2 = File.ReadAllText(directory + "\\ApplicationDownLoadURL.txt");
        s2 = s2.Replace("\n", "");
        int startindex1 = 0;
        int startindex2 = 0;
        int Downloadstartindex1 = 0;
        int Downloadstartindex2 = 0;
        int FIleByte = 0;
        int index1 = s.IndexOf(":", startindex1)+1;
        startindex2 = index1 + 1;
        int index2 = s.IndexOf("-", startindex2);
        string tmp;
        tmp = s.Substring(index1, index2 - index1);
        startindex1 = index1 + 1;

        int douwnloadindex1 = s2.IndexOf(":", Downloadstartindex1)+1;
        Downloadstartindex2 = Downloadstartindex1 + 1;
        int downloadindex2 = s2.IndexOf("DownLoadurl-", Downloadstartindex2);
 
        string tmp2;
        Downloadstartindex1 = douwnloadindex1 + 1;

        S_DownLoadPacket pkt = new S_DownLoadPacket();
        pkt.URL = new List<string>();
        pkt.FileName = new List<string>();
        for (int i = 0; i < d.BundleVersionList.Count; i++)
        {
           index1 = s.IndexOf(":", startindex1)+1;
            startindex2 = index1 + 1;
           index2 = s.IndexOf("-", startindex2);
           
            if (index2 != -1) {
                tmp = s.Substring(index1 , index2 - index1);
            }
            else
            {
                tmp = s.Substring(index1 );
            }

                douwnloadindex1 = s2.IndexOf(":", Downloadstartindex1)+1;
                Downloadstartindex2 = douwnloadindex1 + 1;
               downloadindex2 = s2.IndexOf("[byte", Downloadstartindex2);
              int  downloadindex3 = s2.IndexOf("DownLoadurl-", Downloadstartindex1);
            Downloadstartindex1 = douwnloadindex1 + 1;
            string tmp3;
           
        FIleByte+= int.Parse(  s2.Substring(downloadindex2 + "[byte".Length,
              s2.IndexOf("KB]", downloadindex2) - downloadindex2 - "[byte".Length));
            tmp3 = s2.Substring(downloadindex3 + "DownLoadurl-".Length, douwnloadindex1 - downloadindex3  - "DownLoadurl-".Length-1);
            
            if (tmp != d.BundleVersionList[i])
            {
                
                if (downloadindex2 != -1)
                {

                    tmp2 = s2.Substring(douwnloadindex1 , downloadindex2 - douwnloadindex1);
                }
                else
                {
                    tmp2 = s2.Substring(douwnloadindex1 );
                }

                pkt.FileName.Add(tmp3);
                pkt.URL.Add(tmp2);
             
            }

            pkt.FileByte = FIleByte;

        }
        if (pkt.URL.Count != 0)
        {
            pkt.message = "Asset Download Need";
            session.Send(pkt.Write());
        }
        else
        {

            S_Message pkt2 = new S_Message();
            pkt2.message = "Application Version Check Complete";
            session.Send(pkt2.Write());
        }
    }
   public static int testcounter;
    #endregion

}
