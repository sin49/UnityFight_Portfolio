using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Audio;

public class Character_Audio_Player : Audio_Player
{
  public AudioClip HitClip;
  
    public void PlayHitClip(Character_action action)
    {
        StartCoroutine(PlayHit(action));
    }
    // 행동 종류별 타격음: 일반 공격 < 스킬 < 필살기. 없으면 예전 공통 Hit
    static string HitKind(Character_action a)
    {
        if (a.action_name == "LB") return "hit_ultimate";
        return a.action_name == "normal" ? "hit_normal" : "hit_skill";
    }
     IEnumerator PlayHit(Character_action action)
    {

        yield return new WaitForSeconds(action.init_time);
        AudioClip clip = Sfx.Pick(HitKind(action)) ?? HitClip;
        if (clip == null) yield break;
        m_AudioSource.volume = 0.75f;
        Play(clip);
    }

}
