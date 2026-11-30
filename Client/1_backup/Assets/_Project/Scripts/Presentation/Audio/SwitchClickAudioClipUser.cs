using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SwitchClickAudioClipUser : AudioClipUser
{
   
         public override void PlayClickSound()
    {
        if (instance != null)
        {
            instance.PlaySwitchClickSound();
        }
        else
        {
            DevLog.Log("Can't find UISoundPlayer");
        }
    
}
}
