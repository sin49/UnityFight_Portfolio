using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;



public class Stage : MonoBehaviour, Character_observer, StageBroadCaster
{


    BattleSetup Setup;
    public readonly CharacterRoster roster = new CharacterRoster();
    public TargetSelector Targets { get; set; }


    public int WaveCount => Setup != null ? Setup.Waves.Count : 0;   // 전투 시작 전엔 0
    public string OpponentName => Setup != null ? Setup.OpponentName : null;   // null이면 PvE
    public GameObject PullingChrObjList;
    public List<GameCharacter> PullingChrList = new List<GameCharacter>();

    public void Begin(BattleSetup setup)
    {
        Setup = setup;
        info = setup.Stage;
        Players = setup.Players;
        Enemies = setup.EnemyTypes;
        PlayerDatas = setup.PlayerDatas;
        if (setup.Terrain != null)
        {
            Terrain = setup.Terrain;
        }
        Fx.Open();
        initializeStage();
        Began?.Invoke();   // HUD가 씬에 적힌 예전 값 대신 이 전투 값으로 바로 바뀌게
        StartCoroutine(StageStarter());

    }

    private void Update()
    {
        if (battlerunnig)
        {
            flow.Tick(Time.deltaTime, PlayerCreated.Count, EnemyCreated.Count);
            TerrainGenerate();
        }
    }
    public void AddPullingChrList(GameCharacter character)
    {
        character.transform.SetParent(Stage._stage.PullingChrObjList.transform);

        PullingChrList.Add(character);
    }
    public GameCharacter GetCharacterFromPullingList(int type)
    {

        for (int i = PullingChrList.Count - 1; i >= 0; i--)
        {
            var c = PullingChrList[i];
            if (c.SpawnType == type)
            {
                PullingChrList.RemoveAt(i);
                c.name += "+";

                c.gameObject.SetActive(true);
                return c;
            }
        }

        return null;

    }
    public static Stage _stage = null;

    public PvpResultUI PvpResult;
    private void Awake()
    {
        _stage = this;
        Targets = new TargetSelector(roster);
        BackGroundAudioPlayer.instance.PlaystageBG();
        WinCanvas.transform.parent.gameObject.SetActive(false);
        LoseCanvas.SetActive(false);
    }

    #region UI
    //icon
    public CharacterGameStatusUI[] icon_ui_list = new CharacterGameStatusUI[5];
    public Canvas slider_Canvas;
    public Canvas font_Canvas;
    public Canvas Pause_Canvas;
    public GameObject CHRslider;

    List<character_slider> CHRslider_create = new List<character_slider>();
    public GameObject Damage_font_Enemy;
    public GameObject Damage_font_Player;
    List<GameObject> Damage_font_pulling_Enemy = new List<GameObject>();
    List<GameObject> Damage_font_pulling_Player = new List<GameObject>();
    public BossHpBar bossHpBar;
    void create_slider(GameCharacter gc)
    {
        character_slider h = Instantiate(CHRslider, slider_Canvas.transform).GetComponent<character_slider>();
        CHRslider_create.Add(h);
        gc.AddObserver(h);
        // 같은 모델끼리 싸우는 PvP에서도 팀이 바로 보이게: 아군 청록, 적 주황
        var fill = h.HP_slider != null ? h.HP_slider.GetComponent<UnityEngine.UI.Slider>()?.fillRect : null;
        var img = fill != null ? fill.GetComponent<UnityEngine.UI.Image>() : null;
        if (img != null) img.color = gc.T == Team.Player ? new Color(0.25f, 0.85f, 0.75f) : new Color(1f, 0.55f, 0.2f);

    }
    void pulling_HPbar(GameCharacter gc)
    {
        foreach (character_slider a in CHRslider_create)
        {
            if (a.Character_transform == gc.gameObject)
            {
                a.update_information(gc.current_hp, gc);
                a.gameObject.SetActive(true);
            }
        }
    }
    public Damage_font pulling_damage_font(Team T)
    {
        GameObject obj = null;
        List<GameObject> Damage_Font_List;
        GameObject damage_font;
        if (T == Team.Enemy)
        {
            damage_font = Damage_font_Enemy;
            Damage_Font_List = Damage_font_pulling_Enemy;
        }
        else
        {
            damage_font = Damage_font_Player;
            Damage_Font_List = Damage_font_pulling_Player;
        }
        for (int i = 0; i < Damage_Font_List.Count; i++)
        {
            if (!Damage_Font_List[i].activeSelf)
            {
                obj = Damage_Font_List[i];
                obj.SetActive(true);
                break;
            }
        }
        if (obj == null)
        {
            obj = Instantiate(damage_font, font_Canvas.transform);
            Damage_Font_List.Add(obj);
        }
        return obj.GetComponent<Damage_font>();
    }
    #endregion

