// AI-written integration probe (Claude). Drives the real GameCharacter.FixedUpdate with stand-in engine
// objects and checks the CharacterActionController wiring (STEP 1) without opening Unity.
using System.Reflection;
using UnityEngine;

static class Program
{
    const BindingFlags Flags = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
    static object Field(object o, string key)
    {
        for (Type t = o.GetType(); t != null; t = t.BaseType)
        {
            var f = t.GetField(key, Flags | BindingFlags.DeclaredOnly);
            if (f != null) return f.GetValue(o);
        }
        throw new Exception("no field " + key);
    }
    static void SetField(object o, string key, object value)
    {
        for (Type t = o.GetType(); t != null; t = t.BaseType)
        {
            var f = t.GetField(key, Flags | BindingFlags.DeclaredOnly);
            if (f != null) { f.SetValue(o, value); return; }
        }
        throw new Exception("no field " + key);
    }

    // ActionClass.figure tags the action so ProbeAction can record which one ran (1 normal, 2 skill1, 3 LB)
    static Character_action Act(string label, float windup = .2f) =>
        new() { action = nameof(ProbeAction), action_name = label, init_time = windup,
                ActionDesc = [new ActionClass { figure = label == "skill1" ? 2 : label == "LB" ? 3 : 1 }] };

    static GameCharacter Create(string label, bool animation = false)
    {
        var obj = new GameObject(label); obj.transform.position = new(.5f, .5f, 0);
        obj.AddComponent<CapsuleCollider>(); obj.AddComponent<Character_Particle_System>();
        var c = obj.AddComponent<GameCharacter>(); c.is_animation = animation;
        c.information = new()
        {
            id = label, BaseHP = 100, BaseATK = 10, distancenumber = 100,
            normalattack = Act("normal"), skills = [Act("skill1")], LB = Act("LB", .3f), actionset = ["normal", "skill1"]
        };
        GameObject.Invoke(c, "Awake"); obj.SetActive(true); c.active_obj();
        SetField(c, "check_viewport", false);
        return c;
    }
    static (GameCharacter Actor, GameCharacter Target) Pair(string label, bool animation = false)
    {
        var target = Create(label + "-target", animation); var actor = Create(label, animation);
        // STEP 2: 대상은 진짜 CharacterRoster/TargetSelector로 찾음. 테스트마다 새 Stage(명단)
        Stage._stage = new Stage();
        actor.T = Team.Player; target.T = Team.Enemy;
        Stage._stage.roster.Add(actor, Team.Player); Stage._stage.roster.Add(target, Team.Enemy);
        return (actor, target);
    }
    static void Tick(GameCharacter actor, int frames)
    { for (int i = 0; i < frames; i++) { GameObject.Invoke(actor, "FixedUpdate"); actor.TickCoroutines(); } }
    static CharacterActionController Ctrl(GameCharacter c) => (CharacterActionController)Field(c, "action");
    static void UntilWindup(GameCharacter actor)
    {
        for (int i = 0; i < 50; i++) { Tick(actor, 1); if (Ctrl(actor).Phase == ActionPhase.Windup) return; }
        throw new Exception("no windup reached");
    }
    static int Calls(GameCharacter target, string label = null) =>
        label == null ? ProbeAction.Calls.Where(k => k.Key.StartsWith(target.name + "|")).Sum(k => k.Value)
                      : ProbeAction.Calls.GetValueOrDefault(target.name + "|" + label);

