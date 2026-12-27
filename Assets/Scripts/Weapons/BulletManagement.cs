using UnityEngine;

/// <summary>Per-gun ammo and ballistics settings.</summary>
[CreateAssetMenu(fileName = "BulletManagement", menuName = "ScriptableObjects/BulletManagement", order = 1)]
public class BulletManagement : ScriptableObject
{
    public int currentAmmo = 30;
    public int maxAmmo = 30;
    public float damage = 10f;
    [Tooltip("Shots per second.")]
    public float fireRate = 8f;
    public WeaponType weaponType = WeaponType.Pistol;
    public AudioClip fireSoundClip;
    public float reloadTime = 1.5f;
    public AudioClip reloadSoundClip;
    [Tooltip("How far this gun's bullets reach, in metres (from the camera). Past this they hit nothing.")]
    public float range = 120f;

    public bool HasAmmo => currentAmmo > 0;

    /// <summary>Uses one round. Returns false when the magazine is empty.</summary>
    public bool ConsumeRound()
    {
        if (currentAmmo <= 0) return false;
        currentAmmo--;
        return true;
    }

    public void Refill() => currentAmmo = maxAmmo;

    /// <summary>Copies these settings onto a runtime weapon.</summary>
    public void ApplyTo(WeaponBase weapon)
    {
        if (weapon == null) return;
        weapon.damage = damage;
        weapon.fireRate = fireRate;
        weapon.range = range;
        weapon.magazineSize = maxAmmo;
        weapon.reloadTime = reloadTime;
        if (fireSoundClip != null) weapon.fireSound = fireSoundClip;
        if (reloadSoundClip != null) weapon.reloadSound = reloadSoundClip;
    }
}
