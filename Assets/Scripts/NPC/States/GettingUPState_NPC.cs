using UnityEngine;

/// <summary>Stands back up after a ragdoll / knockdown, then reacts according to role.</summary>
public class GettingUPState_NPC : EnemyState
{
    const float GetUpDuration = 1.6f;

    public GettingUPState_NPC(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        var rb = enemy.Ragdoll;
        if (rb != null) rb.DisableRagdoll();
        else if (enemy.agent != null && !enemy.agent.enabled && UnityEngine.AI.NavMesh.SamplePosition(enemy.transform.position, out var hit, 3f, UnityEngine.AI.NavMesh.AllAreas))
        {
            enemy.agent.enabled = true;
            enemy.agent.Warp(hit.position);
        }
        base.Enter();
        StopAgent();
        animator.SafeSetTrigger(AnimParams.GetUp);
    }

    public override void Update()
    {
        base.Update();
        if (Elapsed < GetUpDuration) return;
        if (enemy.IsDead) { stateMachine.ChangeState(enemy.deathState); return; }
        switch (enemy.nPCRole)
        {
            case NPCRole.RunOnAttack:
            case NPCRole.Innocent:
            case NPCRole.Driver:
                stateMachine.ChangeState(enemy.runState);
                break;
            case NPCRole.GF:
                stateMachine.ChangeState(enemy.enableFollowing ? (EnemyState)enemy.readyToFollowState : enemy.idleState);
                break;
            default:
                enemy.npcHelper.isInAttackMode = true;
                stateMachine.ChangeState(CombatStateForRole());
                break;
        }
    }

    public override void Exit() => base.Exit();
}
