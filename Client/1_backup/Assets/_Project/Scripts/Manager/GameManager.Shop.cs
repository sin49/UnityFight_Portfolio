// 상점: 상점 목록 요청·저장
// 2026-11-30: GameManager를 하는 일별로 파일을 나눔 (partial). 코드 내용은 그대로 옮김
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DataExecute;
using UnityEngine.SceneManagement;
using UnityEngine.Audio;
using System;
using network;
using TMPro;

public partial class GameManager
{
    #region shop
    public List<ShopItem> CurrentShopList { get; set; }
    public IEnumerator SaveShopList(List<ShopItem> list,int shopid,  Action act,Action act2)
    {
       
        if (act != null) act.Invoke();
        ActiveLoadingImg();
        yield return new WaitForSeconds(0.1f);
        DeactiveLoadingImg();

        if (!OnError && act2 != null)
            act2.Invoke();

        ////act.Invoke();

    }
    public IEnumerator RequestShopList(int shopid,Action act)
    {
        if (CurrentShopList == null)
            CurrentShopList = new List<ShopItem>();

        CurrentShopList.Clear();
        ActiveLoadingImg();
        yield return new WaitForSeconds(0.1f);

        DataExecute.UserDataManager dataManager = new DataExecute.UserDataManager();

        // shop_basic.json을 읽어옴 (Assets/StreamingAssets/Shop/shop_basic.json 에 있어야 함)
        ShopItemDictionary shopData = dataManager.readShopCatalog("shop_basic");

        if (shopData != null && shopData.ItemDictionary.Count > 0)
        {
            DevLog.Log("상점 JSON 로드 성공: shop_basic.json");
            // 첫 번째 묶음(List)에 있는 경험치 포션들을 가져옴
            foreach (ShopItem item in shopData.ItemDictionary[0].List)
            {
                CurrentShopList.Add(item);
            }
        }
        else
        {
            Debug.LogWarning("상점 JSON을 찾지 못했습니다. 경로를 확인하세요.");
        }

        DeactiveLoadingImg();

        if (!OnError && act != null)
            act.Invoke();

    }
    #endregion
}
