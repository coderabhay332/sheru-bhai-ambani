using Akshat;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Per-NPC blackboard used by the Enemy states (hit flags, attack mode, destinations) plus
/// vehicle-impact detection through a trigger collider.
/// </summary>
public class NpcHelper : MonoBehaviour
{
    public delegate void OnPlayerSiren();

    public bool isHit;
    public Vector3 runAtLocation;
    public Player player;
    Enemy enemy;
    public Vector3 destination;
    public bool isInteracting;
    public bool isAllowedToChangeState = true;
    public bool comingToPlayer;
    public bool onSwordHit;
    public bool isInAttackMode;
    public bool isZigzag;
    public Vector3 customDirection;
    public Vector2 zigZagDirection = new Vector2(3f, 1.2f);
    public bool activateSwordAttack;
    public bool alreadyDie;
    public bool shouldCountAsKill = true;
    public GameObject targetToKill;
    public bool targetSelected;
    public bool isArmyinAttackMode;
    public bool isPoliceinAttackMode;

    /// <summary>Raised when the player's police siren is used; police NPCs switch to attack mode.</summary>
    public static OnPlayerSiren onPlayerSiren;
    public static bool isSirenAllowed = true;

    [Tooltip("Vehicle speed (m/s) above which hitting this NPC sends it flying.")]
    public float vehicleImpactSpeed = 6f;

    /// <summary>Broadcasts the siren to every police NPC.</summary>
    public void PlaySiren()
    {
        if (!isSirenAllowed) return;
        onPlayerSiren?.Invoke();
    }

    void OnEnable()
    {
        enemy = GetComponent<Enemy>();
        isHit = false;
        isInteracting = false;
        isAllowedToChangeState = true;
        comingToPlayer = false;
        onSwordHit = false;
        isInAttackMode = false;
        isZigzag = false;
        activateSwordAttack = false;
        alreadyDie = false;
        targetToKill = null;
        targetSelected = false;
        isArmyinAttackMode = false;
        isPoliceinAttackMode = false;
        destination = transform.position;
        runAtLocation = transform.position;
    }

    void Start()
    {
        if (player == null) player = Player.Find();
    }

    /// <summary>A point <paramref name="distance"/> metres ahead, snapped to the NavMesh.</summary>
    public Vector3 GetFrontLocation(float distance)
    {
        Vector3 p = transform.position + transform.forward * distance;
        return NavMesh.SamplePosition(p, out var hit, Mathf.Max(2f, distance * 0.5f), NavMesh.AllAreas) ? hit.position : p;
    }

    public void SetDestinationOfNPC(Vector3 dest)
    {
        destination = dest;
        if (enemy == null) enemy = GetComponent<Enemy>();
        var agent = enemy != null ? enemy.agent : GetComponent<NavMeshAgent>();
        if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;
        if (NavMesh.SamplePosition(dest, out var hit, 4f, NavMesh.AllAreas)) dest = hit.position;
        agent.isStopped = false;
        agent.SetDestination(dest);
    }

    void OnTriggerEnter(Collider other)
    {
        if (enemy == null || alreadyDie) return;
        var rb = other.attachedRigidbody;
        if (rb == null || rb.isKinematic) return;
        var vehicle = rb.GetComponent<VehicleBase>();
        if (vehicle == null) return;
        float speed = rb.linearVelocity.magnitude;
        if (speed < vehicleImpactSpeed) return;

        if (vehicle.IsPlayerDriven)
        {
            WantedSystem.ReportCrime(enemy.nPCRole == NPCRole.Police ? CrimeType.AssaultPolice : CrimeType.Assault,
                transform.position, vehicle.PlayerDriver.transform);
        }
        var rbImpl = GetComponent<RBImplementation>();
        if (rbImpl != null) rbImpl.FlyAway(rb.linearVelocity + Vector3.up * speed * 0.3f);
        enemy.OnHit(speed * 4f);
    }
}
