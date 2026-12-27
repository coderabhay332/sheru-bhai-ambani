using UnityEngine;

/// <summary>Ninja sword attack: dash in, slash with a wind-up, back off briefly.</summary>
public class SwordAttackState_NPC : EnemyState
{
    float attackTime;
    float slashAt = -1f;
    float repathTime;

    const float Reach = 2f;
    const float Damage = 18f;

    public SwordAttackState_NPC(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        enemy.npcHelper.isInAttackMode = true;
        enemy.npcHelper.activateSwordAttack = true;
        attackTime = 0.3f;
        slashAt = -1f;
    }

    public override void Update()
    {
        base.Update();
        var ps = enemy.playerScript;
        if (enemy.player == null || ps != null && ps.died || enemy.distanceFromPlayer > 40f)
        {
            enemy.npcHelper.isInAttackMode = false;
            stateMachine.ChangeState(enemy.idleState);
            return;
        }
        Vector3 target = enemy.GetActivePlayerTarget();
        if (enemy.distanceFromPlayer > Reach)
        {
            if (Time.time >= repathTime) { repathTime = Time.time + 0.2f; MoveAgent(target, RunSpeed); }
            return;
        }
        StopAgent();
        enemy.FaceTarget(target);
        attackTime -= Time.deltaTime;
        if (attackTime <= 0f && slashAt < 0f)
        {
            animator.SafeSetTrigger(AnimParams.Sword);
            slashAt = Time.time + 0.4f;
        }
        if (slashAt > 0f && Time.time >= slashAt)
        {
            slashAt = -1f;
            attackTime = Random.Range(1.1f, 1.8f);
            if (ps != null && enemy.distanceFromPlayer <= Reach + 0.4f)
            {
                if (ps.playerInsideCar && ps.Controller != null && ps.Controller.CurrentVehicle != null)
                    ps.Controller.CurrentVehicle.OnHit(Damage, ps.Controller.CurrentVehicle.transform.position - enemy.transform.position);
                else ps.TakeDamage(Damage, enemy, false, enemy.transform);
            }
        }
    }

    public override void Exit()
    {
        base.Exit();
        enemy.npcHelper.activateSwordAttack = false;
        StopAgent();
    }
}
