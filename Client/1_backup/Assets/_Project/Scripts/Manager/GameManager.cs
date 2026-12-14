using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DataExecute;
using UnityEngine.SceneManagement;
using UnityEngine.Audio;
using System;
using network;
using TMPro;

public enum ClientRunMode { Standalone, Online }

// 게임 전체 싱글턴. 하는 일별 코드는 GameManager.Shop / Popup / Settings / Account.cs
public partial class GameManager : MonoBehaviour
{
  
    public UserAccountData Account;
    public GamePlayCache GamePlayCache;


    public static GameManager instance;
    private void Awake()
    {
        if(instance==null)
        instance = this;
        else if(instance!=this)
        {
            Destroy(this.gameObject);
        }

        network =new UnityNetWorkHandler( this.gameObject.GetComponent<NetworkManager>());
        GamePlayCache = new GamePlayCache() { BasciGamePlayTutorialComplete1 = true ,BasciGamePlayTutorialComplete2=true,CharacterSortOption1=0,CharacterSortOption2=0};
        error.gameObject.SetActive(false);

        Account = null;

        DontDestroyOnLoad(this);
  
    }
    private void Start()
    {
        loadSetting();
    }
    private void FixedUpdate()
    {
        if (Account != null) 
            Account.AccountUpdate();

        if (Input.GetKey(KeyCode.Escape))
            Application.Quit();

    }
    public void SendPacket(IPacket packet) => network.Send(packet);
    public string UID => Account.uid;

}
