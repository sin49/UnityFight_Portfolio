using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
namespace menu
{
    public class ShopItemIconUI : itemListIconUI,ItemObserver
{
       public ShopItem item;
        public TextMeshProUGUI PriceText;
        public Button ItemDescButton;
        public Image NeedItemIcon;
        public int index;

        public TextMeshProUGUI NameText;
        public void set_Data(ShopItem item, ShopUI t,int index) {
          this.item  = item;
            item.data = LoadManager.instance.getitem(item.itemid);
            item.NeedItem = LoadManager.instance.getitem(item.Needitemid);
            UpdateItemInfo();
         
            this.index = index;
            d = item as item;
            ItemButton.onClick.AddListener(()=>t.ActivePurchaseUI(this,this.index));

        }
      public void UpdateItemDatas(ShopItem item)
        {
            this.item = item;
            d = item as item;
            UpdateItemInfo();

        }
        private void OnDisable()
        {
            ItemButton.onClick.RemoveAllListeners();
        }
        public void UpdateInformation(item n)
        {
            if (n.itemid==item.Needitemid&&item.price > n.Amount)
            {
                PriceText.color = Color.red;
                ItemButton.interactable = false;
            }
            if (item.Amount <= 0)
            {
                amountText.text = "<color=#FF0000>품절됨</color>";
                ItemButton.interactable = false;
            }
            else
            {
                amountText.text = "재고 " + item.Amount;   // 보유 수량과 헷갈리지 않게
            }
        }
       
        public override void UpdateItemInfo()
        {
            base.UpdateItemInfo();
            UpdateInformation(item);
            NameText.text = item.data.Name;
            amountText.text = item.Amount <= 0 ? "<color=#FF0000>품절됨</color>" : "재고 " + item.Amount;
            PriceText.text = item.price.ToString();
            if (item.price > GameManager.instance.Account.GetMoney().Amount)
            {
                PriceText.color = Color.red;
                ItemButton.interactable = false;
            }
            itemIcon.sprite = item.data.itemSprite;
            NeedItemIcon.sprite = item.NeedItem.itemSprite;
          
        }
       
    }
}
