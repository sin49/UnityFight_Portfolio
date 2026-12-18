using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using System.Reflection;
using menu;
using Newtonsoft.Json;

public partial class LoadManager : MonoBehaviour
{
   //캐릭터 스프라이트도 아이템이랑 비슷하게 미리 로드하는 식으로

    public bool onload;
    Queue<IEnumerator> LoadingQueue;
    Dictionary<string, Sprite> CharacterSpriteDictionary = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
    public Sprite getcharactersprite(string s)
    {
        DevLog.Log(s);
        CharacterContentMapping.Content content;
        if (!CharacterContentMapping.TryGet(s, out content)) return null;
        s = content.PortraitAddress;

        Sprite spr;
        if (CharacterSpriteDictionary.TryGetValue(s, out spr))
        {
            return spr;
        }
        else
        {
            DevLog.Log("Can't Find Item");
            return null;
        }
    }
    Dictionary<string, ItemData> itemDictionary;

   

    void OnPvPFinished(S_PvpOpponent opponent, PlayerData[] players, bool win)
    {
        var account = GameManager.instance.Account;
        var mine = new S_PvpOpponent
        {
            OpponentName = string.IsNullOrEmpty(account.username) ? account.uid : account.username,
            Deck = new List<PlayerData>(players),
        };
        var ui = Stage._stage.PvpResult;
        ui.show(win, mine, opponent);

        try
        {
            GameManager.instance.SendPacket(
                PvpClientHandler.ReportResult(
                GameManager.instance.UID, opponent.OpponentUID, win));
        }
        catch (InvalidOperationException)   // 전투 중에 연결이 끊김
        {
            ui.ShowFailed();
        }
    }
    public ItemData getitem(string s)
    {

        s = ItemId.Canonicalize(s);
      
        ItemData i;
        if (itemDictionary.TryGetValue(s, out i))
        {
            return i;
        }
        else
        {
            DevLog.Log("Can't Find Item");
            return null;
        }
    }

