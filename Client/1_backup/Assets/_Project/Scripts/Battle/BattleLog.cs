public static class BattleLog
{
    [System.Diagnostics.Conditional("BATTLE_LOG")]
    public static void Info(string message) => UnityEngine.Debug.Log(message);
}
