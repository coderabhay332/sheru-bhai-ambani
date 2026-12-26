using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Animator setters that silently skip parameters the controller does not define,
/// so scripts work with any rig/controller (or none) without log spam.
/// </summary>
public static class AnimatorExtensions
{
    static readonly Dictionary<RuntimeAnimatorController, HashSet<int>> cache =
        new Dictionary<RuntimeAnimatorController, HashSet<int>>();

    public static bool HasParam(this Animator a, int hash)
    {
        if (a == null || !a.isActiveAndEnabled) return false;
        var ctrl = a.runtimeAnimatorController;
        if (ctrl == null) return false;
        if (!cache.TryGetValue(ctrl, out var set))
        {
            set = new HashSet<int>();
            foreach (var p in a.parameters) set.Add(p.nameHash);
            cache[ctrl] = set;
        }
        return set.Contains(hash);
    }

    public static void SafeSetFloat(this Animator a, int hash, float v)
    {
        if (a.HasParam(hash)) a.SetFloat(hash, v);
    }

    public static void SafeSetFloat(this Animator a, int hash, float v, float damp, float dt)
    {
        if (a.HasParam(hash)) a.SetFloat(hash, v, damp, dt);
    }

    public static void SafeSetBool(this Animator a, int hash, bool v)
    {
        if (a.HasParam(hash)) a.SetBool(hash, v);
    }

    public static void SafeSetInteger(this Animator a, int hash, int v)
    {
        if (a.HasParam(hash)) a.SetInteger(hash, v);
    }

    public static void SafeSetTrigger(this Animator a, int hash)
    {
        if (a.HasParam(hash)) a.SetTrigger(hash);
    }
}

/// <summary>Shared animator parameter hashes used by player and NPC scripts.</summary>
public static class AnimParams
{
    public static readonly int Speed = Animator.StringToHash("Speed");
    public static readonly int Grounded = Animator.StringToHash("Grounded");
    public static readonly int Jump = Animator.StringToHash("Jump");
    public static readonly int Roll = Animator.StringToHash("Roll");
    public static readonly int Punch = Animator.StringToHash("Punch");
    public static readonly int Kick = Animator.StringToHash("Kick");
    public static readonly int Hit = Animator.StringToHash("Hit");
    public static readonly int Dead = Animator.StringToHash("Dead");
    public static readonly int Driving = Animator.StringToHash("Driving");
    public static readonly int WeaponType = Animator.StringToHash("WeaponType");
    public static readonly int Shoot = Animator.StringToHash("Shoot");
    public static readonly int Sword = Animator.StringToHash("Sword");
    public static readonly int Dance = Animator.StringToHash("Dance");
    public static readonly int Kiss = Animator.StringToHash("Kiss");
    public static readonly int Pray = Animator.StringToHash("Pray");
    public static readonly int Sorry = Animator.StringToHash("Sorry");
    public static readonly int GetUp = Animator.StringToHash("GetUp");
    public static readonly int Attack = Animator.StringToHash("Attack");
    public static readonly int Aim = Animator.StringToHash("Aim");
    public static readonly int Thrown = Animator.StringToHash("Thrown");
}