    #region 스테이지 진행


    BattleFlow flow;

    bool battlerunnig;

    public event System.Action<int> SecondsLeftChanged;
    public event System.Action Began;

    public float left_time => flow != null ? flow.TimeLeft : Setup != null ? Setup.TimeLimit : MaxLeftTime;
    float MaxLeftTime = 180;
    public GameObject UICanvas;
    public GameObject StartText;
    public GameClearUI WinCanvas;
    public TextMeshProUGUI ClearLVText;
    public GameObject LoseCanvas;
    public StageInformation info;
    int PlayerDieCount = 0;
    PlayerData[] PlayerDatas;
    public TextMeshProUGUI RoundText;
    public int current_round_number = 0;
    public float WaveChangeWaitTIme = 3.5f;

    void ShowUltimate(GameCharacter c, string skill)
    {
        pulling_damage_font(Team.Player).set_text("<size=150%>" + skill + "</size>", c.transform);
    }

    public void ReTryStage()
    {
        if (Setup.Stage == null)
        {
            BackStage();
            return;
        }

        Time.timeScale = 1;
        if (GameManager.instance.Account.Stamina >= info.StaminaNeed)
            LoadManager.instance.ReLoadGame(info, Enemies, Players, PlayerDatas, Terrain);
        else
        {

            BackStage();
        }
    }
    public void BackStage()
    {
        Time.timeScale = 1;
        LoadManager.instance.BackMainMenu(info);
    }
    public void ResetStage(StageInformation info, List<GameObject> characters, List<GameObject> Players, PlayerData[] playerdata, GameObject Terrain)
    {
        Begin(BattleSetup.FromStage(info, Players, characters, playerdata, Terrain));
    }



    void initializeStage()
    {
        var startLabel = StartText.GetComponent<TMPro.TextMeshProUGUI>();
        if (startLabel != null)
            startLabel.text = OpponentName != null ? "<size=60%>VS</size>\n" + OpponentName : "GAME START";
        StartText.gameObject.SetActive(true);

        current_round_number = 1;
        Pause_Canvas.gameObject.SetActive(true);
        initailizeField();

        set_CenterPoint_viewport();

    }

    bool active_player()
    {
        foreach (GameCharacter player in PlayerCreated)
        {
            player.active_obj();
        }
        return true;
    }
    bool active_enemy()
    {
        foreach (GameCharacter enemy in EnemyCreated)
        {
            enemy.active_obj();
        }
        return true;
    }
    void OnWaveRequested(int wave)
    {
        current_round_number = wave;
        create_enemy_List(wave);
        create_enemy();
        if (wave > 1)
        {
            active_enemy();
        }
    }

