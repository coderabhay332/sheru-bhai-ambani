using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Single weapon implementation covering pistols, rifles (hitscan) and swords (melee arc).
/// Use ApplyPreset to get sensible defaults for a WeaponType, then tweak in the inspector.
/// Works for both the player and NPCs (owner is excluded from hits).
/// </summary>
public class WeaponBase : MonoBehaviour
{
    public WeaponType weaponType = WeaponType.Pistol;
    public string displayName = "Pistol";
    public Sprite icon;

    [Header("Damage")]
    public float damage = 20f;
    [Tooltip("Shots (or swings) per second.")]
    public float fireRate = 3f;
    public float range = 60f;
    [Tooltip("Cone half-angle in degrees.")]
    public float spread = 1.5f;
    public float impactForce = 4f;
    public bool automatic;

    [Header("Ammo (ignored for melee)")]
    public int magazineSize = 12;
    public int ammoInMagazine = 12;
    public int reserveAmmo = 48;
    public float reloadTime = 1.4f;
    public bool infiniteAmmo;

    [Header("Melee")]
    public float meleeRadius = 1.1f;
    public float meleeReach = 1.4f;
    [Tooltip("Delay between swing start and the hit frame.")]
    public float meleeHitDelay = 0.2f;

    [Header("FX")]
    public Transform muzzle;
    public AudioClip fireSound;
    public AudioClip reloadSound;
    public float tracerDuration = 0.05f;
    public Color tracerColor = new Color(1f, 0.85f, 0.4f, 1f);
    public LayerMask hitMask = ~0;

    public Transform Owner { get; set; }
    public bool IsMelee => weaponType == WeaponType.Sword || weaponType == WeaponType.Unarmed;
    public bool IsReloading { get; private set; }
    public bool HasAmmo => IsMelee || infiniteAmmo || ammoInMagazine > 0 || reserveAmmo > 0;

    /// <summary>(inMagazine, reserve)</summary>
    public event Action<int, int> OnAmmoChanged;
    public event Action OnFired;

