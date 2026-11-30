

using System;
using System.Collections.Generic;

using UnityEngine;

public sealed class TargetSelector 
{
    readonly CharacterRoster roster;
    readonly System.Random random;

    public TargetSelector(CharacterRoster roster, System.Random random = null)
    {
        this.roster = roster;
        this.random = random??new System.Random();
    }

    public ITargetable FindNearest(Team team, Vector3 from)
    {
        var targets = roster.Get(team);
        ITargetable nearest = null;
        float nearestDistance = float.MaxValue;
        for(int i=0; i < targets.Count; i++)
        {
            var target = targets[i];
            if (!target.IsAlive) continue;
            float distance = (target.Position - from).sqrMagnitude;
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = target;
            }
        }
       
        return nearest;
    }


    struct Scored { public ITargetable unit;public float score; }
    readonly List<Scored> buffer = new List<Scored>();
    static readonly Comparison<Scored> Ascending = (a, b) => a.score.CompareTo(b.score);

    public void Select(Team team, Vector3 from, Priority priority, PrioritySort sort, int count, List<ITargetable> results)
    {
        results.Clear();
        buffer.Clear();
        bool anyFocused = false;

        var List= roster.Get(team);
      
        for (int i = 0; i < List.Count; i++)
        {
            if (List[i].Focused && List[i].IsAlive)
            {
                anyFocused = true;
                break;
            }
        }

        
 

      
         
            for (int i = 0; i < List.Count; i++)
            {
                var u = List[i];
                if (!u.IsAlive) continue;
                if (anyFocused && !u.Focused) continue;

 
            float score = 0;
            switch (priority)
            {
                case Priority.Distance:
                    score = (u.Position - from).sqrMagnitude;
                    break;
                case Priority.HP:
                    score = u.CurrentHp;
                    break;
            }
            buffer.Add(new Scored { unit = u, score = score });
            }


            if(buffer.Count == 0)
            {
                return;
            }

            buffer.Sort(Ascending);

            switch(sort)
            {
                case PrioritySort.highest:
                    Take(0, 1, Math.Min(count,buffer.Count), results);
                    break;
                case PrioritySort.Lowest:
                    Take(buffer.Count - 1, -1, Math.Min(count,buffer.Count), results);
                    break;
                case PrioritySort.secondHighest:
                    if(buffer.Count > 1)
                    {
                        Take(1, 1, Math.Min(count, buffer.Count - 1), results);
                    }
                    else
                    {
                        Take(0, 1, 1, results);
                    }
                    break;
                case PrioritySort.SecondLowest:
                    if (buffer.Count > 1)
                    {
                        Take(buffer.Count - 2, -1, Math.Min(count, buffer.Count - 1), results);
                    }
                    else
                    {
                        Take(0, 1, 1, results);
                    }
                    break;
                case PrioritySort.All:
                    Take(0, 1, buffer.Count, results);
                    break;
                case PrioritySort.RandomAndMultiple:
                    for(int i = 0; i < count; i++)
                    {
                        results.Add(buffer[random.Next(buffer.Count)].unit);
                    }
                    break;
                case PrioritySort.RandomAndNotMultiple:
                    int c = Math.Min(count, buffer.Count);
                    for (int i = 0; i < c; i++)
                    {
                        int j=random.Next(i, buffer.Count);
                        var tmp = buffer[i];

                        buffer[i] = buffer[j];
                        buffer[j] = tmp;
                        results.Add(buffer[i].unit);
                    }
                    break;

            }
        
    }

    public void AddInRange(Team team, Vector3 center, float radius, List<ITargetable> results)
    {
        var targets = roster.Get(team);
        for (int i = 0; i < targets.Count; i++)
        {
            if (!targets[i].IsAlive) continue;
            if ((targets[i].Position - center).sqrMagnitude <= radius * radius)
            {
                results.Add(targets[i]);
            }
        }
    }

    void Take(int start,int step,int count,List<ITargetable> results)
    {
        for(int i=0,idx=start; i < count && idx < buffer.Count; i++, idx += step)
        {
            results.Add(buffer[idx].unit);
        }
    }
}

