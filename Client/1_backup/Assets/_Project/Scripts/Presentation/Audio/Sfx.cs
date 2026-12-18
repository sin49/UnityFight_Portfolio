using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

// 효과음 한 곳에서 재생: Sfx.Play("victory")
// 소리는 Resources/Audio/Sfx/<이름>/ 폴더에 넣음. 폴더에 여러 개면 무작위로 골라서 반복감을 줄임
// 출력은 GameAudio 믹서의 SE 그룹 → 설정의 효과음 볼륨이 그대로 적용됨
public static class Sfx
{
    const string Root = "Audio/Sfx/";
    static readonly Dictionary<string, AudioClip[]> cache = new Dictionary<string, AudioClip[]>();
    static AudioSource source;

    public static void Play(string name, float volume = 1f)
    {
        AudioClip clip = Pick(name);
        if (clip == null) return;
        AudioSource s = Source();
        if (s != null) s.PlayOneShot(clip, volume);
    }

    // 캐릭터처럼 자기 AudioSource로 틀고 싶을 때
    public static AudioClip Pick(string name)
    {
        AudioClip[] clips;
        if (!cache.TryGetValue(name, out clips))
        {
            clips = Resources.LoadAll<AudioClip>(Root + name);
            cache[name] = clips;
            if (clips.Length == 0) UnityEngine.Debug.LogWarning("[Sfx] 소리 없음: " + name);
        }
        return clips.Length == 0 ? null : clips[Random.Range(0, clips.Length)];
    }

    static AudioSource Source()
    {
        if (source != null) return source;
        var go = new GameObject("Sfx");
        Object.DontDestroyOnLoad(go);
        source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.spatialBlend = 0;
        source.outputAudioMixerGroup = SeGroup();
        return source;
    }

    public static AudioMixerGroup SeGroup()
    {
        var gm = GameManager.instance;
        if (gm == null || gm.audiomixer == null) return null;
        AudioMixerGroup[] groups = gm.audiomixer.FindMatchingGroups("SE");
        return groups.Length > 0 ? groups[0] : null;
    }
}
