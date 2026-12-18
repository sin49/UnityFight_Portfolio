using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// TutorialScript의 단계를 순서대로 실행. 씬이 바뀌어도(메뉴 → 전투 → 메뉴) 살아 있음.
public class TutorialRunner : MonoBehaviour
{
    public static TutorialRunner Instance { get; private set; }

    List<TutorialStep> steps;
    Action<UserAccountData> markDone;   // 끝났을 때 계정에 남길 완료 표시
    TutorialOverlay overlay;
    bool tapped;

    static UserAccountData Account => GameManager.instance != null ? GameManager.instance.Account : null;

    // 메인 메뉴에 들어올 때마다 부름. 처음 하는 계정이면 기본 튜토리얼 시작
    public static void StartIfNew()
    {
        if (Account != null && !Account.TutorialClear1) Begin();
    }

    // 설정의 "튜토리얼 다시 보기"
    public static void Begin() => Run(TutorialScript.Build(), a => a.TutorialClear1 = true);

    // PvP 로비를 처음 열었을 때 한 번 (조작 안내 없이 모드 소개만)
    public static void StartPvpIfNew()
    {
        if (Account != null && !Account.TutorialClear2)
            Run(TutorialScript.BuildPvp(), a => a.TutorialClear2 = true);
    }

    static void Run(List<TutorialStep> steps, Action<UserAccountData> markDone)
    {
        if (Instance != null) return;   // 다른 튜토리얼이 진행 중이면 겹치지 않게
        var go = new GameObject("Tutorial");
        DontDestroyOnLoad(go);
        Instance = go.AddComponent<TutorialRunner>();
        Instance.steps = steps;
        Instance.markDone = markDone;
        Instance.StartCoroutine(Instance.Play());
    }

    void Awake()
    {
        overlay = TutorialOverlay.Create(transform);
        overlay.Tapped += () => tapped = true;
        overlay.SkipPressed += Finish;
    }

    IEnumerator Play()
    {
        foreach (var step in steps)
        {
            if (step.Delay > 0) yield return new WaitForSecondsRealtime(step.Delay);
            if (step.If != null && !Check(step.If))
            {
                DevLog.Log("튜토리얼 단계 건너뜀: " + step.Text);   // 조건이 안 맞아 넘긴 단계를 콘솔에서 확인
                continue;
            }
            Try(step.Enter);
            if (step.Pause) Time.timeScale = 0;
            tapped = false;
            float until = Time.unscaledTime + step.Seconds;

            while (!Finished(step, until))
            {
                var target = Resolve(step.Target);
                if (step.Hidden) overlay.Hide();
                else overlay.Show(WithLabel(step.Text, target), target,
                    tapToContinue: step.Done == null && step.Seconds <= 0, dim: !step.NoDim);
                yield return null;
            }

            overlay.Hide();
            if (step.Pause) Time.timeScale = 1;
            yield return new WaitForSecondsRealtime(0.2f);   // 같은 클릭이 다음 단계까지 넘기지 않게
        }
        Finish();
    }

    bool Finished(TutorialStep step, float until)
    {
        if (step.Seconds > 0) return Time.unscaledTime >= until || (step.Done != null && Check(step.Done));
        return step.Done == null ? tapped : Check(step.Done);
    }

    // 끝까지 가거나 건너뛰면 완료로 저장 (계정 JSON에 들어가서 서버에도 남음)
    void Finish()
    {
        Time.timeScale = 1;
        var gm = GameManager.instance;
        if (gm != null && gm.Account != null && markDone != null)
        {
            markDone(gm.Account);
            gm.StartCoroutine(gm.saveAccountcorutine(null));
        }
        Instance = null;
        Destroy(gameObject);
    }

    // 대상을 찾는 도중 화면이 바뀌어(씬 이동 등) 참조가 사라지면 "아직 없음"으로 처리
    static RectTransform Resolve(Func<Component> target)
    {
        if (target == null) return null;
        try { var c = target(); return c != null ? c.transform as RectTransform : null; }
        catch (Exception) { return null; }
    }

    // 문구의 {버튼}을 강조한 버튼에 실제로 쓰인 글자로 바꿈 → 버튼 이름이 바뀌어도 안내가 어긋나지 않음
    static string WithLabel(string text, RectTransform target)
    {
        if (text == null || !text.Contains("{버튼}")) return text;
        var label = target != null ? target.GetComponentInChildren<TMPro.TMP_Text>() : null;
        string name = label != null ? label.text.Replace("\n", " ").Trim() : "";
        return text.Replace("{버튼}", name.Length > 0 ? "'" + name + "'" : "이");
    }

    static bool Check(Func<bool> condition)
    {
        try { return condition(); }
        catch (Exception) { return false; }
    }

    static void Try(Action action)
    {
        try { action?.Invoke(); }
        catch (Exception e) { DevLog.Log("튜토리얼 단계 시작 실패: " + e.Message); }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
