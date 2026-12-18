using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SwitchClickAudioClipUser : AudioClipUser
{
   
         public override void PlayClickSound()
    {
        Sfx.Play("ui_toggle", 0.6f);
    
}
}
