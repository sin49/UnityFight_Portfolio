// AI-written dev tool (Claude, 12/5): 전투 측정기(BattleMetricsRecorder)를 켜고 끄는 창.
// 측정기는 기본으로 꺼져 있고, 여기서 켜야 다음 Play부터 생김. label도 Play 전에 여기서 정함.
using UnityEditor;
using UnityEngine;

public class BattleMetricsWindow : EditorWindow
{
    [MenuItem("Tools/Battle Metrics")]
    static void Open() => GetWindow<BattleMetricsWindow>("Battle Metrics");

    void OnGUI()
    {
        bool enabled = EditorPrefs.GetBool(BattleMetricsRecorder.EnabledPrefKey, false);
        string label = EditorPrefs.GetString(BattleMetricsRecorder.LabelPrefKey, "baseline");

        EditorGUI.BeginChangeCheck();
        enabled = EditorGUILayout.Toggle("측정 켜기", enabled);
        label = EditorGUILayout.TextField("label", label);
        if (EditorGUI.EndChangeCheck())
        {
            EditorPrefs.SetBool(BattleMetricsRecorder.EnabledPrefKey, enabled);
            EditorPrefs.SetString(BattleMetricsRecorder.LabelPrefKey, label.Trim());
        }

        EditorGUILayout.HelpBox(enabled
            ? $"다음 Play부터 측정해요 (label '{label}'). 스테이지에 들어가면 자동 재시도로 3회 측정한 뒤 Play가 끝나요.\n결과: docs/measure/battle_metrics_v2.csv\n측정이 끝나면 꺼 두세요."
            : "꺼져 있어요. Play해도 측정기가 생기지 않아요.",
            enabled ? MessageType.Warning : MessageType.Info);
    }
}
