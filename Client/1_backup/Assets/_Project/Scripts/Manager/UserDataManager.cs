using System;
using System.Security.Cryptography;
using System.IO;
using System.Text;
using System.Runtime.InteropServices;

using UnityEngine;

namespace DataExecute
{
    // 파일 저장·읽기 도우미. 하는 일별 코드는 UserDataManager.DataFiles / AccountTemplet / CryptoCache / Settings.cs
    public partial class UserDataManager
    {

        string Streaming_Directory;
        string DB_Directory;
        public UserDataManager()
        {
            Streaming_Directory = Directory.GetCurrentDirectory() + "\\Assets" + "\\StreamingAssets";
            DB_Directory= Directory.GetCurrentDirectory() + "\\Assets\\_Project\\Data\\Json";
        }

        #region JSON 공통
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
