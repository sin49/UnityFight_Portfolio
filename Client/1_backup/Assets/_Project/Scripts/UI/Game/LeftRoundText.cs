using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class LeftRoundText : MonoBehaviour,StageObserver
{
    TextMeshProUGUI s;

    public void UpdateInformation(int n)
    {
        if (Show(n)) StartCoroutine(RoundTextColorChanged());
    }
    // PvP는 라운드가 하나뿐이라 "PvP"만 (상대 이름은 가운데 시작 글자에 나옴). 반환값: 라운드를 보여 줬는지
    bool Show(int n)
    {
        if (Stage._stage.OpponentName != null) { s.text = "PvP"; return false; }
        if (Stage._stage.WaveCount == 0) { s.text = ""; return false; }   // 아직 전투 시작 전
        s.text = n + "/" + Stage._stage.WaveCount;
        return true;
    }
    IEnumerator RoundTextColorChanged()
    {
        s.color = Color.red;
        yield return new WaitForSeconds(0.2f);
        s.color = Color.black;
    }
    // Update is called once per frame
    private void Awake()
    {
        s = this.gameObject.GetComponent<TextMeshProUGUI>();
      
    }
    private void Start()
    {
        Stage._stage.AddObserver(this);
        Stage._stage.Began += Refresh;
        Refresh();   // 씬에 적힌 예전 값(1/3)이 잠깐 보이지 않게
    }
    void Refresh() => Show(Mathf.Max(1, Stage._stage.current_round_number));
    private void OnDestroy()
    {
        if (Stage._stage != null) Stage._stage.Began -= Refresh;
    }
  
}
