// 공용 UI: 로딩 이미지·팝업·에러·레벨업 창 (DontDestroyOnLoad 캔버스)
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
    public TextMeshProUGUI ChasingLOG;
    public void ActiveChasingLog(String s)
    {
        ChasingLOG.gameObject.SetActive(true);
        ChasingLOG.text = s;
    }
   
    #region GameManagerCanvas
    public GameObject LoadingImg;
    public GameObject SingleModeText;
    public GameObject grayBG;
    public GameObject invisibleBG;
    public bool OnError;
    public DescriptionPopUp ITemPopUp;
    public DescriptionPopUp ChrPopUP;
   public ItemDescriptionUI ItemDescription;
   
    public LVUpUI LVUpUI;
    public ErrorMessage error;
    public WarningMessage Warning;
    public void ActiveGrayBG()
    {
        grayBG.SetActive(true);
    }
    public void ActiveInvisibleBG()
    {
        invisibleBG.SetActive(true);
    }
    public void DeactiveInvisibleBG()
    {
        invisibleBG.SetActive(false);
    }
    public  void DeactiveGrayBG()
    {
        if (!LoadingImg.activeSelf &&
            !ItemDescription.gameObject.activeSelf && !error.gameObject.activeSelf &&
            !Warning.gameObject.activeSelf)
            grayBG.SetActive(false);
    }
    public void ActiveSignleModeText()
    {
        SingleModeText.SetActive(true);
    }
    public void ActiveChrPopUp(string name,Transform t)
    {
        ChrPopUP.ActivePopUp(name,t);
        ChrPopUP.gameObject.SetActive(true);
    }
    public void ActiveLVUpUI(int LV,int PastStamina,
        int CurrentStamina)
    {
        ActiveGrayBG();
        Sfx.Play("level_up");
        LVUpUI.ActiveLVUpUI(LV.ToString(),
            PastStamina.ToString(), CurrentStamina.ToString());
    }
    public void ActiveError(string s)
    {
        ActiveGrayBG();
        error.activemessage(s);
        OnError = true;
    }
    public void ActiveWarning(string s,Action a=null)
    {
        ActiveGrayBG();
        Warning.activemessage(s, a);
    }
    public void ActiveDescPopUp(string name,string desc,Transform t)
    {
        ITemPopUp.ActivePopUp(name,desc,t);
        ITemPopUp.gameObject.SetActive(true);
    }
  
    public void ActiveItemDescription(item i)
    {
        ActiveGrayBG();
        ItemDescription.ActiveItem(i);
        ItemDescription.gameObject.SetActive(true);
    }
    public void ActiveLoadingImg()
    {
        if (SceneManager.GetActiveScene().name != "Loading")
        {
            LoadingImg.SetActive(true);
            ActiveInvisibleBG();
        }
    }
    public void DeactiveLoadingImg()
    {

        LoadingImg.SetActive(false);
        DeactiveInvisibleBG();
    }
    #endregion
}
