using System.Collections;
using UnityEngine;

/// <summary>
/// Stray dogs, cows, goats. Uses a reduced state set (no weapons, no social states).
/// Aggressive animals (dogs) bite back when hit; passive ones (cows) bolt.
/// </summary>
public class AnimalNPCTree : NPCBase
{
    public enum AnimalKind { Dog, Cow, Goat }

    [Header("Animal")]
    public AnimalKind kind = AnimalKind.Dog;
    public bool aggressive = true;
    [Tooltip("Dogs bark at (and sometimes chase) players who come this close.")]
    public float territoryRadius = 5f;
    [Range(0f, 1f)] public float chaseChance = 0.2f;
    public AudioClip hitSound;
    public AudioClip idleSound;
    public float idleSoundInterval = 12f;

    Renderer[] renderers;
    MaterialPropertyBlock mpb;
    Coroutine hitRoutine;
    AudioSource audioSource;
    float nextIdleSound, nextTerritoryCheck;
    static readonly int ColorId = Shader.PropertyToID("_Color");

    protected override void Awake()
    {
        role = NPCRole.Animal;
        danceChance = prayChance = kissChance = 0f;
        weaponType = WeaponType.Unarmed;
        base.Awake();
        renderers = GetComponentsInChildren<Renderer>();
        mpb = new MaterialPropertyBlock();
        audioSource = GetComponent<AudioSource>();
        ApplyKindDefaults();
    }

    void ApplyKindDefaults()
    {
        switch (kind)
        {
            case AnimalKind.Dog:
                walkSpeed = 1.8f; runSpeed = 7f; meleeDamage = 6f; attackRange = 1.3f; attackCooldown = 0.8f; maxHealth = 40f; break;
            case AnimalKind.Cow:
                walkSpeed = 0.9f; runSpeed = 4f; maxHealth = 200f; knockdownThreshold = 9999f; aggressive = false; break;
            case AnimalKind.Goat:
                walkSpeed = 1.2f; runSpeed = 5f; maxHealth = 50f; aggressive = false; break;
        }
        Health = maxHealth;
    }

    protected override void RegisterStates()
    {
        Add(new Idle_NPC(this));
        Add(new MoveState_NPC(this));
        Add(new RunState_NPC(this));
        Add(new AttackState_NPC(this));
        Add(new HitState_NPC(this));
        Add(new DeathState_NPC(this));
        Add(new GettingUPState_NPC(this));
        Add(new RecoveryState_NPC(this));
    }

    public override NPCStateId ChooseAmbientState() => NPCStateId.Move;

    protected override void Update()
    {
        base.Update();
        if (IsDead) return;

        if (audioSource != null && idleSound != null && Time.time >= nextIdleSound)
        {
            nextIdleSound = Time.time + idleSoundInterval * Random.Range(0.7f, 1.5f);
            audioSource.PlayOneShot(idleSound);
        }

        if (kind == AnimalKind.Dog && aggressive && Time.time >= nextTerritoryCheck)
        {
            nextTerritoryCheck = Time.time + 1f;
            var p = FindFirstObjectByType<PlayerController>();
            if (p != null && !p.IsInVehicle && CurrentState != null && CurrentState.IsAmbient &&
                Vector3.Distance(p.transform.position, transform.position) < territoryRadius &&
                Random.value < chaseChance)
            {
                EngageTarget(p.transform, WeaponType.Unarmed);
            }
        }
    }

    public override void OnHit(float damage, Vector3 direction)
    {
        if (IsDead) return;
        if (hitRoutine != null) StopCoroutine(hitRoutine);
        hitRoutine = StartCoroutine(HitNPCCoroutine(damage, direction));
    }

    /// <summary>Flash red, play a yelp, apply damage/knockback via the base, then react.</summary>
    IEnumerator HitNPCCoroutine(float damage, Vector3 direction)
    {
        if (audioSource != null && hitSound != null) audioSource.PlayOneShot(hitSound);
        base.OnHit(damage, direction);
        for (int i = 0; i < 3 && !IsDead; i++)
        {
            SetTint(new Color(1f, 0.3f, 0.3f));
            yield return new WaitForSeconds(0.06f);
            ClearTint();
            yield return new WaitForSeconds(0.06f);
        }
        ClearTint();
        hitRoutine = null;
    }

    void SetTint(Color c)
    {
        foreach (var r in renderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(mpb);
            mpb.SetColor(ColorId, c);
            r.SetPropertyBlock(mpb);
        }
    }

    void ClearTint()
    {
        foreach (var r in renderers) if (r != null) r.SetPropertyBlock(null);
    }

    public override NPCStateId OnHitResponse()
    {
        if (aggressive && LastAttacker != null && Health > maxHealth * 0.3f)
        {
            Target = LastAttacker;
            return NPCStateId.Attack;
        }
        ThreatPosition = LastAttacker != null ? LastAttacker.position : transform.position - LastHitDirection;
        RunForTime(10f);
        return NPCStateId.Run;
    }

    public override void Panic(Vector3 source, float seconds = 8f)
    {
        if (aggressive && kind == AnimalKind.Dog && Random.value < 0.5f) return; // brave dog
        base.Panic(source, seconds);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        hitRoutine = null;
        ClearTint();
    }
}
