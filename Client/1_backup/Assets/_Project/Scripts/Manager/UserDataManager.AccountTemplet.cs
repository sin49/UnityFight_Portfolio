// 계정 템플릿(AccountTemplet.json)과 계정 파일: 읽기·만들기·갱신, 서버 사본 동기화
// 2026-11-30: UserDataManager를 하는 일별로 파일을 나눔 (partial). 코드 내용은 그대로 옮김
using System;
using System.Security.Cryptography;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;

using UnityEngine;

namespace DataExecute
{
    public partial class UserDataManager
    {
        #region accountDataCreate
        public UserAccountDataNetworkMember GetUserAccountTemplet()
        {
            string filepath = DB_Directory+"\\AccountTemplet.json";
            
            if (!new FileInfo(filepath).Exists)
            {
                DevLog.Log("생성");
                CreateUserAccountTemplet(filepath);
            }
          
            return JsonToObject<UserAccountDataNetworkMember>(ReadFile(filepath));
        }
        public UserAccountDataNetworkMember GetUserAccountTemplet(string version)
        {
            string filepath = DB_Directory + "\\AccountTemplet.json";

            if (!new FileInfo(filepath).Exists)
            {
                DevLog.Log("생성");
                CreateUserAccountTemplet(filepath, version);
            }
            var a= JsonToObject<UserAccountDataNetworkMember>(ReadFile(filepath));
          
            return a;
        }
        public void CreateUserAccountTemplet(string filepath)
        {

            UserAccountDataNetworkMember d = new UserAccountDataNetworkMember()
            {
                _uid = "randomstring 10-12",
                username = "",
                _accountlv = 1,
                _MaxStamina = 30,
                _Stamina = 30,
                _Max_Exp = 100,
                _Exp = 0
                ,
                LastestConnect = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
            };
         
            createFile(filepath, DataTojson(d));
        }
   
        public void CreateUserAccountTemplet(string filepath,string version)
        {

            UserAccountDataNetworkMember d = new UserAccountDataNetworkMember()
            {
                _uid = "randomstring 10-12",
                username = "",
                _accountlv = 1,
                _MaxStamina = 30,
                _Stamina = 30,
                _Max_Exp = 100,
                _Exp = 0
                ,
             
                LastestConnect = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")

            };
            createFile(filepath, DataTojson(d));
        }

        public void UpdateUserAccountTemplet(PlayerData Cdata, string version)
        {
            string filepath = DB_Directory + "\\AccountTemplet.json";
            UserAccountDataNetworkMember d = GetUserAccountTemplet();
            if (d.Characterlist == null)
                d.Characterlist = new System.Collections.Generic.List<PlayerData>();
            int ci = d.Characterlist.FindIndex(x => x.id == Cdata.id);   // Contains는 참조 비교라 누를 때마다 중복 추가됐음
            if (ci >= 0) d.Characterlist[ci] = Cdata;
            else d.Characterlist.Add(Cdata);

            createFile(filepath, DataTojson(d));
            SyncServerTemplet(d);
        }

        // 서버는 새 계정을 만들 때 자기 사본(Server/01Server/DBprototype/DataTemplet/AccountTemplet.json)을 읽음.
        // 에디터에서 캐릭터·스테이지를 추가하면 그 두 목록만 서버 사본에 옮김.
        // uid·이름·스태미나 같은 계정 기본값은 서버 사본 것을 유지 (클라 템플릿은 싱글 모드용 값이 들어 있음).
        void SyncServerTemplet(UserAccountDataNetworkMember clientTemplet)
        {
            string serverPath = Path.GetFullPath(Path.Combine(Directory.GetCurrentDirectory(),
                "..", "..", "Server", "01Server", "DBprototype", "DataTemplet", "AccountTemplet.json"));
            if (!File.Exists(serverPath))
            {
                Debug.LogWarning("서버 계정 템플릿을 찾지 못해 동기화하지 않음: " + serverPath);
                return;
            }
            var server = JsonToObject<UserAccountDataNetworkMember>(ReadFile(serverPath));
            server.Characterlist = clientTemplet.Characterlist;
            server.Stagelist = clientTemplet.Stagelist;
            createFile(serverPath, DataTojson(server));
            DevLog.Log("서버 계정 템플릿 동기화: " + serverPath);
        }
        public void UpdateUserAccountTemplet( StageData Sdata, string version)
        {
            string filepath = DB_Directory + "\\AccountTemplet.json";
            UserAccountDataNetworkMember d = GetUserAccountTemplet(version);
            if (d.Stagelist == null)
                d.Stagelist = new System.Collections.Generic.List<StageData>();
            if (!d.Stagelist.Exists(x => x.ID == Sdata.ID))   // Contains는 참조 비교라 중복 추가됐음
                d.Stagelist.Add(Sdata);

            createFile(filepath, DataTojson(d));
            SyncServerTemplet(d);
        }
       
        public UserAccountDataNetworkMember GetAccount()
        {
            
            string filepath = Streaming_Directory + "\\User.json";
           
            try
            {
                return JsonToObject<UserAccountDataNetworkMember>(ReadFile(filepath));
            }
            catch
            {
                return null;
            }

        }
        public void createAccount(UserAccountDataNetworkMember data,string directory,string name)
        {
            string s = ObjectTojson(data);
            string filepath = directory + $"\\{name}.json";
            createFile(filepath, s);
        }
        public void createAccount(UserAccountData data)
        {
            string s = ObjectTojson(data);
            string filepath = Streaming_Directory + "\\User.json";
            createFile(filepath, s);
        }

        //            //if (d.Value.name!=)
               
        #endregion
    }
}
