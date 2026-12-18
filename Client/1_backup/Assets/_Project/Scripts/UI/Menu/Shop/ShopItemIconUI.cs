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
            CoverCardWithButton();
            ItemButton.onClick.AddListener(()=>t.ActivePurchaseUI(this,this.index));

        }

        // 아래 작은 '구매' 버튼 대신 상품 카드(아이콘) 어디를 눌러도 구매 창이 열리게:
        // 구매 버튼을 카드 전체를 덮는 투명 버튼으로 바꿈
        bool covered;
        void CoverCardWithButton()
        {
            if (covered) return;
            covered = true;
            var rt = (RectTransform)ItemButton.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.SetAsLastSibling();   // 맨 위에서 클릭을 받음
            if (ItemButton.targetGraphic != null)
                ItemButton.targetGraphic.color = new Color(1, 1, 1, 0);   // 보이지 않지만 클릭은 받음
            ItemButton.transition = Selectable.Transition.None;
            foreach (var label in ItemButton.GetComponentsInChildren<TMP_Text>(true))
                label.gameObject.SetActive(false);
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
