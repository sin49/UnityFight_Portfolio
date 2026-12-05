// Measurement tool written by AI (Claude) for before/after comparison.
// Off by default: turn it on in Tools > Battle Metrics (Editor) or with BATTLE_METRICS in a Development Build.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;

/// <summary>
/// 전투 구간의 프레임 시간과 GC 할당을 기록해 CSV로 남긴다.
/// 씬에 배치할 필요 없음: 플레이 시작 시 자동 생성(DontDestroyOnLoad).
/// 흐름: 전투 진행 감지 → 워밍업 → 지정 시간 기록 → CSV 저장 → 다음 전투까지 대기.
/// Inspector(DontDestroyOnLoad 아래 [BattleMetricsRecorder])에서 label을 바꾸면 CSV에 같이 기록된다.
/// </summary>
public class BattleMetricsRecorder : MonoBehaviour
{
    [Tooltip("CSV에 남길 실행 이름. 예: baseline, log-removed")]
    public string label = "baseline";
    public float warmupSeconds = 2f;
    public float recordSeconds = 10f;
    public bool writePerFrameCsv = true;
    [Tooltip("이 횟수만큼 전투를 측정하면 배치 종료")]
    public int runsPerBatch = 3;
    [Tooltip("켜면 Stage.ReTryStage()로 자동 반복. 재시도 지형 버그는 11/28 수정됨.\n" +
             "끄면: 측정이 끝날 때마다 Stage.BackStage()로 스테이지 선택 화면에 돌아감 → 같은 스테이지에 다시 들어가면 다음 회차 측정")]
    public bool autoRetry = true;
    [Tooltip("배치가 끝나면 Play 모드 자동 종료 (Editor)")]
    public bool exitPlayModeWhenDone = true;
    int runIndex;
    bool batchStarted;
    readonly List<float> batchAllocPerFrame = new List<float>();
    readonly List<float> batchAvgFrameMs = new List<float>();

    // 선택: 행동 1회당 할당을 보려면 행동이 실제로 실행되는 곳에서 한 줄 호출.
    // 빌드에서 호출이 사라지도록 Conditional 처리.
    static int actionCount;
    [System.Diagnostics.Conditional("UNITY_EDITOR"), System.Diagnostics.Conditional("DEVELOPMENT_BUILD")]
    public static void CountAction() => actionCount++;

    enum State { WaitingForBattle, Warmup, Recording, Done }
    State state;
    float stateTime;
    float lastLeftTime = -1f;
    Stage measuredStage;

    ProfilerRecorder gcAllocRecorder, gcAllocCountRecorder, mainThreadRecorder;

    struct FrameSample
    {
        public float frameMs, mainThreadMs;
        public long gcAllocBytes, gcAllocCount;
    }
    readonly List<FrameSample> samples = new List<FrameSample>(4096);
    int gcCollectionsAtStart, actionsAtStart;
    DateTime startedAt;

    // 12/5: 기본은 꺼짐. 예전에는 Play할 때마다 생겨서 자동 재시도·Play 종료가 일반 플레이를 방해했음.
    // 에디터: Tools > Battle Metrics 창에서 켜고 label을 정함 (EditorPrefs에 저장, Play 전에 설정)
    // Development Build: Scripting Define Symbols에 BATTLE_METRICS를 넣었을 때만
    public const string EnabledPrefKey = "UnityFight.BattleMetrics.Enabled";
    public const string LabelPrefKey = "UnityFight.BattleMetrics.Label";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoCreate()
    {
#if UNITY_EDITOR
        if (!UnityEditor.EditorPrefs.GetBool(EnabledPrefKey, false)) return;
        string startLabel = UnityEditor.EditorPrefs.GetString(LabelPrefKey, "baseline");
#elif DEVELOPMENT_BUILD && BATTLE_METRICS
        string startLabel = "build";
#else
        return;
#endif
#if UNITY_EDITOR || (DEVELOPMENT_BUILD && BATTLE_METRICS)
        if (FindAnyObjectByType<BattleMetricsRecorder>() != null) return;
        var go = new GameObject("[BattleMetricsRecorder]");
        DontDestroyOnLoad(go);
        go.AddComponent<BattleMetricsRecorder>().label = startLabel;
#endif
    }

