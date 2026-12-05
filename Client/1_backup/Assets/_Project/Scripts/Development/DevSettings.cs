// 테스트용 스위치. 에디터·Development Build에서만 켜지고, 릴리스 빌드에서는 항상 꺼짐
public static class DevSettings
{
    public const string UnlockAllStagesPrefKey = "UnityFight.Dev.UnlockAllStages";

    // 스테이지 잠금을 화면에서만 무시함. 계정 데이터의 stagelock은 바꾸지 않으므로 저장·서버에는 영향 없음
    // 에디터: Tools > Dev > Unlock All Stages (기본 켜짐)
    public static bool UnlockAllStages
    {
        get
        {
#if UNITY_EDITOR
            return UnityEditor.EditorPrefs.GetBool(UnlockAllStagesPrefKey, true);
#elif DEVELOPMENT_BUILD
            return true;
#else
            return false;
#endif
        }
    }
}
