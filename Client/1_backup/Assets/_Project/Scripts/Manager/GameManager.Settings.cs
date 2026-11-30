// 설정: 음량·그래픽 (ini 파일)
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
    #region setting
    
    public SettingData _settingdata;
    public AudioMixer audiomixer;
    public int GraphicSettingindex = 2;
    public void SaveSetting()
    {
        FileIOManager.CreateSetting(_settingdata);
    }
    public void loadSetting()
    {
        _settingdata = FileIOManager.loadSetting();
        if( _settingdata.BGMVolume!=0 ) 
        audiomixer.SetFloat("BG", Mathf.Log10(_settingdata.BGMVolume) * 10);
        else
            audiomixer.SetFloat("BG", -80);
        if( _settingdata.SEVolume!=0)
        audiomixer.SetFloat("SE", Mathf.Log10(_settingdata.SEVolume) * 10);
        else
            audiomixer.SetFloat("SE", -80);
        QualitySettings.SetQualityLevel(GraphicSettingindex, false);
    }
    public void ReWriteSetting(string section, string key, string value)
    {
        FileIOManager.ReWriteSetting(section, key, value);
    }
    #endregion
}
