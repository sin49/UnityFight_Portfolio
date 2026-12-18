using Newtonsoft.Json;
using ServerCore;
using System;
using System.IO;
using System.Linq;

namespace Server.script
{
    // 파일 모드의 상점 재고 저장소: 계정 파일과 같은 data root 아래 shopitemDB/Daily/{uid}.json
    // (예전에는 작업 폴더 경로에서 "\\Server\\"를 찾아 위치를 정해서 저장소 루트에서 실행하면 터졌고,
    //  저장은 "Daily{uid}.json", 읽기는 "Daily\\{uid}.json"을 봐서 저장한 재고를 다시 읽지 못했음)
    class ShopDBManager
    {
        static string FileOf(Shopid n, string uid)
        {
            if (string.IsNullOrEmpty(uid) || !uid.All(char.IsLetterOrDigit))
                throw new ArgumentException("invalid uid");   // 파일 경로로 쓰므로 영문·숫자만
            string dir = Path.Combine(ServerPaths.Root, "shopitemDB", n.ToString());
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, uid + ".json");
        }

        public static ShopListCache SaveShopCacheFile(Shopid n, ShopListCache cache, string uid)
        {
            File.WriteAllText(FileOf(n, uid), JsonConvert.SerializeObject(cache, Formatting.Indented));
            return cache;
        }

        // 저장된 재고가 없으면 null (클라이언트가 기본 상품 목록으로 시작해서 저장함)
        public static ShopListCache LoadShopCacheFile(Shopid n, string uid)
        {
            string path = FileOf(n, uid);
            return File.Exists(path) ? JsonConvert.DeserializeObject<ShopListCache>(File.ReadAllText(path)) : null;
        }
    }
}
