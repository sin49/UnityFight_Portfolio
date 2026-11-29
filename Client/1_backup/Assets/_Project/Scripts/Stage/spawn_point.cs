using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class spawn_point : MonoBehaviour
{

  public  Transform parenttransform;
    float spawn_distance_meter_x=3;
    public int index;

    public virtual void spawn(GameCharacter c)
    {
        if(c.gameObject.activeSelf)
            c.gameObject.SetActive(false);
        c.transform.SetParent(parenttransform);
        //distance에 따라 배치
        float side=(index%2==0) ? 1 : -1;
        c.transform.position = this.transform.position+Vector3.up*0.1f + Vector3.right * ((spawn_distance_meter_x * ((index + 1) / 2)) * side);
        c.transform.rotation = this.transform.rotation;
        c.gameObject.SetActive(true);
       
        index++;
        
    }
    public void reset_spawn_index()
    {
        index = 0;
    }
   
}
