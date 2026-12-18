// 서버 접속·계정: 실행 모드(싱글/온라인), 버전 확인, 계정 생성·접속·저장, 오프라인 스태미나 계산
// 2026-11-30: GameManager를 하는 일별로 파일을 나눔 (partial). 코드 내용은 그대로 옮김
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using DataExecute;
using UnityEngine.SceneManagement;
using UnityEngine.Audio;
using System;
using network;
using TMPro;

public partial class GameManager
{
    #region network&load
    public string ServerMessage;
    public bool OnServerConnect;
    UnityNetWorkHandler network;
    public void DisConnectServer()
    {
        network.DisConnectServer();
        Account = null;
    }
   public IEnumerator TryCheckAppVer()
    {
        yield break;

    }
    [SerializeField] ClientRunMode runMode = ClientRunMode.Standalone;
    public ClientRunMode RunMode { get { return runMode; } }
    // Compatibility property for existing Title/UI callers; no second mode bool.
    public bool singlemode
    {
        get { return runMode == ClientRunMode.Standalone; }
        set { SetRunMode(value ? ClientRunMode.Standalone : ClientRunMode.Online); }
    }

    // Choose a mode on Title, before starting an account operation.
    public void SetRunMode(ClientRunMode mode)
    {
        if (runMode == mode) return;
        if (network != null) network.DisConnectServer();
        runMode = mode;
        OnServerConnect = false;
        ServerMessage = null;
        Account = null;
    }
    public void UseStandaloneMode() { SetRunMode(ClientRunMode.Standalone); }
    public void UseOnlineMode() { SetRunMode(ClientRunMode.Online); }
    public IEnumerator TryConnectServer()
    {
        if (singlemode)
        {
            OnServerConnect = false;
            yield break;
        }
        OnError = false;
        yield return network.WaitForConnection(false);   // 실패 안내는 타이틀이 함
    }
  
    public void Deleteaccountcorutine()
    {
        FileIOManager.DeleteConnectionCache();
        ActiveWarning("클라이언트의 데이터가 초기화 되었습니다.\n" +
            "타이틀로 돌아갑니다.", () =>
            {
                Account = null;
                LoadManager.instance.LoadTitle();
            });
        
    }
    
    public IEnumerator createaccountcorutine(string username)//코루틴으로 만들어야하나?
    {
        if (singlemode)
        {
            yield return StartCoroutine(createaccountcorutineSingle(username));
            yield break;
        }
        OnError = false;
        ActiveLoadingImg();
        yield return StartCoroutine(network.TryCreateAccount(username));
        DeactiveLoadingImg();
        if (!OnError && Account != null) FileIOManager.MakeConnectionCache(Account);
    }
    public IEnumerator createaccountcorutineSingle(string username)
    {
        if (!singlemode)
        {
            yield return StartCoroutine(createaccountcorutine(username));
            yield break;
        }

        OnError = false;
        ActiveLoadingImg();
        yield return new WaitForSeconds(0.2f);
        Account= LoadManager.instance.loaddummyAccount();
        //Account.

        DeactiveLoadingImg();

    }
    public IEnumerator ConnectAccountCorutine(string uid)//계정 연결 시도
    {
        if (singlemode)
        {
            yield return StartCoroutine(FakeConnectAccountCorutine(uid));
            yield break;
        }
        OnError = false;
        ActiveLoadingImg();
        yield return StartCoroutine(network.TryConnectAccount(uid));
        DeactiveLoadingImg();
        if (!OnError && Account != null) FileIOManager.MakeConnectionCache(Account);
    }
    public IEnumerator FakeConnectAccountCorutine(string uid)//서버 고장 문제로 싱글 전환 가짜 계정 생성
    {
        if (!singlemode)
        {
            yield return StartCoroutine(ConnectAccountCorutine(uid));
            yield break;
        }

        OnError = false;
        ActiveLoadingImg();
        yield return new WaitForSeconds(0.2f); // 연출용 대기

        // 1. UserDataManager를 통해 로컬에 만들어둔 완벽한 템플릿(AccountTemplet.json)을 불러옵니다.
        DataExecute.UserDataManager dataManager = new DataExecute.UserDataManager();
        UserAccountDataNetworkMember templateMember = dataManager.GetUserAccountTemplet();

        if (Account == null)
        {
            Account = new UserAccountData();
        }

        // 2. 서버에서 받은 것처럼 템플릿 데이터를 계정에 덮어씌웁니다.
        Account.GetNetworkMember(templateMember);

        // 3. UI 구동을 위해 UID와 골드/스테미나를 넉넉하게 세팅해 줍니다.
        Account.uid = uid;
        Account.username = "포트폴리오(싱글)";
        Account.MaxStamina = 999;
        Account.Stamina = 999;
        Account.SetMoney(999999);

        // 4. 로컬 캐시 갱신 후 화면 전환
        FileIOManager.MakeConnectionCache(Account);

        DeactiveLoadingImg();
        yield break;
    }
    public IEnumerator saveAccountcorutine(Action act)//계정 저장
    {
        if (singlemode)
        {
            ActiveLoadingImg();
            yield return new WaitForSeconds(0.1f);
            DeactiveLoadingImg();
            if (act != null) act();
            yield break;
        }
        OnError = false;
        ActiveLoadingImg();
        if (Account == null)
            ActiveError("No online account is loaded.");
        else
            yield return StartCoroutine(network.TrySaveAccount(Account, act));
        DeactiveLoadingImg();
    }
   
    #region calculate stamina
    static Tuple<float, int> calculatebydate(string current, string Lastest, float timer, int stamina, int Maxstamina)
    {

        if (stamina < Maxstamina)
        {
            TimeSpan ts = DateTime.ParseExact(current, "yyyyMMddHHmmss", null) - DateTime.ParseExact(Lastest, "yyyyMMddHHmmss", null);
            int second = Mathf.RoundToInt((float)ts.TotalSeconds);

            int AddStamina = second / global.StaminaCreateTime;
            stamina += AddStamina;
      
            if (stamina >= Maxstamina)
            {

                stamina = Maxstamina;
                timer = global.StaminaCreateTime;
            }
            else
            {
                timer -= second % global.StaminaCreateTime;
                if (timer <= 0)
                {

                    if (++stamina == Maxstamina)
                    {
                        timer = global.StaminaCreateTime;
                    }
                    else
                    {
                        timer = global.StaminaCreateTime + timer;
                    }
                }
            }
        }

        return new Tuple<float, int>(timer, stamina);
       
    }

    #endregion

    #endregion
}
