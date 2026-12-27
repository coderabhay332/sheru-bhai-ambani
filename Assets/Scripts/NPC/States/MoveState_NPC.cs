using UnityEngine;
using UnityEngine.AI;

/// <summary>Walking: patrols between two points, wanders, or (zombies / gunmen) closes in on the player.</summary>
public class MoveState_NPC : EnemyState
{
    float moveToNewLocationTime;
    Transform cachedTransform;
    int currentTargetIndex;
    float stoppingDistance = 0.6f;
    float repathTime;

    public MoveState_NPC(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        cachedTransform = enemy.transform;
        SetMoveBehavior();
        moveToNewLocationTime = Random.Range(10f, 16f);
        if (enemy.agent != null) enemy.agent.stoppingDistance = stoppingDistance;

        if (IsZombie || enemy.npcHelper.isInAttackMode) return;
        if (enemy.isPatrolling && enemy.patrolWaypoints != null && enemy.patrolWaypoints.Length > 0)
        {
            MoveAgent(enemy.patrolWaypoints[currentTargetIndex % enemy.patrolWaypoints.Length], WalkSpeed);
            return;
        }
        Vector3 dest = RandomPoint(cachedTransform.position, 20f);
        enemy.npcHelper.destination = dest;
        MoveAgent(dest, WalkSpeed);
    }

    public override void Update()
    {
        base.Update();
        if (IsZombie) { ZombieMoveState(); return; }
        if (enemy.npcHelper.isInAttackMode && (enemy.nPCRole == NPCRole.GunFight || enemy.nPCRole == NPCRole.Police || enemy.nPCRole == NPCRole.Military))
        {
            GunFightMoveState();
            return;
        }
        if (enemy.npcHelper.isInAttackMode)
        {
            stateMachine.ChangeState(CombatStateForRole());
            return;
        }
        if (enemy.enableFollowing) { stateMachine.ChangeState(enemy.readyToFollowState); return; }
        if (enemy.isPatrolling) { HandlePatrolling(); return; }
        if (ReachedDestination() || Elapsed > moveToNewLocationTime) stateMachine.ChangeState(enemy.idleState);
    }

    void HandlePatrolling()
    {
        var points = enemy.patrolWaypoints;
        if (points == null || points.Length == 0) { stateMachine.ChangeState(enemy.idleState); return; }
        if (!ReachedDestination(0.3f)) return;
        currentTargetIndex = (currentTargetIndex + 1) % points.Length;
        stateMachine.ChangeState(enemy.idleState);
    }

    void ZombieMoveState()
    {
        if (enemy.player != null && enemy.distanceFromPlayer < 25f)
        {
            if (enemy.distanceFromPlayer < 1.6f) { stateMachine.ChangeState(enemy.attackState); return; }
            if (Time.time >= repathTime)
            {
                repathTime = Time.time + 0.4f;
                MoveAgent(enemy.GetActivePlayerTarget(), WalkSpeed * 1.4f);
            }
            return;
        }
        if (Time.time >= repathTime && ReachedDestination())
        {
            repathTime = Time.time + 1f;
            MoveAgent(RandomPoint(cachedTransform.position, 12f), WalkSpeed);
        }
        if (Elapsed > moveToNewLocationTime) stateMachine.ChangeState(enemy.idleState);
    }

    /// <summary>Gunmen walk to a flanking position around the player, then open fire.</summary>
    void GunFightMoveState()
    {
        if (Time.time >= repathTime)
        {
            repathTime = Time.time + 1.5f;
            Vector3 target = enemy.GetActivePlayerTarget();
            Vector3 side = Quaternion.Euler(0f, Random.Range(-70f, 70f), 0f) * (cachedTransform.position - target);
            side.y = 0f;
            Vector3 dest = target + side.normalized * Random.Range(8f, 14f);
            MoveAgent(dest, RunSpeed * 0.7f);
        }
        if (ReachedDestination(1f) || Elapsed > 4f)
            stateMachine.ChangeState(enemy.nPCRole == NPCRole.Military ? (EnemyState)enemy.rifleShootState : enemy.pistolShootState);
    }

    public override void Exit()
    {
        base.Exit();
        StopAgent();
    }

    void SetMoveBehavior() => SetFloat("MoveBlendIndex", (float)RoleAnimIndex());

    static Vector3 RandomPoint(Vector3 around, float radius)
    {
        for (int i = 0; i < 8; i++)
        {
            Vector3 p = around + Random.insideUnitSphere * radius;
            if (NavMesh.SamplePosition(p, out var hit, 4f, NavMesh.AllAreas)) return hit.position;
        }
        return around;
    }
}