    void OnWaveCleared(int wave)
    {

        current_round_number=wave+ 1;
        notifyObserver();
        if (Setup.WaveHasBoss(wave+1))
        {
            BossWarningBanner.Ensure(BossWarningText);
            BossWarningText.gameObject.SetActive(true);
            Sfx.Play("boss_warning");
            BackGroundAudioPlayer.instance.PlayBossBG();
        }
        else
        {
            RoundText.text = "Round " + (wave + 1) + "/" + Setup.Waves.Count;
            RoundText.gameObject.SetActive(true);
        }
    }
    void OnBattleEnded(BattleResult result)
    {
        battlerunnig = false;
        Sfx.Play(result == BattleResult.Win ? "victory" : "defeat");
        Fx.ClearAll();
        DeActiveCharacter();
        UICanvas.SetActive(false);
        font_Canvas.gameObject.SetActive(false);
        slider_Canvas.gameObject.SetActive(false);
        Pause_Canvas.gameObject.SetActive(false);
        if(Setup.Finished != null)
        {
            Setup.Finished(result);
            return;
        }
        if (result == BattleResult.Win)
        {
            StageClear();
        }
        else
        {
            LoseCanvas.SetActive(true);
        }

    }
    IEnumerator StageStarter()
    {
        yield return create_player();
        flow= new BattleFlow(Setup.Waves.Count, Setup.TimeLimit, WaveChangeWaitTIme);
        flow.WaveRequested += OnWaveRequested;
        flow.WaveCleared += OnWaveCleared;
        flow.SecondsLeftChanged += s => SecondsLeftChanged?.Invoke(s);
        flow.Ended += OnBattleEnded;
        flow.Start();

        UICanvas.SetActive(true);
        StartText.gameObject.SetActive(true);

        yield return new WaitForSeconds(0.25f);
        notifyObserver();
        yield return new WaitForSeconds(0.75f);
        active_player();
        active_enemy();
        battlerunnig = true;
    }
    void DeActiveCharacter()
    {
        foreach (GameCharacter player in PlayerCreated)
        {
            player.deactive_chr();
        }
        foreach (GameCharacter enemy in EnemyCreated)
        {
            enemy.deactive_chr();
        }
    }
    
    StageMission stagemisionClear(StageMission s)
    {
        switch (s.mission)
        {
            case StageMissionEnum.clear:
                s.Clear = true;
                break;
            case StageMissionEnum.minLimit_120:
                if (MaxLeftTime - left_time < 120)
                    s.Clear = true;
                break;
            case StageMissionEnum.PlayerDeath_0:
                if (PlayerDieCount == 0)
                    s.Clear = true;
                
                break;
        }
        return s;
    }
    void StageClear()
    {
        DevLog.Log("라운드 종료");

        font_Canvas.gameObject.SetActive(false);
        slider_Canvas.gameObject.SetActive(false);
        DeActiveCharacter();
        ClearLVText.text = "";
        var a = GameManager.instance.Account.get_Stage(info.ID).stagemission;

        List<item> litemist = new List<item>();
       
        foreach (StageReward reward in info.rewardlist)
        {
            float rand = Random.Range(0f, 1f);   // 정수 버전 Range(0, 1)은 항상 0이었음
            if (reward.per >= 1f || rand < reward.per)   // float Range는 1.0도 나올 수 있어서 100%는 따로
            {

                litemist.Add(reward.item);
                DevLog.Log("Reward+=" + reward.item.itemid);
            }
        }
        WinCanvas.getStageReward(litemist);
        WinCanvas.getPlayerData(PlayerDatas, info.StaminaNeed * 20);
        //코루틴으로 바꾸고 yield return으로 처리 아니면 다 집어 넣기
        StartCoroutine(GameManager.instance.saveAccountcorutine(() =>
        {
           
            for (int n = 0; n < PlayerDatas.Length; n++)
            {
                
                    PlayerDatas[n].getEXP(info.StaminaNeed * 20);

                    GameManager.instance.Account.set_Character(PlayerDatas[n]);
                
            }
            GameManager.instance.Account.Stamina -= info.StaminaNeed;
            GameManager.instance.Account.getAccountEXP(info.StaminaNeed);
            foreach (item i in litemist) {
                GameManager.instance.Account.set_item(i);
            }
            for (int n = 0; n < a.Count; n++)
            {
                stagemisionClear(a[n]);   // 조건을 만족할 때만 Clear (이미 깬 미션은 그대로 유지)
                if (a[n].Clear)
                {
                    ClearLVText.text += "★";
                    if (ClearLVText.text.Length == 1)
                        ClearLVText.text += "\n";
                }
            }

            string currentID = info.ID;
            string[] split = currentID.Split('-'); // "Main0-0"을 "Main0"과 "0"으로 분리
            if (split.Length == 2)
            {
                if (int.TryParse(split[1], out int stageNum))
                {
                    string nextStageID = split[0] + "-" + (stageNum + 1); // "Main0-1" 생성
                    var nextStage = GameManager.instance.Account.get_Stage(nextStageID);
                    if (nextStage != null)
                    {
                        nextStage.stagelock = false; // 다음 스테이지 잠금 해제
                    }
                }
            }

            WinCanvas.transform.parent.gameObject.SetActive(true);
        }));

    }
    #endregion