    static int fails;
    static void Check(bool ok, string name, string detail)
    { Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {name}: {detail}"); if (!ok) fails++; }

    public static void Main()
    {
        // 1. normal combat: rotation normal -> skill1 -> normal ...
        {
            var p = Pair("rotation"); ProbeAction.Order.Clear();
            Tick(p.Actor, 300);   // 6s: windup .2 + recovery 1 per action -> ~5 actions
            string order = string.Join(",", ProbeAction.Order.Take(4));
            Check(order == "normal,skill1,normal,skill1", "rotation follows actionset", $"first 4 = {order}, total effects = {Calls(p.Target)}");
        }
        // 2. knockback during windup -> same action retried after stun, keeps attacking
        {
            var p = Pair("cancel"); ProbeAction.Order.Clear();
            UntilWindup(p.Actor);
            p.Actor.forced(Vector3.zero, .1f);
            Tick(p.Actor, 300);
            Check(Calls(p.Target) >= 3 && ProbeAction.Order.FirstOrDefault() == "normal",
                "knockback during windup", $"effects after = {Calls(p.Target)}, first = {ProbeAction.Order.FirstOrDefault()} (original bug: 0)");
        }
        // 3. re-enable N times (pool reuse) -> one LB per press
        foreach (bool animation in new[] { false, true })
            foreach (int enables in new[] { 1, 3, 6 })
            {
                var p = Pair($"reuse-{animation}-{enables}", animation);
                for (int i = 1; i < enables; i++) { p.Actor.gameObject.SetActive(false); p.Actor.gameObject.SetActive(true); p.Actor.active_obj(); SetField(p.Actor, "check_viewport", false); }
                p.Actor.LB_gauge = 100; p.Actor.use_LB();
                Tick(p.Actor, 30);
                Check(Calls(p.Target, "LB") == 1, $"LB once after {enables} enable(s), anim={animation}", $"LB effects = {Calls(p.Target, "LB")} (original bug: one per enable)");
            }
        // 4. LB while stunned still fires; normal actions do not run during stun
        {
            var p = Pair("stun-lb");
            p.Actor.LB_gauge = 100; p.Actor.use_LB();
            p.Actor.set_cant_handle_time(2f);
            Tick(p.Actor, 30);   // 0.6s, still stunned
            Check(Calls(p.Target, "LB") == 1 && Calls(p.Target, "normal") == 0, "LB during stun", $"LB = {Calls(p.Target, "LB")}, normal = {Calls(p.Target, "normal")}");
        }
        // 5. LB button with empty gauge / pressed twice
        {
            var p = Pair("lb-guard");
            p.Actor.LB_gauge = 50; p.Actor.use_LB(); Tick(p.Actor, 30);
            bool emptyBlocked = Calls(p.Target, "LB") == 0;
            p.Actor.LB_gauge = 100; p.Actor.use_LB(); p.Actor.LB_gauge = 100; p.Actor.use_LB(); Tick(p.Actor, 30);
            Check(emptyBlocked && Calls(p.Target, "LB") == 1, "LB guard", $"empty gauge blocked = {emptyBlocked}, double press -> LB = {Calls(p.Target, "LB")}");
        }
        // 6. gauge rises from normal actions, and resets on LB
        {
            var p = Pair("gauge");
            Tick(p.Actor, 300);
            float g = p.Actor.LB_gauge;
            p.Actor.LB_gauge = 100; p.Actor.use_LB();
            Check(g > 0 && p.Actor.LB_gauge == 0, "LB gauge", $"after attacks = {g}, after LB = {p.Actor.LB_gauge}");
        }
        // 7. no target -> no actions, no exception
        {
            var c = Create("alone"); Stage._stage = new Stage(); c.T = Team.Player; Stage._stage.roster.Add(c, Team.Player);
            int before = ProbeAction.Order.Count;
            Exception error = null;
            try { Tick(c, 100); } catch (Exception e) { error = e; }
            Check(error == null && ProbeAction.Order.Count == before, "no target", error == null ? "idle, no actions" : error.GetType().Name + ": " + error.Message);
        }
        // 8. STEP 2: a dead enemy in the roster is skipped, attacks go to the living one
        {
            var p = Pair("dead-skip");
            var dead = Create("dead-skip-dead"); dead.T = Team.Enemy; dead.current_hp = 0;
            p.Target.transform.position = new(3f, .5f, 0);   // the dead one is nearer, so it would be picked if not filtered
            Stage._stage.roster.Add(dead, Team.Enemy);
            Tick(p.Actor, 150);
            Check(Calls(dead) == 0 && Calls(p.Target) > 0, "dead enemy skipped (TargetSelector)", $"dead = {Calls(dead)}, alive = {Calls(p.Target)}");
        }
        // 9. B-5-3 enemy variant: rates survive re-enable (spawn() turns the enemy off and on -> Initialized runs again)
        {
            var boss = Create("variant-boss");
            int baseHp = boss.MAX_hp, baseAtk = boss.ATK;
            var toon = new Material(); toon.SetColor("_BaseColor", new Color(1, 1, 1, 1)); toon.SetColor("_1st_ShadeColor", new Color(.8f, .6f, .6f, 1));
            var body = boss.gameObject.AddComponent<Renderer>(); body.sharedMaterials = [toon];
            var fx = new Material(); fx.SetColor("_BaseColor", new Color(1, 1, 1, 1));
            var particle = boss.gameObject.AddComponent<ParticleSystemRenderer>(); particle.sharedMaterials = [fx];
            var v = new EnemyVariant { hpRate = 12, atkRate = 2.5f, scale = 1.8f, boss = true, tint = new Color(.6f, .3f, 1, 1) };
            string error = null;
            try
            {
                boss.ApplyVariant(v);
                boss.ApplyVariant(v);                                   // twice must not stack (x144)
                boss.gameObject.SetActive(false); boss.gameObject.SetActive(true);   // what spawn() does
            }
            catch (Exception e) { error = e.GetType().Name + ": " + e.Message; }
            int wantHp = (int)Math.Round(baseHp * 12f), wantAtk = (int)Math.Round(baseAtk * 2.5f);
            Check(error == null && boss.MAX_hp == wantHp && boss.current_hp == wantHp && boss.ATK == wantAtk,
                "variant rates after re-enable",
                error ?? $"base hp {baseHp} -> {boss.MAX_hp} (want {wantHp}), current {boss.current_hp}; base atk {baseAtk} -> {boss.ATK} (want {wantAtk})");
            Check(error == null && boss.transform.localScale == Vector3.one * 1.8f, "variant scale", error ?? $"scale.x = {boss.transform.localScale.x}");
            if (error == null)
            {
                Color baseC = body.materials[0].GetColor("_BaseColor"), shade = body.materials[0].GetColor("_1st_ShadeColor");
                bool tinted = Math.Abs(baseC.r - .6f) < 1e-4 && Math.Abs(baseC.g - .3f) < 1e-4 && Math.Abs(shade.r - .48f) < 1e-4;   // 두 번 불러도 한 번만 곱해짐
                bool fxUntouched = particle.materials[0].GetColor("_BaseColor").g == 1;
                bool sharedUntouched = toon.GetColor("_BaseColor").g == 1;
                Check(tinted && fxUntouched && sharedUntouched, "variant tint (renderers, not stacked, particles and shared material untouched)",
                    $"base {baseC}, shade {shade}, particle untouched = {fxUntouched}, shared untouched = {sharedUntouched}");
            }
            var plain = Create("variant-default");
            plain.ApplyVariant(EnemyVariant.Default);
            Check(plain.transform.localScale == Vector3.one, "default variant keeps scale 1", $"scale.x = {plain.transform.localScale.x} (0 = enemy invisible)");
        }
        Console.WriteLine(fails == 0 ? "ALL PASS" : $"{fails} check(s) failed");
        Environment.ExitCode = fails == 0 ? 0 : 1;
    }
}
