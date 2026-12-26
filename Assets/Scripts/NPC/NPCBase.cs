using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// NavMeshAgent-driven NPC with a full state machine. Subclasses (PedNPCTree, AnimalNPCTree)
/// customise ambient behaviour and how the NPC reacts to being hit.
/// </summary>
[RequireComponent(typeof(NavMeshAgent))]
[RequireComponent(typeof(Rigidbody))]
public class NPCBase : MonoBehaviour, IOnHIt, IAttackerAware
{
    [Header("Identity")]
    public NPCRole role = NPCRole.Civilian;
    [Tooltip("Pool key. NPCManager sets this when spawning.")]
    public string poolKey;

    [Header("Health")]
    public float maxHealth = 100f;
    [Tooltip("Hits at or above this damage knock the NPC down.")]
    public float knockdownThreshold = 30f;
    public float despawnDelay = 8f;

    [Header("Movement")]
    public float walkSpeed = 1.6f;
    public float runSpeed = 5f;
    public float wanderRadius = 25f;
    public float turnSpeed = 540f;

    [Header("Combat")]
    public WeaponType weaponType = WeaponType.Unarmed;
    public WeaponBase weapon;
    public float meleeDamage = 8f;
    public float attackRange = 1.6f;
    public float attackCooldown = 1.1f;
    public float sightRange = 35f;
    [Tooltip("Distance at which a chased target is given up.")]
    public float loseTargetRange = 60f;
    [Range(0f, 1f)] public float aimAccuracy = 0.6f;
    [Tooltip("Civilians with high bravery fight back instead of fleeing.")]
    [Range(0f, 1f)] public float bravery = 0.15f;

    [Header("Ambient")]
    [Range(0f, 1f)] public float danceChance = 0.06f;
    [Range(0f, 1f)] public float prayChance = 0.05f;
    [Range(0f, 1f)] public float kissChance = 0.05f;
    public NPCWaypoint currentWaypoint;

    public NavMeshAgent Agent { get; private set; }
    public Animator Anim { get; private set; }
    public Rigidbody Body { get; private set; }
    public float Health { get; protected set; }
    public bool IsDead => Health <= 0f;
    public Transform Target { get; set; }
    public Transform Leader { get; private set; }
    public Transform LastAttacker { get; private set; }
    public Vector3 ThreatPosition { get; set; }
    public Vector3 LastHitDirection { get; private set; }
    public VehicleBase Vehicle { get; private set; }
    public NPCBase SocialPartner { get; set; }
    public float RunUntil { get; set; }
    public bool IsRagdoll { get; private set; }
    public bool IsHostileToPlayer { get; set; }
    public virtual bool CanBeRecruited => role == NPCRole.Gangster && !IsDead && !IsHostileToPlayer && Leader == null;

    public NPCStateId CurrentStateId => current != null ? current.Id : NPCStateId.Idle;
    public NPCStateId PreviousStateId { get; private set; }
    public NPCState CurrentState => current;

    public event Action<NPCBase> OnDied;
    public event Action<NPCBase, NPCStateId> OnStateChanged;
    public static event Action<NPCBase, Transform> OnAnyNPCKilled;

    protected readonly Dictionary<NPCStateId, NPCState> states = new Dictionary<NPCStateId, NPCState>();
    NPCState current;
    Collider[] colliders;
    Rigidbody[] ragdollBodies;
    Coroutine destroyRoutine, moveRoutine;
    float nextAttackTime;
    Vector3 spawnPosition;
    static readonly RaycastHit[] losHits = new RaycastHit[8];

    // ---------------- Lifecycle ----------------

