using System.Collections;
using TMPro;
using UnityEngine;

public class PvpResultUI : MonoBehaviour
{

    public TextMeshProUGUI WinText;
    public TextMeshProUGUI StateText;

    public TextMeshProUGUI ScoreText;

    public PvPOpponentRow Mine;       // 왼쪽: 내 이름·점수·덱
    public PvPOpponentRow Opponent;   // 오른쪽: 상대 이름·점수·덱
 
    bool ResultReceived;
    void OnEnable() { PvpClientHandler.RecordUpdated += OnSaved;
        PvpClientHandler.ScoreUpdated += OnScore;
    }
    void OnDisable() { PvpClientHandler.RecordUpdated -= OnSaved;
        PvpClientHandler.ScoreUpdated -= OnScore;
    }

    void OnScore(int score, int change, int opponentScore)
    {
        Mine.ScoreText.text = score.ToString();
        if (opponentScore >= 0) Opponent.ScoreText.text = opponentScore.ToString();   // 봇은 점수가 안 바뀜
        ScoreText.text = $"{score - change} → {score} ({change:+0;-0;0})";
        ScoreText.color = change >= 0 ? new Color(1f, 0.82f, 0.3f) : new Color(1f, 0.4f, 0.4f);
        Sfx.Play(change >= 0 ? "score_up" : "score_down");
    }
    public void show(bool win, S_PvpOpponent mine, S_PvpOpponent opponent)
    {
        this.gameObject.SetActive(true);
        Mine.Show(mine, null);
        Mine.ScoreText.text = "";   // 내 점수는 서버 응답이 오면 표시
        Opponent.Show(opponent, null);
        ScoreText.SetText("");

        WinText.SetText(win ? "Win" : "Lose");
        if(!StateText.gameObject.activeSelf)
        StateText.gameObject.SetActive(true);
        StateText.SetText("결과 처리 중...");

        StartCoroutine(WaitResponse());

    }
    IEnumerator WaitResponse()
    {
        yield return new WaitForSecondsRealtime(5f);
        if (!ResultReceived) ShowFailed();
    }
    public void ShowFailed() => StateText.SetText("기록이 저장되지 않았습니다");
    void OnSaved(int w, int l)         
    {
        ResultReceived = true;
        StateText.gameObject.SetActive(false);
    }
    public void MenuButton() => LoadManager.instance.BackMainMenu(null);
}
   

