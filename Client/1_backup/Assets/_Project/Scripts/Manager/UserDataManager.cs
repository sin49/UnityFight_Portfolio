using System;
using System.Security.Cryptography;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;

using UnityEngine;

namespace DataExecute
{
    public class UserDataManager
    {

        string Streaming_Directory;
        string DB_Directory;
        public UserDataManager()
        {
            Streaming_Directory = Directory.GetCurrentDirectory() + "\\Assets" + "\\StreamingAssets";
            DB_Directory= Directory.GetCurrentDirectory() + "\\Assets\\_Project\\Data\\Json";
        }

        #region JSON
        string ObjectTojson(object obj)
        {
    
            return JsonUtility.ToJson(CharacterContentMapping.NormalizeData(obj));
        }
        // 에디터 도구가 만드는 데이터 파일(캐릭터·아이템·스테이지·상점·계정 템플릿)은 사람이 읽고 diff를 볼 수 있게 줄바꿈 포함
        string DataTojson(object obj)
        {
            return JsonUtility.ToJson(CharacterContentMapping.NormalizeData(obj), true);
        }
        T JsonToObject<T>(string jsondata)
        {
            return CharacterContentMapping.NormalizeData(JsonUtility.FromJson<T>(jsondata));
        }
        // File.*AllText: 예외가 나도 파일 핸들이 닫힘 (예전 FileStream은 Close 전에 예외가 나면 파일이 잠긴 채 남음)
        void createFile(string FilePath,string jsondata)
        {
            File.WriteAllText(FilePath, jsondata, new UTF8Encoding(false));
        }
        string ReadFile(string FilePath)
        {
            return File.ReadAllText(FilePath, Encoding.UTF8);
        }
        void DeleteFile(string FilePath)
        {
            if (File.Exists(FilePath))
                File.Delete(FilePath);
            else
                return;
        }
        #region itemCreate
        public void CreateItemData(ItemData d)
        {
            string s = DataTojson(d);
            // 스프라이트는 Addressables로 따로 불러옴. JsonUtility는 {"instanceID":…}만 남기는데 다음 실행에선 의미 없는 값이라 파일에서 뺌
            s = System.Text.RegularExpressions.Regex.Replace(s, @",\s*""itemSprite""\s*:\s*\{[^{}]*\}", "");
            string filepath = DB_Directory + "\\item\\" + d.id + ".json";
            if (!Directory.Exists(DB_Directory + "\\item"))
            {
                Directory.CreateDirectory(DB_Directory + "\\item");
            }
            createFile(filepath, s);
        }
        public ItemData LoadItemData(string id)
        {
            try
            {
                string filepath = DB_Directory + "\\item\\" + id + ".json";
                return JsonToObject<ItemData>(ReadFile(filepath));
            }
            catch
            {
                return null;
            }
        }
        #endregion
        #region StageCreate
        public void createStageinfo(StageInformation d,string version)
        {
            string s = DataTojson(d);
            string filepath = DB_Directory + "\\Stage\\" +d.ID + ".json";
            if (!Directory.Exists(DB_Directory + "\\Stage"))
            {
                Directory.CreateDirectory(DB_Directory + "\\Stage");
            }
            createFile(filepath, s);
            StageData a= new StageData() { ID = d.ID, name = d.name, stagelock = false };
            if (!GetUserAccountTemplet().Stagelist.Exists(x => x.ID == a.ID))
            {
                UpdateUserAccountTemplet(a, version);
            }
        }
        public StageInformation LoadStageinfo(string id)
        {
            try
            {
                string filepath = DB_Directory + "\\Stage\\" + id + ".json";
                return JsonToObject<StageInformation>(ReadFile(filepath));
            }
            catch
            {
                Debug.Log("맵 불려오기 에러");
                return null;
            }
        }
        #endregion
        #region accountDataCreate
        public UserAccountDataNetworkMember GetUserAccountTemplet()
        {
            string filepath = DB_Directory+"\\AccountTemplet.json";
            
            if (!new FileInfo(filepath).Exists)
            {
                Debug.Log("생성");
                CreateUserAccountTemplet(filepath);
            }
          
            return JsonToObject<UserAccountDataNetworkMember>(ReadFile(filepath));
        }
        public UserAccountDataNetworkMember GetUserAccountTemplet(string version)
        {
            string filepath = DB_Directory + "\\AccountTemplet.json";

            if (!new FileInfo(filepath).Exists)
            {
                Debug.Log("생성");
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
            Debug.Log("서버 계정 템플릿 동기화: " + serverPath);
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
                     
         #region ChracterinformationCreatejson
        public void createChracterInformation(CharacterInformation c)
        {
            string assetName = CharacterContentMapping.Get(c.id).JsonName;
            string s = DataTojson(c);
            string filepath = DB_Directory+ $"\\Character\\{assetName}.json";
            if(!Directory.Exists(DB_Directory + "\\Character")){
                Directory.CreateDirectory(DB_Directory + "\\Character");
                    }
            createFile(filepath, s);
        }
        public CharacterInformation readCharacterinformation(string DataName)
        {
            try
            {
                string assetName = CharacterContentMapping.Get(DataName).JsonName;
                string FilePath = DB_Directory + $"\\Character\\{assetName}.json";
                return JsonToObject<CharacterInformation>(ReadFile(FilePath));
            }
            catch
            {
                return null;
            }
        }

        #endregion
        #region ShopCatalog
        public void createShopCatalog(ShopItemDictionary S)
        {
            string s = DataTojson(S);
            // 게임(readShopCatalog)은 StreamingAssets\Shop에서 읽음. 예전에는 Data\Json\Shop에 저장해서 만든 상점이 게임에 안 보였음
            string filepath = Streaming_Directory + $"\\Shop\\{S.id}.json";
            if (!Directory.Exists(Streaming_Directory + "\\Shop"))
            {
                Directory.CreateDirectory(Streaming_Directory + "\\Shop");
            }
            createFile(filepath, s);
        }
        public ShopItemDictionary readShopCatalog(string DataName)
        {
            string FilePath = Application.streamingAssetsPath + $"\\Shop\\{DataName}.json";
            try
            {
                return JsonToObject<ShopItemDictionary>(ReadFile(FilePath));
            }
            catch
            {
                return null;
            }
        }

        #endregion
        #endregion
        #region Encrypt
        public Rfc2898DeriveBytes createkey(string password)
        {
            byte[] KeyByte = Encoding.UTF8.GetBytes(password);
            byte[] saltByte = SHA512.Create().ComputeHash(KeyByte);
            Rfc2898DeriveBytes key = new Rfc2898DeriveBytes(KeyByte, saltByte, 1000);
            return key;
        }
        public Rfc2898DeriveBytes CreateVector(string vector)
        {
            byte[] vectorByte = Encoding.UTF8.GetBytes(vector);
            byte[] saltByte = SHA512.Create().ComputeHash(vectorByte);
            Rfc2898DeriveBytes key = new Rfc2898DeriveBytes(vectorByte, saltByte, 10000);
            return key;
        }
        public byte[] Encrypt(byte[] origin, string password)
        {
            RijndaelManaged aes = new RijndaelManaged();
            Rfc2898DeriveBytes key = createkey(password);
            Rfc2898DeriveBytes vector = CreateVector("rla9rb9x0oghk9dl1x9ld");

            aes.BlockSize = 128;
            aes.KeySize = 256;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.Key = key.GetBytes(32);
            aes.IV = vector.GetBytes(16);

            ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, aes.IV);

            using (MemoryStream ms = new MemoryStream())
            {
                using (CryptoStream cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                {
                    cs.Write(origin, 0, origin.Length);
                }
                return ms.ToArray();
            }
        }
        public byte[] Decrypt(byte[] origin, string password)
        {
            RijndaelManaged aes = new RijndaelManaged();
            Rfc2898DeriveBytes key = createkey(password);
            Rfc2898DeriveBytes vector = CreateVector("rla9rb9x0oghk9dl1x9ld");
            aes.BlockSize = 128;
            aes.KeySize = 256;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            aes.Key = key.GetBytes(32);
            aes.IV = vector.GetBytes(16);
            ICryptoTransform decryptor = aes.CreateDecryptor(aes.Key, aes.IV);

            using (MemoryStream ms = new MemoryStream())
            {
                using (CryptoStream cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Write))
                {
                    cs.Write(origin, 0, origin.Length);
                }
                return ms.ToArray();
            }
        }
        byte[] StringToByte(string value)
        {
            Byte[] buffer = Encoding.UTF8.GetBytes(value);

            return buffer;
        }
        string ByteToString(byte[] value)
        {
            string str = Encoding.Default.GetString(value);
            return str;
        }
        public void saveEncryptFile(byte[] b, string filepath,string filename)
        {
            string path = filepath + $"\\{filename}.txt";
            string encryptfile = "";
            for (int n = 0; n < b.Length; n++)
            {
                encryptfile += (char)b[n];
            }
            createFile(path, encryptfile);
            Debug.Log("연결 캐시 생성");
            changefileexception(filepath, filename, "txt", "Enctypt");
        }
        public byte[] LoadEncryptFile(string filepath, string filename)
        {
            changefileexception(filepath, filename, "Enctypt", "txt");

            string path = filepath + $"\\{filename}.txt";
            var a = ReadFile(path);
            byte[] result = new byte[a.Length];
            for (int n = 0; n < result.Length; n++)
            {
                result[n] = (byte)a[n];
            }
            changefileexception(filepath, filename, "txt", "Enctypt");
            return result;
        }
        void changefileexception(string filepath,string filename,string currentexception,string changeexception)
        {
            string path = filepath + $"\\{filename}.{currentexception}";
            string changePath = filepath + $"\\{filename}.{changeexception}";
            File.Copy(path, changePath, true);
            File.Delete(path);
        }
        #endregion
        #region connectorCache

        public void MakeConnectionCache(string UID_,string Version)
        {
            ConnectionCache cache = new ConnectionCache()
            {
                Name = System.Net.Dns.GetHostName(),
                IP = System.Net.Dns.GetHostEntry(System.Net.Dns.GetHostName()).ToString()
                ,LaunchingVersion= Version,
                UID = UID_,
                LastestConnection= DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")

            };

            string s = ObjectTojson(cache);
            var encrypt = Encrypt(StringToByte(s), "420241");
            string filepath = Streaming_Directory;
            saveEncryptFile(encrypt, filepath, "ConnectCache");
            
        }
        public ConnectionCache loadConnectionCache()
        {
            try
            {
                string filepath = Streaming_Directory;
                var encryptbyte = LoadEncryptFile(filepath, "ConnectCache");
                var dectyptbyte = Decrypt(encryptbyte, "420241");
                string s = ByteToString(dectyptbyte);
                return JsonToObject<ConnectionCache>(s);
            }
            catch
            {
                return null;
            }
        }

        #endregion
        #region ini
        [DllImport("kernel32", CharSet = CharSet.Unicode)]
        static extern long WritePrivateProfileString(
        string Section, string Key, string Value, string FilePath);
        [DllImport("kernel32", CharSet = CharSet.Unicode)]
        static extern int GetPrivateProfileString(
     string Section, string Key, string Default, StringBuilder RetVal, int Size, string FilePath);
      
        #region setting
        public void CreateSetting(SettingData s)
        {

            WritePrivateProfileString("Sound", "BackGround", s.BGMVolume.ToString(), Streaming_Directory + "\\config.ini") ;
            WritePrivateProfileString("Sound", "SoundEffect", s.SEVolume.ToString(), Streaming_Directory + "\\config.ini");
        }
        public SettingData loadSetting()
        {
            string filepath = Streaming_Directory + "\\config.ini";
            if (File.Exists(filepath))
            {
                SettingData data = new SettingData();
                var value =new StringBuilder(255);
                GetPrivateProfileString("Sound", "BackGround", "100", value, 255, filepath);
                data.BGMVolume = int.Parse(value.ToString());
                GetPrivateProfileString("Sound", "SoundEffect", "100", value, 255, filepath);
                data.SEVolume = int.Parse(value.ToString());
                return data;
            }
            else
            {
                SettingData s = new SettingData() { BGMVolume = 100, SEVolume = 100 };
                CreateSetting(s);
                return s;
            }
               
        }
        public void ReWriteSetting(string section,string key,string value)
        {
            string filepath = Streaming_Directory + "\\config.ini";
            WritePrivateProfileString(section, key, value, filepath);
        }
        #endregion
        #endregion

        #region 미사용
        //xml,json 공부를 위해 계정의 데이터를 유저 데이터 맵 데이터, 캐릭터 데이터로 나눠서 코딩하다가
        //파일 하나로 관리하는게 낫겠다는 판단으로
        //전부 비활성화 시키고
        //account데이터 하나만 관리하기로 결정

        //Q 왜 남김?
        //A 공부의 흔적을 남기기 위해

        //    try
        //    catch
        //    try

        //    catch
        //    try
        //    catch

        //#region XML
        //#region PlayerDataXml

        //XmlDocument CreateUserData(XmlDocument xml, string FileName)

        //    PlayerData p_data = new PlayerData

        //XmlDocument CreateXmlData(string xmlname, PlayerData PlayerTable)

        //#region createElement
        //XmlNode CreatePlayerData(XmlDocument xml, PlayerData Data)

        //#endregion

        //#region DeleteXml
        //#endregion
        //#region replaceXml
        //XmlDocument ReplaceXmlData(XmlDocument xml)

        //#endregion

        //#region Load
        //UserAccountData LoadUserData(XmlDocument xml, String Path)

        //#endregion
        //#endregion
        //#endregion
        //#region Characterjson

        //CharacterDataList ReadCharacterjson(string FilePath)

        //#endregion
        //#region Itemjson

        //ItemDataList ReadItemjson(string FilePath)

        //#endregion
        //#region Stagejson

        //StageDataList ReadStagejson(string FilePath)

        //#endregion
        #endregion
    }

}