    public void DataLoadExecute()
    {
        StartCoroutine(LoadingStart());
    }
    IEnumerator LoadingStart()
    {
        Loadingprogress = 0;

            GameManager.instance.ActiveLoadingImg();
        yield return StartCoroutine(processQueueAsync());
        GameManager.instance.DeactiveLoadingImg();
        MaxLoadingprogress = 0;
        Loadingprogress = 0;
    }
    IEnumerator processQueueAsync()
    {
        onload = true;
        GameManager.instance.ActiveLoadingImg();

        while (LoadingQueue.Count != 0)
        {
            IEnumerator corutine = LoadingQueue.Dequeue();
            yield return StartCoroutine(corutine);

        }

        onload = false;
        GameManager.instance.DeactiveLoadingImg();

    }
    #region load method
    public void TryLoadItem(item i)
    {
        if (itemDictionary == null)
            itemDictionary = new Dictionary<string, ItemData>();
        ItemData data=null;
        if(itemDictionary.TryGetValue(ItemId.Canonicalize(i.itemid), out data))
        {
            i.data = data;
        }
        else
        {
            PushitemLoadRequest(i.itemid, (data) =>
            {
                itemDictionary[ItemId.Canonicalize(i.itemid)] = data;
                i.data = data;
            });
        }
    }
    public void TryLoadItem(List< item> i)
    {
        if (itemDictionary == null)
            itemDictionary = new Dictionary<string, ItemData>();
        ItemData data = null;
        foreach (item obj in i)
        {
            if (itemDictionary.TryGetValue(ItemId.Canonicalize(obj.itemid), out data))
            {
                obj.data = data;
            }
            else
            {
                PushitemLoadRequest(obj.itemid, (data) =>
                {
                    itemDictionary[ItemId.Canonicalize(obj.itemid)] = data;
                    obj.data = data;
                });
            }
        }
    }
    public void PushCharacterSFX(string sfxname,Action<AudioClip> action)
    {
        LoadingQueue.Enqueue(LoadCharacterSfxAddressableAsync(sfxname, action));
        MaxLoadingprogress += 2;
    }
    public void PushCharacterloadrequest(string s, Action<GameObject> action)
    {
        LoadingQueue.Enqueue(LoadCharacterPrefabAddressableAsync(CharacterContentMapping.Get(s).PrefabAddress, action));
        MaxLoadingprogress += 2;
    }
    public void PushCharacterloadrequest(string bundlename,string s, Action<GameObject> action)
    {
        LoadingQueue.Enqueue(LoadCharacterPrefabAddressableAsync(CharacterContentMapping.Get(s).PrefabAddress, action));
        MaxLoadingprogress += 2;
    }
    public void PushCharactersloadrequest(List<String> s, Action<List<GameObject>> action)
    {
        LoadingQueue.Enqueue(LoadCharacterPrefabsAddressableAsync(CharacterContentMapping.Resolve(s, c => c.PrefabAddress), action));
        MaxLoadingprogress += s.Count+1;
    }
    public void PushCharacterSpriteloadrequest(string s, Action<Sprite> action)
    {
      
        LoadingQueue.Enqueue(LoadCharacterPortraitAddressableAsync(CharacterContentMapping.Get(s).PortraitAddress, action));
        MaxLoadingprogress += 2;
    }
    public void PushCharacterSpriteloadrequest(string bundlename,string s, Action<Sprite> action)
    {

        LoadingQueue.Enqueue(LoadCharacterPortraitAddressableAsync(CharacterContentMapping.Get(s).PortraitAddress, action));
        MaxLoadingprogress += 2;
    }
    public void PushCharactersSpriteloadrequest(List<String> s, Action<List<Sprite>> action)
    {
        LoadingQueue.Enqueue(LoadCharacterPortraitsAddressableAsync(CharacterContentMapping.Resolve(s, c => c.PortraitAddress), action));
        MaxLoadingprogress += s.Count + 1;
    }
   public void PushItemspriteLoadRequest(string s,Action<Sprite> action)
    {
        LoadingQueue.Enqueue(LoadItemSpriteAddressableAsync(s, action));
        MaxLoadingprogress += 2;
    }
    public void PushLoadTerrainRequest(string s,Action<GameObject> action)
    {
        LoadingQueue.Enqueue(LoadTerrainPrefabAddressableAsync(s, action));
        MaxLoadingprogress += 2;
    }
    public void PushItemspriteLoadRequest(string bundlename,string s, Action<Sprite> action)
    {
        LoadingQueue.Enqueue(LoadItemSpriteAddressableAsync(s, action));
        MaxLoadingprogress += 2;
    }
    public void PushItemsSpriteLoadRequest(List<String> s, Action<List<Sprite>> action)
    {
        LoadingQueue.Enqueue(LoadItemSpritesAddressableAsync(s, action));
        MaxLoadingprogress += s.Count + 1;
    }
    public void PushCharacteranimatorloadrequest(string s, Action<RuntimeAnimatorController> action)
    {
       
        LoadingQueue.Enqueue(LoadCharacterAnimatorAddressableAsync(CharacterContentMapping.Get(s).AnimatorAddress, action));
        MaxLoadingprogress += 2;
    }
    public void PushCharacteranimatorsloadrequest(List<String> s, Action<List<RuntimeAnimatorController>> action)
    {
        LoadingQueue.Enqueue(LoadCharacterAnimatorsAddressableAsync(CharacterContentMapping.Resolve(s, c => c.AnimatorAddress), action));
        MaxLoadingprogress += s.Count + 1;
    }

