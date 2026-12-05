using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

[Serializable]
public class UserAccountData
{
    public void initializelist()
    {
        Characterlist = new Dictionary<string, PlayerData>();
        Clist = new List<PlayerData>();
        Stagelist = new Dictionary<string, StageData>();
        itemlist = new Dictionary<string, item>();
    }

    [SerializeField]
    string _uid;
    public string uid { get { return _uid; } set { _uid = value; } }
    public string username;
    [SerializeField]
    int _accountlv;
    public int accountlv { get { return _accountlv; } set { _accountlv = value; } }
    [SerializeField]
    int _Max_Exp = 10;
    public int Max_Exp { get { return _Max_Exp; } set { _Max_Exp = value; } }
    public void getAccountEXP(int n)
    {
        bool LVUP=false;
        Exp += n;
        int tmp = MaxStamina;
        while (Exp >= Max_Exp)
        {
            LVUP = true;
            Exp -= Max_Exp;
            accountlv++;
            if (MaxStamina < 100)   // 100까지만 증가 (예전 > 100은 시작값 30에서 영원히 안 늘었음)
                MaxStamina++;
            Stamina += MaxStamina;
            if (Max_Exp < 600)
                Max_Exp += 10 * (accountlv - 1);

        }
        if (LVUP)
        {
            GameManager.instance.ActiveLVUpUI(accountlv, tmp, MaxStamina);
        }
    }
    [SerializeField]
    int _Exp;
    public int Exp { get { return _Exp; } set { _Exp = value; } }
    public string LastestConnect;

    public string MaxStageClearData;

    public string StarChracter;
    public GameObject StarCharacterModel { get; set; }

    #region itemlist

    [SerializeField]
    Dictionary<string, item> itemlist=new Dictionary<string, item>();

    public void SetMoney(int n)
    {
        if (itemlist.ContainsKey(ItemId.Money)) itemlist[ItemId.Money].Amount += n;
        else
        {
            itemlist.Add(ItemId.Money, new item() { itemid = ItemId.Money, Amount = n });

        }
    }
    public item GetMoney()
    {
        item money; if (itemlist.TryGetValue(ItemId.Money, out money)) return money;
        else
        {
            SetMoney(0);
            return itemlist[ItemId.Money];
        }
    }

    public void PushItemDicLoadRequest()
    {
        foreach(KeyValuePair<string,item> kvp in itemlist)
        {
            kvp.Value.data = LoadManager.instance.getitem(kvp.Value.itemid);
        }
    }

    public Dictionary<string, item> get_itemList()
    {
     
            return itemlist;
    }

    public item get_item(string id)
    {

        id = ItemId.Canonicalize(id);
        item d = null;
        itemlist.TryGetValue(id, out d);
        return d;
    }
    public void Delete_item(string id)
    {
        itemlist.Remove(ItemId.Canonicalize(id));
    }
    public void Add_item(ItemData d)
    {

        if (itemlist == null)
            itemlist = new Dictionary<string, item>();
        string id = ItemId.Canonicalize(d.id);
        itemlist.Add(id, new item() { data = d, itemid = id, Amount = 1 });
    }
    public bool set_item(item d)   // 반영했으면 true, 거부했으면 false
    {
        if (itemlist == null)
            itemlist = new Dictionary<string, item>();
        d.itemid = ItemId.Canonicalize(d.itemid);
        if (LoadManager.instance.getitem(d.itemid) == null)
        {
            DevLog.Log("비정상적인 데이터 입력을 발견, 입력을 종료합니다.");
            return false;
        }
    
        // 가진 것보다 많이 빼려고 하면 거부 (예전에는 음수 수량이 그대로 남았음)
        int owned = itemlist.TryGetValue(d.itemid, out item have) ? have.Amount : 0;
        if (owned + d.Amount < 0)
        {
            Debug.LogWarning($"아이템 부족: {d.itemid} 보유 {owned}, 변경 {d.Amount} → 거부");
            return false;
        }

        if (have != null)
        {
            have.Amount += d.Amount;
            if (have.Amount == 0)
                itemlist.Remove(d.itemid);
        }
        else
        {
            // 수량 0이어도 항목은 만듦 (원래 동작). LeftItemUI 등이 0개짜리 항목을 만들어 두고 get_item으로 읽음.
            // 여기서 0을 거르면 get_item이 null → 메뉴의 재화 표시에서 NullReferenceException (12/5 수정)
            itemlist.Add(d.itemid, d);
        }
        // foreach 도중 Remove하면 InvalidOperationException → 지울 키를 먼저 모은 뒤 삭제
        List<string> invalid = null;
        foreach (KeyValuePair<string, item> kvp in itemlist)
        {
            if (LoadManager.instance.getitem(kvp.Key) == null)
                (invalid ??= new List<string>()).Add(kvp.Key);
        }
        if (invalid != null)
        {
            DevLog.Log("비정상적인 데이터를 발견, 데이터를 삭제합니다.");
            foreach (string key in invalid)
                itemlist.Remove(key);
        }
        return true;
    }
    #endregion
    #region characterlist

