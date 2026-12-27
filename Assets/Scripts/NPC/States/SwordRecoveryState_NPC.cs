using UnityEngine;

/// <summary>Staggered by a sword hit: brief block/recoil, then back to the sword attack.</summary>
public class SwordRecoveryState_NPC : EnemyState
{
    float recoveryTimer;

    public SwordRecoveryState_NPC(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        StopAgent();
        recoveryTimer = Random.Range(0.8f, 1.3f);
        animator.SafeSetTrigger(AnimParams.Hit);
        // Step back from the attacker.
        if (enemy.player != null && enemy.agent != null && enemy.agent.enabled && enemy.agent.isOnNavMesh)
        {
            Vector3 back = enemy.transform.position + (enemy.transform.position - enemy.player.position).normalized * 1.5f;
            enemy.agent.isStopped = false;
            enemy.agent.speed = 2f;
            enemy.agent.SetDestination(back);
        }
    }

    public override void Update()
    {
        base.Update();
        if (enemy.player != null) enemy.FaceTarget(enemy.player.position);
        recoveryTimer -= Time.deltaTime;
        if (recoveryTimer > 0f) return;
        enemy.npcHelper.onSwordHit = false;
        stateMachine.ChangeState(enemy.swordAttackState);
    }

    public override void Exit()
    {
        base.Exit();
        StopAgent();
    }
}
