using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Character_Particle_System : MonoBehaviour
{
    public ParticleSystem HitEffect;
    public ParticleSystem DieEffect;
   
    public void CreateHitEffect(Vector3 Position)
    {
        Fx.Track(Instantiate(HitEffect, Position, HitEffect.transform.rotation).gameObject);
    }
    public void CreateDieEffect()
    {
        Fx.Track(Instantiate(DieEffect,this.transform.position,DieEffect.transform.rotation).gameObject);
    }
}
