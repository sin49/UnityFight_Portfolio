using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class ClickAudioClipUser : AudioClipUser
{

    public override void PlayClickSound()
    {
        Sfx.Play("ui_click", 0.6f);
    }
}
