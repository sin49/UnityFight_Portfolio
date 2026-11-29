using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CameramoveTest : MonoBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        //y축을 30도 회전
        transform.Translate(Vector3.forward * Time.deltaTime, Space.World);

    }
}
