using UnityEditor;

public static class DevSettingsMenu
{
    const string UnlockAllStagesPath = "Tools/Dev/Unlock All Stages";

    [MenuItem(UnlockAllStagesPath)]
    static void ToggleUnlockAllStages()
    {
        EditorPrefs.SetBool(DevSettings.UnlockAllStagesPrefKey, !DevSettings.UnlockAllStages);
    }

    [MenuItem(UnlockAllStagesPath, true)]
    static bool ToggleUnlockAllStagesValidate()
    {
        Menu.SetChecked(UnlockAllStagesPath, DevSettings.UnlockAllStages);
        return true;
    }
}
