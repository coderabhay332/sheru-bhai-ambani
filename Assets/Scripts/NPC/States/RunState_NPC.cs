using UnityEngine;
using UnityEngine.AI;

/// <summary>Flees from the player, optionally zig-zagging, until far enough away.</summary>
public class RunState_NPC : EnemyState
{
    Vector3 target;
    Transform cachedTransform;
    float repathTime;
    int zigSign = 1;

    public RunState_NPC(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        cachedTransform = enemy.transform;
        SetRunBehavior();
        enemy.npcHelper.isZigzag = Random.value < 0.35f;
        PickTarget();
        if (Random.value < 0.6f) enemy.Scream();
    }

    void PickTarget()
    {
        Vector3 from = enemy.player != null ? enemy.player.position : cachedTransform.position - cachedTransform.forward;
        Vector3 away = cachedTransform.position - from;
        away.y = 0f;
        if (away.sqrMagnitude < 0.01f) away = Random.insideUnitSphere;
        away.y = 0f;
        away.Normalize();

        Vector3 desired = enemy.npcHelper.runAtLocation;
        if ((desired - cachedTransform.position).sqrMagnitude < 4f || Vector3.Dot(desired - cachedTransform.position, away) < 0f)
            desired = cachedTransform.position + Quaternion.Euler(0f, Random.Range(-45f, 45f), 0f) * away * 25f;

        if (enemy.npcHelper.isZigzag)
        {
            Vector3 lateral = Vector3.Cross(Vector3.up, away) * enemy.npcHelper.zigZagDirection.x * zigSign;
            zigSign = -zigSign;
            desired = cachedTransform.position + away * 6f * enemy.npcHelper.zigZagDirection.y + lateral;
        }
        target = NavMesh.SamplePosition(desired, out var hit, 6f, NavMesh.AllAreas) ? hit.position : desired;
        enemy.npcHelper.runAtLocation = target;
        MoveAgent(target, RunSpeed);
    }

    public override void Update()
    {
        base.Update();
        DetermineNPCAction();
    }

    void DetermineNPCAction()
    {
        if (enemy.npcHelper.isInAttackMode && enemy.nPCRole != NPCRole.RunOnAttack && enemy.nPCRole != NPCRole.Innocent)
        {
            stateMachine.ChangeState(CombatStateForRole());
            return;
        }
        bool safe = enemy.distanceFromPlayer > 40f;
        if (safe && Elapsed > 4f || Elapsed > 20f)
        {
            enemy.npcHelper.isHit = false;
            // Far away NPCs that ran are recycled so new people can spawn.
            if (enemy.distanceFromPlayer > 70f && enemy.nPCManager != null) { enemy.nPCManager.DeactiveNPC(enemy.gameObject); return; }
            stateMachine.ChangeState(enemy.idleState);
            return;
        }
        if (Time.time >= repathTime && (ReachedDestination(1f) || enemy.npcHelper.isZigzag && ReachedDestination(2f)))
        {
            repathTime = Time.time + 0.3f;
            PickTarget();
        }
    }

    public override void Exit()
    {
        base.Exit();
        StopAgent();
        enemy.npcHelper.isZigzag = false;
    }

    void SetRunBehavior() => SetFloat("RunBlendIndex", (float)RoleAnimIndex());
}
