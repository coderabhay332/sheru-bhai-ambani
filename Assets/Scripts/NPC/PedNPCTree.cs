using System.Collections;
using UnityEngine;

/// <summary>
/// Pedestrians, police and gang members. Civilians flee crimes and phone the police,
/// police pursue the player according to the wanted level, gang members fight back
/// and can be recruited.
/// </summary>
public class PedNPCTree : NPCBase
{
    [Header("Pedestrian")]
    [Tooltip("Max distance at which a crime is noticed.")]
    public float witnessRange = 25f;
    [Range(0f, 1f)] public float callPoliceChance = 0.35f;
    public float phoneCallDuration = 3f;
    [Tooltip("Fleeing civilians this far from the player are returned to the pool.")]
    public float fleeDespawnDistance = 70f;
    public float thinkInterval = 0.25f;

    float nextThink;
    bool calling;
    Coroutine disableRoutine;
    Transform player;
    PlayerHealth playerHealth;

    protected override void Awake()
    {
        base.Awake();
        if (role == NPCRole.Police) { walkSpeed = 1.8f; runSpeed = 5.8f; bravery = 1f; }
        if (role == NPCRole.Gangster) { bravery = 1f; }
    }

    void OnEnable()
    {
        WantedSystem.OnCrimeCommitted += HandleCrime;
        WantedSystem.LevelChanged += HandleWantedChanged;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        WantedSystem.OnCrimeCommitted -= HandleCrime;
        WantedSystem.LevelChanged -= HandleWantedChanged;
        calling = false;
        disableRoutine = null;
    }

    public override void ResetNPC(Vector3 position)
    {
        base.ResetNPC(position);
        calling = false;
        if (disableRoutine != null) { StopCoroutine(disableRoutine); disableRoutine = null; }
    }

    protected override void Update()
    {
        base.Update();
        if (IsDead || IsRagdoll || Time.time < nextThink) return;
        nextThink = Time.time + thinkInterval;
        CachePlayer();

        switch (role)
        {
            case NPCRole.Police: ThinkPolice(); break;
            case NPCRole.Gangster: ThinkGangster(); break;
            case NPCRole.Civilian: ThinkCivilian(); break;
        }
    }

    void CachePlayer()
    {
        if (player != null) return;
        var pc = FindFirstObjectByType<PlayerController>();
        if (pc == null) return;
        player = pc.transform;
        playerHealth = pc.Health;
    }

    Transform PlayerTargetTransform()
    {
        if (player == null) return null;
        var pc = player.GetComponent<PlayerController>();
        // While the player drives, aim at the vehicle so bullets damage it.
        if (pc != null && pc.CurrentVehicle != null) return pc.CurrentVehicle.transform;
        return player;
    }

    // ---------------- Police ----------------

    void ThinkPolice()
    {
        if (Vehicle != null) return;
        int level = WantedSystem.Level;
        if (player == null || playerHealth == null || playerHealth.IsDead || level == 0)
        {
            if (Target != null && (Target == player || (player != null && Target.GetComponent<VehicleBase>() != null)))
            {
                Target = null;
                IsHostileToPlayer = false;
                ChangeState(NPCStateId.Idle);
            }
            return;
        }

        IsHostileToPlayer = true;
        Transform t = PlayerTargetTransform();
        bool sees = CanSee(player) || CanSee(t);
        if (sees && WantedSystem.Instance != null) WantedSystem.Instance.ReportPoliceSighting(player.position);

        float dist = Vector3.Distance(transform.position, player.position);
        if (!sees && dist > sightRange)
        {
            // Head to last known position.
            if (WantedSystem.Instance != null && IsAmbientNow())
                MoveTo(WantedSystem.Instance.LastKnownPlayerPosition, runSpeed);
            return;
        }

        WeaponType wanted = level >= 4 ? WeaponType.Rifle : level >= 2 ? WeaponType.Pistol : WeaponType.Unarmed;
        if (weaponType != wanted) EquipWeapon(wanted);
        var desired = CombatStateFor(wanted);
        if (Target != t || CurrentStateId != desired)
        {
            if (CurrentStateId == NPCStateId.Hit || CurrentStateId == NPCStateId.GettingUp || CurrentStateId == NPCStateId.Recovery) return;
            EngageTarget(t, wanted);
        }
    }