    public void PushCharacterdbLoadRequest(string ID, Action<CharacterInformation> action)
    {
        LoadingQueue.Enqueue(LoadCharacterJsonAddressableAsync(CharacterContentMapping.Get(ID).JsonAddress, action));
        MaxLoadingprogress += 2;
    }
    public void PushCharacterdbsLoadRequest(List<String> ID, Action<List<CharacterInformation>> action)
    {
        LoadingQueue.Enqueue(LoadCharacterJsonsAddressableAsync(CharacterContentMapping.Resolve(ID, c => c.JsonAddress), action));
        MaxLoadingprogress += ID.Count+1;
    }
    public void PushStagedbLoadRequest(string ID, Action<StageInformation> action)
    {
        LoadingQueue.Enqueue(LoadStageJsonAddressableAsync(StageContentMapping.Get(ID).JsonAddress, action));
        MaxLoadingprogress += 2;
    }
    public void PushStageDownLoadRequest()
    {
        LoadingQueue.Enqueue(LoadAllStageJsonsAddressableAsync((list)=>
        {
           
            List<string> StageinfoIDs=new List<string>();
           
            //데이터 추가
            foreach (StageInformation item in list) {
                if(
                !GameManager.instance.Account.get_StageList().ContainsKey(item.ID))
                {

                    GameManager.instance.Account.set_Stage(new StageData()
                    {
                        ID = item.ID
                        ,
                        name = item.name,
                        stagemission = item.missionarray,
                        stagelock = true
                    });
                  
                }
                }
          
        }));
    }
    public void PushitemdbLoadRequest(string ID, Action<ItemData> action)
    {
        LoadingQueue.Enqueue(LoadItemJsonAddressableAsync(ID, action));
        MaxLoadingprogress += 2;
    }
    public void PushitemdbsLoadRequest(List<string> ID, Action<List< ItemData>> action)
    {
        LoadingQueue.Enqueue(LoadItemJsonsAddressableAsync(ID, action));
        MaxLoadingprogress += 2;
    }
    public void PushitemLoadRequest(string ID, Action<ItemData> action)
    {
        LoadingQueue.Enqueue(LoadItemJsonWithLegacySpriteAsync(ID, action));
        MaxLoadingprogress += 2;
    }
    public void PushitemsLoadRequest(List<string> ID, Action<List<ItemData>> action)
    {
        LoadingQueue.Enqueue(LoadItemsJsonWithLegacySpritesAsync(ID, action));
        MaxLoadingprogress += 2;
    }
    #endregion

    public static LoadManager instance;
    private void Awake()
    {
        LoadingQueue = new Queue<IEnumerator>();
        if (instance == null)
            instance = this;
        else if (instance != this)
        {
            Destroy(this.gameObject);
        }
        bundleDirectory = Application.streamingAssetsPath+"/Assetbundle";
    }

    T convertTextasset<T>(TextAsset Text)
    {
       return CharacterContentMapping.NormalizeData(JsonUtility.FromJson<T>(Text.text));
    }
  
    [HideInInspector]
   public float Loadingprogress;
    [HideInInspector]
    public float MaxLoadingprogress;
    float processingcount;
    public TextAsset DummyAccount;
    public UserAccountData loaddummyAccount()
    {
        DevLog.Log("더미 계정 생성");
        var networkMember = convertTextasset<UserAccountDataNetworkMember>(DummyAccount);

        // 2. 실제 데이터 클래스 생성 및 리스트 초기화
        UserAccountData dummy = new UserAccountData();
        dummy.initializelist();

        // 3. GetNetworkMember 함수를 통해 List 데이터를 Dictionary로 안전하게 변환
        dummy.GetNetworkMember(networkMember);

        return dummy;
    }

    public void loadMainMenu()
    {
        SceneManager.LoadScene("Loading");
       
        StartCoroutine(loadMenuScene()    );

    }
    IEnumerator loadMenuScene()
    {
        if (GameManager.instance.Account.StarChracter == "")
        {
            GameManager.instance.Account.StarChracter = "p01";
        }
        PushCharacterloadrequest(GameManager.instance.Account.StarChracter, (o) => { GameManager.instance.Account.StarCharacterModel = o; });
        // Names are read synchronously by list icons/tooltips before explicit master requests.
        bool characterJsonReady = false;
        var characterIds = new List<string>();
        foreach (var content in CharacterContentMapping.AllContents)
            characterIds.Add(content.CharacterId);
        PushCharacterdbsLoadRequest(characterIds, list => characterJsonReady = list.TrueForAll(info => info != null));
       
        yield return StartCoroutine(LoadAllItemJsonWithLegacySpritesAsync());
        DevLog.Log("아이템 호출");
        yield return StartCoroutine (LoadAllCharacterPortraitsAddressableAsync());
        DevLog.Log("캐릭터 호출");
        GameManager.instance.Account.loadPlayerSprites();

        GameManager.instance.Account.PushItemDicLoadRequest();
        yield return StartCoroutine(processQueueAsync());
        if (!characterJsonReady)
        {
            Debug.LogError("Character JSON preparation failed. MainMenu entry cancelled.");
            yield break;
        }
        yield return StartCoroutine(loadingsceneAsync("MainMenu"));
        yield return new WaitUntil(() =>{ if (menu.Menu.instance!=null) return true; else return false; }) ;

        menu.Menu.instance.ActiveMainMenu();
        
    }
 
