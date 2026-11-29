using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Character_Animation
{
    public Character_Animation(GameCharacter gc,RuntimeAnimatorController animator)
    {
        model = gc.transform.GetChild(0);
       ani = model.GetComponent<Animator>();

            ani.runtimeAnimatorController = animator;
    }
    Animator ani;
    Transform model;
    struct animation_buffer{
      
       public string animation_name;
        public float animation_length;
        }
    animation_buffer ani_buffer;

    //필요한거 animator받기
    //핸들러에 에니메이션 실행 기능 추가하기

    public void initialize_animation()
    {
        ani_buffer = new animation_buffer();
        reset_all_parameter();

    }
    public void active_stun_timer_animator(float f)
    {
        ani.SetFloat("stun", f);
        
    }
    public void active_Move_animation()
    {
        ani.SetBool("OnMove", true);
    }
    public void stop_move_animation() { ani.SetBool("OnMove", false); }
    public void active_Salute()
    {
        if (ani.HasState(0, Animator.StringToHash("Salute")))   // E00(적)에는 Salute 상태가 없음
            ani.Play("Salute");
    }
    public void active_Damaged_animation()
    {
        if (ani.GetCurrentAnimatorClipInfo(0).Length > 0 && ani.GetCurrentAnimatorClipInfo(0)[0].clip.name == "Idle")
            ani.Play("Damaged");
    }
   public void active_death_animation()
    {
    
        ani.SetBool("Die", true);
        ani.Play("Die");

    }
    //에니메이션 속도 조절
    public void set_animation_speed(float s)
    {
        ani.speed = s;
    }
    //현재 에니메이션을 멈춘다
    public void stop_current_animation()
    {

        float t = ani.GetCurrentAnimatorStateInfo(0).normalizedTime;
    
        ani_buffer.animation_length = t;
   
        PlayState("idle", 0);
    }
    //멈췄던 에니메이션을 다시 재생한다.
    public void resume_animation()
    {
        if (ani_buffer.animation_name == null)
            return;

        ani.Play(ani_buffer.animation_name, 0, ani_buffer.animation_length);
        ani_buffer.animation_name =null;
    }
    //특정 파라미터를 리셋한다
 public   void reset_parameter(string s)
    {

        switch (s)
        {
            case "stun":
                ani.SetFloat("stun", 0);
                break;
            case "Die":
                ani.SetBool("Die", false);
                break;
            case "OnMove":
                ani.SetBool("OnMove", false);
                break;
            default:
                break;
        }
    }
    void reset_all_parameter()
    {
        ani.SetFloat("stun", 0);
        ani.SetBool("Die", false);

        ani.SetBool("OnMove", false);
    }
    public void active_action_animation(Character_action s)
    {
        PlayState(s.action_name, 0);
    }

    // 행동/코드에서 쓰는 이름 → 애니메이터 상태 이름 (대소문자 무시)
    static readonly Dictionary<string, string> stateNames = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase)
    {
        { "idle",   "BatttleIdle" },
        { "LB",     "Special" },
        { "normal", "normal" },
        { "Skill1", "skill1" },
    };
    // 상태가 없는 애니메이터(예: E00에는 skill1이 없음)는 normal로 대신 재생, 그것도 없으면 재생하지 않음
    const string fallbackState = "normal";

    void PlayState(string name, float normalizedTime)
    {
        if (string.IsNullOrEmpty(name))
            return;
        string state = stateNames.TryGetValue(name, out var mapped) ? mapped : name;
        if (!ani.HasState(0, Animator.StringToHash(state)))
        {
            if (!ani.HasState(0, Animator.StringToHash(fallbackState)))
                return;
            state = fallbackState;
        }
        ani.Play(state, 0, normalizedTime);
    }
}
// 모델 위치·각도 고정은 GameCharacter.LateUpdate에서 처리 (modelOffset)
