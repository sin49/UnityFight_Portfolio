using System;
using UnityEngine;

// 튜토리얼 한 단계 = "무엇을 강조하고 + 무슨 말을 하고 + 언제 다음으로 넘어가는지"
// 예전에는 switch 29칸에 강조 위치·크기 숫자와 버튼 가림막 13개를 직접 넣었음.
// 지금은 단계만 적으면 강조 위치는 대상 UI에서 자동으로 계산함 (TutorialOverlay).
public sealed class TutorialStep
{
    public string Text;              // 말풍선 문구. null이면 말풍선 없음
    public Func<Component> Target;   // 강조할 UI. 이 영역만 누를 수 있음. null이면 강조 없음
    public Func<bool> Done;          // 다음 단계로 넘어가는 조건. null이면 화면을 누르면 넘어감
    public Func<bool> If;            // 이 조건이 false면 단계를 건너뜀 (예: 전투에서 졌을 때)
    public Action Enter;             // 단계 시작할 때 한 번 실행
    public bool Pause;               // 이 단계 동안 전투 멈춤
    public float Delay;              // 단계 시작 전 기다리는 시간(실제 시간)
    public bool Hidden;              // 화면에 아무것도 안 띄우고 조건만 기다림 (로딩, 전투 진행 중)
    public float Seconds;            // 0보다 크면 이 시간이 지나면 넘어감 (전투를 막지 않는 안내)
    public bool NoDim;               // 화면을 어둡게 하지 않고 클릭도 막지 않음

    // 말만 하고, 화면을 누르면 다음으로
    public static TutorialStep Say(string text, Func<Component> target = null, bool pause = false) =>
        new TutorialStep { Text = text, Target = target, Pause = pause };

    // 대상을 누르게 하고, 조건이 맞으면 다음으로
    public static TutorialStep Tap(string text, Func<Component> target, Func<bool> done, bool pause = false) =>
        new TutorialStep { Text = text, Target = target, Done = done, Pause = pause };

    // 전투를 멈추지 않고 잠깐 띄우는 안내. 대상이 있으면 테두리만 표시
    public static TutorialStep Tip(string text, float seconds = 4f, Func<Component> target = null) =>
        new TutorialStep { Text = text, Target = target, Seconds = seconds, NoDim = true };

    // 화면을 가리지 않고 조건만 기다림
    public static TutorialStep Wait(Func<bool> done, float delay = 0) =>
        new TutorialStep { Done = done, Delay = delay, Hidden = true };

    public TutorialStep When(Func<bool> condition) { If = condition; return this; }
    public TutorialStep OnEnter(Action action) { Enter = action; return this; }
    public TutorialStep After(float seconds) { Delay = seconds; return this; }
}
