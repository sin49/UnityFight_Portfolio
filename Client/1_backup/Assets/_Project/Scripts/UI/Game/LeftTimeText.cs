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
        Show((int)Stage._stage.left_time);
        Stage._stage.SecondsLeftChanged += Show;
    }
    private void OnDestroy()
    {
        if(Stage._stage != null)
        {
            Stage._stage.SecondsLeftChanged -= Show;
        }
    }
}