    float nextFireTime;
    LineRenderer tracer;
    AudioSource audioSource;
    static readonly RaycastHit[] hitBuffer = new RaycastHit[16];
    static readonly Collider[] overlapBuffer = new Collider[24];

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 1f;
            audioSource.maxDistance = 80f;
        }
        if (!IsMelee) CreateTracer();
    }

    public void ApplyPreset(WeaponType type)
    {
        weaponType = type;
        switch (type)
        {
            case WeaponType.Pistol:
                displayName = "Pistol"; damage = 22f; fireRate = 3f; range = 60f; spread = 1.5f;
                magazineSize = 12; ammoInMagazine = 12; reserveAmmo = 48; reloadTime = 1.3f; automatic = false; break;
            case WeaponType.Rifle:
                displayName = "Rifle"; damage = 16f; fireRate = 9f; range = 120f; spread = 2.5f;
                magazineSize = 30; ammoInMagazine = 30; reserveAmmo = 120; reloadTime = 2f; automatic = true; break;
            case WeaponType.Sword:
                displayName = "Sword"; damage = 45f; fireRate = 1.6f; meleeRadius = 1.2f; meleeReach = 1.5f;
                meleeHitDelay = 0.25f; automatic = false; break;
            case WeaponType.Unarmed:
                displayName = "Fists"; damage = 12f; fireRate = 2.5f; meleeRadius = 0.8f; meleeReach = 1.0f;
                meleeHitDelay = 0.15f; break;
        }
        if (!IsMelee && tracer == null && audioSource != null) CreateTracer();
        OnAmmoChanged?.Invoke(ammoInMagazine, reserveAmmo);
    }

    public bool CanFire => Time.time >= nextFireTime && !IsReloading && (IsMelee || infiniteAmmo || ammoInMagazine > 0);

    /// <summary>
    /// Fires or swings. aimOrigin/aimDirection should come from the camera for the player
    /// and from the NPC's eyes for AI. Returns true if an attack happened.
    /// </summary>
    public bool TryAttack(Vector3 aimOrigin, Vector3 aimDirection)
    {
        if (!CanFire)
        {
            if (!IsMelee && !IsReloading && ammoInMagazine <= 0 && reserveAmmo > 0) Reload();
            return false;
        }
        nextFireTime = Time.time + 1f / Mathf.Max(0.01f, fireRate);

        if (IsMelee) StartCoroutine(MeleeSwing());
        else Shoot(aimOrigin, aimDirection);

        if (fireSound != null) audioSource.PlayOneShot(fireSound);
        OnFired?.Invoke();
        return true;
    }

    void Shoot(Vector3 aimOrigin, Vector3 aimDirection)
    {
        if (!infiniteAmmo) ammoInMagazine--;
        OnAmmoChanged?.Invoke(ammoInMagazine, reserveAmmo);

        Vector3 dir = Quaternion.Euler(UnityEngine.Random.Range(-spread, spread), UnityEngine.Random.Range(-spread, spread), 0f)
                      * Quaternion.LookRotation(aimDirection.normalized) * Vector3.forward;
        Vector3 start = muzzle != null ? muzzle.position : aimOrigin;
        Vector3 end = aimOrigin + dir * range;

        int n = Physics.RaycastNonAlloc(aimOrigin, dir, hitBuffer, range, hitMask, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        int bestIdx = -1;
        for (int i = 0; i < n; i++)
        {
            if (IsOwnerCollider(hitBuffer[i].collider)) continue;
            if (hitBuffer[i].distance < best) { best = hitBuffer[i].distance; bestIdx = i; }
        }
        if (bestIdx >= 0)
        {
            var hit = hitBuffer[bestIdx];
            end = hit.point;
            HitUtility.TryHit(hit.collider, damage, dir, Owner);
            if (hit.rigidbody != null && !hit.rigidbody.isKinematic)
                hit.rigidbody.AddForceAtPosition(dir * impactForce, hit.point, ForceMode.Impulse);
        }

        WantedSystem.ReportCrime(CrimeType.Gunshot, start, Owner);
        if (tracer != null) StartCoroutine(ShowTracer(start, end));
        if (ammoInMagazine <= 0 && reserveAmmo > 0) Reload();
    }

    IEnumerator MeleeSwing()
    {
        yield return new WaitForSeconds(meleeHitDelay);
        Transform t = Owner != null ? Owner : transform;
        Vector3 center = t.position + Vector3.up * 1f + t.forward * meleeReach;
        int n = Physics.OverlapSphereNonAlloc(center, meleeRadius, overlapBuffer, hitMask, QueryTriggerInteraction.Ignore);
        var hitAlready = new System.Collections.Generic.HashSet<IOnHIt>();
        for (int i = 0; i < n; i++)
        {
            var c = overlapBuffer[i];
            if (IsOwnerCollider(c)) continue;
            var target = c.GetComponentInParent<IOnHIt>();
            if (target == null || !hitAlready.Add(target)) continue;
            HitUtility.TryHit(c, damage, (t.forward + Vector3.up * 0.2f).normalized, Owner);
            if (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic)
                c.attachedRigidbody.AddForce(t.forward * impactForce, ForceMode.Impulse);
        }
    }

    bool IsOwnerCollider(Collider c)
    {
        if (c == null) return true;
        if (Owner == null) return false;
        return c.transform == Owner || c.transform.IsChildOf(Owner);
    }

    public void Reload()
    {
        if (IsMelee || IsReloading || infiniteAmmo) return;
        if (reserveAmmo <= 0 || ammoInMagazine >= magazineSize) return;
        StartCoroutine(ReloadRoutine());
    }

    IEnumerator ReloadRoutine()
    {
        IsReloading = true;
        if (reloadSound != null) audioSource.PlayOneShot(reloadSound);
        yield return new WaitForSeconds(reloadTime);
        int needed = magazineSize - ammoInMagazine;
        int taken = Mathf.Min(needed, reserveAmmo);
        ammoInMagazine += taken;
        reserveAmmo -= taken;
        IsReloading = false;
        OnAmmoChanged?.Invoke(ammoInMagazine, reserveAmmo);
    }

    public void AddAmmo(int amount)
    {
        if (IsMelee) return;
        reserveAmmo += Mathf.Max(0, amount);
        OnAmmoChanged?.Invoke(ammoInMagazine, reserveAmmo);
        if (ammoInMagazine == 0) Reload();
    }

    void OnDisable()
    {
        IsReloading = false;
        if (tracer != null) tracer.enabled = false;
    }

    void CreateTracer()
    {
        var go = new GameObject("Tracer");
        go.transform.SetParent(transform, false);
        tracer = go.AddComponent<LineRenderer>();
        tracer.positionCount = 2;
        tracer.useWorldSpace = true;
        tracer.startWidth = 0.03f;
        tracer.endWidth = 0.01f;
        tracer.material = new Material(Shader.Find("Sprites/Default"));
        tracer.startColor = tracerColor;
        tracer.endColor = new Color(tracerColor.r, tracerColor.g, tracerColor.b, 0f);
        tracer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        tracer.enabled = false;
    }

    IEnumerator ShowTracer(Vector3 a, Vector3 b)
    {
        tracer.SetPosition(0, a);
        tracer.SetPosition(1, b);
        tracer.enabled = true;
        yield return new WaitForSeconds(tracerDuration);
        tracer.enabled = false;
    }
}