    public IEnumerator Checkbunddle()
    {
       
        //#1
        yield return null;
        //#2

        //#3

    }
  
    IEnumerator loadingsceneAsync(string s)
    {
        MaxLoadingprogress += 1;
        Loadingprogress = 0;
        yield return StartCoroutine(processQueueAsync());
       AsyncOperation async = SceneManager.LoadSceneAsync(s);
        async.allowSceneActivation = false;

        while (true)
        {
            yield return null;

            Loadingprogress =processingcount+ async.progress;

                if (async.progress>=0.65f)
                {

                async.allowSceneActivation = true;
                processingcount = 0;
                Loadingprogress = 0;
                MaxLoadingprogress = 0;
                yield break;
                }

        }
    }

    string selectstage;
   public void loadgame(StageData stagedata,StageInformation info, PlayerData[] players)
    {
        SceneManager.LoadScene("Loading");
        selectstage = stagedata.ID;
        
        StartCoroutine(loadingGamesceneAsync(stagedata,info, players));
    }
    public void LoadPvP(S_PvpOpponent opponent, PlayerData[] players)
    {
        SceneManager.LoadScene("Loading");
        selectstage = "PvP";

        StartCoroutine(loadingPvPsceneAsync(opponent, players));
    }

    IEnumerator LoadBattleCharacters(PlayerData[] players, IReadOnlyList<CharacterData> enemies, string terrainName,BattleLoadResult result)
    {
        var ids=new List<string>();
        int playerCount = 0;
        foreach(PlayerData p in players)
        {
            if (p == null) break;

            ids.Add(p.id);
            playerCount++;
        }
        foreach(CharacterData e in enemies)
        {
            ids.Add(e.id);
        }
        List<GameObject> loaded = null;

        PushLoadTerrainRequest(terrainName, (data) => result.Terrain = data);
        PushCharactersloadrequest(ids, list => loaded = list);
        PushCharacterdbsLoadRequest(ids, list =>
        {
            for (int i = 0; i < playerCount; i++)
            {
                loaded[i].GetComponent<GameCharacter>().set_Character(list[i], players[i]);
                result.Stats.Add((list[i], players[i]));
            }
            for (int i = playerCount; i < list.Count; i++)
            {
                loaded[i].GetComponent<GameCharacter>().set_Character(list[i], enemies[i - playerCount]);
                result.Stats.Add((list[i], enemies[i - playerCount]));
            }
        }

        );
        PushCharacteranimatorsloadrequest(ids, list =>
        {
            for (int i = 0; i < list.Count; i++)    
                loaded[i].GetComponent<GameCharacter>().setAnimation(list[i]);
        });
        PushCharacterSFX("Hit", clip =>
        {
            foreach (GameObject obj in loaded)
                if (obj.TryGetComponent(out Character_Audio_Player audio))
                    audio.HitClip = clip;
        });
        yield return StartCoroutine(processQueueAsync());
        result.Characters = loaded;
        result.PlayerCount = playerCount;

    }
    const string PvpTerrainName = "Main0";   // PvP는 스테이지 정보가 없어 지형을 고정
    const float PvpTimeLimit = 90f;          // 시간 초과 = 공격 실패
    IEnumerator loadingPvPsceneAsync(S_PvpOpponent opponent, PlayerData[] players)
    {


        var r = new BattleLoadResult();
        yield return StartCoroutine(LoadBattleCharacters(players, opponent.Deck, PvpTerrainName, r));
        yield return StartCoroutine(loadingsceneAsync(StageSceneName));
        yield return new WaitUntil(() => Stage._stage != null);

        var s = new BattleSetup { PlayerDatas = players, Terrain = r.Terrain, TimeLimit = PvpTimeLimit, OpponentName = opponent.OpponentName };
        s.Players.AddRange(r.Players());
        s.EnemyTypes.AddRange(r.Enemies());
        var wave = new BattleWave();
        for (int i = 0; i < s.EnemyTypes.Count; i++) wave.Enemies.Add(i);
        s.Waves.Add(wave);

        s.Finished = result => OnPvPFinished(opponent, players, result == BattleResult.Win);

        s.PlayerStats = r.Stats.GetRange(0, r.PlayerCount);
        s.EnemyStats = r.Stats.GetRange(r.PlayerCount, r.Stats.Count - r.PlayerCount);
        Stage._stage.set_spawn_position_meter_by_viewport = 0.85f;   // PvP는 상대가 처음부터 화면 안에 보이게
        BackGroundAudioPlayer.instance.PlayBossBG();   // PvP는 보스전 곡
        Stage._stage.Begin(s);
    }

  
    IEnumerator loadingGamesceneAsync(StageData stagedata, StageInformation info, PlayerData[] players)
    {

        var r = new BattleLoadResult();
        yield return StartCoroutine(LoadBattleCharacters(players, info.SpawnCharacterList, info.TerrainDataName, r));
        yield return StartCoroutine(loadingsceneAsync(StageSceneName));
        yield return new WaitUntil(() => Stage._stage != null);

        Stage._stage.Begin(BattleSetup.FromStage(info, r.Players(), r.Enemies(), players, r.Terrain));

    }

