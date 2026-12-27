using UnityEngine;

/// <summary>Dances on the spot (ambient or when asked by the player), then idles.</summary>
public class DanceState_NPC : EnemyState
{
    float danceTimer;

    public DanceState_NPC(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        StopAgent();
        danceTimer = Random.Range(6f, 10f);
        SetFloat("DanceIndex", Random.Range(0, 4));
    }

    public override void Update()
    {
        base.Update();
        if (enemy.npcHelper.isHit || enemy.npcHelper.isInAttackMode) { stateMachine.ChangeState(enemy.recoveryState); return; }
        if (enemy.npcHelper.isInteracting && enemy.player != null) enemy.FaceTarget(enemy.player.position);
        danceTimer -= Time.deltaTime;
        if (danceTimer <= 0f)
            stateMachine.ChangeState(enemy.enableFollowing ? (EnemyState)enemy.readyToFollowState : enemy.idleState);
    }

    public override void Exit()
    {
        base.Exit();
        enemy.npcHelper.isInteracting = false;
    }
}
