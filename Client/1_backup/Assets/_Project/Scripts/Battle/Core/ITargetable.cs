using UnityEngine;

public interface ITargetable 
{
   Vector3 Position { get; }
    bool IsAlive { get; }
    int CurrentHp { get; }

    bool Focused { get; }
}
