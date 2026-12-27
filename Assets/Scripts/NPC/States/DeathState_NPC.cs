using UnityEngine;

/// <summary>Dies: ragdoll (or death animation), stops navigation and returns to the pool after a delay.</summary>
public class DeathState_NPC : EnemyState
{
    float deactivateTime;

    public DeathState_NPC(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        SetDeathBehavior();
        deactivateTime = 8f;
        var helper = enemy.npcHelper;
        helper.alreadyDie = true;
        helper.isInAttackMode = false;
        if (enemy.agent != null && enemy.agent.enabled)
        {
            if (enemy.agent.isOnNavMesh) enemy.agent.ResetPath();
            enemy.agent.enabled = false;
        }
        if (enemy.pistol != null) enemy.pistol.SetActive(false);
        if (enemy.transform.parent != null && enemy.transform.parent.GetComponentInParent<VehicleBase>() != null)
            enemy.transform.SetParent(null, true);

        var rb = enemy.Ragdoll;
        if (rb != null && !rb.IsKnockedDown)
        {
            Vector3? from = enemy.LastAttacker != null ? enemy.LastAttacker.position : (Vector3?)null;
            rb.EnableRagdoll(from, 6f);
        }
        if (enemy.isAllowScreamSound) enemy.Scream();
    }

    public override void Update()
    {
        base.Update();
        deactivateTime -= Time.deltaTime;
        if (deactivateTime > 0f) return;
        deactivateTime = float.MaxValue;
        if (enemy.nPCManager != null) enemy.nPCManager.DeactiveNPC(enemy.gameObject);
        else enemy.gameObject.SetActive(false);
    }

    public override void Exit() => base.Exit();

    void SetDeathBehavior() => SetDeathBehaviorByRole(RoleAnimIndex());

    void SetDeathBehaviorByRole(AnimRoleIndex animRoleIndex)
    {
        float index = animRoleIndex == AnimRoleIndex.Normal ? Random.Range(0, 3) : (float)animRoleIndex;
        SetFloat("DeadBlendIndex", index);
    }
}
