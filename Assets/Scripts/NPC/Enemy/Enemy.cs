using Akshat;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// State-machine NPC (street people, gang members, police, army, zombies, the GF).
/// Navigation uses a NavMeshAgent; every behaviour lives in an <see cref="EnemyState"/>.
/// </summary>
[RequireComponent(typeof(NpcHelper))]
public class Enemy : MonoBehaviour, IOnHIt, IOnAttackSword, IAttackerAware
{
    public StateMachine stateMachine;
    public NavMeshAgent agent;
    public Transform player;
    public Animator animator;
    public float turnSpeed = 8f;
    public NPCRole nPCRole;
    public NPCType nPCType;
    public float health = 100f;
    public NPCManager nPCManager;
    public GameObject pistol;
    [HideInInspector] public NpcHelper npcHelper;

    [Header("NPC States")]
    public Idle_NPC idleState;
    public MoveState_NPC moveState;
    public RunState_NPC runState;
    public PrayState_NPC prayState;
    public ReadyToFollowState_NPC readyToFollowState;
    public DeathState_NPC deathState;
    public RecoveryState_NPC recoveryState;
    public HitState_NPC hitState;
    public AttackState_NPC attackState;
    public PistolShootState_NPC pistolShootState;
    public RifleShootState_NPC rifleShootState;
    public SwordAttackState_NPC swordAttackState;
    public SwordRecoveryState_NPC swordRecoveryState;
    public DanceState_NPC danceState;
    public KissState_NPC kissState;
    public SorryState_NPC sorryState;
    public DriverIdle_NPC driverIdleState;
    public DriveThrown_NPC driveThrownState;
    public GettingUPState_NPC gettingUpState;

    float timeToFreeze;
    bool freezeAvaible = true;
    bool callUnfreezeOnce;
    bool isHit;
    public Player playerScript;
    RBImplementation rBImplementation;
    public LayerMask playerLayerMask = ~0;
    public float distanceFromPlayer;
    bool isFrozen;
    public float npcScale = 1f;
    ModList modList;
    public GameObject bulletTracerPrefab;
    public Transform bulletTracerSpawnPoint;

    [Header("Patrol Parameters")]
    public bool isPatrolling;
    public Vector3[] patrolWaypoints;
    public Vector3 p1;
    public Vector3 p2;
    [SerializeField] PetrollingData petrollingData;

    [Header("GF")]
    public bool enableFollowing;
    public bool enableProtection;

    [Space(20)]
    [Header("Sound")]
    public AudioSource audioSource;
    public AudioClip screamSound;
    public AudioClip pistolSound;
    public AudioClip rifleSound;
    public bool isAllowScreamSound = true;

    [Header("Weapons")]
    [Space(20)]
    public GameObject weaponHolderParent;

    GameManager _gameManager;
    float timer;
    bool isCheck;

    float maxHealth;
    Transform lastAttacker;
    NPCRole inspectorRole;
    bool roleCaptured;
    bool authoredFollowing, authoredProtection;
    static readonly int SpeedHash = Animator.StringToHash("Speed");

    GameManager gameManager
    {
        get
        {
            if (_gameManager == null) _gameManager = GameManager.Instance;
            return _gameManager;
        }
    }

    /// <summary>Last transform that damaged this NPC (set through HitUtility).</summary>
    public Transform LastAttacker => lastAttacker;
    public bool IsDead => health <= 0f;
    public bool IsFrozen => isFrozen;
    public bool IsHit => isHit;

    // ---------------- Damage ----------------

    public void OnHit(float damage) => ApplyDamage(damage, false);

    public void OnAttackSword(float damage) => ApplyDamage(damage, true);

    void IOnHIt.OnHit(float damage, Vector3 direction) => ApplyDamage(damage, false);

    public void SetLastAttacker(Transform attacker) => lastAttacker = attacker;

