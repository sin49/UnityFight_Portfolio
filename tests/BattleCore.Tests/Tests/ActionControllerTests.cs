// AI-written tests for the user's CharacterActionController (docs/redesign-guide.md STEP 1).
using System.Collections.Generic;

public static class ActionControllerTests
{
    sealed class FakeAction : IBattleAction
    {
        public readonly string Name; public float WindupTime { get; }
        public FakeAction(string name, float windup) { Name = name; WindupTime = windup; }
        public override string ToString() => Name;
    }

    const float Dt = 0.02f;
    static readonly FakeAction A = new FakeAction("A", 0.2f), B = new FakeAction("B", 0.3f), LB = new FakeAction("LB", 0.5f);

    static (CharacterActionController c, List<string> executed, List<string> ultimates) Make(float recovery = 1f)
    {
        var c = new CharacterActionController(new IBattleAction[] { A, B }, recovery);
        var executed = new List<string>(); var ultimates = new List<string>();
        c.Executed += a => executed.Add(((FakeAction)a).Name);
        c.UltimateExecuted += a => ultimates.Add(((FakeAction)a).Name);
        return (c, executed, ultimates);
    }

    static void Run(CharacterActionController c, float seconds, bool canAct = true, bool inRange = true)
    { for (int i = 0, n = (int)System.Math.Round(seconds / Dt); i < n; i++) c.Tick(Dt, canAct, inRange); }

    [Test] public static void Starts_in_waiting()
    {
        var (c, _, _) = Make();
        Assert.Equal(ActionPhase.Waiting, c.Phase, "initial phase");
        Assert.True(c.Current == null, "no current action at start");
    }

    [Test] public static void Does_not_start_without_target_or_while_stunned()
    {
        var (c, ex, _) = Make();
        Run(c, 1f, canAct: true, inRange: false);
        Run(c, 1f, canAct: false, inRange: true);
        Assert.Equal(ActionPhase.Waiting, c.Phase, "still waiting");
        Assert.Equal(0, ex.Count, "nothing executed");
    }

    [Test] public static void Windup_then_execute_then_recovery()
    {
        var (c, ex, _) = Make();
        c.Tick(Dt, true, true);
        Assert.Equal(ActionPhase.Windup, c.Phase, "windup after first tick");
        Assert.True(ReferenceEquals(A, c.Current), "first action is A");
        Run(c, 0.1f);
        Assert.Equal(0, ex.Count, "not executed before windup time");
        Run(c, 0.12f);
        Assert.Equal("A", string.Join(",", ex), "A executed once windup time passed");
        Assert.Equal(ActionPhase.Recovery, c.Phase, "recovery after execute");
        Assert.True(c.Current == null, "current cleared after execute");
    }

    [Test] public static void Rotation_order_A_B_A()
    {
        var (c, ex, _) = Make(recovery: 0.1f);
        Run(c, 2f);
        Assert.True(ex.Count >= 3, "at least three actions in 2s");
        Assert.Equal("A,B,A", string.Join(",", ex.GetRange(0, 3)), "queue rotates");
    }

    [Test] public static void Cancel_during_windup_retries_same_action()
    {
        var (c, ex, _) = Make();
        c.Tick(Dt, true, true); Run(c, 0.1f);
        c.Cancel();
        Assert.Equal(ActionPhase.Waiting, c.Phase, "back to waiting");
        Assert.True(ReferenceEquals(A, c.Current), "A kept for retry (11/27 policy)");
        Run(c, 1f, canAct: false);               // stun after knockback
        Run(c, 0.5f);
        Assert.Equal("A", ex.Count > 0 ? ex[0] : "(none)", "retried action is A, not B");
    }

    [Test] public static void Cancel_does_not_leave_character_stuck()
    {
        var (c, ex, _) = Make(recovery: 0.1f);
        c.Tick(Dt, true, true); Run(c, 0.1f);
        c.Cancel();
        Run(c, 3f);
        Assert.True(ex.Count >= 3, "keeps attacking after cancel (original bug: 0)");
    }

