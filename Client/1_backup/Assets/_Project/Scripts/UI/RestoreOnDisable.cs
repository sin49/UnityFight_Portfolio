using System;
using UnityEngine;

// 대상이 꺼질 때 한 번만 실행하고 스스로 사라짐 (편성에서 연 강화 화면을 닫을 때 원래 화면 상태로 되돌리기용)
public class RestoreOnDisable : MonoBehaviour
{
    Action restore;

    public static void Add(GameObject target, Action restore)
    {
        var r = target.GetComponent<RestoreOnDisable>() ?? target.AddComponent<RestoreOnDisable>();
        r.restore = restore;
    }

    void OnDisable()
    {
        Action a = restore;
        restore = null;
        Destroy(this);
        a?.Invoke();
    }
}
