using UnityEngine;

/// <summary>
/// Anything that can take a hit: player, NPCs, animals, vehicles.
/// Name kept as in the original class layout.
/// </summary>
public interface IOnHIt
{
    /// <param name="damage">Damage in health points.</param>
    /// <param name="direction">World-space direction the hit travels (attacker → victim).</param>
    void OnHit(float damage, Vector3 direction);
}

/// <summary>Optional extension: lets a victim know who hit it.</summary>
public interface IAttackerAware
{
    void SetLastAttacker(Transform attacker);
}

public static class HitUtility
{
    /// <summary>Finds an IOnHIt on the collider or any of its parents and applies the hit.</summary>
    public static bool TryHit(Collider col, float damage, Vector3 direction, Transform attacker)
    {
        if (col == null) return false;
        var target = col.GetComponentInParent<IOnHIt>();
        if (target == null) return false;
        if (attacker != null && target is Component c && c.transform == attacker) return false;
        if (attacker != null && target is IAttackerAware aware) aware.SetLastAttacker(attacker);
        target.OnHit(damage, direction);
        return true;
    }
}

/// <summary>Targets that react specially to sword hits (original IL2CPP interface).</summary>
public interface IOnAttackSword
{
    void OnAttackSword(float damage);
}
