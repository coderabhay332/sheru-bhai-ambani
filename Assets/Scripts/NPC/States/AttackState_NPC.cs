using UnityEngine;

/// <summary>Runs at the player and punches (fighters, drunks, zombies).</summary>
public class AttackState_NPC : EnemyState
{
    float attackTimer;
    bool performedAttack;
    float swingStart;
    float repathTime;

    const float Reach = 1.6f;
    const float Cooldown = 1.2f;
    const float HitDelay = 0.35f;

    public AttackState_NPC(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        enemy.npcHelper.isInAttackMode = true;
        attackTimer = 0.2f;
        performedAttack = true;
        SetFloat("AttackBlendIndex", (float)RoleAnimIndex());
    }

    public override void Update()
    {
        base.Update();
        var ps = enemy.playerScript;
        if (enemy.player == null || (ps != null && ps.died)) { Disengage(); return; }
        if (enemy.distanceFromPlayer > 35f) { Disengage(); return; }

        Vector3 target = enemy.GetActivePlayerTarget();
        bool inVehicle = ps != null && ps.playerInsideCar;
        float reach = inVehicle ? Reach + 1.2f : Reach;

        if (enemy.distanceFromPlayer > reach)
        {
            if (Time.time >= repathTime)
            {
                repathTime = Time.time + 0.25f;
                MoveAgent(target, IsZombie ? WalkSpeed * 1.4f : RunSpeed);
            }
            return;
        }

        StopAgent();
        enemy.FaceTarget(target);
        attackTimer -= Time.deltaTime;
        if (attackTimer <= 0f)
        {
            attackTimer = Cooldown + Random.Range(0f, 0.4f);
            performedAttack = false;
            swingStart = Time.time;
            animator.SafeSetTrigger(AnimParams.Punch);
        }
        if (!performedAttack && Time.time - swingStart >= HitDelay)
        {
            performedAttack = true;
            if (enemy.distanceFromPlayer <= reach + 0.3f && ps != null)
            {
                if (inVehicle && ps.Controller != null && ps.Controller.CurrentVehicle != null)
                    ps.Controller.CurrentVehicle.OnHit(5f, ps.Controller.CurrentVehicle.transform.position - enemy.transform.position);
                else
                    ps.TakeDamage(IsZombie ? 12f : 8f, enemy, false, enemy.transform, true);
            }
        }
    }

    void Disengage()
    {
        enemy.npcHelper.isInAttackMode = false;
        stateMachine.ChangeState(enemy.idleState);
    }

    public override void Exit()
    {
        base.Exit();
        StopAgent();
    }
}
