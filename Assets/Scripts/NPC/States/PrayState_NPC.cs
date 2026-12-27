using UnityEngine;

/// <summary>Kneels and begs (or prays as an ambient activity), then gets up and leaves.</summary>
public class PrayState_NPC : EnemyState
{
    float prayTime;

    public PrayState_NPC(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        StopAgent();
        prayTime = Random.Range(4f, 7f);
    }

    public override void Update()
    {
        base.Update();
        bool threatened = enemy.npcHelper.isHit || enemy.distanceFromPlayer < 6f;
        if (threatened && enemy.player != null) enemy.FaceTarget(enemy.player.position);
        if (Elapsed < prayTime) return;
        stateMachine.ChangeState(threatened ? (EnemyState)enemy.runState : enemy.idleState);
    }

    public override void Exit() => base.Exit();
}
