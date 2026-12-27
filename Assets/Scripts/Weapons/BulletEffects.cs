using System.Collections.Generic;
using UnityEngine;

/// <summary>Muzzle/fire particle set played when a gun fires.</summary>
[System.Serializable]
public struct BulletEffects
{
    public List<ParticleSystem> fireEffects;

    public void Play()
    {
        if (fireEffects == null) return;
        foreach (var p in fireEffects)
            if (p != null) { p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); p.Play(true); }
    }

    public void Stop()
    {
        if (fireEffects == null) return;
        foreach (var p in fireEffects)
            if (p != null) p.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }
}
