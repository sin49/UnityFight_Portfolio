// 계정: 생성(C_CreateAccount), 접속(C_ConnectRequest), 저장(C_SaveUserAccountData)
// 2026-11-30: 패킷 처리를 기능별 파일로 나눔 (partial). 코드 내용은 그대로 옮김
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
    public static void C_CreateAccountHandler(PacketSession session, IPacket packet)
    {
        C_CreateAccountData d= packet as C_CreateAccountData;
        var a = LocalTask. LoadAccountTemplet();
        a.username = d.name;
        a.LastestConnect= DateTime.Now.ToString("yyyyMMddHHmmss");
    
        if (ServerSetting.Instance.DBSaveSetting==DBsavesetting.Directory)
        {
            a._uid = LocalTask.createuid();

         LocalTask.   saveaccount(a);
            Console.WriteLine($"Name:{a.username} UID:{a._uid}의 계정이 생성되었습니다");

            S_LoadAccount s = new S_LoadAccount();
            s.d = a;
            s.ServerMessage = "account create Complete";
            session.Send(s.Write());
        }
        else if(ServerSetting.Instance.DBSaveSetting == DBsavesetting.Mysql)
        {

            a =  SqlTask.insertDBsql(ServerSetting.Instance.sqlSetting.conn, a);
            testcounter++;
            Console.WriteLine($"Name:{a.username} UID:{a._uid}의 계정이 생성되었습니다 오늘 생성된 계정 수:{testcounter}");
            S_LoadAccount s = new S_LoadAccount();
            s.d = a;
            s.ServerMessage = "account create Complete";
            session.Send(s.Write());
        }

    }
    public static void C_ConnectRequestHandler(PacketSession session, IPacket packet)
    {
        C_ConnectRequest pkt = packet as C_ConnectRequest;
        ClientSession clientSession = session as ClientSession;

        Console.WriteLine($"UID{pkt.UID}의 연결 요청...");
        UserAccountData a = null;
        if (ServerSetting.Instance.DBSaveSetting == DBsavesetting.Directory)
        {
            a = LocalTask.LoadAccount(pkt.UID);

            //탐색 실패시 클라이언트로 부터 오류를 보낸다
            if (a == null)
            {
                Console.WriteLine($"[위험]{pkt.UID} 탐색 실패 DB나 클라이언트의 손상이 우려됩니다.");
                S_ErrorPacket Connecterror = new S_ErrorPacket();
                Connecterror.Error = "계정을 찿을 수 없습니다. 캐시 손상의 우려가 있습니다."
                    ;
                clientSession.Send(Connecterror.Write());
                return;
            }
            else
            {
                Console.WriteLine($"UID{pkt.UID}불려오기 성공...");
                S_LoadAccount AccountData = new S_LoadAccount();
                AccountData.d = a;
                AccountData.ServerMessage = "account Load Complete";
                clientSession.Send(AccountData.Write());

            }
        }else if (ServerSetting.Instance.DBSaveSetting == DBsavesetting.Mysql)
        {
            a= SqlTask.LoadDBsql(pkt.UID, ServerSetting.Instance.sqlSetting.conn);
            if (a == null)
            {
                Console.WriteLine($"[위험]{pkt.UID} 탐색 실패 DB나 클라이언트의 손상이 우려됩니다.");
                S_ErrorPacket Connecterror = new S_ErrorPacket();
                Connecterror.Error = "계정을 찿을 수 없습니다."
                    ;
                clientSession.Send(Connecterror.Write());
                return;
            }
            else
            {
                Console.WriteLine($"UID{pkt.UID}불려오기 성공...");
                S_LoadAccount AccountData = new S_LoadAccount();
                AccountData.d = a;
                AccountData.ServerMessage = "account Load Complete";
                clientSession.Send(AccountData.Write());

            }
        }
        
    }
    public static void C_SaveAccountDataPacket(PacketSession session, IPacket packet)
    {
        C_SaveAccountData pkt = packet as C_SaveAccountData;
        if (ServerSetting.Instance.DBSaveSetting == DBsavesetting.Directory)
        {
           LocalTask. saveaccount(pkt.d);
          
            //save 완료를 알리는 string만 보내는 패킷 생성 후 보내기

            S_Message s = new S_Message();

            s.message = "account Save Complete";
            session.Send(s.Write());
        }
        else if(ServerSetting.Instance.DBSaveSetting == DBsavesetting.Mysql)
        {
            SqlTask.UpdateDBUID2(pkt.d, ServerSetting.Instance.sqlSetting.conn);
          
            //save 완료를 알리는 string만 보내는 패킷 생성 후 보내기

            S_Message s = new S_Message();

            s.message = "account Save Complete";
            session.Send(s.Write());
        }

    }
}
