
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public class GameCharacter : _GameOBj, Character,ITargetable {

    protected override void Awake()
    {
        base.Awake();
        s = Stage._stage;

    }
    // Update is called once per frame
    protected void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        if (!checker())
        {
            if(object_activasion&& !isDie&& action!=null)
                action.Tick(dt, false, false);
            return;
        }

        execute_frame_handler();

            set_target();


        bool inrange = false;
        if (chasing_target != null)
        {
            if (target_distance > information.distancenumber)
            {
                execute_Handler(Move_handler);

            }

            else
            {
                inrange = true;
                is_target_on_distance = true;

                rgd.linearVelocity=new Vector3(0, rgd.linearVelocity.y, 0);
                if (is_animation)
                {
                    C_ani.stop_move_animation();
                }
              
            }
           
        }
        action.Tick(dt, true, inrange);

        #region backup

        //} else if (target_distance == 9999)

        #endregion
    }

    // Animator가 포즈를 쓴 뒤에 모델(자식)을 본체 기준 위치로 고정
    void LateUpdate()
    {
        if (model == null) return;
        model.localPosition = modelOffset;
        model.localRotation = Quaternion.identity;
    }
    #region 캐릭터

    public int SpawnType=-1;

    public string ID;
    public string chr_name;
    public Sprite chr_sprite;
    [SerializeField]
    int LV;
    [SerializeField]
    int grade;

    CharacterData data;
    #endregion
    #region 능력치
    public List<StatusEffect> StautusEffectList;
    public CharacterInformation information { get { return _information; }set { _information = value; } }
    [SerializeField]
     CharacterInformation _information;
    public Team T { get; set; }
    public int MAX_hp;

    [SerializeField]
    Vector3 modelOffset=new Vector3(0, -1, 0);
    Transform model;
    [SerializeField]
    protected int _ATK;
    public int ATK { get { return _ATK; } set { _ATK = value; } }
    public int current_atk;

    public int current_hp;

    public float HitteDamageNumber=1;

    #region 데이터 불러오기
    public void set_Character(CharacterInformation c, CharacterData d)
    {
        CharacterContentMapping.NormalizeData(c);
        CharacterContentMapping.NormalizeData(d);
        if (d is PlayerData p) c.getSkillLV(p);
        chr_name = c.name;
        LV = d.LV;
        ID = CharacterContentMapping.Canonicalize(d.id);
     
        chr_sprite = d.charactersprite;
        _information = c;
        MAX_hp = information.BaseHP + Mathf.RoundToInt(LV * information.HP_Grownth * grade);
        ATK = information.BaseATK + Mathf.RoundToInt(LV * information.ATK_Grownth * grade);

        if (grade == 0)
            grade = 1;

    }
    public void GetEffect(ParticleSystem Hitparticle, ParticleSystem Dieparticle)
    {
        HitEffect = Hitparticle;
        DieEffect = Dieparticle;
    }

    #endregion

    #endregion
    #region 초기화

    protected override void Initialized()
    {
        
        ID = CharacterContentMapping.Canonicalize(ID);
        CharacterContentMapping.NormalizeData(_information);
        base.Initialized();

        MAX_hp = Mathf.RoundToInt((information.BaseHP +LV * information.HP_Grownth * grade) * hpRate);
        ATK = Mathf.RoundToInt((information.BaseATK + (LV * information.ATK_Grownth * grade)) * atkRate);
        LB_gauge_gain = 10;
        current_hp = MAX_hp;
        current_atk = ATK;
        var a = this.GetComponent<CapsuleCollider>();
        if(transform.childCount > 0) { 
            model = transform.GetChild(0);
            model.localPosition = modelOffset;
            model.localRotation = Quaternion.identity;
        }

        HitteDamageNumber = 1;
        deadbody_duration = 0.5f;
        rgd.freezeRotation = true;
        initialize_target();
        initialize_action();
        LB_gauge = 0;
        if (is_animation)
            initialize_animation();
        particle_System = this.GetComponent<Character_Particle_System>();
        TryGetComponent(out AudioPlayer);
        StautusEffectList = new List<StatusEffect>();
    }

    #endregion
    #region 활성화
    public override void active_obj()
    {
        base.active_obj();
        if (is_animation)
        {
            C_ani.set_animation_speed(1);
        }
    }
    public override void deactive_chr()
    {
        base.deactive_chr();
        action.Reset();
        if (is_animation)
        {
            C_ani.set_animation_speed(0);
        }
    }
    void CancelAction()
    {
        if (action != null)
            action.Cancel();
        if(is_animation)
        {
            C_ani.stop_current_animation();
        }
    }
    #endregion
    #region 피격 & 회복 처리
    public void set_pulling()
    {
        is_pulling = true;
    }
    void Die()
    {
 
        isDie = true;
          action.Reset(); 
        Sfx.Play("die", 0.5f);
        if (is_pulling)
            Stage._stage.AddPullingChrList(this);

        rgd.linearVelocity = Vector3.zero;
       
    }
    protected override void _Destroy()
    {
        base._Destroy();
        if (deadbody_duration <= 0)
            particle_System.CreateDieEffect();
    }
    void hitted(int a)
    {
        if (a == 0)
            return;
        
        current_hp -=Mathf.RoundToInt( a*HitteDamageNumber);

        create_damage_font(a);
        notifyObserver();

        if (current_hp <= 0)
        {

            current_hp = 0;
            Die();

            return;
        }
        
    }
    void create_damage_font(int a)
    {
        Damage_font font = s.pulling_damage_font(T);
        font.set_font(a, this.transform);
    }
    public void heal(int a)
    {
        if ((current_hp += a) > MAX_hp)
            current_hp = MAX_hp;
        notifyObserver();
    }
    #endregion
    #region 상태 효과 처리
    float forceTimer;
  public  bool focused;
    public override void forced(Vector3 vec, float forced_time)
    {
        CancelAction();
        forceTimer = forced_time;
        frame_handelr.Add(() =>
        {
            forceTimer -= Time.deltaTime;
            set_cant_handle_time(forceTimer);
            if (forceTimer <= 0)
                return true;
            else
                return false;
        });
        base.forced(vec, forced_time);
    }
   
    #endregion
    #region 옵저버
    Stage s;
    List<Character_observer> MyObserver = new List<Character_observer>();
    public void AddObserver(Character_observer s)
    {
        MyObserver.Add(s);
        s.update_information(current_hp, this);
    }

    public void DeleteObserver(Character_observer s)
    {
        MyObserver.Remove(s);
    }
  
    public void notifyObserver()
    {
        foreach (Character_observer s in MyObserver)
        {
            s.update_information(current_hp, this);
        }
    }
    #endregion
    #region 행동
    float action_delay = 1f;


    CharacterActionController action;
    List<IBattleAction> rotationBuffer = new List<IBattleAction>();



  

    public bool Auto_LB;

    public void GetStatus(StatusEffect b)
    {

        StautusEffectList.Add(b);
        frame_handelr.Add(b.invoke);
    }
   
    void initialize_action()
    {

        LimitBurst = information.LB;
        if(action != null)
        {
            action.Reset();
            return;
        }
        rotationBuffer.Clear();
        foreach (string s in information.actionset)
        {
            if (s.Contains("skill"))
            {
                rotationBuffer.Add(information.skills[int.Parse(s.Substring(5)) - 1]);
            }
            else
            {
                rotationBuffer.Add(information.normalattack);
            }
        }
        action=new CharacterActionController(rotationBuffer, action_delay);
        action.WindupStarted += OnWindupStarted;
        action.Executed += OnActionExecuted;
        action.UltimateExecuted += OnUltimateExecuted;
    }
    void OnWindupStarted(IBattleAction a)
    {
        transform.LookAt(new Vector3(chasing_target.transform.position.x, this.transform.position.y, chasing_target.transform.position.z));
        if(is_animation)
        {
            C_ani.active_action_animation((Character_action)a);
            
        }
        BattleMetricsRecorder.CountAction();
    }
    void OnActionExecuted(IBattleAction a)
    {
        var act=(Character_action)a;
        act.Invoke(current_atk, this);
        if(AudioPlayer != null)
        {
            AudioPlayer.PlayHitClip(act);
        }
     if(chasing_target != null)
        {
            Vector3 hitPos = this.transform.position + (this.transform.position -
                chasing_target.transform.position) / 2 * -1;
            particle_System.CreateHitEffect(hitPos);
            if (act.action_name != "normal") Fx.Spawn("HitSkill", hitPos + Vector3.up * 0.5f, 1.5f);   // 스킬은 이펙트 하나 더
        }
        gain_LBgauge();
        notifyObserver();
    }
    void OnUltimateExecuted(IBattleAction a)
    {
        var act = (Character_action)a;
        act.Invoke(current_atk, this);
        if (AudioPlayer != null) AudioPlayer.PlayHitClip(act);
        if (chasing_target != null)   // 캐릭터마다 다른 필살기 타격 (Resources/Fx/Ultimate_<id>)
            Fx.SpawnFor("Ultimate", ID, chasing_target.transform.position + Vector3.up, 2f);
        notifyObserver();
    }

  

    
    #endregion
    #region 필살기
    public bool is_LB_can_use_anywhere;
    public float LB_gauge { get; set; }
    
    public readonly float LB_gauge_max = 100;
    public event Action<GameCharacter, string> UltimateStarted;

    float LB_gauge_gain;
    bool on_LB;
    bool start_lb;
    Character_action LimitBurst;

   void gain_LBgauge()
    {
        if (LB_gauge < LB_gauge_max)
            LB_gauge += LB_gauge_gain;
        else
            return;
        if (LB_gauge > LB_gauge_max)
            LB_gauge = LB_gauge_max;
    }
    public void gain_LBgauge(float gain)
    {
        if (LB_gauge < LB_gauge_max)
            LB_gauge += gain;
        else
            return;
        if (LB_gauge > LB_gauge_max)
            LB_gauge = LB_gauge_max;
        notifyObserver();
    }
    public void use_LB()
    {
        if(LB_gauge<LB_gauge_max||LimitBurst==null||LimitBurst.action==null)
            return;
        if (!action.TryStartUltimate(LimitBurst))
            return;
        if (is_animation)
            C_ani.active_action_animation(LimitBurst);

        UltimateStarted?.Invoke(this, LimitBurst.skillname);
        Sfx.Play("ultimate_cast");
        Fx.Spawn("UltimateCast", transform.position, 1.5f);

        LB_gauge = 0;
        notifyObserver();
        
    }
   
    #endregion
    #region 핸들러
    List<Action> Move_handler = new List<Action>();
    List<Action<int>> Hitted_Handler = new List<Action<int>>();
    List<Action<int>> Healed_Handler = new List<Action<int>>();
    List<Func<bool>> frame_handelr = new List<Func<bool>>();



   

    public void register_frame_handler(Func<bool> a)
    {
        frame_handelr.Add(a);
    }
    void execute_Handler(List<Action> handler)
    {
        foreach (Action action in handler)
        {
            action.Invoke();
        }
    }
    void execute_Handler(List<Action<int>> handler,int n)
    {
        foreach (Action<int> action in handler)
        {
            action.Invoke(n);
        }
    }
   
    
    void execute_frame_handler()
    {
        for (int n = 0; n < frame_handelr.Count; n++)
        {
            if (frame_handelr[n].Invoke())
            {
                frame_handelr.RemoveAt(n);
                n--;
            }
        }
    }
   
    protected override void register_shader_handler()
    {
        
        base.register_shader_handler();
        Hitted_Handler.Add(chr_shader.change_hitted_emission);
        Hitted_Handler.Add(new Action<int>((num1) => {
            register_frame_handler(chr_shader.return_hitted_emission); 
        }));
        Healed_Handler.Add(chr_shader.change_healed_emission);
        Healed_Handler.Add(new Action<int>((num1) => {
            register_frame_handler(chr_shader.return_healed_emission);
        }));

    }
    protected override void initialize_handler()
    {
        Hitted_Handler.Clear();
        Healed_Handler.Clear();
        frame_handelr.Clear();

        Move_handler.Clear();


        base.initialize_handler();
        if (is_animation)
            register_animation_handler();
    }
    protected void register_animation_handler()
    {
    
        _Destroy_handler.Add(C_ani.active_death_animation);
        CantHandle_handler.Add(C_ani.active_stun_timer_animator);
      
        Move_handler.Add(C_ani.active_Move_animation);
        Hitted_Handler.Add((a)=> { C_ani.active_Damaged_animation(); });
    }
    protected override void register_Handler()
    {
        base.register_Handler();
        CantHandle_handler.Add((t) => chasing_target = null );
        Hitted_Handler.Add(hitted);
        Healed_Handler.Add(heal);
        Move_handler.Add(move);
       
    }
    public void execute_Heal_handler(int n)
    {
        foreach (Action<int> a in Healed_Handler)
        {
            a.Invoke(n);
        }
    }
    public void execute_Hit_handler(int n)
    {
        foreach (Action<int> a in Hitted_Handler)
        {
            a.Invoke(n);
        }
    }
    #endregion
    #region 타게팅 & 이동
    GameCharacter chasing_target;
    public Vector3 Position => transform.position;
    public bool IsAlive => object_activasion && current_hp > 0;
    public int CurrentHp => current_hp;
    public bool Focused => focused;

    float target_distance { get {return 
                chasing_target == null ? 9999 : (chasing_target.transform.position - transform.position).magnitude; } }
    public bool is_target_on_distance;
    void initialize_target()
    {
        chasing_target = null;
    }

   void move()
    {
        if (target_distance > information.distancenumber)
        {
            chase_target();
        }
        else
        {
            move_forward();
        }
    }
   
    void set_target()
    {

     

        if (chasing_target != null && (!chasing_target.object_activasion || chasing_target.current_hp <= 0
            ))
            chasing_target = null;
        if (chasing_target == null )
        {
        
            is_target_on_distance = false;
            Team opponent = T == Team.Player ? Team.Enemy : Team.Player;
            chasing_target = Stage._stage.Targets.FindNearest(opponent, transform.position) as GameCharacter;
            if (chasing_target != null)
            {
         
                Func<bool> func = new Func<bool>(() =>
                {
                    if (target_distance <= information.distancenumber)
                    {

                        rgd.linearVelocity = Vector3.zero;
                        notifyObserver();
                        return true;
                    }
                    else
                        return false;

                });
                    frame_handelr.Add(func);
                if (is_animation)
                {
                    Func<bool> func2 = new Func<bool>(() =>
                    {
                     
                        if (is_target_on_distance)
                        {
                            C_ani.reset_parameter("OnMove");
                            return true;
                        }else
                            return false;
                    });
                    frame_handelr.Add(func2);
                }
            }

        }

    }

    void chase_target()
    {
      
        if (chasing_target.on_viewport)
        {
   
            transform.LookAt(new Vector3(chasing_target.transform.position.x, this.transform.position.y, chasing_target.transform.position.z));
  
            rgd.linearVelocity = transform.forward * 10;
        }
        else move_forward();
    }
    void move_forward()
    {
  
        if (T == Team.Player)
            transform.rotation = Quaternion.identity;
        else
            transform.rotation = new Quaternion(0, 180, 0,0);

        rgd.linearVelocity = transform.forward * 10 * speed;

    }
    #endregion
    #region 셰이더
    protected CharacterShader chr_shader;
    protected override void initialize_shader(ColorShaderManager m = null)
    {
        if (chr_shader == null)
            chr_shader = new CharacterShader(this.gameObject,true);       
        base.initialize_shader(chr_shader); 
        chr_shader.set_Emission_by_team(T);
    }
    #endregion
    #region 애니메이션
    Character_Animation C_ani;
    public bool is_animation=true;
    public RuntimeAnimatorController this_ani_controller;
    void initialize_animation()
    {
        if(C_ani==null)
            C_ani = new Character_Animation(this, this_ani_controller);
        else
            C_ani.initialize_animation();
    }
    public void setAnimation(RuntimeAnimatorController animator)
    {
        if (animator != null)
        {
            is_animation = true;
            this_ani_controller = animator;
        }
        else
        {
            is_animation = false;
        }
    }
    // 화면 밖에서 밀려 들어오는 동안 걷는 연출, 도착하면 멈춤
    protected override void OnViewportPush(Vector3 dir)
    {
        if (!is_animation || C_ani == null) return;
        if (dir == Vector3.zero)
        {
            C_ani.stop_move_animation();
            return;
        }
        C_ani.active_Move_animation();
        transform.rotation = Quaternion.LookRotation(dir);
    }

    #endregion
    #region 사운드
    Character_Audio_Player AudioPlayer;

    #endregion
    #region 이펙트
    Character_Particle_System particle_System;

    public ParticleSystem HitEffect;
    public ParticleSystem DieEffect;
    public void CreateHitEffect(Vector3 Position)
    {
        Instantiate(HitEffect, Position, HitEffect.transform.rotation);
    }
    public void CreateDieEffect()
    {
        Instantiate(DieEffect, this.transform.position, DieEffect.transform.rotation);
    }
    #endregion
    #region 변형처리 보스처리
    // 변종 배율. 저장만 하고 실제 계산은 Initialized (spawn()이 껐다 켜면서 다시 돎)
    float hpRate = 1f;
    float atkRate = 1f;
    public bool IsBoss { get; private set; }
    string variantName;
    public string DisplayName => string.IsNullOrEmpty(variantName) ? chr_name : variantName;   // 보스 HP 바 이름
    public void ApplyVariant(EnemyVariant variant)
    {
        hpRate = variant.HpRate;
        atkRate = variant.AtkRate;
        IsBoss = variant.boss;

        transform.localScale = Vector3.one * variant.Scale;
        variantName = variant.displayName;
        if (variant.HasTint)
        {
            ApplyTint(variant.tint);
        }
    }
    void ApplyTint(Color tint)
    {
        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            if (r is ParticleSystemRenderer) continue;
            var src = r.sharedMaterials;
            var mat = r.materials;
            for (int i = 0; i<mat.Length; i++)
            {
                if (mat[i].HasProperty("_BaseColor"))
                    mat[i].SetColor("_BaseColor", src[i].GetColor("_BaseColor") * tint);
                if (mat[i].HasProperty("_1st_ShadeColor"))
                    mat[i].SetColor("_1st_ShadeColor", src[i].GetColor("_1st_ShadeColor") * tint);
            }
        }
    }
    #endregion
}

