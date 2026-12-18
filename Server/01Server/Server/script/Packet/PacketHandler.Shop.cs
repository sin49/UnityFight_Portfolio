// 상점: 목록 요청(C_RequestShopList), 구매 후 저장(C_SaveShop)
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
    public static void C_SaveShopHandler(PacketSession session, IPacket packet)
    {
        C_SaveShopPacket d= packet as C_SaveShopPacket;

        ShopListCache c = new ShopListCache() { rerollCount = d.rerollcount, shoplist = d.itemlist };
        S_Message pkt = new S_Message();

        if (ServerSetting.Instance.DBSaveSetting == DBsavesetting.Directory)
        {
            
            ShopDBManager.SaveShopCacheFile((Shopid)d.shopid, c, d.UID);
         LocalTask.   saveaccount(d.account);

        }
        else if (ServerSetting.Instance.DBSaveSetting == DBsavesetting.Mysql)
        {
           SqlTask. updateDailyshopplayerdb(d.UID, c, ServerSetting.Instance.sqlSetting.conn);
            SqlTask.UpdateDBUID2(d.account, ServerSetting.Instance.sqlSetting.conn);

        }

        pkt.message = "ShopList Save Compete";
        session.Send(pkt.Write());
    }
    // 이 계정에 저장된 상점 재고를 보냄. 저장된 게 없으면 빈 목록 → 클라이언트가 기본 상품 목록으로 시작해서 저장함
    // (예전엔 MariaDB 모드에서 dailyshopdb로 무작위 12개를 만들었는데, 클라이언트 상품 목록과 달라서 쓰지 않음)
    public static void C_RequestShopListHandler(PacketSession session, IPacket packet)
    {
        C_RequestShopList d = packet as C_RequestShopList;
        ShopListCache a = null;
        if (ServerSetting.Instance.DBSaveSetting == DBsavesetting.Directory)
            a = ShopDBManager.LoadShopCacheFile((Shopid)d.shopid, d.UID);
        else if (ServerSetting.Instance.DBSaveSetting == DBsavesetting.Mysql)
            a = SqlTask.LoadDailyshopplayerdb(d.UID, ServerSetting.Instance.sqlSetting.conn);

        S_LoadShopList pkt = new S_LoadShopList();
        pkt.shopid = d.shopid;
        pkt.itemlist = a?.shoplist ?? new List<ShopItem>();
        pkt.rerollcount = a?.rerollCount ?? 0;
        pkt.message = "ShopList Load Complete";
        session.Send(pkt.Write());
    }
}
