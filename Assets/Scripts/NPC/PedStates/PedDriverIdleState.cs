using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// NPC sitting in a vehicle. Drives along NavMesh paths between random destinations
/// (or waypoints), slows for obstacles and stops when the way is blocked.
/// </summary>
public class PedDriverIdleState : NPCState
{
    public float cruiseSpeedKmh = 40f;
    public float lookAhead = 8f;
    public float cornerReach = 4f;

    readonly NavMeshPath path = new NavMeshPath();
    int corner;
    float repathTime;
    float stuckTime;
    float reverseUntil;

    public PedDriverIdleState(NPCBase owner) : base(owner) { }
    public override NPCStateId Id => NPCStateId.DriverIdle;

    public override void Enter()
    {
        corner = 0;
        stuckTime = 0f;
        Repath();
    }

    void Repath()
    {
        var v = npc.Vehicle;
        repathTime = Time.time + 20f;
        corner = 0;
        if (v == null) return;
        Vector3 from = v.transform.position;
        Vector3 dest = npc.GetNextWanderPoint();
        if ((dest - from).sqrMagnitude < 400f) dest = NPCBase.RandomNavPoint(from + v.transform.forward * 60f, 50f);
        if (NavMesh.SamplePosition(from, out var hit, 6f, NavMesh.AllAreas))
            NavMesh.CalculatePath(hit.position, dest, NavMesh.AllAreas, path);
        else path.ClearCorners();
        corner = path.corners.Length > 1 ? 1 : 0;
    }

    public override void Tick()
    {
        var v = npc.Vehicle;
        if (v == null) { npc.ChangeState(NPCStateId.Idle); return; }
        if (v.IsDestroyed) { v.EjectNPCDriver(v.transform.position); return; }
        if (v.IsPlayerDriven) return;
        if (v.HoldForEntry) { v.SetAIInput(0f, 0f, 1f, true); return; }

        var corners = path.corners;
        if (corners.Length == 0 || corner >= corners.Length || Time.time > repathTime)
        {
            Repath();
            v.SetAIInput(0f, 0f, 1f, false);
            return;
        }

        Vector3 pos = v.transform.position;
        Vector3 targetPoint = corners[corner];
        Vector3 to = targetPoint - pos; to.y = 0f;
        if (to.magnitude < cornerReach)
        {
            corner++;
            if (corner >= corners.Length) Repath();
            return;
        }

        Vector3 local = v.transform.InverseTransformDirection(to.normalized);
        float steer = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg / 35f, -1f, 1f);

        // Obstacle check: slow or stop for anything ahead.
        float speed = v.SpeedKmh;
        float throttle = speed < cruiseSpeedKmh * (1f - Mathf.Abs(steer) * 0.5f) ? 0.6f : 0f;
        float brake = 0f;
        Vector3 origin = pos + Vector3.up * 0.8f + v.transform.forward * 2.2f;
        if (Physics.SphereCast(origin, 0.8f, v.transform.forward, out var hit, lookAhead + speed * 0.15f, ~0, QueryTriggerInteraction.Ignore)
            && !hit.collider.transform.IsChildOf(v.transform))
        {
            bool isCharacter = hit.collider.GetComponentInParent<NPCBase>() != null || hit.collider.GetComponentInParent<PlayerController>() != null;
            float k = hit.distance / (lookAhead + speed * 0.15f);
            throttle *= k;
            brake = isCharacter || k < 0.4f ? 1f - k : 0f;
        }

        // Stuck: back up for a moment.
        if (throttle > 0.1f && speed < 1f) stuckTime += Time.deltaTime; else stuckTime = 0f;
        if (stuckTime > 3f) { reverseUntil = Time.time + 1.5f; stuckTime = 0f; }
        if (Time.time < reverseUntil) { v.SetAIInput(-0.6f, -steer, 0f, false); return; }

        v.SetAIInput(throttle, steer, brake, false);
    }

    public override void Exit()
    {
        var v = npc.Vehicle;
        if (v != null && !v.IsPlayerDriven) v.SetAIInput(0f, 0f, 1f, true);
    }
}