    #region 이펙트 관리

    #endregion

    #region 캐릭터 생성

    List<int> EnemySpawn;
    public spawn_point Player_spawn_point;
    public spawn_point Enemy_spawn_point;

    public TextMeshProUGUI BossWarningText;
     List<GameObject> Enemies;
 
     List<GameObject> Players;

    public List<GameCharacter> EnemyCreated = new List<GameCharacter>();

    public List<GameCharacter> PlayerCreated = new List<GameCharacter>();

    bool create_player()
    {

        for (int n = 0; n < Players.Count; n++)
        {
            if (Setup.PlayerStats != null)
                Players[n].GetComponent<GameCharacter>().set_Character(Setup.PlayerStats[n].Info, Setup.PlayerStats[n].Data);
            GameCharacter chr =Instantiate(Players[n]).GetComponent<GameCharacter>();
            PlayerCreated.Add(chr); roster.Add(chr, Team.Player);
            Player_spawn_point.spawn(chr);
            chr.gameObject.layer = 6;
            chr.UltimateStarted += ShowUltimate;
            chr.T = Team.Player;
            var a = icon_ui_list[4 - n];
            chr.AddObserver(this);
            create_slider(chr);

            a.enable_icon_ui(chr);
            chr.AddObserver(a);

        }
        return true;
     }
    bool create_enemy_List(int roundnumber)
    {
        if (EnemySpawn == null)
            EnemySpawn = new List<int>();
        
            EnemySpawn.Clear();

      EnemySpawn.AddRange(Setup.Waves[roundnumber - 1].Enemies);

      
        return true;
    }
    bool create_enemy( )
    {
        Ray ray = GameCamera.ViewportPointToRay(new Vector3(set_spawn_position_meter_by_viewport, 0.5f, 0));
        Plane ground = new Plane(Vector3.up, Enemy_spawn_point.transform.position);
        if (ground.Raycast(ray, out float dist))
        {
            Vector3 p = ray.GetPoint(dist);
            Enemy_spawn_point.transform.position = new Vector3(Enemy_spawn_point.transform.position.x, Enemy_spawn_point.transform.position.y, p.z);
        }
        Enemy_spawn_point.reset_spawn_index();
        for (int n = 0; n < EnemySpawn.Count; n++)
        {
            int type=EnemySpawn[n];

            GameCharacter chr = GetCharacterFromPullingList(type);
            bool isNew = chr == null;   // 아래에서 chr가 채워지므로 미리 기억
            if (isNew)
            {
                if(Setup.EnemyStats != null)
                    Enemies[type].GetComponent<GameCharacter>().set_Character(Setup.EnemyStats[type].Info, Setup.EnemyStats[type].Data);
                chr = Instantiate(Enemies[type]).GetComponent<GameCharacter>();
                chr.SpawnType = type;
                chr.ApplyVariant(Setup.VariantOf(type));   // 배율은 spawn()의 재활성화 → Initialized에서 반영
            }
            
            chr.T = Team.Enemy;
            chr.gameObject.layer = 7;
         
            chr.set_pulling();
            EnemyCreated.Add(chr); roster.Add(chr, Team.Enemy);
            Enemy_spawn_point.spawn(chr);
            if(chr.IsBoss)
            {
               bossHpBar.Bind(chr);
               Fx.Attach("BossAura", chr.transform, Vector3.zero);   // 보스인 걸 계속 알 수 있게 몸에 붙는 오라
            }
            if (isNew) chr.AddObserver(this);
            if (!chr.IsBoss)
            {
                if (isNew) create_slider(chr);
                else pulling_HPbar(chr);
            }

        }
        return true;
    }

