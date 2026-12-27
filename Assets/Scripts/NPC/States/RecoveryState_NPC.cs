using UnityEngine;

/// <summary>Short pause after a hit reaction, then the role decides: fight, flee, beg or follow.</summary>
public class RecoveryState_NPC : EnemyState
{
    float recoveryTimer;

    public RecoveryState_NPC(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        StopAgent();
        recoveryTimer = Random.Range(0.4f, 0.9f);
    }

    public override void Update()
    {
        base.Update();
        if (enemy.player != null) enemy.FaceTarget(enemy.player.position);
        recoveryTimer -= Time.deltaTime;
        if (recoveryTimer > 0f) return;
        enemy.npcHelper.isHit = false;

        switch (enemy.nPCRole)
        {
            case NPCRole.Innocent:
                stateMachine.ChangeState(Random.value < 0.4f ? (EnemyState)enemy.prayState : enemy.runState);
                break;
            case NPCRole.RunOnAttack:
                stateMachine.ChangeState(enemy.runState);
                break;
            case NPCRole.GF:
                stateMachine.ChangeState(enemy.enableFollowing ? (EnemyState)enemy.readyToFollowState : enemy.sorryState);
                break;
            default:
                stateMachine.ChangeState(CombatStateForRole());
                break;
        }
    }

    public override void Exit() => base.Exit();
}
