using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class _GameOBj : MonoBehaviour,GameObj
{
    CapsuleCollider cap;
    protected virtual void Awake()
    {
        if ((rgd = this.gameObject.GetComponent<Rigidbody>()) == null)
        {
            rgd = this.gameObject.AddComponent<Rigidbody>();
            rgd.constraints = RigidbodyConstraints.FreezeRotation;
        }
         cap = GetComponent<CapsuleCollider>();
    }
    //bool Isgrounded()
    //{
        
    //    Vector3 feet = transform.position + cap.center - Vector3.up * (cap.height * 0.5f - cap.radius);
    //    return Physics.SphereCast(feet + Vector3.up * 0.05f, cap.radius * 0.9f, Vector3.down, out _, 0.15f, groundMask);
    //}


    protected bool checker()
    {
            if (!object_activasion)
        {
    
            return false;
        }
        if (isDie)
        {
          
            foreach (Action a in _Destroy_handler)
            {
                a.Invoke();
            }
            return false;
        }
        if (Mathf.Abs(rgd.linearVelocity.y) > 0.03f)
            return false;
        if (check_viewport && !handle_object_by_viewport())
        {
  
            return false;
        }
        if (cant_handle_time >0)
        {
           
foreach(Action<float> act in CantHandle_handler)
            {
                act.Invoke(cant_handle_time);
            }
            return false;
        }
        return true;
    }
  
    protected virtual void OnEnable()
    {
        Initialized();
        initialize_handler();
    }
  
    protected virtual void Initialized()
    {

        object_activasion = false;
        velocity_buffer = Vector3.zero;
        deadbody_duration = 0;
        cant_handle_time = 0;
        check_viewport = true;
        isDie = false;
        on_viewport = false;
       
        rgd.linearVelocity = Vector3.zero;
        this.transform.position += Vector3.up * (this.GetComponent<CapsuleCollider>().height* 0.5f);
       
        if(isShader)
            initialize_shader();
    }
    #region 활성화
    public bool object_activasion;
    Vector3 velocity_buffer;
    public virtual void active_obj()
    {
        object_activasion = true;
        if(velocity_buffer != Vector3.zero)
            rgd.linearVelocity = velocity_buffer;
    }

    public virtual void deactive_chr()
    {
        object_activasion = false;
        velocity_buffer = rgd.linearVelocity;
        rgd.linearVelocity = Vector3.zero;
    }
    #endregion

    #region 사망
    public float deadbody_duration { get; set; }
    protected bool is_pulling;
    protected bool isDie;
   protected virtual void _Destroy()
    {
        if ((deadbody_duration -= Time.deltaTime) <= 0){
            if (is_pulling)
                this.gameObject.SetActive(false);
            else
                Destroy(this.gameObject);
        }
    }
    #endregion

    #region 물리
    protected Rigidbody rgd;
    protected float speed=1;
  
   
    public virtual void forced(Vector3 vec, float forced_time)
    {
        rgd.linearVelocity = Vector3.zero;
        rgd.AddForce(-1 * vec, ForceMode.Impulse);
        cant_handle_time = forced_time;
    }

    #endregion
    #region 행동 불가
    protected float cant_handle_time;
    public void set_cant_handle_time(float f)
    {
        cant_handle_time = f > cant_handle_time ? f : cant_handle_time;
    }
    #endregion
    #region 뷰포트 처리
    protected bool on_viewport;
    bool check_viewport;
    void go_to_viewport()
    {
        Transform cam = Camera.main.transform;
        // 화면의 오른쪽 / 위쪽이 바닥에서 어느 방향인지 (높이 성분 제거)
        Vector3 screenRight = Vector3.ProjectOnPlane(cam.right, Vector3.up).normalized;
        Vector3 screenUp = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized;

        Vector3 dir = Vector3.zero;
        if (viewport_position.x > 0.95f) dir -= screenRight;   // 오른쪽 밖 → 왼쪽으로
        else if (viewport_position.x < 0.05f) dir += screenRight;   // 왼쪽 밖 → 오른쪽으로
        if (viewport_position.y > 1.05f) dir -= screenUp;      // 위쪽 밖 → 아래로
        else if (viewport_position.y < 0.2f) dir += screenUp;      // 아래쪽 밖 → 위로

        Vector3 v = dir * 10 * speed;
        v.y = rgd.linearVelocity.y;            // 떨어지는 중이면 중력은 유지
        rgd.linearVelocity = v;

        if (viewport_position.x <= 0.95f && viewport_position.x >= 0.05f && viewport_position.y >= 0.2f && viewport_position.y <= 1.05f)
        {
            on_viewport = true;
            OnViewportPush(Vector3.zero);   // 화면 안에 도착 → 이동 연출 끝
        }
        else
            OnViewportPush(dir);            // 화면 안으로 밀려 들어오는 중 → 이동 연출
    }
    // 화면 밖에서 밀려 들어오는 동안 호출. dir == zero면 도착(멈춤). 연출은 자식 클래스가 담당
    protected virtual void OnViewportPush(Vector3 dir) { }
    Vector3 viewport_position;

    void snap_to_viewport()
    {
        if (viewport_position.x > 0.95f)
        {
            viewport_position.x = 0.95f;
        }
        else if (viewport_position.x < 0.05f)
        {
            viewport_position.x = 0.05f;
        }
        if (viewport_position.y > 1.05)
        {
            viewport_position.y = 1.05f;
        }
        else if (viewport_position.y < 0.2f)
        {
            viewport_position.y = 0.2f;
        }
        Ray ray = Camera.main.ViewportPointToRay(new Vector3(viewport_position.x, viewport_position.y, 0));
        Plane ground = new Plane(Vector3.up, transform.position);
        if (ground.Raycast(ray, out float dist))
        {
            Vector3 p = ray.GetPoint(dist);
            transform.position = new Vector3(p.x, transform.position.y, p.z);
        }
           
    }
    bool IsInsideViewport(Vector3 vp) =>
    vp.x >= 0.05f && vp.x <= 0.95f && vp.y >= 0.2f && vp.y <= 1.05f;
    private bool handle_object_by_viewport()
    {
        viewport_position = Camera.main.WorldToViewportPoint(transform.position);
        if (on_viewport && !IsInsideViewport(viewport_position))
            on_viewport = false;

        //Debug.Log(viewport_position);
        if (on_viewport)
         {
             if (cant_handle_time > 0)
                 snap_to_viewport();
             return true;
         }
         else
         {
             go_to_viewport();
             return false;
         }
    }

    #endregion

    #region shader
    public bool isShader;
    public Material material;
    public Color _Color;
    public Material Transparent_Material;
    
   ColorShaderManager shader = null;
    protected virtual void initialize_shader(ColorShaderManager m=null)
    {
        
        if (shader == null)
        {
            if (m != null)
                shader = m;
            else
                shader = new ColorShaderManager(this.gameObject,true);

            shader.Transparent_Material = Transparent_Material;
            shader.accept_shader_setting(_Color, new Vector4(0, 0, 0, 255),material);
        }
        else
            shader.set_original_shader();
    }
   void Destroy_shader()
    {
        
        if(shader!=null)
        shader.active_Transparent_Shader(deadbody_duration);
    }
    #endregion
    #region 핸들러
    protected List<Action> _Destroy_handler=new List<Action>();
    protected List<Action<float>> CantHandle_handler=new List<Action<float>>();
    protected virtual void initialize_handler()
    {
        _Destroy_handler.Clear();
        CantHandle_handler.Clear();
        register_Handler();
        //if(isShader)
        //    register_shader_handler();
    }
    protected virtual void register_Handler()
    {
        _Destroy_handler.Add(_Destroy);
        CantHandle_handler.Add(new Action<float>((t) => { cant_handle_time -= Time.deltaTime; }));
    }
    protected virtual void register_shader_handler()
    {
        _Destroy_handler.Add(Destroy_shader);
    }
    protected void execute_handler(List<Action> handler)
    {
        foreach (Action a in handler)
        {
            a.Invoke();
        }
    }
    #endregion
}