    protected virtual void Awake()
    {
        Agent = GetComponent<NavMeshAgent>();
        Anim = GetComponentInChildren<Animator>();
        Body = GetComponent<Rigidbody>();
        Body.isKinematic = true;
        Body.interpolation = RigidbodyInterpolation.Interpolate;
        colliders = GetComponentsInChildren<Collider>(true);
        var rbs = new List<Rigidbody>();
        foreach (var rb in GetComponentsInChildren<Rigidbody>(true)) if (rb != Body) rbs.Add(rb);
        ragdollBodies = rbs.ToArray();
        foreach (var rb in ragdollBodies) rb.isKinematic = true;
        Agent.angularSpeed = turnSpeed;
        Agent.autoBraking = true;
        RegisterStates();
        if (weapon == null && weaponType != WeaponType.Unarmed) EquipWeapon(weaponType);
    }

    protected virtual void Start()
    {
        if (current == null) ResetNPC(transform.position);
    }

    /// <summary>Registers all states. Override to replace or add states.</summary>
    protected virtual void RegisterStates()
    {
        Add(new Idle_NPC(this));
        Add(new MoveState_NPC(this));
        Add(new RunState_NPC(this));
        Add(new AttackState_NPC(this));
        Add(new HitState_NPC(this));
        Add(new DeathState_NPC(this));
        Add(new GettingUPState_NPC(this));
        Add(new RecoveryState_NPC(this));
        Add(new DanceState_NPC(this));
        Add(new KissState_NPC(this));
        Add(new PrayState_NPC(this));
        Add(new SorryState_NPC(this));
        Add(new PistolShootState_NPC(this));
        Add(new RifleShootState_NPC(this));
        Add(new SwordAttackState_NPC(this));
        Add(new SwordRecoveryState_NPC(this));
        Add(new DriveThrown_NPC(this));
        Add(new DriverIdle_NPC(this));
        Add(new ReadyToFollowState_NPC(this));
    }

    protected void Add(NPCState s) => states[s.Id] = s;

    /// <summary>Called on spawn from the pool (and on first Start).</summary>
    public virtual void ResetNPC(Vector3 position)
    {
        if (destroyRoutine != null) { StopCoroutine(destroyRoutine); destroyRoutine = null; }
        StopMoveRoutine();
        Health = maxHealth;
        Target = null;
        Leader = null;
        LastAttacker = null;
        SocialPartner = null;
        IsHostileToPlayer = role == NPCRole.Police && WantedSystem.Level > 0;
        Vehicle = null;
        ExitRagdoll();
        spawnPosition = position;
        if (transform.parent != null && transform.parent.GetComponentInParent<VehicleBase>() != null) transform.SetParent(null);
        Warp(position);
        Anim.SafeSetBool(AnimParams.Dead, false);
        Anim.SafeSetBool(AnimParams.Driving, false);
        SetCollidersEnabled(true);
        Body.detectCollisions = true;
        if (current != null) current.Exit();
        current = null;
        ChangeState(NPCStateId.Idle);
    }

    protected virtual void Update()
    {
        if (current == null) return;
        current.Tick();
        if (!IsRagdoll && Agent.enabled)
            Anim.SafeSetFloat(AnimParams.Speed, Agent.velocity.magnitude, 0.1f, Time.deltaTime);
    }

    // ---------------- State machine ----------------

    public void ChangeState(NPCStateId id)
    {
        if (IsDead && id != NPCStateId.Death) return;
        if (!states.TryGetValue(id, out var next))
        {
            Debug.LogWarning($"[{name}] State {id} not registered; falling back to Idle.");
            if (!states.TryGetValue(NPCStateId.Idle, out next)) return;
        }
        if (current != null)
        {
            PreviousStateId = current.Id;
            current.Exit();
        }
        current = next;
        current.InternalEnter();
        OnStateChanged?.Invoke(this, current.Id);
    }

    public bool HasState(NPCStateId id) => states.ContainsKey(id);

    /// <summary>Chooses what to do after idling. Subclasses add flavour.</summary>
    public virtual NPCStateId ChooseAmbientState()
    {
        float r = UnityEngine.Random.value;
        if (r < danceChance && HasState(NPCStateId.DanceState)) return NPCStateId.DanceState;
        r -= danceChance;
        if (r < prayChance && HasState(NPCStateId.PrayState)) return NPCStateId.PrayState;
        r -= prayChance;
        if (r < kissChance && HasState(NPCStateId.KissState) && FindSocialPartner()) return NPCStateId.KissState;
        return NPCStateId.Move;
    }

