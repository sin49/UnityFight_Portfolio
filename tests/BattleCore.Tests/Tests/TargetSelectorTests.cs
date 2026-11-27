// AI-written tests for the user's CharacterRoster / TargetSelector (docs/redesign-guide.md STEP 2).
using System.Collections.Generic;
using UnityEngine;

public static class TargetSelectorTests
{
    sealed class Unit : ITargetable
    {
        public readonly string Name;
        public Vector3 Position { get; set; }
        public bool IsAlive { get; set; } = true;
        public int CurrentHp { get; set; } = 100;
        public bool Focused { get; set; }
        public Unit(string name, float x, int hp = 100) { Name = name; Position = new Vector3(x, 0, 0); CurrentHp = hp; }
        public override string ToString() => Name;
    }

    static (CharacterRoster roster, TargetSelector sel, Unit[] enemies) Make()
    {
        var roster = new CharacterRoster();
        var e = new[] { new Unit("e1", 1, hp: 50), new Unit("e2", 3, hp: 10), new Unit("e3", 5, hp: 80), new Unit("e4", 7, hp: 30) };
        foreach (var u in e) roster.Add(u, Team.Enemy);
        roster.Add(new Unit("p1", 0), Team.Player);
        return (roster, new TargetSelector(roster, new System.Random(1)), e);
    }

    static string Names(List<ITargetable> l) => string.Join(",", l.ConvertAll(t => ((Unit)t).Name));

    [Test] public static void Roster_add_remove_by_team()
    {
        var (roster, _, e) = Make();
        Assert.Equal(4, roster.Get(Team.Enemy).Count, "4 enemies");
        Assert.Equal(1, roster.Get(Team.Player).Count, "1 player");
        roster.Remove(e[0], Team.Enemy);
        Assert.Equal(3, roster.Get(Team.Enemy).Count, "removed");
    }

    [Test] public static void FindNearest_skips_dead_and_handles_empty()
    {
        var (roster, sel, e) = Make();
        Assert.Equal("e1", ((Unit)sel.FindNearest(Team.Enemy, Vector3.zero)).Name, "nearest");
        e[0].IsAlive = false;
        Assert.Equal("e2", ((Unit)sel.FindNearest(Team.Enemy, Vector3.zero)).Name, "dead skipped");
        roster.Clear();
        Assert.True(sel.FindNearest(Team.Enemy, Vector3.zero) == null, "null when empty");
    }

    [Test] public static void FindNearest_does_not_allocate()
    {
        var (_, sel, _) = Make();
        Assert.NoAlloc(() => sel.FindNearest(Team.Enemy, Vector3.zero), "FindNearest allocation");
    }

    // Scores sort ascending (distance, or current HP). Rules fixed in the guide:
    // highest = first N ascending (current behaviour), Lowest = first N descending (was identical to highest),
    // secondHighest/SecondLowest = skip one then N, All = every candidate. Count is clamped to candidates.
    [Test] public static void Select_distance_highest_and_lowest_differ()
    {
        var (_, sel, _) = Make(); var r = new List<ITargetable>();
        sel.Select(Team.Enemy, Vector3.zero, Priority.Distance, PrioritySort.highest, 2, r);
        Assert.Equal("e1,e2", Names(r), "highest = nearest first");
        sel.Select(Team.Enemy, Vector3.zero, Priority.Distance, PrioritySort.Lowest, 2, r);
        Assert.Equal("e4,e3", Names(r), "Lowest = farthest first (original bug: same as highest)");
    }

    [Test] public static void Select_hp_and_second_variants()
    {
        var (_, sel, _) = Make(); var r = new List<ITargetable>();
        sel.Select(Team.Enemy, Vector3.zero, Priority.HP, PrioritySort.highest, 1, r);
        Assert.Equal("e2", Names(r), "lowest hp first");
        sel.Select(Team.Enemy, Vector3.zero, Priority.HP, PrioritySort.secondHighest, 1, r);
        Assert.Equal("e4", Names(r), "second in ascending hp");
        sel.Select(Team.Enemy, Vector3.zero, Priority.HP, PrioritySort.SecondLowest, 1, r);
        Assert.Equal("e1", Names(r), "second in descending hp");
    }

    [Test] public static void Select_clamps_count_and_all()
    {
        var (_, sel, e) = Make(); var r = new List<ITargetable>();
        sel.Select(Team.Enemy, Vector3.zero, Priority.Distance, PrioritySort.highest, 10, r);
        Assert.Equal(4, r.Count, "count clamped (original: index out of range)");
        e[1].Focused = true;
        sel.Select(Team.Enemy, Vector3.zero, Priority.Distance, PrioritySort.All, 1, r);
        Assert.Equal("e2", Names(r), "All with focused = focused only (original: index out of range)");
        sel.Select(Team.Enemy, Vector3.zero, Priority.Distance, PrioritySort.secondHighest, 1, r);
        Assert.Equal("e2", Names(r), "second variant with one candidate falls back to the only one");
    }

    [Test] public static void Select_focused_targets_take_priority()
    {
        var (_, sel, e) = Make(); var r = new List<ITargetable>();
        e[2].Focused = true;
        sel.Select(Team.Enemy, Vector3.zero, Priority.Distance, PrioritySort.highest, 1, r);
        Assert.Equal("e3", Names(r), "focused wins over nearer");
    }

    [Test] public static void Select_random_without_duplicates()
    {
        var (_, sel, _) = Make(); var r = new List<ITargetable>();
        sel.Select(Team.Enemy, Vector3.zero, Priority.Distance, PrioritySort.RandomAndNotMultiple, 4, r);
        Assert.Equal(4, new HashSet<ITargetable>(r).Count, "no duplicates");
        sel.Select(Team.Enemy, Vector3.zero, Priority.Distance, PrioritySort.RandomAndMultiple, 6, r);
        Assert.Equal(6, r.Count, "duplicates allowed");
    }

    [Test] public static void Select_reuses_results_and_does_not_allocate()
    {
        var (_, sel, _) = Make(); var r = new List<ITargetable>(8);
        sel.Select(Team.Enemy, Vector3.zero, Priority.Distance, PrioritySort.highest, 3, r);
        sel.Select(Team.Enemy, Vector3.zero, Priority.Distance, PrioritySort.highest, 1, r);
        Assert.Equal(1, r.Count, "results cleared before filling");
        Assert.NoAlloc(() => sel.Select(Team.Enemy, Vector3.zero, Priority.Distance, PrioritySort.highest, 2, r), "Select allocation");
        Assert.NoAlloc(() => sel.Select(Team.Enemy, Vector3.zero, Priority.HP, PrioritySort.Lowest, 2, r), "Select HP allocation");
    }

    [Test] public static void AddInRange_adds_alive_units_within_radius()
    {
        var (_, sel, e) = Make(); var r = new List<ITargetable>();
        e[1].IsAlive = false;
        sel.AddInRange(Team.Enemy, new Vector3(4, 0, 0), 1.5f, r);
        Assert.Equal("e3", Names(r), "e3 within 1.5 of x=4, dead e2 skipped");
    }
}
