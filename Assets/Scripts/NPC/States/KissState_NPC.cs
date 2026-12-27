using UnityEngine;

/// <summary>GF walks up to the player, faces them and plays the kiss animation.</summary>
public class KissState_NPC : EnemyState
{
    float kissTime;
    bool kissing;

    public KissState_NPC(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        // The animator bool is raised only once the NPC is in front of the player.
        animator = enemy.animator;
        startTime = Time.time;
        kissing = false;
        kissTime = 3f;
        enemy.npcHelper.isInteracting = true;
    }

    public override void Update()
    {
        if (enemy.player == null) { stateMachine.ChangeState(enemy.idleState); return; }
        if (!kissing)
        {
            if (enemy.distanceFromPlayer > 1.1f && Elapsed < 8f)
            {
                MoveAgent(enemy.player.position + enemy.player.forward * 0.8f, WalkSpeed * 1.4f);
                return;
            }
            StopAgent();
            kissing = true;
            base.Enter();
        }
        enemy.FaceTarget(enemy.player.position);
        kissTime -= Time.deltaTime;
        if (kissTime <= 0f)
            stateMachine.ChangeState(enemy.enableFollowing ? (EnemyState)enemy.readyToFollowState : enemy.idleState);
    }

    public override void Exit()
    {
        if (kissing) base.Exit();
        kissing = false;
        enemy.npcHelper.isInteracting = false;
        StopAgent();
    }
}
