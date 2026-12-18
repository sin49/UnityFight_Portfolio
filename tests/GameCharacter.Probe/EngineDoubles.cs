// AI-authored test infrastructure only (copied from authorship-audit fix-verification, updated 11/30 for STEP 1 wiring).
// Deliberate boundaries: no Unity physics, scene engine, animation, rendering,
// real PlayerLoop or SDK. Production classes are compiled unchanged via csproj.
using System.Collections;
using System.Reflection;

namespace UnityEngine
{
    [AttributeUsage(AttributeTargets.Field)] public class SerializeField:Attribute {}
    public class Object
    {
        public static implicit operator bool(Object o)=>o is not null;
        public static T Instantiate<T>(T source,Vector3 position,Quaternion rotation) where T:Object => source;
        public static void Destroy(Object o) {}
    }
    public struct Vector3(float x,float y,float z)
    {
        public float x=x,y=y,z=z;
        public static Vector3 zero=>new(0,0,0);
        public static Vector3 one=>new(1,1,1);
        public static Vector3 up=>new(0,1,0);public Vector3 normalized=>this;public static Vector3 ProjectOnPlane(Vector3 v,Vector3 n)=>v;
        public float sqrMagnitude=>x*x+y*y+z*z;
        public float magnitude=>(float)Math.Sqrt(x*x+y*y+z*z);
        public static Vector3 operator +(Vector3 a,Vector3 b)=>new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator *(Vector3 a,float n)=>new(a.x*n,a.y*n,a.z*n);
        public static Vector3 operator *(float n,Vector3 a)=>a*n;
        public static Vector3 operator /(Vector3 a,float n)=>a*(1/n);
        public static bool operator ==(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
        public static bool operator !=(Vector3 a,Vector3 b)=>!(a==b);
        public override bool Equals(object o)=>o is Vector3 v&&this==v;
        public override int GetHashCode()=>HashCode.Combine(x,y,z);
    }
    public struct Quaternion(float x,float y,float z,float w)
    { public static Quaternion identity=>new(0,0,0,1); public static Quaternion LookRotation(Vector3 d)=>identity; }
    public struct Vector4(float x,float y,float z,float w) {}
    public struct Color(float r,float g,float b,float a)
    {
        public float r=r,g=g,b=b,a=a;
        public static Color operator *(Color x,Color y)=>new(x.r*y.r,x.g*y.g,x.b*y.b,x.a*y.a);
        public override string ToString()=>$"({r:0.##},{g:0.##},{b:0.##})";
    }
    public class Transform
    {
        public Vector3 position,localPosition,localScale=new(1,1,1);
        public Vector3 forward=>new(0,0,1);public Vector3 right=>new(1,0,0);
        public Quaternion rotation,localRotation;
        public int childCount=>0;
        public void LookAt(Vector3 _) {}
        public Transform GetChild(int _)=>this;
    }
    public class GameObject(string label):Object
    {
        public string name=label;
        public Transform transform=new();
        public bool activeSelf;
        private readonly List<Component> components=[];
        public T AddComponent<T>() where T:Component,new()
        { var c=new T{gameObject=this};components.Add(c);return c; }
        public T GetComponent<T>() where T:class=>components.OfType<T>().FirstOrDefault();
        public T[] GetComponentsInChildren<T>(bool includeInactive=false) where T:class=>components.OfType<T>().ToArray();   // 자식 없음: 자기 것만
        public void SetActive(bool active)
        {
            if(activeSelf==active)return;
            activeSelf=active;
            foreach(var c in components.OfType<MonoBehaviour>())
            {
                if(!active)c.StopAllCoroutines();
                Invoke(c,active?"OnEnable":"OnDisable");
            }
        }
        public static void Invoke(object c,string method)
        {
            var m=c.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public);
            m?.Invoke(c,null);
        }
    }
    public class Component:Object
    {
        public GameObject gameObject;
        public Transform transform=>gameObject.transform;
        public string name=>gameObject.name;
        public T GetComponent<T>() where T:class=>gameObject.GetComponent<T>();
        public bool TryGetComponent<T>(out T c) where T:class{c=gameObject.GetComponent<T>();return c!=null;}
        public T[] GetComponentsInChildren<T>(bool includeInactive=false) where T:class=>gameObject.GetComponentsInChildren<T>(includeInactive);
    }
    public class Coroutine(IEnumerator enumerator)
    { public IEnumerator Enumerator=enumerator; public object Waiting; public float Remaining; public bool Stopped; }
    public class MonoBehaviour:Component
    {
        private readonly List<Coroutine> jobs=[];
        public int ActiveJobs=>jobs.Count(c=>!c.Stopped);
        public Coroutine StartCoroutine(IEnumerator routine)
        {
            var c=new Coroutine(routine);jobs.Add(c);Advance(c);return c;
        }
        public void StopCoroutine(Coroutine c){if(c!=null)c.Stopped=true;}
        public void StopAllCoroutines(){foreach(var c in jobs)c.Stopped=true;jobs.Clear();}
        static void Advance(Coroutine c)
        {
            if(!c.Enumerator.MoveNext()){c.Stopped=true;return;}
            c.Waiting=c.Enumerator.Current;
            if(c.Waiting is WaitForSeconds seconds)c.Remaining=seconds.Time;
        }
        public void TickCoroutines()
        {
            foreach(var c in jobs.ToArray())
            {
                if(c.Stopped)continue;
                if(c.Waiting is WaitUntil until&&!until.Predicate())continue;
                if(c.Waiting is WaitForSeconds){c.Remaining-=Time.deltaTime;if(c.Remaining>0)continue;}
                Advance(c);
            }
            jobs.RemoveAll(c=>c.Stopped);
        }
    }
    public class WaitUntil(Func<bool> predicate){public Func<bool> Predicate=predicate;}
    public class WaitForSeconds(float time){public float Time=time;}
    public static class Time{public static float deltaTime=.02f;public static float fixedDeltaTime=.02f;}
    public static class Mathf
    { public static int RoundToInt(float f)=>(int)MathF.Round(f); public static float Round(float f)=>MathF.Round(f); public static float Abs(float f)=>MathF.Abs(f); }
    public static class Debug
    { public static void Log(object _){} public static void LogWarning(object _){} }
    public class Rigidbody:Component
    { public Vector3 linearVelocity;public RigidbodyConstraints constraints; public bool freezeRotation;public void AddForce(Vector3 v,ForceMode mode){linearVelocity=v;} }
    public enum RigidbodyConstraints{FreezeRotation} public enum ForceMode{Impulse}
    public class CapsuleCollider:Component {public float height=0;}
    public class Camera {public static Camera main=new();public Transform transform=new();public Vector3 WorldToViewportPoint(Vector3 v)=>v;public Vector3 ViewportToWorldPoint(Vector3 v)=>v;public Ray ViewportPointToRay(Vector3 v)=>new Ray(v,new Vector3(0,-1,0));}
    public struct Ray(Vector3 o,Vector3 d){public Vector3 GetPoint(float t)=>o+d*t;}
    public struct Plane(Vector3 n,Vector3 p){public bool Raycast(Ray r,out float t){t=0;return false;}}
    public class Material:Object
    {
        readonly Dictionary<string,Color> colors=new();
        public Material(){} public Material(Material src){foreach(var kv in src.colors)colors[kv.Key]=kv.Value;}
        public bool HasProperty(string n)=>colors.ContainsKey(n);
        public Color GetColor(string n)=>colors[n];
        public void SetColor(string n,Color c)=>colors[n]=c;
    }
    public class Renderer:Component
    {
        public Material[] sharedMaterials=[];
        Material[] instances;
        public Material[] materials=>instances??=sharedMaterials.Select(m=>new Material(m)).ToArray();   // Unity처럼 첫 접근 때 사본
    }
    public class ParticleSystemRenderer:Renderer {} public class Sprite:Object {} public class RuntimeAnimatorController:Object {}
    public class ParticleSystem:Component {}
}
namespace UnityEngine.Serialization {}

