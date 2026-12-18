using DataExecute;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace menu
{
    public class CharactersSelectUI : CharacterSortListUIHandler
    {

        public CharacterSelectIconUI characterListIcon;

        StageData selectStage;
        StageInformation info;
        Action<PlayerData[]> OnConfirm;
        public PvPOpponentRow Opponent;   // PvP 도전할 때만 켜는 상대 방어 덱
        const float OpponentSpace = 165;  // 출전/도전 버튼 위 상대 덱 칸 높이. 그만큼 캐릭터 목록 아래를 줄임
        ScrollRect list;
        float listBottom, barBottom;

        public void ShowOpponent(S_PvpOpponent o)
        {
            Opponent.gameObject.SetActive(true);
            Opponent.Show(o, null);
            SetListBottom(OpponentSpace);
        }
        void SetListBottom(float space)
        {
            if (list == null) return;
            RectTransform v = list.viewport;
            v.offsetMin = new Vector2(v.offsetMin.x, listBottom + space);
            if (list.verticalScrollbar != null)
            {
                var bar = (RectTransform)list.verticalScrollbar.transform;
                bar.offsetMin = new Vector2(bar.offsetMin.x, barBottom + space);
            }
        }

        // 편성 기억: "stage" / "attack" / "defense" 따로. static이라 전투 후 씬이 바뀌어도 남음
        static readonly Dictionary<string, string[]> lastDeck = new();
        string deckKey;

        public static void Remember(string key, IEnumerable<PlayerData> deck) =>
            lastDeck[key] = deck.Select(d => d.id).ToArray();

        public void ActiveSelectUI(string key, string title, string button, Action<PlayerData[]> confirm)
        {
            selectStage = null;
            info = null;
            OnConfirm = confirm;
            Open(key, title, button);
        }

        public void ActiveSelectUI(StageData d, StageInformation info)
        {
            OnConfirm = null;
            selectStage = d;
            this.info = info;
            Open("stage", d.name, "출전");
        }

        void Open(string key, string title, string button)
        {
            deckKey = key;
            staginfoText.text = title;
            StartButton.GetComponentInChildren<TextMeshProUGUI>().text = button;
            if (Opponent != null) Opponent.gameObject.SetActive(false);
            SetListBottom(0);
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            LoadDeck();   // 목록보다 먼저 채워야 목록의 선택 표시가 맞음
            sortNCreateCharacterList();
        }

        void LoadDeck()
        {
            for (int i = 0; i < 5; i++)
            {
                SelectedPlayerUI[i].resetData();
                selectedplayerbuttons[i] = null;
            }
            if (!lastDeck.TryGetValue(deckKey, out var ids)) return;

            var owned = GameManager.instance.Account.get_CharacterList().Values;
            int n = 0;
            foreach (string id in ids)
            {
                PlayerData d = owned.FirstOrDefault(p => p.id == id && !p.characterlock);
                if (d != null && n < 5) SelectedPlayerUI[n++].setData(d, transform);
            }
        }

        public TextMeshProUGUI staginfoText;

        // ── 편성에서 강화로 바로 가기 ──
        // 강화 화면은 캐릭터 메뉴(CharacterUIs) 안에 있음. 그 묶음을 잠깐 켜되 캐릭터 목록은 숨기고 강화 화면만 보여 줌
        // 뒤로 가면 Menu가 편성 화면을 다시 켜고, 편성·상대 정보·저장 전 덱은 숨겨져 있던 그대로 남음
        bool backFromUpgrade;
        public void OpenUpgrade(PlayerData d)
        {
            CharacterUI chr = Menu.instance.CharacterUI;
            if (chr == null || chr.CharacterUpgrade == null) return;
            GameObject group = chr.CharacterUpgrade.transform.parent.gameObject;
            bool groupWasOn = group.activeSelf;
            bool listWasOn = chr.gameObject.activeSelf;
            group.SetActive(true);            // 처음 켤 때 CharacterUI.Awake가 돌아서 강화 화면 준비가 됨
            chr.gameObject.SetActive(false);  // 목록은 숨김
            RestoreOnDisable.Add(chr.CharacterUpgrade, () =>
            {
                chr.gameObject.SetActive(listWasOn);
                group.SetActive(groupWasOn);
            });
            backFromUpgrade = true;
            chr.selecteCharacter(d);
        }
        void OnEnable()
        {
            if (!backFromUpgrade) return;
            backFromUpgrade = false;
            // 레벨 등 바뀐 값만 다시 그림. 덱은 그대로 두고 저장하지 않음
            for (int i = 0; i < 5; i++)
                if (SelectedPlayerUI[i].Data != null) SelectedPlayerUI[i].setData(SelectedPlayerUI[i].Data, transform);
            sortNCreateCharacterList();
        }

        public SelectedCharacterIconUI[] SelectedPlayerUI = new SelectedCharacterIconUI[5];

      public  CharacterSelectIconUI[] selectedplayerbuttons = new CharacterSelectIconUI[5];
        public void selectPlayer(PlayerData d, CharacterSelectIconUI ui)
        {

            if (SelectedPlayerUI[4].Data!=null)
                return;

            CharacterSelectIconUI buttontrasform= ui;
            for (int i = 0; i < 5; i++)
            {

                if (SelectedPlayerUI[i].Data== null)
                {
  
                    SelectedPlayerUI[i].setData(d,this.transform);
                    selectedplayerbuttons[i]= buttontrasform;

                    break;
                }
                
            }
            if(!StartButton.interactable)
            {
                StartButton.interactable = true;
            }
    
        }
        public void removePlayer(PlayerData d)
        {
            int index=0;
            for(int i = 0; i < 5; i++)
            {
                if (SelectedPlayerUI[i].Data==null)
                    break;
                else if ( SelectedPlayerUI[i].Data==d)
                {
                    SelectedPlayerUI[i].resetData();
                    index = i;
                    selectedplayerbuttons[i].selectedFalse();
                    selectedplayerbuttons[i] = null;
                    break;
                }
            }
           for(int n = index; n < 4; n++)
            {
                SelectedPlayerUI[n].setData(SelectedPlayerUI[n + 1].Data) ;
                SelectedPlayerUI[n + 1].resetData();
                selectedplayerbuttons[n] = selectedplayerbuttons[n + 1];
                selectedplayerbuttons[n + 1] = null;
            }

        }

        private void Awake()
        {
  
            StartButton.onClick.AddListener(StartButtonInput);
            list = GetComponent<ScrollRect>();
            if (list != null)
            {
                listBottom = list.viewport.offsetMin.y;
                if (list.verticalScrollbar != null) barBottom = ((RectTransform)list.verticalScrollbar.transform).offsetMin.y;
            }
            listcreater.ScrollListHandlerUI = this;
        }
        private void Update()
        {
            if (SelectedPlayerUI[0].Data==null)
            {
                StartButton.interactable = false;
            }
            else
            {
                StartButton.interactable = true;
            }
        }

        public override void  CreateList(List<PlayerData> list,List<CharacterInformation> infolist = null)
        {
            base.CreateList();
            for (int n = 0; n < list.Count; n++)
            {
                if (!list[n].characterlock)
                {
                    if (infolist != null)
                    {
                        CreateListIcon(ScrollViewContent.transform).GetComponent<CharacterSelectIconUI>().setData(list[n], this.transform,
                            (charactersortoption1)GameManager.instance.GamePlayCache.CharacterSortOption1, infolist[n]);

                    }
                    else
                    {
                        CreateListIcon(ScrollViewContent.transform).GetComponent<CharacterSelectIconUI>().setData(list[n], this.transform
                           );
                    }

                }
            }
        }

       public Button StartButton;
        
        void StartButtonInput()
        {

            List<PlayerData> selectedPlayerlist = new List<PlayerData>();
            for (int n = 0; n < 5; n++)
            {
                if (SelectedPlayerUI[n].Data != null)
                    selectedPlayerlist.Add (SelectedPlayerUI[n].Data);
                else
                    break;
            }
            PlayerData[] list=selectedPlayerlist.ToArray();
            Remember(deckKey, list);
           
            if (OnConfirm != null) OnConfirm((PlayerData[])list.Clone());
            else LoadManager.instance.loadgame(selectStage, info, (PlayerData[])list.Clone());
        }

    }
}