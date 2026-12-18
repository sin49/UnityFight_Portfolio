using System;
using System.Collections.Generic;

using UnityEngine;
using UnityEngine.Serialization;
[Serializable]
public class Character_action : IBattleAction
{

    public string skillname;
    public string skilldescription;

    public ActionType ActionType;

    public List<ActionClass> ActionDesc = new List<ActionClass>();
    List<float> ActionPowers { get; set; }
    List<float> Actiondurations { get; set; }

    public List<float> getActionpowers()
    {
        UpdateActionDescs();
        return ActionPowers;
    }
    public List<float> getActiondurations()
    {
        UpdateActionDescs();
        return Actiondurations;
    }
    public void UpdateActionDescs()
    {
        if (ActionPowers == null && Actiondurations == null)
        {
            ActionPowers = new List<float>();
            Actiondurations = new List<float>();
        }
        else if (ActionPowers.Count!=0) {
            return;
        }

        foreach (ActionClass ac in ActionDesc)
        {
            if (ac.getfigurepercent(skillLV) != 0)
                ActionPowers.Add(ac.getfigurepercent(skillLV));
            if (ac.getEffectPower(skillLV) != 0)
                Actiondurations.Add(ac.getEffectPower(skillLV));
        }

    }

    public int skillLV;
    
    public int SkillUpgrradefee { get {return 1000 + 1000 * (2 * skillLV); } }

    public float init_time;//실행 전 대기 시간
    public float WindupTime => init_time;   // IBattleAction
    public string action_name;

    public Team target_team;//player==우리팀,enemy==상대방
    public string action;

    public void UpgradeSkill()
    {
        skillLV++;
      
        if (ActionPowers != null && Actiondurations != null)
        {
            ActionPowers.Clear();
            Actiondurations.Clear();
        }
    }

    public Character_action(Team t = Team.Enemy, float init_time = 0.2f,
    Priority p = Priority.Distance, PrioritySort m = PrioritySort.highest, int
        targetmmbernumber = 1)
    {
        ActionDesc = new List<ActionClass>();
        skillname = "test";

        skilldescription = $"test description 공격력의 % 만큼 블라블라";
        this.action = null;
        target_team = t;
        this.init_time = init_time;
       
        action = "attack_basic";

    }
    public Character_action(iAct action,Team t=Team.Enemy,float init_time=0.2f,
    Priority p=Priority.Distance, PrioritySort m = PrioritySort.highest,int
        targetmmbernumber=1)
    {
        this.action = action.GetType().Name;
        target_team = t;
        this.init_time = init_time;
     
    }
   
    iAct act { get; set; }
   List<GameCharacter>[] targetBuffer;
    public void Invoke(int DMG,GameCharacter c) {
        
        if (action == null)
        {
            return;
        }
        if (targetBuffer == null || targetBuffer.Length != ActionDesc.Count)
        {
            targetBuffer = new List<GameCharacter>[ActionDesc.Count];
            for (int i = 0; i < targetBuffer.Length; i++) targetBuffer[i] = new List<GameCharacter>();
        }
        for (int i = 0; i < ActionDesc.Count; i++)
            ActionDesc[i].Target(c, targetBuffer[i]);


        try
        {
            if (act == null)
            {
                act = Activator.CreateInstance(Type.GetType(action)) as iAct;
            }

#if BATTLE_LOG
            // 반복문으로 문자열을 만드는 블록은 [Conditional]로 못 지워서 #if로 감쌈
            string n;
            n = $"{action_name}이 {c.name} 측으로 실행 됨\n" +
                $"액션 대상:";
            foreach (List<GameCharacter> targetlist in targetBuffer)
            {
                foreach (GameCharacter target in targetlist)
                {
                    n += target.name + " ";
                }
            }
            BattleLog.Info(n);
#endif

            for (int i = 0; i < ActionDesc.Count; i++)
            {
                act.Active(DMG, skillLV, ActionDesc[i], targetBuffer[i]);
                BattleLog.Info("액션 실행 중" + i);

            }
        }
        catch
        {
            UnityEngine.Debug.LogWarning($"불려오기 실패: 시도 함수{action}");
            return;
        }
       
    }//실행

}
[Serializable]
public class ActionClass
{
    public ActionClass()
    {
        figure = 100;
        target_team = Team.Enemy;
        TargetMemberNumber = 1;
    }
    public ActionDescription ActionDesc;
    public float figure;
    public float figureByMaxLV;
    public float EffectPower = 0;
    public float EffectPowerByMaxLV = 0;
    public float getEffectPower(int Lv)
    {
        return (float)Math.Round((EffectPower + (EffectPowerByMaxLV / 9 * (Lv-1))),2);
    }
    public BuffType bufftype = BuffType.none;
    public DebuffType debufftype = DebuffType.none;
    public Priority priority;
    public PrioritySort PrioritySort;
    public AttackType attacktype=AttackType.single;
    public float attacksize=0;
    public int TargetMemberNumber;
    public Team target_team;//player==우리팀,enemy==상대방
    public float getfigurepercent(int LV)
    {
        return  (int)Mathf.Round(figure + Mathf.Round(figureByMaxLV / 9) * (LV- 1)) ;
    }
    public int getfigure(int n,int atk=1)
    {
        return (atk*Mathf.RoundToInt(figure + Mathf.Round(figureByMaxLV / 9) * (n - 1)))/100;
    }
    static readonly List<ITargetable> selectBuffer = new List<ITargetable>();
    public void Target(GameCharacter c,List<GameCharacter> results)
    {
        results.Clear();
        if(priority==Priority.self)
        {
            results.Add(c);
                return;
        }

        Team team = target_team == Team.Player ? c.T : (c.T == Team.Player ?
            Team.Enemy : Team.Player);
        var targets = Stage._stage.Targets;

        targets.Select(team, c.transform.position, priority,
            PrioritySort, TargetMemberNumber, selectBuffer);
        if (attacktype == AttackType.Circlerange)
        {
            int picked = selectBuffer.Count;
            for (int i = 0; i < picked; i++)
                targets.AddInRange(team, selectBuffer[i].Position, attacksize, selectBuffer);
            selectBuffer.RemoveRange(0, picked);
        }
        for (int i = 0; i < selectBuffer.Count; i++)
            results.Add((GameCharacter)selectBuffer[i]);
    }
}