    /// <summary>Decides the reaction after a hit has been absorbed (Recovery state).</summary>
    public virtual NPCStateId OnHitResponse()
    {
        if (Leader != null) return NPCStateId.ReadyToFollow;
        if (LastAttacker != null && (role != NPCRole.Civilian || UnityEngine.Random.value < bravery))
        {
            Target = LastAttacker;
            return CombatStateFor(weaponType);
        }
        ThreatPosition = LastAttacker != null ? LastAttacker.position : transform.position - LastHitDirection;
        RunForTime(8f);
        return NPCStateId.Run;
    }

    public NPCStateId CombatStateFor(WeaponType w)
    {
        switch (w)
        {
            case WeaponType.Pistol: return NPCStateId.PistolShoot;
            case WeaponType.Rifle: return NPCStateId.RifleShoot;
            case WeaponType.Sword: return NPCStateId.SwordAttack;
            default: return NPCStateId.Attack;
        }
    }

    public void EngageTarget(Transform t) => EngageTarget(t, weaponType);

    public void EngageTarget(Transform t, WeaponType with)
    {
        if (IsDead || t == null || IsRagdoll) return;
        Target = t;
        var id = CombatStateFor(with);
        if (CurrentStateId != id) ChangeState(id);
    }

    /// <summary>Makes a civilian panic and flee from a position (gunshots, explosions...).</summary>
    public virtual void Panic(Vector3 source, float seconds = 8f)
    {
        if (IsDead || IsRagdoll || Vehicle != null) return;
        if (current != null && !current.IsAmbient && CurrentStateId != NPCStateId.Run) return;
        ThreatPosition = source;
        RunForTime(seconds);
        if (CurrentStateId != NPCStateId.Run) ChangeState(NPCStateId.Run);
    }

    public virtual void OnBumpedByPlayer(PlayerController player)
    {
        if (IsDead || IsRagdoll || Vehicle != null) return;
        if (current != null && current.IsAmbient && HasState(NPCStateId.SorryState))
        {
            Target = player.transform;
            ChangeState(NPCStateId.SorryState);
        }
    }

    public void StartFollowing(Transform leader)
    {
        if (IsDead) return;
        Leader = leader;
        role = NPCRole.Follower;
        IsHostileToPlayer = false;
        ChangeState(NPCStateId.ReadyToFollow);
    }

    public void StopFollowing()
    {
        Leader = null;
        if (role == NPCRole.Follower) role = NPCRole.Gangster;
        if (!IsDead) ChangeState(NPCStateId.Idle);
    }

    public bool FindSocialPartner()
    {
        var mgr = NPCManager.Instance;
        if (mgr == null) return false;
        foreach (var other in mgr.ActiveNPCs)
        {
            if (other == this || other.IsDead || other.role != NPCRole.Civilian) continue;
            if (other.current == null || !other.current.IsAmbient || other.SocialPartner != null) continue;
            if ((other.transform.position - transform.position).sqrMagnitude > 9f) continue;
            SocialPartner = other;
            other.SocialPartner = this;
            other.ChangeState(NPCStateId.KissState);
            return true;
        }
        return false;
    }

    // ---------------- Damage ----------------

    public void SetLastAttacker(Transform attacker) => LastAttacker = attacker;

    public virtual void OnHit(float damage, Vector3 direction)
    {
        if (IsDead) return;
        Transform attacker = LastAttacker;
        bool byPlayer = attacker != null && attacker.GetComponent<PlayerController>() != null;
        Health -= damage;
        LastHitDirection = direction.sqrMagnitude > 0.001f ? direction.normalized : -transform.forward;

        if (byPlayer && role != NPCRole.Follower)
        {
            IsHostileToPlayer = true;
            WantedSystem.ReportCrime(role == NPCRole.Police ? CrimeType.AssaultPolice : CrimeType.Assault, transform.position, attacker);
        }

        if (Health <= 0f)
        {
            Health = 0f;
            if (byPlayer)
                WantedSystem.ReportCrime(role == NPCRole.Police ? CrimeType.KillPolice : CrimeType.Murder, transform.position, attacker);
            Die();
            return;
        }

        if (Vehicle != null) return; // drivers just take damage
        if (damage >= knockdownThreshold) ChangeState(NPCStateId.GettingUp);
        else ChangeState(NPCStateId.Hit);
    }