    void ApplyDamage(float damage, bool bySword)
    {
        if (IsDead || !isActiveAndEnabled) return;
        health -= damage;
        isHit = true;
        npcHelper.isHit = true;
        npcHelper.onSwordHit = bySword;
        if (isFrozen) Unfreeze();

        bool byPlayer = lastAttacker != null && (lastAttacker == player || lastAttacker.GetComponentInParent<PlayerController>() != null);
        if (byPlayer && nPCRole != NPCRole.GF)
            WantedSystem.ReportCrime(nPCRole == NPCRole.Police ? CrimeType.AssaultPolice : CrimeType.Assault, transform.position, lastAttacker);

        if (health <= 0f)
        {
            health = 0f;
            if (byPlayer)
                WantedSystem.ReportCrime(nPCRole == NPCRole.Police ? CrimeType.KillPolice : CrimeType.Murder, transform.position, lastAttacker);
            stateMachine.ChangeState(deathState, true);
            return;
        }
        if (nPCRole == NPCRole.Driver && stateMachine.currentState == driverIdleState) return;

        switch (nPCRole)
        {
            case NPCRole.GunFight:
            case NPCRole.Police:
            case NPCRole.Military:
                GunFightHit();
                break;
            case NPCRole.Ninja:
            case NPCRole.ComeAndPunchFight:
            case NPCRole.Zombie:
            case NPCRole.ZombieCrawlers:
                SwordHit();
                break;
            default:
                InnocentHit();
                break;
        }
    }

    // ---------------- Lifecycle ----------------

    void Awake()
    {
        if (agent == null) agent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        npcHelper = GetComponent<NpcHelper>();
        rBImplementation = GetComponent<RBImplementation>();
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (bulletTracerSpawnPoint == null && pistol != null) bulletTracerSpawnPoint = pistol.transform;
        maxHealth = Mathf.Max(1f, health);

        stateMachine = new StateMachine();
        idleState = new Idle_NPC(this, stateMachine, "Idle");
        moveState = new MoveState_NPC(this, stateMachine, "Move");
        runState = new RunState_NPC(this, stateMachine, "Run");
        prayState = new PrayState_NPC(this, stateMachine, "Pray");
        readyToFollowState = new ReadyToFollowState_NPC(this, stateMachine, "Move");
        deathState = new DeathState_NPC(this, stateMachine, "Dead");
        recoveryState = new RecoveryState_NPC(this, stateMachine, "Idle");
        hitState = new HitState_NPC(this, stateMachine, "GotHit");
        attackState = new AttackState_NPC(this, stateMachine, "Attack");
        pistolShootState = new PistolShootState_NPC(this, stateMachine, "PistolShoot");
        rifleShootState = new RifleShootState_NPC(this, stateMachine, "RifleShoot");
        swordAttackState = new SwordAttackState_NPC(this, stateMachine, "SwordAttack");
        swordRecoveryState = new SwordRecoveryState_NPC(this, stateMachine, "SwordRecovery");
        danceState = new DanceState_NPC(this, stateMachine, "Dance");
        kissState = new KissState_NPC(this, stateMachine, "Kiss");
        sorryState = new SorryState_NPC(this, stateMachine, "Sorry");
        driverIdleState = new DriverIdle_NPC(this, stateMachine, "Driving");
        driveThrownState = new DriveThrown_NPC(this, stateMachine, "Thrown");
        gettingUpState = new GettingUPState_NPC(this, stateMachine, "GetUp");
    }

    void OnEnable()
    {
        if (!roleCaptured)
        {
            inspectorRole = nPCRole;
            authoredFollowing = enableFollowing;
            authoredProtection = enableProtection;
            roleCaptured = true;
        }
        NpcHelper.onPlayerSiren += ActivateAttackModeByPolice;
        WantedSystem.LevelChanged += OnWantedLevelChanged;
        OnReset();
        if (petrollingData.enablePetrolling) EnablePetrolling(petrollingData.point1, petrollingData.point2);
        AssignRole();
        EnableNavAgent();
        bool armed = nPCRole == NPCRole.GunFight || nPCRole == NPCRole.Police || nPCRole == NPCRole.Military || nPCRole == NPCRole.Ninja;
        if (weaponHolderParent != null) weaponHolderParent.SetActive(armed);
        if (pistol != null) pistol.SetActive(armed && nPCRole != NPCRole.Ninja);
        stateMachine.Initialize(nPCRole == NPCRole.Driver && transform.parent != null ? (EnemyState)driverIdleState : idleState);
    }

    void Start()
    {
        if (playerScript == null) playerScript = Player.Find();
        if (playerScript != null)
        {
            if (player == null) player = playerScript.transform;
            modList = playerScript.modList;
        }
        if (nPCManager == null) nPCManager = NPCManager.Instance;
        if (!Mathf.Approximately(npcScale, 1f) && npcScale > 0f) transform.localScale = Vector3.one * npcScale;
        if (gameManager != null && gameManager.character == Character.ZOMBIE && nPCRole == NPCRole.Zombie)
            isAllowScreamSound = false; // zombies don't scream at their own kind
    }