    [NonSerialized]
    List<PlayerData> Clist = new List<PlayerData>();

    [SerializeField]
    Dictionary<string, PlayerData> Characterlist=new Dictionary<string, PlayerData>();
    public void DeleteCharacter(string uid)
    {
        Characterlist.Remove(CharacterContentMapping.Canonicalize(uid));
      
    }

    public void AddCharacter(PlayerData d)
    {
        d.id = CharacterContentMapping.Canonicalize(d.id);
        Characterlist.Add(d.id,d);
    }
   
    public Dictionary<string,PlayerData> get_CharacterList()
    {
       
            return Characterlist;
    }
    
    public void loadPlayerSprites()
    {
       
        foreach(KeyValuePair<string,PlayerData> kvp in Characterlist)
        {
            kvp.Value.charactersprite =
                LoadManager.instance.getcharactersprite(
                    kvp.Value.id);
        }
      
    }
   
    public void set_Character(PlayerData d)
    {
        d.id = CharacterContentMapping.Canonicalize(d.id);

        if (Characterlist.ContainsKey(d.id))
        {
            Characterlist[d.id] = d;
        }
        else
        {
            Clist.Add(d);
            Characterlist.Add(d.id, d);
            DevLog.Log("캐릭터 넣음");
        }

    }
    #endregion
    #region stagelist

    [SerializeField]
    Dictionary<string, StageData> Stagelist = new Dictionary<string, StageData>();
   
    public void DeleteStage(string id)
    {
        Stagelist.Remove(id);
    }
    public Dictionary<string, StageData> get_StageList()
    {
  
            return Stagelist;
    }
    public Dictionary<string, StageData> get_StageList(string s)
    {

        var kvps=new Dictionary<string, StageData>();

        foreach(KeyValuePair<string,StageData> kvp in Stagelist)
        {
       
            string key= kvp.Key;

            if (key.Contains(s))
            {
        
                kvps.Add(kvp.Key, kvp.Value);
            }
        }

        return kvps;
    }
    public StageData get_Stage(string s)
    {

        StageData d = null;

        if (Stagelist.TryGetValue(s, out d))
        {

            return d;
        }
        else
        {
            return null;
        }
    }
    public void set_Stage(StageData d)
    {

        if (Stagelist.ContainsKey(d.ID))
        {
            DevLog.Log(d.ID + "변경됨");
            Stagelist[d.ID] = d;
           
        }
        else
        {
            DevLog.Log(d.ID+ "추가됨");
            Stagelist.Add(d.ID, d);
           
        }
    }
    #endregion

    [SerializeField]
    public bool TutorialClear1;
    [SerializeField] public bool TutorialClear2;
    [SerializeField]
    int _MaxStamina;
    public int MaxStamina { get { return _MaxStamina; } set { _MaxStamina = value; } }
    [SerializeField]
    int _Stamina;
    public int Stamina { get { return _Stamina; } set { _Stamina = value; } }

    [SerializeField]
    float _StaminaTimer;

    public float StaminaTimer { get { return _StaminaTimer; } set { _StaminaTimer = value; } }
    public PlayerData[] PDatalist { get; set; }

