using System.Collections;
using TMPro;
using UnityEngine;

public class PvpResultUI : MonoBehaviour
{

    public TextMeshProUGUI WinText;
    public TextMeshProUGUI StateText;
 
    bool ResultReceived;
    void OnEnable() { PvpClientHandler.RecordUpdated += OnSaved; }
    void OnDisable() { PvpClientHandler.RecordUpdated -= OnSaved; }
    public void show(bool win)
    {
        this.gameObject.SetActive(true);

        WinText.SetText(win ? "Win" : "Lose");
        if(!StateText.gameObject.activeSelf)
        StateText.gameObject.SetActive(true);
        StateText.SetText("결과 처리 중...");

        StartCoroutine(WaitResponse());

    }
    IEnumerator WaitResponse()
    {
        yield return new WaitForSecondsRealtime(5f);
        if (!ResultReceived) StateText.SetText("전송 실패");
    }
    void OnSaved(int w, int l)         
    {
        ResultReceived = true;
        StateText.gameObject.SetActive(false);
    }
    public void MenuButton() => LoadManager.instance.BackMainMenu(null);
}
   

