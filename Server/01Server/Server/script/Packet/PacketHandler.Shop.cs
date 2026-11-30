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
    public static void C_RequestShopListHandler(PacketSession session, IPacket packet)
    {
        C_RequestShopList d = packet as C_RequestShopList;
        ShopListCache a=null;
        if (ServerSetting.Instance.DBSaveSetting == DBsavesetting.Directory)
        {

           a = ShopDBManager.LoadShopCacheFile((Shopid)d.shopid, d.UID);

        }
        else if (ServerSetting.Instance.DBSaveSetting == DBsavesetting.Mysql)
        {
            Console.WriteLine(d.UID + "의 상점 데이터 발견 되지 않음 상점 데이터 생성 중");
            if ((a= SqlTask.LoadDailyshopplayerdb(d.UID, ServerSetting.Instance.sqlSetting.conn)) == null){
                var shoplist= SqlTask.getshopdb(ServerSetting.Instance.sqlSetting.conn);
   
                //가중치 만큼 데이터 추가 생성
                int count = shoplist.Count;
                for(int n = 0; n < count; n++)
                {
                    for(int i = 0; i < shoplist[n].weight; i++)
                    {
                        shoplist.Add(shoplist[n]);
                    }
                }
                //리스트 섞기
                Random r = new Random();
              count= shoplist.Count;
                while (count > 1)
                {
                    count--;
                    int tmp = r.Next(count + 1);
                    ShopItemListforsql value = shoplist[tmp];
                    shoplist[tmp] = shoplist[count];
                    shoplist[count] = value;
                }//피셔-에이츠 셔플 참조 https://stackoverflow.com/questions/273313/randomize-a-listt
                 //리스트 생성
                a = new ShopListCache();
                a.shoplist = new List<ShopItem>();
                for(int n = 0; n < 12; n++)
                {
                    int rng = r.Next(shoplist.Count);
                    a.shoplist.Add(shoplist[rng].Item);
                }
                SqlTask.insertDailyshopplayerdb(d.UID, a, ServerSetting.Instance.sqlSetting.conn);
            }
            else
            {
                Console.WriteLine(d.UID + "의 상점 데이터 발견 됨");
            }

        }

        S_LoadShopList pkt = new S_LoadShopList();
        pkt.shopid = d.shopid;
        pkt.itemlist = a.shoplist;
        pkt.rerollcount = a.rerollCount;
        pkt.message = "ShopList Load Complete";
        session.Send(pkt.Write());

    }
}