    public void AccountUpdate()
    {
        if (Stamina < MaxStamina)
        {
            if (_StaminaTimer > 0)
                _StaminaTimer -= Time.deltaTime;
            else
            {
                _StaminaTimer = global.StaminaCreateTime;

               Stamina++;
             
            }
        }
    }

    #region network
    internal void NormalizeCharacterIds()
    {
        // Preflight before changing keys or progress objects; never merge aliases.
        var normalized = new Dictionary<string, PlayerData>();
        foreach (var pair in Characterlist)
        {
            string id = pair.Value != null && !string.IsNullOrEmpty(pair.Value.id)
                ? pair.Value.id : pair.Key;
            id = CharacterContentMapping.Canonicalize(id);
            if (normalized.ContainsKey(id))
                throw new InvalidOperationException("Duplicate logical character ID: " + id);
            normalized.Add(id, pair.Value);
        }
        StarChracter = CharacterContentMapping.Canonicalize(StarChracter);
        foreach (var pair in normalized)
            CharacterContentMapping.NormalizeData(pair.Value);
        // Retain the dictionary object exposed by get_CharacterList().
        Characterlist.Clear();
        foreach (var pair in normalized)
            Characterlist.Add(pair.Key, pair.Value);
    }

    public UserAccountDataNetworkMember ReturnNetworkMember()
    {
        NormalizeCharacterIds();
        var a= new UserAccountDataNetworkMember()
        {
            _uid = this._uid,
            username = this.username,
            _accountlv = this.accountlv,
            _Max_Exp = this._Max_Exp,
            _Exp = this._Exp,
            _MaxStamina = this._MaxStamina,
            LastestConnect = this.LastestConnect,
            MaxStageClearData = this.MaxStageClearData,
            StarChracter = CharacterContentMapping.Canonicalize(this.StarChracter),
          Stagelist=new List<StageData>(),
          Characterlist=new List<PlayerData>(),
          Itemlist=new List<item>(),
            TutorialClear1 = this.TutorialClear1,
            TutorialClear2 = this.TutorialClear2,
            _Stamina = this._Stamina,
            _StaminaTimer = this._StaminaTimer

        };
        foreach(KeyValuePair<string, PlayerData> kvp in Characterlist)
        {
            a.Characterlist.Add(CharacterContentMapping.NormalizeData(kvp.Value));
        }
        foreach (KeyValuePair<string, StageData> kvp in Stagelist)
        {
            a.Stagelist.Add(kvp.Value);
        }
        foreach (KeyValuePair<string, item> kvp in itemlist)
        {
            a.Itemlist.Add(kvp.Value);
        }
        return a;
     
    }
    public void GetNetworkMember(UserAccountDataNetworkMember member)
    {
        CharacterContentMapping.NormalizeData(member);
        _uid = member._uid;
        username = member.username;
        _accountlv = member._accountlv;
        _Max_Exp = member._Max_Exp;
        _Exp = member._Exp;
        _MaxStamina = member._MaxStamina;
        LastestConnect = member.LastestConnect;
        MaxStageClearData = member.MaxStageClearData;
        StarChracter = member.StarChracter;
    
        TutorialClear1 = member.TutorialClear1;
        TutorialClear2 = member.TutorialClear2;
        _Stamina = member._Stamina;
        _StaminaTimer = member._StaminaTimer;
        itemlist.Clear();
        Characterlist.Clear();

        foreach (PlayerData kvp in member.Characterlist)
        {
            Characterlist.Add(kvp.id,kvp);
        }
        foreach (StageData kvp in member.Stagelist)
        {
            if(Stagelist.ContainsKey(kvp.ID))
            {
                Stagelist[kvp.ID] = kvp;
            }
            else
                Stagelist.Add(kvp.ID, kvp);
        }
        foreach (item kvp in member.Itemlist)
        {
            kvp.itemid = ItemId.Canonicalize(kvp.itemid);
            itemlist[kvp.itemid] = kvp;
        }
    }
    #endregion

}

public class global
{
    public static int StaminaCreateTime = 300;
   
}