    [Test] public static void Stun_freezes_windup_and_recovery()
    {
        var (c, ex, _) = Make(recovery: 1f);
        c.Tick(Dt, true, true); Run(c, 0.1f);
        Run(c, 5f, canAct: false);
        Assert.Equal(ActionPhase.Windup, c.Phase, "windup frozen while stunned");
        Assert.Equal(0, ex.Count, "no execute while stunned");
        Run(c, 0.12f);
        Assert.Equal(1, ex.Count, "remaining windup finishes after stun");
        Run(c, 0.5f); Run(c, 5f, canAct: false);
        Assert.Equal(ActionPhase.Recovery, c.Phase, "recovery frozen while stunned (remaining kept)");
        Run(c, 0.52f);
        Assert.True(c.Phase != ActionPhase.Recovery, "recovery ends after remaining time");
    }

    [Test] public static void Recovery_continues_out_of_range()
    {
        var (c, _, _) = Make(recovery: 0.5f);
        c.Tick(Dt, true, true); Run(c, 0.22f);
        Assert.Equal(ActionPhase.Recovery, c.Phase, "in recovery");
        Run(c, 0.6f, canAct: true, inRange: false);
        Assert.Equal(ActionPhase.Waiting, c.Phase, "recovery elapsed while moving (intentional change)");
    }

    [Test] public static void Cancel_outside_windup_does_nothing()
    {
        var (c, ex, _) = Make(recovery: 1f);
        c.Tick(Dt, true, true); Run(c, 0.22f);
        c.Cancel();
        Assert.Equal(ActionPhase.Recovery, c.Phase, "cancel ignored in recovery");
        Assert.Equal(1, ex.Count, "execute count unchanged");
    }

    [Test] public static void Ultimate_interrupts_windup_and_ignores_stun_and_cancel()
    {
        var (c, ex, ult) = Make();
        c.Tick(Dt, true, true); Run(c, 0.1f);
        Assert.True(c.TryStartUltimate(LB), "ultimate accepted");
        Assert.Equal(ActionPhase.Ultimate, c.Phase, "ultimate phase");
        Assert.True(!c.TryStartUltimate(LB), "second request rejected while casting");
        c.Cancel();
        Assert.Equal(ActionPhase.Ultimate, c.Phase, "cancel ignored during ultimate");
        Run(c, 0.52f, canAct: false);
        Assert.Equal(1, ult.Count, "ultimate executes once even while stunned");
        Assert.Equal(0, ex.Count, "interrupted normal action not executed");
        Assert.Equal(ActionPhase.Recovery, c.Phase, "recovery after ultimate");
    }

    [Test] public static void Ultimate_events_fire_once_after_many_resets()
    {
        var (c, _, ult) = Make();
        for (int i = 0; i < 5; i++) c.Reset();      // pool reuse
        c.TryStartUltimate(LB); Run(c, 0.6f);
        Assert.Equal(1, ult.Count, "one ultimate per request (original bug: one per OnEnable)");
    }

    [Test] public static void Reset_restores_initial_state()
    {
        var (c, ex, _) = Make(recovery: 0.1f);
        Run(c, 0.5f);
        c.Reset();
        Assert.Equal(ActionPhase.Waiting, c.Phase, "waiting after reset");
        Assert.True(c.Current == null, "current cleared");
        int before = ex.Count;
        Run(c, 0.25f);
        Assert.Equal("A", ex[before], "rotation restarts from A");
    }

    [Test] public static void Tick_does_not_allocate()
    {
        var c = new CharacterActionController(new IBattleAction[] { A, B }, 0.1f);
        c.Executed += _ => { };
        Assert.NoAlloc(() => c.Tick(Dt, true, true), "Tick allocation");
    }
}
