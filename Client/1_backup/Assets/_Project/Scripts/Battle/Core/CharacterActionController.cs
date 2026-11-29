using System;
using System.Collections.Generic;


public enum ActionPhase
{
    Waiting,
    Windup,
    Recovery,
    Ultimate
}

public sealed class CharacterActionController
{
    IBattleAction ultimate;
    int nextIndex;
    float timer;
    IReadOnlyList<IBattleAction> rotation;

    float recoverTime;

    public CharacterActionController(IReadOnlyList<IBattleAction> rotation, float recoveryTime)
    {
        this.rotation = rotation;
        this.recoverTime = recoveryTime;
        Reset();
    }
    public ActionPhase Phase { get; private set; }
    public IBattleAction Current { get; private set; }
    public event Action<IBattleAction> WindupStarted;
    public event Action<IBattleAction> Executed;
    public event Action<IBattleAction> UltimateExecuted;


    public void Tick(float dt, bool canAct, bool targetInRange) {
        switch (Phase)
        {
            case ActionPhase.Waiting:
                if (canAct && targetInRange)
                {
                    if (Current == null)
                    {
                        Current = rotation[nextIndex];
                        nextIndex = (nextIndex + 1) % rotation.Count;
                      
                    }
                    Phase = ActionPhase.Windup;
                    timer = 0;
                    WindupStarted?.Invoke(Current);
                }
                
                break;
            case ActionPhase.Windup:
                if (canAct)
                {
                    timer += dt;
                    if (timer >= Current.WindupTime)
                    {
                        var done = Current;
                        Current = null;
                  
                        Phase = ActionPhase.Recovery;
                        timer = recoverTime;

                        Executed?.Invoke(done);
                    }

                }
              
                    break;
                case ActionPhase.Recovery:
                if(canAct)
                {
                    timer -= dt;
                    if (timer <= 0)
                    {
                        Phase = ActionPhase.Waiting;
                    }
                }
             
                break;
                case ActionPhase.Ultimate:
                timer += dt;
                if (timer >= ultimate.WindupTime)
                {
                    var done = ultimate;
                    ultimate = null;
                    Phase = ActionPhase.Recovery;
                    timer = recoverTime;
                    UltimateExecuted?.Invoke(done);

                }
               
                    break;
        }
    }
    public void Cancel()
    {
        if (Phase != ActionPhase.Windup)
            return;

        Phase = ActionPhase.Waiting;
        timer = 0;
    }
    public bool TryStartUltimate(IBattleAction ultimate) {
       if(Phase == ActionPhase.Ultimate)
            return false;
        if (Phase == ActionPhase.Windup)
            Cancel();

      this.ultimate = ultimate;
        Phase = ActionPhase.Ultimate;
        timer = 0;

        return true;
    }
    public void Reset()
    {
        Phase = ActionPhase.Waiting;
        Current = null;
        ultimate = null;
        nextIndex = 0;
        timer = 0;

    }
}
