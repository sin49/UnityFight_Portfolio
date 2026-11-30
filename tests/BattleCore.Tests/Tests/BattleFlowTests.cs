// AI-written tests for the user's BattleFlow (docs/redesign-guide.md STEP 4).
using System.Collections.Generic;

public static class BattleFlowTests
{
    const float Dt = 0.02f;

    static (BattleFlow f, List<int> waves, List<BattleResult> ended, List<int> seconds) Make(int waves = 2, float time = 60f, float interval = 3.5f)
    {
        var f = new BattleFlow(waves, time, interval);
        var w = new List<int>(); var e = new List<BattleResult>(); var s = new List<int>();
        f.WaveRequested += w.Add; f.Ended += e.Add; f.SecondsLeftChanged += s.Add;
        return (f, w, e, s);
    }
    static void Run(BattleFlow f, float seconds, int players, int enemies)
    { for (int i = 0, n = (int)System.Math.Round(seconds / Dt); i < n; i++) f.Tick(Dt, players, enemies); }

    [Test] public static void Start_requests_first_wave()
    {
        var (f, w, e, _) = Make();
        f.Start();
        Assert.Equal("1", string.Join(",", w), "wave 1 requested");
        Assert.Equal(1, f.CurrentWave, "current wave");
        Assert.Equal(BattleResult.None, f.Result, "no result yet");
    }

    [Test] public static void Next_wave_after_interval_once()
    {
        var (f, w, _, _) = Make(waves: 2, interval: 3.5f);
        f.Start(); Run(f, 1f, 3, 4);
        Run(f, 3.0f, 3, 0);
        Assert.Equal("1", string.Join(",", w), "no wave 2 before interval");
        Run(f, 1.0f, 3, 0);
        Assert.Equal("1,2", string.Join(",", w), "wave 2 exactly once after interval");
    }

    [Test] public static void Last_wave_cleared_is_win_once()
    {
        var (f, _, e, _) = Make(waves: 1);
        f.Start(); Run(f, 1f, 3, 2); Run(f, 1f, 3, 0);
        Assert.Equal("Win", string.Join(",", e), "win once");
        Run(f, 5f, 0, 0);
        Assert.Equal(1, e.Count, "no events after result");
    }

    [Test] public static void All_players_dead_is_lose()
    {
        var (f, _, e, _) = Make();
        f.Start(); Run(f, 1f, 3, 2); Run(f, 0.1f, 0, 2);
        Assert.Equal(BattleResult.Lose, f.Result, "lose");
        Assert.Equal(1, e.Count, "ended once");
    }

    [Test] public static void Wave_cleared_fires_once_before_next_wave()   // 11/30: "Round n" text at clear time
    {
        var f = new BattleFlow(3, 60f, 3.5f);
        var cleared = new List<int>(); var requested = new List<int>(); var ended = new List<BattleResult>();
        f.WaveCleared += cleared.Add; f.WaveRequested += requested.Add; f.Ended += ended.Add;
        f.Start(); Run(f, 1f, 3, 4);
        Run(f, 1f, 3, 0);
        Assert.Equal("1", string.Join(",", cleared), "wave 1 cleared once, right away");
        Assert.Equal("1", string.Join(",", requested), "wave 2 not yet requested");
        Run(f, 2f, 3, 0);                       // still waiting (3s < 3.5s)
        Assert.Equal("1", string.Join(",", cleared), "no repeat while waiting");
        Run(f, 0.6f, 3, 2);                     // interval ends, wave 2 spawned (2 enemies)
        Assert.Equal("1,2", string.Join(",", requested), "wave 2 requested after interval");
        Run(f, 1f, 3, 0);                       // wave 2 cleared
        Run(f, 4f, 3, 2);                       // wave 3 spawned
        Run(f, 1f, 3, 0);                       // last wave cleared
        Assert.Equal("1,2,3", string.Join(",", requested), "three waves requested");
        Assert.Equal("1,2", string.Join(",", cleared), "last wave does not fire WaveCleared");
        Assert.Equal("Win", string.Join(",", ended), "last wave -> Win");
    }

    [Test] public static void Time_over_is_not_a_win()
    {
        var (f, _, e, _) = Make(time: 2f);
        f.Start(); Run(f, 3f, 3, 2);
        Assert.Equal("TimeOver", string.Join(",", e), "time over (original bug: StageClear)");
        Assert.Near(0f, f.TimeLeft, "time clamped at 0");
    }

    [Test] public static void Seconds_event_only_when_display_changes()
    {
        var (f, _, _, s) = Make(time: 5f);
        f.Start(); Run(f, 2.5f, 3, 2);
        Assert.True(s.Count <= 4, $"about one event per second, got {s.Count} for 2.5s (HUD should not update every frame)");
        Assert.True(s.Count >= 2, "seconds event fires");
        Assert.Equal(2, s[s.Count - 1], "last shown second is floor(TimeLeft)");
    }

    [Test] public static void Tick_does_not_allocate()
    {
        var f = new BattleFlow(2, 1000f, 3.5f);            // no list-recording subscribers (they allocate)
        f.SecondsLeftChanged += _ => { }; f.WaveRequested += _ => { };
        f.Start();
        Assert.NoAlloc(() => f.Tick(Dt, 3, 2), "Tick allocation");
    }
}