    #endregion
    #region 화면
    [UnityEngine.Range(0.5f, 1.5f)]
    public float set_spawn_position_meter_by_viewport=1.15f;
    public float viewport_snab_meter_z;
    public Camera GameCamera;
    public Vector3 screenCenter; 
    public Vector3 viewportCenter;
   public void set_CenterPoint_viewport()
    {
        viewportCenter = new Vector3(0.5f, 0.5f, 10 + (1.0f / Mathf.Tan(GameCamera.transform.rotation.x)));
        screenCenter = GameCamera.ViewportToWorldPoint(viewportCenter);
    }
  
    #endregion

    #region 테라인 생성
    public GameObject current_Field;
    GameObject Terrain;
    GameObject next_Field;
    float Field_Length;
    List<GameObject> Field_pulling = new List<GameObject>();
    public Transform FieldTransform;
    void initailizeField()
    {
        if (Terrain != null)
        {
            current_Field = Instantiate( Terrain);

            current_Field.gameObject.SetActive(true);
        }
             
        Terrain t = current_Field.GetComponent<Terrain>();
        Field_Length = t.terrainData.size.z;
        if (!Field_pulling.Contains(current_Field)) 
            Field_pulling.Add(current_Field);
       
            current_Field.transform.position = new Vector3(-20,0,-25);

        next_Field = null;
    }
    void TerrainGenerate()
    {

        if (next_Field != null && Stage._stage.screenCenter.z >= next_Field.transform.position.z + next_Field.transform.position.z / 4)
        {
           
            current_Field.SetActive(false);
            current_Field = next_Field;
            next_Field = null;
        }
        if (next_Field == null && Stage._stage.screenCenter.z >= current_Field.transform.position.z)
        {
            (next_Field = pulling_Field()).transform.position = current_Field.transform.position + Vector3.forward * Field_Length;
        }
    }
        
    GameObject pulling_Field()
        {
            foreach (GameObject obj in Field_pulling)
            {
                if (!obj.activeSelf)
                {
                    obj.SetActive(true);
                    return obj;
                }
            }
            var NewField = Instantiate(current_Field, FieldTransform);
            Field_pulling.Add(NewField);
            return NewField;
        }

        #endregion

    #region 옵저빙
    public void update_information(int a, GameCharacter character)
    {
        
        if (a > 0)
            return;
   
        switch (character.T)
        {
            case Team.Player:
                PlayerCreated.Remove(character);
                roster.Remove(character, Team.Player);

                PlayerDieCount++;
               
                break;
            case Team.Enemy:
                EnemyCreated.Remove(character);
                roster.Remove(character, Team.Enemy);
                break;
        }
        
    }
    List<StageObserver> Observers;
    public void AddObserver(StageObserver s)
    {
        if (Observers == null)
            Observers = new List<StageObserver>();
        Observers.Add(s);
    }

    public void DeleteObserver(StageObserver s)
    {
        Observers.Remove(s);
    }

    public void notifyObserver()
    {
        if (Observers == null)
            Observers = new List<StageObserver>();
        foreach (StageObserver observer in Observers)
        {
            observer.UpdateInformation(current_round_number);
        }
    }
    #endregion

    #region DebugMode
    public void allCharacterRecoverStart()
    {
      
        StartCoroutine(allCharacterRecoverCoroutine());
    }
   public void allEnemyKill()
    {
        for(int n=EnemyCreated.Count-1;n>=0; n--)
        {
            EnemyCreated[n].execute_Hit_handler(9999);
        }
       
    }
    public void allPlayerSpFull()
    {
        foreach (GameCharacter player in PlayerCreated)
        {
            player.gain_LBgauge(100) ;
        }
    }
    public void allPlayerSpRecover(float f)
    {
        foreach (GameCharacter player in PlayerCreated)
        {
            player.gain_LBgauge(f);
        }
    }
    public void allPlayerKill()
    {
        foreach (GameCharacter player in PlayerCreated)
        {
            player.execute_Hit_handler(9999); ;
        }
    }
    IEnumerator allCharacterRecoverCoroutine()
    {
        while (true)
        {
            yield return null;
            foreach(GameCharacter player in PlayerCreated)
            {
                player.execute_Heal_handler(player.MAX_hp);
            }
            foreach(GameCharacter Enemy in EnemyCreated)
            {
                Enemy.execute_Heal_handler(Enemy.MAX_hp);
            }
        }
    }
    #endregion

}