    protected virtual void Die()
    {
        if (Vehicle != null)
        {
            var v = Vehicle;
            Vehicle = null;
            v.ClearNPCDriver(this);
            transform.SetParent(null, true);
            transform.position = v.exitPoint.position;
            SetCollidersEnabled(true);
            Body.detectCollisions = true;
            Anim.SafeSetBool(AnimParams.Driving, false);
        }
        if (SocialPartner != null) { SocialPartner.SocialPartner = null; SocialPartner = null; }
        ChangeState(NPCStateId.Death);
        OnDied?.Invoke(this);
        OnAnyNPCKilled?.Invoke(this, LastAttacker);
    }

    // ---------------- Combat helpers ----------------

    public bool CanSee(Transform t)
    {
        if (t == null) return false;
        Vector3 eye = transform.position + Vector3.up * 1.6f;
        Vector3 to = (t.position + Vector3.up * 1.2f) - eye;
        float dist = to.magnitude;
        if (dist > sightRange) return false;
        int n = Physics.RaycastNonAlloc(eye, to / dist, losHits, dist, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var c = losHits[i].collider;
            if (c.transform.IsChildOf(transform) || c.transform.IsChildOf(t)) continue;
            var v = c.GetComponentInParent<VehicleBase>();
            if (v != null && t.IsChildOf(v.transform)) continue; // target is in that vehicle
            if (losHits[i].distance < dist - 0.5f) return false;
        }
        return true;
    }

    public static bool IsTargetAlive(Transform t)
    {
        if (t == null || !t.gameObject.activeInHierarchy) return false;
        var p = t.GetComponent<PlayerHealth>();
        if (p != null) return !p.IsDead;
        var n = t.GetComponent<NPCBase>();
        if (n != null) return !n.IsDead;
        var a = t.GetComponent<VehicleBase>();
        if (a != null) return !a.IsDestroyed;
        return true;
    }

    public void FaceTowards(Vector3 point)
    {
        Vector3 to = point - transform.position;
        to.y = 0f;
        if (to.sqrMagnitude < 0.0001f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(to), turnSpeed * Time.deltaTime);
    }

    public bool AttackReady => Time.time >= nextAttackTime;
    public void ConsumeAttack(float cooldown) => nextAttackTime = Time.time + cooldown;

    /// <summary>Applies melee damage to whatever is in front after <paramref name="delay"/> seconds.</summary>
    public void DoMeleeHit(float damage, float delay, float reach = 1.3f, float radius = 0.8f)
    {
        StartCoroutine(MeleeRoutine(damage, delay, reach, radius));
    }

    IEnumerator MeleeRoutine(float damage, float delay, float reach, float radius)
    {
        yield return new WaitForSeconds(delay);
        if (IsDead || IsRagdoll) yield break;
        Vector3 center = transform.position + Vector3.up + transform.forward * reach;
        var hits = Physics.OverlapSphere(center, radius, ~0, QueryTriggerInteraction.Ignore);
        var done = new HashSet<IOnHIt>();
        foreach (var c in hits)
        {
            if (c.transform.IsChildOf(transform)) continue;
            var t = c.GetComponentInParent<IOnHIt>();
            if (t == null || !done.Add(t)) continue;
            if (t is NPCBase other && !IsEnemy(other)) continue;
            HitUtility.TryHit(c, damage, (transform.forward + Vector3.up * 0.15f).normalized, transform);
        }
    }

