using UnityEngine;

/// <summary>
/// Base class for every Enemy state. Entering a state raises the animator bool named
/// <see cref="animBoolName"/>; exiting lowers it. Parameters missing from the controller are skipped.
/// </summary>
public class EnemyState
{
    protected Enemy enemy;
    protected StateMachine stateMachine;
    protected string animBoolName;
    protected Animator animator;

    readonly int animBoolHash;
    /// <summary>Time.time when this state was last entered.</summary>
    protected float startTime;

    public EnemyState(Enemy enemy, StateMachine stateMachine, string animBoolName)
    {
        this.enemy = enemy;
        this.stateMachine = stateMachine;
        this.animBoolName = animBoolName;
        animator = enemy != null ? enemy.animator : null;
        animBoolHash = string.IsNullOrEmpty(animBoolName) ? 0 : Animator.StringToHash(animBoolName);
    }

    public virtual void Enter()
    {
        animator = enemy.animator;
        startTime = Time.time;
        if (animBoolHash != 0) animator.SafeSetBool(animBoolHash, true);
    }

    public virtual void Update() { }

    public virtual void Exit()
    {
        if (animBoolHash != 0) animator.SafeSetBool(animBoolHash, false);
    }

    public void SetFloat(string name, float value)
    {
        if (animator == null || string.IsNullOrEmpty(name)) return;
        animator.SafeSetFloat(Animator.StringToHash(name), value);
    }

    protected float Elapsed => Time.time - startTime;

    protected bool AgentReady => enemy.agent != null && enemy.agent.enabled && enemy.agent.isOnNavMesh;

    protected void StopAgent()
    {
        if (!AgentReady) return;
        enemy.agent.isStopped = true;
        enemy.agent.ResetPath();
    }

    protected void MoveAgent(Vector3 destination, float speed)
    {
        if (!AgentReady) return;
        enemy.agent.speed = speed;
        enemy.agent.isStopped = false;
        enemy.agent.SetDestination(destination);
    }

    protected bool ReachedDestination(float tolerance = 0.5f)
    {
        if (!AgentReady) return true;
        if (enemy.agent.pathPending) return false;
        return enemy.agent.remainingDistance <= enemy.agent.stoppingDistance + tolerance;
    }

    /// <summary>Animator blend index for the NPC's role.</summary>
    protected AnimRoleIndex RoleAnimIndex()
    {
        switch (enemy.nPCRole)
        {
            case NPCRole.DrunkMan: return AnimRoleIndex.Drunk;
            case NPCRole.Zombie: return AnimRoleIndex.Zombie;
            case NPCRole.ZombieCrawlers: return AnimRoleIndex.ZombieCrawlers;
            case NPCRole.Ninja: return AnimRoleIndex.NinjaProtector;
            case NPCRole.Military:
                return enemy.npcHelper != null && enemy.npcHelper.isArmyinAttackMode ? AnimRoleIndex.MilitaryAttack : AnimRoleIndex.Military;
            default: return AnimRoleIndex.Normal;
        }
    }

    /// <summary>The state the NPC should use to fight the player, based on its role.</summary>
    protected EnemyState CombatStateForRole()
    {
        switch (enemy.nPCRole)
        {
            case NPCRole.GunFight:
            case NPCRole.Police:
                return enemy.pistolShootState;
            case NPCRole.Military:
                return enemy.rifleShootState;
            case NPCRole.Ninja:
                return enemy.swordAttackState;
            case NPCRole.ComeAndPunchFight:
            case NPCRole.Zombie:
            case NPCRole.ZombieCrawlers:
            case NPCRole.DrunkMan:
                return enemy.attackState;
            case NPCRole.GF:
                return enemy.readyToFollowState;
            default:
                return enemy.runState;
        }
    }

    protected bool IsZombie => enemy.nPCRole == NPCRole.Zombie || enemy.nPCRole == NPCRole.ZombieCrawlers;

    /// <summary>Walk speed scaled for the role's gait.</summary>
    protected float WalkSpeed
    {
        get
        {
            switch (enemy.nPCRole)
            {
                case NPCRole.DrunkMan: return 0.9f;
                case NPCRole.Zombie: return 0.8f;
                case NPCRole.ZombieCrawlers: return 0.45f;
                case NPCRole.Military:
                case NPCRole.Police: return 1.8f;
                default: return 1.5f;
            }
        }
    }

    protected float RunSpeed
    {
        get
        {
            switch (enemy.nPCRole)
            {
                case NPCRole.DrunkMan: return 3f;
                case NPCRole.Zombie: return 2.6f;
                case NPCRole.ZombieCrawlers: return 1.2f;
                case NPCRole.Ninja: return 6f;
                default: return 5f;
            }
        }
    }
}