    void OnReset()
    {
        health = maxHealth;
        isHit = false;
        isFrozen = false;
        callUnfreezeOnce = false;
        freezeAvaible = true;
        timer = 0f;
        isCheck = false;
        lastAttacker = null;
        enableFollowing = authoredFollowing;
        enableProtection = authoredProtection;
        if (animator != null) { animator.speed = 1f; animator.enabled = true; }
    }

    public void EnablePetrolling(Vector3 p1, Vector3 p2)
    {
        this.p1 = p1;
        this.p2 = p2;
        petrollingData.enablePetrolling = true;
        petrollingData.point1 = p1;
        petrollingData.point2 = p2;
        patrolWaypoints = new[] { p1, p2 };
        isPatrolling = true;
    }

    void Update()
    {
        if (player == null)
        {
            if (playerScript == null) playerScript = Player.Find();
            if (playerScript != null) player = playerScript.transform;
        }
        CalculateDistanceFromPlayer();
        ImplementingFreezeSystem();
        if (isFrozen) return;

        stateMachine.currentState?.Update();

        if (agent != null && agent.enabled && animator != null)
            animator.SafeSetFloat(SpeedHash, agent.velocity.magnitude, 0.1f, Time.deltaTime);

        // Police re-check the wanted level every couple of seconds.
        timer += Time.deltaTime;
        if (timer >= 2f)
        {
            timer = 0f;
            if (nPCRole == NPCRole.Police && WantedSystem.Level > 0 && !isCheck) ActivateAttackModeByPolice();
            if (nPCRole == NPCRole.Police && WantedSystem.Level == 0 && isCheck)
            {
                isCheck = false;
                npcHelper.isPoliceinAttackMode = false;
                npcHelper.isInAttackMode = false;
                if (!IsDead) stateMachine.ChangeState(idleState);
            }
        }
    }

    void OnWantedLevelChanged(int level)
    {
        if (level > 0 && nPCRole == NPCRole.Police && distanceFromPlayer < 80f) ActivateAttackModeByPolice();
    }

    void ActivateAttackModeByPolice()
    {
        if (nPCRole != NPCRole.Police || IsDead || !isActiveAndEnabled) return;
        isCheck = true;
        npcHelper.isPoliceinAttackMode = true;
        npcHelper.isInAttackMode = true;
        if (pistol != null) pistol.SetActive(true);
        if (stateMachine.currentState != pistolShootState && stateMachine.currentState != deathState &&
            stateMachine.currentState != hitState)
            stateMachine.ChangeState(pistolShootState);
    }

    void GunFightHit()
    {
        npcHelper.isInAttackMode = true;
        if (nPCRole == NPCRole.Military) npcHelper.isArmyinAttackMode = true;
        if (nPCRole == NPCRole.Police) npcHelper.isPoliceinAttackMode = true;
        stateMachine.ChangeState(hitState, true);
    }

    void SwordHit()
    {
        npcHelper.isInAttackMode = true;
        if (npcHelper.onSwordHit && nPCRole == NPCRole.Ninja) stateMachine.ChangeState(swordRecoveryState, true);
        else stateMachine.ChangeState(hitState, true);
    }

    void InnocentHit()
    {
        npcHelper.isInAttackMode = false;
        if (player != null) npcHelper.runAtLocation = transform.position + (transform.position - player.position).normalized * 25f;
        stateMachine.ChangeState(hitState, true);
    }

    void OnDisable()
    {
        NpcHelper.onPlayerSiren -= ActivateAttackModeByPolice;
        WantedSystem.LevelChanged -= OnWantedLevelChanged;
        if (stateMachine != null && stateMachine.currentState != null) stateMachine.currentState.Exit();
    }

    // ---------------- Freeze mod ----------------

    /// <summary>Applies the "Freeze NPC" mod toggled on the Player.</summary>
    public void ImplementingFreezeSystem()
    {
        bool wantFreeze = playerScript != null && playerScript.freezeNPC && !IsDead;
        if (wantFreeze)
        {
            timeToFreeze += Time.deltaTime;
            // Short grace period so NPCs freeze mid-motion rather than on the frame the mod flips.
            if (freezeAvaible && timeToFreeze >= 0.1f)
            {
                Freeze();
                freezeAvaible = false;
                callUnfreezeOnce = true;
            }
        }
        else
        {
            timeToFreeze = 0f;
            if (callUnfreezeOnce)
            {
                Unfreeze();
                callUnfreezeOnce = false;
                freezeAvaible = true;
            }
        }
    }

