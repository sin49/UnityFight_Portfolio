using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
[Serializable]
public class StageInformation
{
    public string ID;
    public string name;
    public int waveNumber;
    public List<CharacterData> SpawnCharacterList;
    // SpawnCharacterList와 같은 번호끼리 짝 (i번 적의 색·크기·배율·보스 여부). 없거나 짧으면 기본값 → 예전 스테이지 파일도 그대로 동작
    public List<EnemyVariant> enemyVariants = new List<EnemyVariant>();
    public List<spawnInformation> spawn;
    public int StaminaNeed;
    public List<StageReward> rewardlist;
    public List< StageMission> missionarray = new List<StageMission>();
    public String TerrainDataName;

    public EnemyVariant VariantOf(int enemyIndex)
    {
        if (enemyVariants == null || enemyIndex < 0 || enemyIndex >= enemyVariants.Count || enemyVariants[enemyIndex] == null)
            return EnemyVariant.Default;
        return enemyVariants[enemyIndex];
    }
}

[Serializable]
public class spawnInformation
{
   
     public spawnInformation(int n)
    {
        index = n;
        number = 1;
        round = 1;
    }
    public int index;
    public int number;
    public int round;
    
}
[Serializable]
public class StageReward
{
    public item item;
    [Range(0,1)]
    public float per;
}