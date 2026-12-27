using UnityEngine;

/// <summary>Standing idle. Picks the next activity by role: chase (zombies), follow (GF), patrol or wander.</summary>
public class Idle_NPC : EnemyState
{
    float idleDuration;

    public Idle_NPC(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        StopAgent();
        SetIdleBehavior();
        idleDuration = enemy.isPatrolling ? Random.Range(1f, 2.5f) : Random.Range(2f, 6f);
    }

    public override void Update()
    {
        base.Update();
        if (IsZombie) ZombieIdleState();
        else InGeneralIdleState();
    }

    void ZombieIdleState()
    {
        if (enemy.player != null && enemy.distanceFromPlayer < 25f)
        {
            stateMachine.ChangeState(enemy.attackState);
            return;
        }
        if (Elapsed >= idleDuration) stateMachine.ChangeState(enemy.moveState);
    }

    void InGeneralIdleState()
    {
        var helper = enemy.npcHelper;
        if (enemy.nPCRole == NPCRole.Driver && enemy.transform.parent != null)
        {
            stateMachine.ChangeState(enemy.driverIdleState);
            return;
        }
        if (enemy.enableFollowing)
        {
            stateMachine.ChangeState(enemy.readyToFollowState);
            return;
        }
        if (helper.isInAttackMode && enemy.distanceFromPlayer < 60f)
        {
            stateMachine.ChangeState(CombatStateForRole());
            return;
        }
        if (Elapsed < idleDuration) return;
        if (!enemy.isPatrolling && enemy.nPCRole != NPCRole.Police && enemy.nPCRole != NPCRole.Military)
        {
            float r = Random.value;
            if (r < 0.05f) { stateMachine.ChangeState(enemy.danceState); return; }
            if (r < 0.08f) { stateMachine.ChangeState(enemy.prayState); return; }
        }
        stateMachine.ChangeState(enemy.moveState);
    }

    public override void Exit() => base.Exit();

    void SetIdleBehavior() => SetIdleBehaviorByRole(RoleAnimIndex());

    void SetIdleBehaviorByRole(AnimRoleIndex animRoleIndex) => SetFloat("IdleBlendIndex", (float)animRoleIndex);
}