    public void Freeze()
    {
        if (isFrozen) return;
        isFrozen = true;
        if (agent != null && agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
        if (animator != null) animator.speed = 0f;
    }

    public void Unfreeze()
    {
        if (!isFrozen) return;
        isFrozen = false;
        if (agent != null && agent.enabled && agent.isOnNavMesh) agent.isStopped = false;
        if (animator != null) animator.speed = 1f;
    }

    // ---------------- Helpers ----------------

    /// <summary>Where the NPC should look/shoot: the player's vehicle while driving, else the player.</summary>
    public Vector3 GetActivePlayerTarget()
    {
        if (playerScript != null) return playerScript.GetTargetPoint();
        return player != null ? player.position + Vector3.up * 1.2f : transform.position + transform.forward;
    }

    void EnableNavAgent()
    {
        if (agent == null) return;
        if (transform.parent != null && transform.parent.GetComponentInParent<VehicleBase>() != null)
        {
            agent.enabled = false;
            return;
        }
        if (NavMesh.SamplePosition(transform.position, out var hit, 5f, NavMesh.AllAreas))
        {
            agent.enabled = true;
            agent.Warp(hit.position);
            agent.angularSpeed = turnSpeed * 60f;
            agent.autoBraking = true;
        }
        else agent.enabled = false;
    }

    void AssignRole()
    {
        switch (nPCType)
        {
            case NPCType.Police: nPCRole = NPCRole.Police; return;
            case NPCType.GF: nPCRole = NPCRole.GF; return;
            case NPCType.Military: nPCRole = NPCRole.Military; return;
            case NPCType.DriverType: nPCRole = NPCRole.Driver; return;
        }
        // Generic pedestrians keep an explicitly authored special role, otherwise get a random one.
        switch (inspectorRole)
        {
            case NPCRole.Zombie:
            case NPCRole.ZombieCrawlers:
            case NPCRole.Ninja:
            case NPCRole.GF:
            case NPCRole.Military:
            case NPCRole.Police:
            case NPCRole.Driver:
                nPCRole = inspectorRole;
                return;
        }
        if (gameManager != null && gameManager.character == Character.ZOMBIE)
        {
            nPCRole = NPCRole.Innocent;
            return;
        }
        RandomlyAssignRole();
    }

    void RandomlyAssignRole()
    {
        float r = Random.value;
        if (r < 0.40f) nPCRole = NPCRole.RunOnAttack;
        else if (r < 0.60f) nPCRole = NPCRole.Innocent;
        else if (r < 0.78f) nPCRole = NPCRole.ComeAndPunchFight;
        else if (r < 0.90f) nPCRole = NPCRole.GunFight;
        else nPCRole = NPCRole.DrunkMan;
    }

    /// <summary>Turns toward <paramref name="target"/> on the horizontal plane at <see cref="turnSpeed"/>.</summary>
    public Quaternion FaceTarget(Vector3 target)
    {
        Vector3 dir = target - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.0001f) return transform.rotation;
        Quaternion look = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, look, turnSpeed * Time.deltaTime);
        return transform.rotation;
    }

    void CalculateDistanceFromPlayer()
    {
        if (player == null) { distanceFromPlayer = float.MaxValue; return; }
        Vector3 target = playerScript != null && playerScript.playerInsideCar ? GetActivePlayerTarget() : player.position;
        distanceFromPlayer = Vector3.Distance(transform.position, target);
    }

    public float DistanceToPlayer() => distanceFromPlayer;

    public void StartFollowPlayer()
    {
        if (IsDead) return;
        enableFollowing = true;
        npcHelper.comingToPlayer = true;
        stateMachine.ChangeState(readyToFollowState);
    }

    public void GiveMeKISS()
    {
        if (!IsDead) stateMachine.ChangeState(kissState, true);
    }

    public void ShowDance()
    {
        if (IsDead) return;
        npcHelper.isInteracting = true;
        stateMachine.ChangeState(danceState, true);
    }

    public void SaySorry()
    {
        if (!IsDead) stateMachine.ChangeState(sorryState, true);
    }

    public void ProtectMe()
    {
        enableProtection = true;
        StartFollowPlayer();
    }

    /// <summary>Plays the scream clip if allowed (used by hit/run states).</summary>
    public void Scream()
    {
        if (!isAllowScreamSound || screamSound == null) return;
        if (audioSource != null) audioSource.PlayOneShot(screamSound);
        else AudioSource.PlayClipAtPoint(screamSound, transform.position);
    }

    /// <summary>Gives the ragdoll component to the death/thrown states.</summary>
    public RBImplementation Ragdoll => rBImplementation;
}