    public void LoadTitle()
    {
        SceneManager.LoadScene("Loading");
        StartCoroutine(loadTtitleAsync());
    }
    IEnumerator loadTtitleAsync()
    {
        GameManager.instance.Account=null;
        GameManager.instance.DisConnectServer();
        yield return StartCoroutine(loadingsceneAsync("Title"));
    }
    public void ReLoadGame(StageInformation info, List<GameObject> characters, List<GameObject>Players, PlayerData[] playerdatas, GameObject Terrain)
    {
        SceneManager.LoadScene("Loading");
        StartCoroutine(ReloadingGamesceneAsync(info,characters, Players, playerdatas, Terrain));
    }
    string StageSceneName = "StageTest";
    IEnumerator ReloadingGamesceneAsync(StageInformation info,List<GameObject> characters, List<GameObject> Players, PlayerData[] playerdatas, GameObject Terrain)
    {
        yield return StartCoroutine(loadingsceneAsync(StageSceneName));

        yield return new WaitUntil(() => Stage._stage != null);

        Stage._stage.ResetStage(info,characters, Players, playerdatas, Terrain);
        DevLog.Log("리로딩 완료");
    }

    public void BackMainMenu(StageInformation info)
    {
        SceneManager.LoadScene("Loading");
      
        StartCoroutine(BackMainMenusceneAsync( info));
    }
    
     IEnumerator BackMainMenusceneAsync(StageInformation info)
    {
        yield return StartCoroutine(loadingsceneAsync("MainMenu"));
        yield return new WaitUntil(()=> Menu.instance!=null);
        if (selectstage.Contains("Main"))
        {
            Menu.instance.ActiveUI(Menu.instance.MainUI.gameObject);
            Menu.instance.StageUI.transform.parent.gameObject.SetActive(true);
            Menu.instance.ActiveUI(Menu.instance.StageUI.gameObject);
            Menu.instance.ActiveUI(Menu.instance.StageUI.MainStageSelectedUI);
            int n = int.Parse(selectstage.Substring(4, 1));
            Menu.instance.StageUI.MainStageSelectedUI.GetComponent<MainStageSelectedUI>().getStageinfo("Main", n);
        }
        else if (selectstage == "PvP")
        {
            // PvP 로비로 복귀. OpenButton이 로비를 다시 받아서 바뀐 점수가 바로 보임
            Menu.instance.ActiveUI(Menu.instance.MainUI.gameObject);
            Menu.instance.StageUI.transform.parent.gameObject.SetActive(true);
            Menu.instance.ActiveUI(Menu.instance.StageUI.gameObject);
            Menu.instance.StageUI.GetComponentInParent<PvpMenuUI>(true).OpenButton();
        }
        else
        {
            Menu.instance.ActiveMainMenu();
        }

      
       
        selectstage = null;
    }

    // LoadBattleCharacters 결과: 앞쪽 PlayerCount개 = 내 캐릭터, 나머지 = 적
    sealed class BattleLoadResult
    {
        public List<GameObject> Characters;

        public List<(CharacterInformation Info, CharacterData Data)> Stats = new();
        public int PlayerCount;
        public GameObject Terrain;

        public List<GameObject> Players()=> Characters.GetRange(0, PlayerCount);
        public List<GameObject> Enemies() => Characters.GetRange(PlayerCount, Characters.Count - PlayerCount);
    }
}