    /// <summary>Fires the equipped gun (or a built-in hitscan if none) at a target.</summary>
    public void FireAt(Transform t, float damage, float spreadDegrees)
    {
        if (t == null) return;
        Vector3 eye = transform.position + Vector3.up * 1.5f;
        Vector3 aim = t.position + Vector3.up * 1.1f;
        // Accuracy: miss by offsetting the aim point.
        if (UnityEngine.Random.value > aimAccuracy) aim += UnityEngine.Random.insideUnitSphere * 1.5f;
        Vector3 dir = (aim - eye).normalized;

        if (weapon != null)
        {
            weapon.infiniteAmmo = true;
            weapon.spread = spreadDegrees;
            weapon.TryAttack(eye, dir);
            return;
        }
        if (Physics.Raycast(eye, dir, out var hit, sightRange * 1.5f, ~0, QueryTriggerInteraction.Ignore))
            if (!hit.collider.transform.IsChildOf(transform)) HitUtility.TryHit(hit.collider, damage, dir, transform);
        WantedSystem.ReportCrime(CrimeType.Gunshot, eye, transform);
    }

    public virtual bool IsEnemy(NPCBase other)
    {
        if (other == null || other == this) return false;
        if (Target == other.transform || LastAttacker == other.transform) return true;
        if (role == NPCRole.Follower) return other.IsHostileToPlayer || other.Target == Leader;
        return false;
    }

    public void EquipWeapon(WeaponType type)
    {
        weaponType = type;
        if (weapon != null) Destroy(weapon.gameObject);
        weapon = null;
        if (type == WeaponType.Unarmed) return;
        var go = PrimitiveFactory.CreateWeaponVisual(type);
        Transform hand = null;
        if (Anim != null && Anim.isHuman) hand = Anim.GetBoneTransform(HumanBodyBones.RightHand);
        if (hand == null)
        {
            hand = transform.Find("HoldPoint");
            if (hand == null)
            {
                hand = new GameObject("HoldPoint").transform;
                hand.SetParent(transform, false);
                hand.localPosition = new Vector3(0.35f, 1.1f, 0.35f);
            }
        }
        go.transform.SetParent(hand, false);
        weapon = go.GetComponent<WeaponBase>();
        weapon.Owner = transform;
        weapon.infiniteAmmo = true;
        Anim.SafeSetInteger(AnimParams.WeaponType, (int)type);
    }

    // ---------------- Navigation ----------------

    public bool AgentReady => Agent.enabled && Agent.isOnNavMesh;

    public void MoveTo(Vector3 destination, float speed)
    {
        if (!AgentReady) return;
        Agent.speed = speed;
        Agent.isStopped = false;
        Agent.SetDestination(destination);
    }

    public void StopMoving()
    {
        if (!AgentReady) return;
        Agent.isStopped = true;
        Agent.ResetPath();
    }

    public bool ReachedDestination(float tolerance = 0.4f)
    {
        if (!AgentReady) return true;
        if (Agent.pathPending) return false;
        return Agent.remainingDistance <= Agent.stoppingDistance + tolerance;
    }

    public Vector3 GetNextWanderPoint()
    {
        if (currentWaypoint == null) currentWaypoint = NPCWaypoint.FindNearest(transform.position, 40f);
        if (currentWaypoint != null)
        {
            var next = currentWaypoint.GetNext(null);
            if (next != null) currentWaypoint = next;
            return currentWaypoint.GetRandomPointInside();
        }
        return RandomNavPoint(transform.position, wanderRadius);
    }

    public static Vector3 RandomNavPoint(Vector3 around, float radius)
    {
        for (int i = 0; i < 8; i++)
        {
            Vector3 p = around + UnityEngine.Random.insideUnitSphere * radius;
            if (NavMesh.SamplePosition(p, out var hit, 4f, NavMesh.AllAreas)) return hit.position;
        }
        return around;
    }

