using UnityEngine;

/// <summary>Flinch animation with a delayed scream, then recovery.</summary>
public class HitState_NPC : EnemyState
{
    float timeToChangeState;
    float screamDelayTime;
    bool screamed;

    public HitState_NPC(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        StopAgent();
        timeToChangeState = 0.65f;
        screamDelayTime = 0.15f;
        screamed = false;
        SetFloat("HitReactionIndex", Random.Range(0, 4));
        animator.SafeSetTrigger(AnimParams.Hit);
    }

    public override void Update()
    {
        base.Update();
        if (!screamed && Elapsed >= screamDelayTime)
        {
            screamed = true;
            if (enemy.nPCRole == NPCRole.Innocent || enemy.nPCRole == NPCRole.RunOnAttack || enemy.nPCRole == NPCRole.GF)
                enemy.Scream();
        }
        if (Elapsed >= timeToChangeState) stateMachine.ChangeState(enemy.recoveryState);
    }

    public override void Exit()
    {
        base.Exit();
        enemy.npcHelper.isHit = false;
    }
}
