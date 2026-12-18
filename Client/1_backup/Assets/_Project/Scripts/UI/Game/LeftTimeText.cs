using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class LeftTimeText : MonoBehaviour
{

    TextMeshProUGUI s;
    // Update is called once per frame
    private void Awake()
    {
        s = this.gameObject.GetComponent<TextMeshProUGUI>();
    }
    void Show(int second)
    {
        s.SetText("{0}:{1:00}", second / 60, second % 60);
    }
    private void Start()
    {
        Stage._stage.SecondsLeftChanged += Show;
        Stage._stage.Began += Refresh;
        Refresh();
    }
    // 전투 설정이 오기 전엔 비워 둠 (기본값 3:00이 잠깐 보이지 않게)
    void Refresh()
    {
        if (Stage._stage.WaveCount == 0) s.text = "";
        else Show((int)Stage._stage.left_time);
    }
    private void OnDestroy()
    {
        if(Stage._stage != null)
        {
            Stage._stage.SecondsLeftChanged -= Show;
            Stage._stage.Began -= Refresh;
        }
    }
}
