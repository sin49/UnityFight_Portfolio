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

    // 구매 후 저장. act = 골드 차감·아이템 지급(계정에 반영), act2 = 저장 끝난 뒤 UI 갱신
    // 온라인: 남은 재고와 계정을 서버(파일 또는 MariaDB)에 같이 저장 → 상점을 다시 열거나 재접속해도 유지
    // 싱글: 서버가 없으므로 이번 실행 동안만 메모리에 유지
    public IEnumerator SaveShopList(List<ShopItem> list, int shopid, Action act, Action act2)
    {
        OnError = false;
        act?.Invoke();
        ActiveLoadingImg();
        if (singlemode)
            yield return new WaitForSeconds(0.1f);
        else
            yield return StartCoroutine(network.TrySaveShopList((int)Shopid.Daily, list, UID));
        DeactiveLoadingImg();

        if (!OnError) act2?.Invoke();
    }

    // 상점 목록. 온라인이면 서버에 저장된 이 계정의 재고를 받고,
    // 아직 없으면(처음 여는 계정) 기본 상품 목록(shop_basic.json)으로 시작해서 서버에 저장해 둠
    public IEnumerator RequestShopList(int shopid, Action act)
    {
        OnError = false;
        ActiveLoadingImg();
        if (singlemode)
        {
            if (CurrentShopList == null || CurrentShopList.Count == 0)
                CurrentShopList = ReadShopCatalog();
            yield return new WaitForSeconds(0.1f);
        }
        else
        {
            CurrentShopList = null;
            yield return StartCoroutine(network.TryRequestShopList((int)Shopid.Daily, UID));
            if (!OnError && (CurrentShopList == null || CurrentShopList.Count == 0))
            {
                CurrentShopList = ReadShopCatalog();
                yield return StartCoroutine(network.TrySaveShopList((int)Shopid.Daily, CurrentShopList, UID));
            }
        }
        DeactiveLoadingImg();

        if (!OnError && act != null)
            act.Invoke();
    }

    // 기본 상품 목록 (Assets/StreamingAssets/Shop/shop_basic.json의 첫 묶음)
    static List<ShopItem> ReadShopCatalog()
    {
        var list = new List<ShopItem>();
        ShopItemDictionary shopData = new DataExecute.UserDataManager().readShopCatalog("shop_basic");
        if (shopData != null && shopData.ItemDictionary.Count > 0)
            list.AddRange(shopData.ItemDictionary[0].List);
        else
            Debug.LogWarning("상점 JSON을 찾지 못했습니다. 경로를 확인하세요.");
        return list;
    }
    #endregion
}
