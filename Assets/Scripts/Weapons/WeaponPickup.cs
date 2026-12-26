using System.Collections;
using UnityEngine;

/// <summary>
/// Floating, spinning pickup. Gives a weapon (or ammo if already owned), health or armour,
/// then respawns after respawnTime seconds.
/// </summary>
[RequireComponent(typeof(Collider))]
public class WeaponPickup : MonoBehaviour
{
    public enum PickupKind { Weapon, Health, Armor }

    public PickupKind kind = PickupKind.Weapon;
    public WeaponType weaponType = WeaponType.Pistol;
    public int ammo = 36;
    public float amount = 50f;
    public float respawnTime = 30f;
    public float spinSpeed = 90f;
    public float bobHeight = 0.15f;
    public AudioClip pickupSound;

    Renderer[] renderers;
    Collider trigger;
    Vector3 basePos;
    bool available = true;

    void Awake()
    {
        trigger = GetComponent<Collider>();
        trigger.isTrigger = true;
        renderers = GetComponentsInChildren<Renderer>();
        basePos = transform.position;
    }

    void Update()
    {
        if (!available) return;
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        transform.position = basePos + Vector3.up * (Mathf.Sin(Time.time * 2f) * bobHeight);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!available) return;
        var player = other.GetComponentInParent<PlayerController>();
        if (player == null || player.Health == null || player.Health.IsDead || player.IsInVehicle) return;

        bool taken = false;
        switch (kind)
        {
            case PickupKind.Weapon:
                player.GiveWeapon(weaponType, ammo);
                taken = true;
                break;
            case PickupKind.Health:
                if (player.Health.CurrentHealth < player.Health.maxHealth) { player.Health.Heal(amount); taken = true; }
                break;
            case PickupKind.Armor:
                if (player.Health.Armor < player.Health.maxArmor) { player.Health.AddArmor(amount); taken = true; }
                break;
        }
        if (!taken) return;
        if (pickupSound != null) AudioSource.PlayClipAtPoint(pickupSound, transform.position);
        StartCoroutine(RespawnRoutine());
    }

    IEnumerator RespawnRoutine()
    {
        SetVisible(false);
        if (respawnTime <= 0f) { Destroy(gameObject); yield break; }
        yield return new WaitForSeconds(respawnTime);
        SetVisible(true);
    }

    void SetVisible(bool v)
    {
        available = v;
        trigger.enabled = v;
        foreach (var r in renderers) if (r != null) r.enabled = v;
    }
}
