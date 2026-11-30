using System.Diagnostics;

// 개발용 로그. 에디터와 Development Build에서만 찍히고, 릴리스 빌드에서는 호출 자체가 컴파일에서 빠짐
// ([Conditional]이라 인자로 넘기는 문자열 이어 붙이기도 실행되지 않음).
// 경고·오류는 릴리스에서도 보여야 하므로 Debug.LogWarning / Debug.LogError를 그대로 사용.
public static class DevLog
{
    [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
    public static void Log(object message)
    {
        UnityEngine.Debug.Log(message);
    }
}
