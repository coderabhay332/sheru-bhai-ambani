using UnityEngine;

/// <summary>Follows the player (GF / recruited NPC) and fights anyone who hurts the player when protection is on.</summary>
public class ReadyToFollowState_NPC : EnemyState
{
    float timeToChangeState;
    const float FollowDistance = 2.2f;
    const float RunDistance = 7f;
    const float TeleportDistance = 60f;

    public ReadyToFollowState_NPC(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        timeToChangeState = 0f;
        if (enemy.agent != null) enemy.agent.stoppingDistance = FollowDistance * 0.8f;
    }

    public override void Update()
    {
        base.Update();
        if (!enemy.enableFollowing || enemy.player == null) { stateMachine.ChangeState(enemy.idleState); return; }

        var ps = enemy.playerScript;
        if (enemy.enableProtection && ps != null && ps.Health != null)
        {
            Transform threat = ps.Health.LastAttacker;
            if (threat != null && threat != enemy.transform && threat.gameObject.activeInHierarchy &&
                Vector3.Distance(threat.position, enemy.transform.position) < 25f)
            {
                var hostile = threat.GetComponent<Enemy>();
                if (hostile != null && !hostile.IsDead)
                {
                    enemy.npcHelper.targetToKill = threat.gameObject;
                    enemy.npcHelper.targetSelected = true;
                    stateMachine.ChangeState(enemy.pistol != null ? (EnemyState)enemy.pistolShootState : enemy.attackState);
                    return;
                }
            }
        }

        // Stay put while the player drives.
        if (ps != null && ps.playerInsideCar) { StopAgent(); return; }

        float dist = Vector3.Distance(enemy.transform.position, enemy.player.position);
        if (dist > TeleportDistance)
        {
            Vector3 behind = enemy.player.position - enemy.player.forward * 2f;
            if (enemy.agent != null && enemy.agent.enabled) enemy.agent.Warp(behind);
            else enemy.transform.position = behind;
            return;
        }
        timeToChangeState -= Time.deltaTime;
        if (dist > FollowDistance)
        {
            if (timeToChangeState <= 0f)
            {
                timeToChangeState = 0.3f;
                Vector3 slot = enemy.player.position - enemy.player.forward * FollowDistance + enemy.player.right * 1.1f;
                MoveAgent(slot, dist > RunDistance ? RunSpeed : WalkSpeed * 1.3f);
            }
        }
        else
        {
            StopAgent();
            enemy.FaceTarget(enemy.transform.position + enemy.player.forward);
        }
    }

    public override void Exit()
    {
        base.Exit();
        StopAgent();
        enemy.npcHelper.comingToPlayer = false;
    }
}
