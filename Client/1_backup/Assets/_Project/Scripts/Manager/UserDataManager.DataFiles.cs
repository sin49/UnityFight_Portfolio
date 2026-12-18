// 에디터 도구용 데이터 파일: 아이템·스테이지·캐릭터 정보·상점 카탈로그 (Data/Json, StreamingAssets/Shop)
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
                UnityEngine.Debug.LogWarning("맵 불려오기 에러");
                return null;
            }
        }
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
    }
}
