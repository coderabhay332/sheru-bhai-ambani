using UnityEngine;

/// <summary>Seated in a vehicle. Leaves the state once the vehicle is gone or the NPC was pulled out.</summary>
public class DriverIdle_NPC : EnemyState
{
    public DriverIdle_NPC(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        if (enemy.agent != null && enemy.agent.enabled)
        {
            if (enemy.agent.isOnNavMesh) enemy.agent.ResetPath();
            enemy.agent.enabled = false;
        }
        animator.SafeSetBool(AnimParams.Driving, true);
    }

    public override void Update()
    {
        base.Update();
        var vehicle = enemy.transform.parent != null ? enemy.transform.parent.GetComponentInParent<VehicleBase>() : null;
        if (vehicle == null)
        {
            stateMachine.ChangeState(enemy.driveThrownState);
            return;
        }
        if (vehicle.IsDestroyed || vehicle.IsPlayerDriven)
        {
            enemy.transform.SetParent(null, true);
            enemy.transform.position = vehicle.exitPoint.position + Vector3.up * 0.2f;
            stateMachine.ChangeState(enemy.driveThrownState);
        }
    }

    public override void Exit()
    {
        base.Exit();
        animator.SafeSetBool(AnimParams.Driving, false);
    }
}
