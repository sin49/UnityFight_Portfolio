using System.Collections.Generic;
using UnityEngine;

// 전투 이펙트 한 곳에서 생성: Fx.Spawn("HitSkill", 위치)
// 프리팹은 Resources/Fx/ 에 있음 (Hovl Studio, Travis 팩에서 복사). 반복 재생하는 것도 있어서 life초 뒤 무조건 지움
public static class Fx
{
    const string Root = "Fx/";
    static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();
    static readonly List<GameObject> alive = new List<GameObject>();

    // 전투 중에 만든 이펙트를 기억해 두었다가 전투가 끝나면 한 번에 지움 (결과 화면 뒤에 남지 않게)
    static bool closed;   // 전투가 끝난 뒤 늦게 생기는 이펙트(사망, 지연 타격)도 바로 지움
    public static void Open() { closed = false; }
    public static void Track(GameObject obj)
    {
        if (closed && obj != null) { Object.Destroy(obj); return; }
        alive.RemoveAll(o => o == null);
        if (obj != null) alive.Add(obj);
    }
    public static void ClearAll()
    {
        closed = true;
        foreach (GameObject o in alive)
            if (o != null) Object.Destroy(o);
        alive.Clear();
    }

    public static GameObject Spawn(string name, Vector3 position, float life = 2f, float scale = 1f)
    {
        GameObject prefab = Load(name);
        if (prefab == null || closed) return null;
        GameObject obj = Object.Instantiate(prefab, position, prefab.transform.rotation);
        if (scale != 1f) obj.transform.localScale *= scale;
        Object.Destroy(obj, life);
        Track(obj);
        return obj;
    }

    // 대상에 붙여서 계속 재생 (보스 오라 등). 대상이 사라지면 같이 사라짐
    public static GameObject Attach(string name, Transform target, Vector3 localOffset)
    {
        GameObject prefab = Load(name);
        if (prefab == null || target == null) return null;
        Transform old = target.Find(name);
        if (old != null) return old.gameObject;   // 재사용되는 캐릭터에 두 번 붙지 않게
        GameObject obj = Object.Instantiate(prefab, target);
        obj.name = name;
        obj.transform.localPosition = localOffset;
        Track(obj);
        return obj;
    }

    // 캐릭터별 이펙트가 있으면 그것, 없으면 공통 이펙트
    public static GameObject SpawnFor(string name, string characterId, Vector3 position, float life = 2f, float scale = 1f)
    {
        string own = name + "_" + characterId;
        return Spawn(Load(own) != null ? own : name, position, life, scale);
    }

    static GameObject Load(string name)
    {
        GameObject prefab;
        if (!cache.TryGetValue(name, out prefab))
        {
            prefab = Resources.Load<GameObject>(Root + name);
            cache[name] = prefab;
        }
        return prefab;
    }
}