// Collaborator doubles. Target selection is deterministic and action effects
// record calls only. These are excluded from claims about target/damage systems.
public class CharacterData{public int LV;public string id;public UnityEngine.Sprite charactersprite;}
public class PlayerData:CharacterData{public int[] skillLV;public int SpecialLV;}
public static class CharacterContentMapping
{public static void NormalizeData(object _){}public static string Canonicalize(string s)=>s;}
public class Stage
{public static Stage _stage=new();
 public readonly CharacterRoster roster=new();public TargetSelector Targets{get;set;}
 public Stage(){Targets=new TargetSelector(roster);}
 public void AddPullingChrList(GameCharacter c){}public Damage_font pulling_damage_font(Team t)=>new();}
public class Damage_font{public void set_font(int n,UnityEngine.Transform t){}}
public class StatusEffect{public bool invoke()=>true;}
public class ColorShaderManager
{
    public ColorShaderManager(UnityEngine.GameObject o,bool b){}
    public UnityEngine.Material Transparent_Material;
    public void accept_shader_setting(UnityEngine.Color c,UnityEngine.Vector4 v,UnityEngine.Material m){}
    public UnityEngine.Color BaseColor; public void SetBaseColor(UnityEngine.Color c){BaseColor=c;}
    public void set_original_shader(){}public void active_Transparent_Shader(float n){}
}
public class CharacterShader(UnityEngine.GameObject o,bool b):ColorShaderManager(o,b)
{
    public void set_Emission_by_team(Team t){}public void change_hitted_emission(int n){}
    public void change_healed_emission(int n){}public bool return_hitted_emission()=>true;public bool return_healed_emission()=>true;
}
public class Character_Animation(GameCharacter c,UnityEngine.RuntimeAnimatorController a)
{
    public void set_animation_speed(float f){}public void stop_move_animation(){}public void initialize_animation(){}
    public void active_death_animation(){}public void active_stun_timer_animator(float f){}
    public void stop_current_animation(){}public void active_action_animation(Character_action a){}
    public void active_Move_animation(){}public void active_Damaged_animation(){}
    public bool resetmodeltransform()=>true;public void reset_parameter(string s){}
}
public class Character_Audio_Player:UnityEngine.Component{public void PlayHitClip(Character_action a){}}
public class Character_Particle_System:UnityEngine.Component{public void CreateHitEffect(UnityEngine.Vector3 p){}public void CreateDieEffect(){}}
public class ProbeAction:iAct
{
    public static readonly Dictionary<string,int> Calls=[];public static readonly List<string> Order=[];
    public bool actionchecker()=>true;
    public void Active(int n,List<GameCharacter> chr=null){}
    public void Active(int n,int lv,ActionClass a,List<GameCharacter> targets)
    { Record(targets.Count>0?targets[0]:null, a.figure==2?"skill1":a.figure==3?"LB":"normal"); }
    public static void Record(GameCharacter target,string label){ if(target==null)return; string key=target.name+"|"+label;Calls[key]=Calls.GetValueOrDefault(key)+1;Order.Add(label); }
}

namespace Unity.VisualScripting { }

public static class BattleMetricsRecorder { public static void CountAction() { } }
// 효과음·이펙트는 연출만 하므로 검사에서는 아무것도 안 함
public static class Sfx { public static void Play(string name, float volume = 1f) { } }
public static class Fx { public static UnityEngine.GameObject Spawn(string name, UnityEngine.Vector3 p, float life = 2f, float scale = 1f) => null; public static UnityEngine.GameObject SpawnFor(string name, string id, UnityEngine.Vector3 p, float life = 2f, float scale = 1f) => null; }