    public Vector3 FleePoint(Vector3 from, float distance)
    {
        Vector3 away = transform.position - from;
        away.y = 0f;
        if (away.sqrMagnitude < 0.01f) away = UnityEngine.Random.insideUnitSphere;
        away.y = 0f;
        away.Normalize();
        for (int i = 0; i < 6; i++)
        {
            Vector3 dir = Quaternion.Euler(0f, UnityEngine.Random.Range(-60f, 60f), 0f) * away;
            if (NavMesh.SamplePosition(transform.position + dir * distance, out var hit, 5f, NavMesh.AllAreas))
                return hit.position;
        }
        return RandomNavPoint(transform.position, distance);
    }

    public void Warp(Vector3 position)
    {
        if (NavMesh.SamplePosition(position, out var hit, 5f, NavMesh.AllAreas))
        {
            if (!Agent.enabled) Agent.enabled = true;
            Agent.Warp(hit.position);
        }
        else
        {
            Agent.enabled = false;
            transform.position = position;
        }
    }

    // ---------------- Ragdoll ----------------

    public void EnterRagdoll(Vector3 force)
    {
        if (IsRagdoll) return;
        IsRagdoll = true;
        StopMoveRoutine();
        if (Agent.enabled) { if (Agent.isOnNavMesh) Agent.ResetPath(); Agent.enabled = false; }
        if (ragdollBodies.Length > 0)
        {
            if (Anim != null) Anim.enabled = false;
            foreach (var rb in ragdollBodies) { rb.isKinematic = false; rb.AddForce(force, ForceMode.VelocityChange); }
        }
        else
        {
            Body.isKinematic = false;
            Body.constraints = RigidbodyConstraints.None;
            Body.AddForce(force, ForceMode.VelocityChange);
            Vector3 axis = Vector3.Cross(Vector3.up, force.sqrMagnitude > 0.01f ? force.normalized : transform.forward);
            Body.AddTorque(axis * 5f, ForceMode.VelocityChange);
        }
    }

    public void ExitRagdoll()
    {
        if (ragdollBodies != null)
            foreach (var rb in ragdollBodies) rb.isKinematic = true;
        if (Anim != null) Anim.enabled = true;
        if (!IsRagdoll) return;
        IsRagdoll = false;
        Vector3 pos = ragdollBodies.Length > 0 ? ragdollBodies[0].position : transform.position;
        Body.isKinematic = true;
        transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        Warp(new Vector3(pos.x, pos.y, pos.z));
    }

    public void SetCollidersEnabled(bool on)
    {
        foreach (var c in colliders) if (c != null) c.enabled = on;
    }

    // ---------------- Vehicles ----------------

