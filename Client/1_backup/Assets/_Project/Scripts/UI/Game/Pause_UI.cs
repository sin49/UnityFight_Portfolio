using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class Pause_UI : MonoBehaviour
{
    public Button resume_button;
    public Button Setting_button;
    public Button PauseButton;
    public GameObject OnPauseUI;
    private void Awake()
    {
        resume_button.onClick.AddListener(() =>
        {
            OnPauseUI.SetActive(false);
            Time.timeScale = 1;
        });
        PauseButton.onClick.AddListener(() =>
        {
            OnPauseUI.SetActive(true);
            Time.timeScale = 0;
        });
        OnPauseUI.SetActive(false);
        // 전투 씬에는 설정 창이 없어서 눌러도 아무 일이 없음 → 버튼을 숨김 (나머지 버튼은 가로 정렬로 다시 붙음)
        if (Setting_button != null) Setting_button.transform.parent.gameObject.SetActive(false);
    }
    private void Update()
    {
      
    }
}
