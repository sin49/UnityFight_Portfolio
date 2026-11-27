// AI-written tests for the user's CharacterCombatState (docs/redesign-guide.md STEP 3, optional).
public static class CombatStateTests
{
    [Test] public static void Damage_rounds_with_multiplier_and_dies_once()
    {
        var s = new CharacterCombatState(100, 10);
        int died = 0; s.Died += () => died++;
        s.TakeDamage(10, 1.25f);
        Assert.Equal(88, s.Hp, "RoundToInt(10*1.25)=12 → 88 (Unity rounds half to even)");
        s.TakeDamage(200, 1f); s.TakeDamage(5, 1f);
        Assert.True(s.IsDead, "dead");
        Assert.Equal(1, died, "Died fires once");
        Assert.True(!s.CanAct, "dead cannot act");
    }

    [Test] public static void Heal_is_capped()
    {
        var s = new CharacterCombatState(100, 10);
        s.TakeDamage(30, 1f); s.Heal(50);
        Assert.Equal(100, s.Hp, "capped at max");
    }

    [Test] public static void Stun_keeps_longer_value_and_ticks_down()
    {
        var s = new CharacterCombatState(100, 10);
        s.ApplyStun(1f); s.ApplyStun(0.3f);
        Assert.Near(1f, s.StunRemaining, "shorter stun ignored");
        Assert.True(!s.CanAct, "stunned");
        for (int i = 0; i < 60; i++) s.Tick(0.02f);
        Assert.True(s.CanAct, "can act after stun");
    }

    [Test] public static void Lb_gauge_caps_and_consumes()
    {
        var s = new CharacterCombatState(100, 10, 100f);
        Assert.True(!s.TryConsumeLb(), "cannot consume empty gauge");
        s.AddLbGauge(70); s.AddLbGauge(70);
        Assert.Near(100f, s.LbGauge, "capped");
        Assert.True(s.LbReady, "ready");
        Assert.True(s.TryConsumeLb(), "consumed");
        Assert.Near(0f, s.LbGauge, "reset to 0");
    }

    [Test] public static void Reset_revives()
    {
        var s = new CharacterCombatState(100, 10);
        s.TakeDamage(500, 1f); s.Reset(120, 12);
        Assert.True(!s.IsDead && s.Hp == 120 && s.Atk == 12, "fresh state after reset");
    }
}