    /// <summary>Seats this NPC as the driver of <paramref name="v"/>.</summary>
    public void EnterVehicleAsDriver(VehicleBase v)
    {
        if (v == null || IsDead) return;
        Vehicle = v;
        Agent.enabled = false;
        Body.isKinematic = true;
        Body.detectCollisions = false;
        Body.interpolation = RigidbodyInterpolation.None;
        SetCollidersEnabled(false);
        transform.SetParent(v.seatPoint, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
        v.AssignNPCDriver(this);
        Anim.SafeSetBool(AnimParams.Driving, true);
        ChangeState(NPCStateId.DriverIdle);
    }

    /// <summary>Called by VehicleBase when the player carjacks this NPC.</summary>
    public void ThrowFromVehicle(VehicleBase v, Vector3 sideDir)
    {
        Vehicle = null;
        transform.SetParent(null, true);
        transform.position = v.exitPoint.position + Vector3.up * 0.3f;
        SetCollidersEnabled(true);
        Body.detectCollisions = true;
        Body.interpolation = RigidbodyInterpolation.Interpolate;
        Anim.SafeSetBool(AnimParams.Driving, false);
        ThreatPosition = v.transform.position;
        LastHitDirection = sideDir;
        ChangeState(NPCStateId.DriveThrown);
    }

    // ---------------- Coroutines ----------------

    /// <summary>Lerp toward a target that may keep moving (e.g. aligning with a partner or door).</summary>
    public Coroutine SmoothMoveToMovingTarget(Transform target, float duration, Action done = null)
    {
        StopMoveRoutine();
        moveRoutine = StartCoroutine(SmoothMoveToMovingTargetRoutine(target, duration, done));
        return moveRoutine;
    }

    IEnumerator SmoothMoveToMovingTargetRoutine(Transform target, float duration, Action done)
    {
        bool agentWas = Agent.enabled;
        Agent.enabled = false;
        Vector3 start = transform.position;
        Quaternion startRot = transform.rotation;
        float t = 0f;
        while (t < duration && target != null)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / duration);
            transform.position = Vector3.Lerp(start, target.position, k);
            transform.rotation = Quaternion.Slerp(startRot, target.rotation, k);
            yield return null;
        }
        if (agentWas && !IsRagdoll && Vehicle == null) Warp(transform.position);
        moveRoutine = null;
        done?.Invoke();
    }

    /// <summary>Lerp to a fixed pose (knockback, alignment).</summary>
    public Coroutine SmoothMoveToFinalPosition(Vector3 position, Quaternion rotation, float duration, Action done = null)
    {
        StopMoveRoutine();
        moveRoutine = StartCoroutine(SmoothMoveToFinalPositionRoutine(position, rotation, duration, done));
        return moveRoutine;
    }

    IEnumerator SmoothMoveToFinalPositionRoutine(Vector3 position, Quaternion rotation, float duration, Action done)
    {
        if (NavMesh.SamplePosition(position, out var hit, 2f, NavMesh.AllAreas)) position = hit.position;
        Vector3 start = transform.position;
        Quaternion startRot = transform.rotation;
        bool useAgent = AgentReady;
        if (useAgent) Agent.updatePosition = false;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / duration);
            transform.position = Vector3.Lerp(start, position, k);
            transform.rotation = Quaternion.Slerp(startRot, rotation, k);
            yield return null;
        }
        if (useAgent && Agent.enabled)
        {
            Agent.updatePosition = true;
            Agent.Warp(transform.position);
        }
        moveRoutine = null;
        done?.Invoke();
    }

    void StopMoveRoutine()
    {
        if (moveRoutine == null) return;
        StopCoroutine(moveRoutine);
        moveRoutine = null;
        if (Agent != null && Agent.enabled) Agent.updatePosition = true;
    }

    /// <summary>Flee for a fixed time; Run state reads RunUntil.</summary>
    public void RunForTime(float seconds)
    {
        RunUntil = Mathf.Max(RunUntil, Time.time + seconds);
    }

    /// <summary>Coroutine form: run away from <paramref name="from"/> for <paramref name="seconds"/>, then idle.</summary>
    public IEnumerator RunForTimeRoutine(Vector3 from, float seconds)
    {
        ThreatPosition = from;
        RunForTime(seconds);
        ChangeState(NPCStateId.Run);
        while (Time.time < RunUntil && CurrentStateId == NPCStateId.Run) yield return null;
        if (CurrentStateId == NPCStateId.Run) ChangeState(NPCStateId.Idle);
    }

    /// <summary>Starts the post-death cleanup (pool return).</summary>
    public void BeginDespawn(float delay)
    {
        if (destroyRoutine != null) StopCoroutine(destroyRoutine);
        destroyRoutine = StartCoroutine(DestroyIenum(delay));
    }

    IEnumerator DestroyIenum(float delay)
    {
        yield return new WaitForSeconds(delay);
        destroyRoutine = null;
        if (NPCManager.Instance != null) NPCManager.Instance.Despawn(this);
        else Destroy(gameObject);
    }

    protected virtual void OnDisable()
    {
        StopMoveRoutine();
        if (destroyRoutine != null) { StopCoroutine(destroyRoutine); destroyRoutine = null; }
        if (SocialPartner != null) { SocialPartner.SocialPartner = null; SocialPartner = null; }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, sightRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position + transform.forward * attackRange * 0.5f, attackRange * 0.5f);
    }
}
