using UnityEngine;

/// <summary>Apologises to the player (after bumping into them or being shouted at).</summary>
public class SorryState_NPC : EnemyState
{
    float praytimer;

    public SorryState_NPC(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        StopAgent();
        praytimer = 2.5f;
    }

    public override void Update()
    {
        base.Update();
        if (enemy.player != null) enemy.FaceTarget(enemy.player.position);
        praytimer -= Time.deltaTime;
        if (praytimer > 0f) return;
        stateMachine.ChangeState(enemy.enableFollowing ? (EnemyState)enemy.readyToFollowState : enemy.idleState);
    }

    public override void Exit() => base.Exit();
}
