
using System.Collections.Generic;

public sealed class CharacterRoster
{
    readonly List<ITargetable> players = new List<ITargetable>();
    readonly List<ITargetable> enemies = new List<ITargetable>();

    List<ITargetable> ListOf(Team team) => team == Team.Player ? players : enemies;

    public IReadOnlyList<ITargetable> Get(Team team) => ListOf(team);
    public void Add(ITargetable target, Team team) { if (!ListOf(team).Contains(target)) ListOf(team).Add(target); }
    public void Remove(ITargetable target, Team team) { ListOf(team).Remove(target); }
    public void Clear()
    {
        players.Clear();
        enemies.Clear();
    }

}
