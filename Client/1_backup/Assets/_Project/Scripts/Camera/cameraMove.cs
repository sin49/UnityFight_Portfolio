using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class cameraMove : MonoBehaviour
{
    GameCharacter target_gc;
    public float speed_weight;

    float z_move;
    public Vector3 CameraPosition = new Vector3(0, 10, 0);
    public Vector3 CameraRotation= new Vector3(60, 0, 0);
    private void Update()
    {
        this.transform.rotation= Quaternion.Euler(CameraRotation);
    }
    private void OnEnable()
    {
        this.transform.position = CameraPosition;
        this.transform.rotation = Quaternion.Euler(CameraRotation);
    }
    private void Start()
    {
        StartCoroutine(CameraMoveOnStage()); 
    }

    // cameraMove에 추가
    GameCharacter FrontMostPlayer()
    {
        var list = Stage._stage.PlayerCreated;
        GameCharacter best = null;
        float bestZ = float.MinValue;
        for (int i = 0; i < list.Count; i++)
        {
            var c = list[i];
            if (c == null || !c.gameObject.activeInHierarchy) continue;
            float z = c.transform.position.z;
            if (z > bestZ) { bestZ = z; best = c; }
        }
        return best;
    }

    public IEnumerator CameraMoveOnStage()
    {
        
        while (true)
        {
            yield return null;

            target_gc = FrontMostPlayer();
            if (target_gc == null)
                continue;   // 플레이어가 아직 생성 전이면 다음 프레임에 다시 찾기 (break하면 추적이 영원히 멈춤)
            Stage._stage.set_CenterPoint_viewport();
            if (target_gc.transform.position.z - Stage._stage.screenCenter.z > 0/*&&!Stage._stage.WaveCleared*/)
            {

                float y_value = this.transform.position.y;
                z_move = (target_gc.transform.position.z - Stage._stage.screenCenter.z) * speed_weight * Time.deltaTime;
                this.transform.Translate(0, 0, z_move,Space.World);
                //처음에는 좌표계를 회전시켜서 회전축 맞춘후 translate했는데
                //카메라의 회전 값이 바뀌니 계산이 너무 복잡해져서 space.world를 이용하기로 함
                Vector3 vp = Camera.main.WorldToViewportPoint(target_gc.transform.position);
                if (vp.x > 0.85f)
                {
                    Ray ray = Camera.main.ViewportPointToRay(new Vector3(0.85f, vp.y, 0));
                    Plane ground = new Plane(Vector3.up, target_gc.transform.position);
                    if (ground.Raycast(ray, out float dist))
                    {
                        float overshoot = target_gc.transform.position.z - ray.GetPoint(dist).z;
                        this.transform.Translate(0, 0, overshoot, Space.World);
                    }
                }

            }
        }
    }
   

}