    // 측정 구간의 Console 로그 집계 (로그·에러가 프레임마다 쏟아지는지 확인용)
    int logCount, warningCount, errorCount;
    readonly Dictionary<string, int> logTop = new Dictionary<string, int>();
    void OnLog(string message, string stackTrace, LogType type)
    {
        if (state != State.Recording) return;
        if (type == LogType.Log) logCount++;
        else if (type == LogType.Warning) warningCount++;
        else errorCount++;
        string key = $"[{type}] " + (message.Length > 90 ? message.Substring(0, 90) : message).Replace('\n', ' ');
        logTop.TryGetValue(key, out int c);
        logTop[key] = c + 1;
    }

    void OnEnable()
    {
        Application.logMessageReceived += OnLog;
        gcAllocRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        gcAllocCountRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocation In Frame Count");
        mainThreadRecorder = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 1);
    }

    void OnDisable()
    {
        Application.logMessageReceived -= OnLog;
        gcAllocRecorder.Dispose();
        gcAllocCountRecorder.Dispose();
        mainThreadRecorder.Dispose();
    }

    void Update()
    {
        Stage stage = Stage._stage;

        // 스테이지가 바뀌면(재시작/다른 스테이지) 다시 측정 대기
        if (stage != measuredStage)
        {
            if (state == State.Recording) Finish("stage changed", allowNextRun: false);
            measuredStage = stage;
            state = State.WaitingForBattle;
            lastLeftTime = -1f;
        }
        if (stage == null) return;

        // left_time이 줄어들고 적이 있으면 전투 진행 중으로 본다 (Time.timeScale=0이면 줄지 않음)
        bool battleRunning = lastLeftTime >= 0f && stage.left_time < lastLeftTime && stage.EnemyCreated.Count > 0;
        lastLeftTime = stage.left_time;

        switch (state)
        {
            case State.WaitingForBattle:
                if (!battleRunning) break;
                if (!batchStarted && autoRetry)
                {
                    // 메뉴에서 들어온 첫 전투(setStage 경로)는 재시도(ResetStage 경로)와 초기화가 달라 측정하지 않음.
                    // 바로 재시도해서 모든 측정을 같은 경로로 맞춘다.
                    batchStarted = true;
                    state = State.Done;
                    Debug.Log($"[BattleMetrics] batch '{label}' start: retrying stage so every run uses the same load path");
                    stage.ReTryStage();
                    break;
                }
                batchStarted = true;
                state = State.Warmup; stateTime = 0f;
                break;
            case State.Warmup:
                stateTime += Time.unscaledDeltaTime;
                if (stateTime >= warmupSeconds) Begin();
                break;
            case State.Recording:
                samples.Add(new FrameSample
                {
                    frameMs = Time.unscaledDeltaTime * 1000f,
                    mainThreadMs = mainThreadRecorder.Valid ? mainThreadRecorder.LastValue * 1e-6f : -1f,
                    gcAllocBytes = gcAllocRecorder.Valid ? gcAllocRecorder.LastValue : -1,
                    gcAllocCount = gcAllocCountRecorder.Valid ? gcAllocCountRecorder.LastValue : -1,
                });
                stateTime += Time.unscaledDeltaTime;
                if (stateTime >= recordSeconds) Finish("completed");
                // 승리·패배 시 Stage가 전투 UI(UICanvas)를 끔 → 결과 화면 프레임이 섞이기 전에 이번 회차를 끝냄
                else if (stage.left_time <= 0f || (stage.UICanvas != null && !stage.UICanvas.activeInHierarchy))
                    Finish("battle ended early");
                break;
        }
    }

    void Begin()
    {
        samples.Clear();
        gcCollectionsAtStart = GC.CollectionCount(0);
        actionsAtStart = actionCount;
        startedAt = DateTime.Now;
        logCount = warningCount = errorCount = 0;
        logTop.Clear();
        stateTime = 0f;
        state = State.Recording;
        Debug.Log($"[BattleMetrics] recording '{label}' for {recordSeconds}s");
    }

    void Finish(string reason, bool allowNextRun = true)
    {
        state = State.Done;
        if (samples.Count == 0) return;

        int gcCollections = GC.CollectionCount(0) - gcCollectionsAtStart;
        int actions = actionCount - actionsAtStart;

        var frameMs = new List<float>(samples.Count);
        double sumFrame = 0, sumMain = 0;
        long sumAlloc = 0, sumAllocCount = 0;
        int framesWithAlloc = 0;
        long maxAlloc = 0;
        string dir = OutputDirectory();
        foreach (var s in samples)
        {
            frameMs.Add(s.frameMs);
            sumFrame += s.frameMs;
            sumMain += s.mainThreadMs;
            sumAlloc += s.gcAllocBytes;
            sumAllocCount += s.gcAllocCount;
            if (s.gcAllocBytes > 0) framesWithAlloc++;
            if (s.gcAllocBytes > maxAlloc) maxAlloc = s.gcAllocBytes;
        }
        frameMs.Sort();
        int n = samples.Count;
        float p95 = frameMs[Mathf.Min(n - 1, (int)(n * 0.95f))];

        var ci = CultureInfo.InvariantCulture;
        string stageId = measuredStage != null && measuredStage.info != null ? measuredStage.info.ID : "";
        string buildType = Application.isEditor ? "Editor" : "DevBuild";
        string row = string.Join(",",
            startedAt.ToString("yyyy-MM-dd HH:mm:ss", ci), Escape(label), (runIndex + 1).ToString(ci), stageId, buildType, reason,
            n.ToString(ci),
            (sumFrame / n).ToString("0.###", ci), p95.ToString("0.###", ci), frameMs[n - 1].ToString("0.###", ci),
            (sumMain / n).ToString("0.###", ci),
            sumAlloc.ToString(ci), (sumAlloc / (double)n).ToString("0.#", ci), maxAlloc.ToString(ci),
            (100.0 * framesWithAlloc / n).ToString("0.#", ci),
            (sumAllocCount / (double)n).ToString("0.##", ci),
            gcCollections.ToString(ci),
            actions.ToString(ci), actions > 0 ? (sumAlloc / (double)actions).ToString("0.#", ci) : "",
            (logCount / (double)n).ToString("0.##", ci), (warningCount / (double)n).ToString("0.##", ci), (errorCount / (double)n).ToString("0.##", ci),
            autoRetry ? "retry" : "menu");

        const string header = "time,label,run,stage,build,end_reason,frames,avg_frame_ms,p95_frame_ms,max_frame_ms,avg_main_thread_ms,total_gc_alloc_bytes,avg_gc_alloc_bytes_per_frame,max_gc_alloc_bytes_frame,frames_with_alloc_pct,avg_gc_alloc_count_per_frame,gc_collections,actions,gc_alloc_bytes_per_action,logs_per_frame,warnings_per_frame,errors_per_frame,load_path";

        Directory.CreateDirectory(dir);
        string summaryPath = Path.Combine(dir, "battle_metrics_v2.csv");
        bool newFile = !File.Exists(summaryPath);
        File.AppendAllText(summaryPath, (newFile ? header + "\n" : "") + row + "\n", Encoding.UTF8);

        if (writePerFrameCsv)
        {
            var sb = new StringBuilder("frame,frame_ms,main_thread_ms,gc_alloc_bytes,gc_alloc_count\n");
            for (int i = 0; i < n; i++)
            {
                var s = samples[i];
                sb.Append(i).Append(',')
                  .Append(s.frameMs.ToString("0.###", ci)).Append(',')
                  .Append(s.mainThreadMs.ToString("0.###", ci)).Append(',')
                  .Append(s.gcAllocBytes.ToString(ci)).Append(',')
                  .Append(s.gcAllocCount.ToString(ci)).Append('\n');
            }
            string frameFile = $"frames_{SafeName(label)}_{startedAt:yyyyMMdd_HHmmss}.csv";
            File.WriteAllText(Path.Combine(dir, frameFile), sb.ToString(), Encoding.UTF8);
        }

        Debug.Log($"[BattleMetrics] '{label}' {reason}: {n} frames, avg {sumFrame / n:0.##} ms, " +
                  $"GC alloc {sumAlloc / (double)n:0} B/frame, GC collections {gcCollections}" +
                  (actions > 0 ? $", {sumAlloc / (double)actions:0} B/action" : "") +
                  $", logs {logCount}/warnings {warningCount}/errors {errorCount}" +
                  $"\n→ {summaryPath}");

        if (logTop.Count > 0)
        {
            var top = new List<KeyValuePair<string, int>>(logTop);
            top.Sort((x, y) => y.Value.CompareTo(x.Value));
            var sbTop = new StringBuilder("[BattleMetrics] most frequent logs during recording:\n");
            for (int i = 0; i < Mathf.Min(8, top.Count); i++)
                sbTop.Append("  ").Append(top[i].Value).Append(" × ").Append(top[i].Key).Append('\n');
            Debug.Log(sbTop.ToString());
            File.WriteAllText(Path.Combine(dir, $"logs_{SafeName(label)}_{startedAt:yyyyMMdd_HHmmss}.txt"), sbTop.ToString(), Encoding.UTF8);
        }

        if (allowNextRun) NextRunOrFinishBatch((float)(sumAlloc / (double)n), (float)(sumFrame / n));
    }

    void NextRunOrFinishBatch(float allocPerFrame, float avgFrameMs)
    {
        batchAllocPerFrame.Add(allocPerFrame);
        batchAvgFrameMs.Add(avgFrameMs);
        runIndex++;

        if (runIndex < runsPerBatch && measuredStage != null)
        {
            if (autoRetry)
            {
                Debug.Log($"[BattleMetrics] run {runIndex}/{runsPerBatch} done → retrying stage");
                measuredStage.ReTryStage();   // 같은 스테이지·파티로 씬을 다시 로드 (보상 처리 전이라 계정 변화 없음)
            }
            else
            {
                Debug.Log($"[BattleMetrics] run {runIndex}/{runsPerBatch} done → 스테이지 선택으로 돌아갑니다. 같은 스테이지·같은 파티로 다시 시작하세요");
                measuredStage.BackStage();    // 보상 처리 전에 나가므로 계정 변화 없음
            }
            return;
        }

        float a = 0, f = 0;
        for (int i = 0; i < batchAllocPerFrame.Count; i++) { a += batchAllocPerFrame[i]; f += batchAvgFrameMs[i]; }
        int k = batchAllocPerFrame.Count;
        Debug.Log($"[BattleMetrics] batch '{label}' done ({k} runs): mean GC alloc {a / k:0} B/frame, mean frame {f / k:0.##} ms");
        runIndex = 0;
        batchStarted = false;
        batchAllocPerFrame.Clear();
        batchAvgFrameMs.Clear();
#if UNITY_EDITOR
        if (exitPlayModeWhenDone) UnityEditor.EditorApplication.ExitPlaymode();
#endif
    }

    static string OutputDirectory()
    {
        // Editor: <repo>/docs/measure (Assets → 1_backup → Client → repo)
        if (Application.isEditor)
            return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "docs", "measure"));
        return Path.Combine(Application.persistentDataPath, "measure");
    }

    static string Escape(string s) => s.Contains(",") ? "\"" + s.Replace("\"", "\"\"") + "\"" : s;
    static string SafeName(string s)
    {
        foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
        return s.Replace(' ', '_');
    }

    [ContextMenu("Measure again on next battle")]
    void Rearm() { state = State.WaitingForBattle; lastLeftTime = -1f; runIndex = 0; batchStarted = false; }
}
