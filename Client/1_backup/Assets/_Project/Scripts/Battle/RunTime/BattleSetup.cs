using System.Collections.Generic;
using UnityEngine;

public sealed class BattleWave
{
    public readonly List<int> Enemies=new List<int>();
}

public sealed class BattleSetup
{
    public readonly List<GameObject> Players = new List<GameObject>();
    public readonly List<GameObject> EnemyTypes = new List<GameObject>();

    public List<(CharacterInformation Info, CharacterData Data)> PlayerStats, EnemyStats;
    public GameObject Terrain;
    public readonly List<BattleWave> Waves = new List<BattleWave>();
    public float TimeLimit=180f;

    public PlayerData[] PlayerDatas;        
    public StageInformation Stage;        
    public System.Action<BattleResult> Finished;   
    public string OpponentName;   // PvP일 때만: 화면에 VS 상대 이름 표시

    public bool WaveHasBoss(int Wave) => Waves[Wave- 1].Enemies.Exists(i => VariantOf(i).boss);

    public readonly List<EnemyVariant> Variants = new List<EnemyVariant>();   // EnemyTypes와 같은 번호끼리 짝 (PvP는 비어 있음)

    public EnemyVariant VariantOf(int type) => type < Variants.Count ? Variants[type] : EnemyVariant.Default;
    public static BattleSetup FromStage(StageInformation info, List<GameObject> players, List<GameObject> enemyTypes,
                                        PlayerData[] playerDatas, GameObject terrain)
    {
        var s = new BattleSetup { Stage = info, PlayerDatas = playerDatas, Terrain = terrain };
        s.Players.AddRange(players);
        s.EnemyTypes.AddRange(enemyTypes);
        for(int i=0; i <enemyTypes.Count; i++)
        {
            
            s.Variants.Add(info.VariantOf(i));
        }
        for (int round = 1; round <= info.waveNumber; round++)
        {
            var wave = new BattleWave();
            foreach (var spawn in info.spawn)
            {
                if (spawn.round != round) continue;
                for (int k = 0; k < spawn.number; k++)
                    wave.Enemies.Add(spawn.index);
            }
            s.Waves.Add(wave);        
        }
        return s;
    }
}