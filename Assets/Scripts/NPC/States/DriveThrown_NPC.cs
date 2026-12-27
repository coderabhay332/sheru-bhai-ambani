using UnityEngine;

/// <summary>Thrown out of a vehicle (carjacked or crash): knocked down, then gets up and flees.</summary>
public class DriveThrown_NPC : EnemyState
{
    float timer;

    public DriveThrown_NPC(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        timer = 2.2f;
        if (enemy.transform.parent != null) enemy.transform.SetParent(null, true);
        enemy.transform.rotation = Quaternion.Euler(0f, enemy.transform.eulerAngles.y, 0f);
        var rb = enemy.Ragdoll;
        if (rb != null)
        {
            Vector3 from = enemy.player != null ? enemy.player.position : enemy.transform.position + enemy.transform.right;
            rb.EnableRagdoll(from, 8f);
        }
        enemy.npcHelper.runAtLocation = enemy.player != null
            ? enemy.transform.position + (enemy.transform.position - enemy.player.position).normalized * 25f
            : enemy.transform.position + enemy.transform.forward * 25f;
        if (enemy.nPCRole == NPCRole.Driver) enemy.nPCRole = NPCRole.RunOnAttack;
    }

    public override void Update()
    {
        base.Update();
        var rb = enemy.Ragdoll;
        if (rb != null && rb.IsKnockedDown) return; // RBImplementation moves us to GettingUp
        timer -= Time.deltaTime;
        if (timer <= 0f) stateMachine.ChangeState(enemy.gettingUpState);
    }

    public override void Exit() => base.Exit();
}
