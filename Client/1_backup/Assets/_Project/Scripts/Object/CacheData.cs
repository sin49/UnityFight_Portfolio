// 로컬 캐시: 접속 정보(ConnectionCache), 플레이 설정(GamePlayCache)
// 2026-11-29: 기능별로 파일을 나눔. 코드 내용은 그대로 옮김
using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

[Serializable]
public class ConnectionCache
{
    public string IP;
    public string Name;
    public string UID;
    public string LaunchingVersion;
    public string LastestConnection;

    public string accountBackupjsondata;

}
[Serializable]
public class GamePlayCache
{
    public bool BasciGamePlayTutorialComplete1;
    public bool BasciGamePlayTutorialComplete2;
    public int CharacterSortOption1;
    public int CharacterSortOption2;
}