    bool IsAmbientNow() => CurrentState != null && CurrentState.IsAmbient;

    void HandleWantedChanged(int level)
    {
        if (role == NPCRole.Police && level == 0 && !IsDead)
        {
            IsHostileToPlayer = false;
            if (Target != null) { Target = null; ChangeState(NPCStateId.Idle); }
        }
    }

    // ---------------- Gang ----------------

    void ThinkGangster()
    {
        if (!IsHostileToPlayer || player == null || playerHealth == null || playerHealth.IsDead) return;
        if (CurrentState != null && CurrentState.IsAmbient && CanSee(player)) EngageTarget(player);
    }

    // ---------------- Civilians ----------------

    void ThinkCivilian()
    {
        if (CurrentStateId == NPCStateId.Run && player != null && disableRoutine == null &&
            Vector3.Distance(transform.position, player.position) > fleeDespawnDistance)
        {
            disableRoutine = StartCoroutine(DisableNPCAfterDelay(2f));
        }
    }

    void HandleCrime(CrimeType crime, Vector3 position, Transform perpetrator)
    {
        if (IsDead || !isActiveAndEnabled || perpetrator == transform) return;
        if (role != NPCRole.Civilian || Vehicle != null) return;
        float d = Vector3.Distance(transform.position, position);
        if (d > witnessRange) return;
        bool isGunshot = crime == CrimeType.Gunshot;
        // Gunshots are heard; other crimes must be seen.
        if (!isGunshot && perpetrator != null && !CanSee(perpetrator)) return;

        bool byPlayer = perpetrator != null && perpetrator.GetComponent<PlayerController>() != null;
        Panic(position, Random.Range(6f, 12f));

        if (byPlayer && !calling && crime != CrimeType.Gunshot && Random.value < callPoliceChance)
            StartCoroutine(CallPoliceRoutine(crime, position));
    }

    /// <summary>Witness stops, "phones" the police, then keeps fleeing.</summary>
    IEnumerator CallPoliceRoutine(CrimeType crime, Vector3 position)
    {
        calling = true;
        yield return new WaitForSeconds(Random.Range(1f, 2.5f));
        if (IsDead || IsRagdoll) { calling = false; yield break; }
        StopMoving();
        Anim.SafeSetBool(AnimParams.Aim, false);
        float end = Time.time + phoneCallDuration;
        while (Time.time < end)
        {
            if (IsDead || IsRagdoll || CurrentStateId == NPCStateId.Hit) { calling = false; yield break; }
            if (player != null) FaceTowards(player.position);
            yield return null;
        }
        if (WantedSystem.Instance != null) WantedSystem.Instance.PoliceCalled(crime, position);
        calling = false;
        Panic(position, 8f);
    }

    /// <summary>Returns this NPC to the pool after a delay unless the player comes close again.</summary>
    public IEnumerator DisableNPCAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        disableRoutine = null;
        if (player != null && Vector3.Distance(transform.position, player.position) < fleeDespawnDistance * 0.8f) yield break;
        if (NPCManager.Instance != null) NPCManager.Instance.Despawn(this);
        else gameObject.SetActive(false);
    }

    public override NPCStateId OnHitResponse()
    {
        if (role == NPCRole.Police && LastAttacker != null)
        {
            Target = LastAttacker;
            return CombatStateFor(weaponType == WeaponType.Unarmed && WantedSystem.Level >= 2 ? WeaponType.Pistol : weaponType);
        }
        return base.OnHitResponse();
    }

    public override bool IsEnemy(NPCBase other)
    {
        if (base.IsEnemy(other)) return true;
        // Police fight hostile gang members who attack them.
        return role == NPCRole.Police && other.role == NPCRole.Gangster && other.Target == transform;
    }
}
