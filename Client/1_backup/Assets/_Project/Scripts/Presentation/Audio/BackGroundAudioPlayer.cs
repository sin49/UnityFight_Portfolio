using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

public class BackGroundAudioPlayer : Audio_Player
{

    [Header("타이틀")]
    public float TitleLoop_Time;
    public float TitleLoopLength;
    [Range(0,1)]
    public float TitleBackGroundVolume;
    public AudioClip TitleBGAudioClip;

    [Header("메인")]
    public float mainLoop_Time;
    public float mainLoopLength;
    [Range(0, 1)]
    public float mainBackGroundVolume;
    public AudioClip mainBGAudioClip;

    [Header("스테이지")]
    public float stageLoop_Time;
    public float stageLoopLength;
    [Range(0, 1)]
    public float stageBackGroundVolume;
    public AudioClip stageBGAudioClip;

    [Header("보스전, PvP")]
    [Range(0, 1)]
    public float bossBackGroundVolume;
    public AudioClip bossBGAudioClip;

    const float DefaultVolume = 0.5f;   // 씬에 0으로 남아 있던 값 대신

    public static BackGroundAudioPlayer instance;
    protected override void Awake()
    {
        base.Awake();
        if (instance == null)
            instance = this;
        
    }
  
    // AudioSource.loop로 곡 전체를 반복. 예전 방식(길이만큼 기다렸다 페이드 후 다시 재생)은
    // 페이드로 0이 된 볼륨을 되돌리지 않아서 두 번째 바퀴부터 소리가 안 났음
    // LoopLength는 씬 값 호환용으로 남겨 둠
    protected void Play(AudioClip clip,float Loop_Time,float BackGroundVolume,float LoopLength)
    {
        if (clip == null) return;
        if (m_AudioSource.clip == clip && m_AudioSource.isPlaying) return;   // 메뉴를 오갈 때 처음부터 다시 틀지 않음
        StopAllCoroutines();
        m_AudioSource.loop = true;
        m_AudioSource.volume = BackGroundVolume > 0 ? BackGroundVolume : DefaultVolume;
        m_AudioSource.clip = clip;
        m_AudioSource.time = Mathf.Clamp(Loop_Time, 0, clip.length - 0.1f);
        m_AudioSource.Play();
    }

    public void PlayTitleBG()
    {
        Play(TitleBGAudioClip,TitleLoop_Time,TitleBackGroundVolume,TitleLoopLength);
    }
    public void PlaymainBG()
    {
        Play(mainBGAudioClip, mainLoop_Time, mainBackGroundVolume, mainLoopLength);
    }
    public void PlaystageBG()
    {
        Play(stageBGAudioClip, stageLoop_Time, stageBackGroundVolume, stageLoopLength);
    }
    public void PlayBossBG()
    {
        Play(bossBGAudioClip != null ? bossBGAudioClip : stageBGAudioClip, 0, bossBackGroundVolume, 0);
    }
    public void PauseBG()
    {
        DevLog.Log("BG is Pause");
        m_AudioSource.Pause();
    }

}
