using UnityEngine;

/// <summary>Rifle gunfight (army): longer range, short automatic bursts.</summary>
public class RifleShootState_NPC : EnemyState
{
    float timeToShoot;
    float timeToChangeLocation;
    int burstLeft;

    const float Damage = 4f;
    const float SpreadAngle = 6f;

    public RifleShootState_NPC(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        enemy.npcHelper.isInAttackMode = true;
        enemy.npcHelper.isArmyinAttackMode = true;
        if (enemy.pistol != null) enemy.pistol.SetActive(true);
        animator.SafeSetBool(AnimParams.Aim, true);
        timeToShoot = Random.Range(0.3f, 0.8f);
        timeToChangeLocation = Random.Range(5f, 8f);
        burstLeft = 0;
    }

    public override void Update()
    {
        base.Update();
        float interval = burstLeft > 0 ? 0.12f : 1.4f;
        EnemyShooting.Tick(enemy, stateMachine, this, ref timeToShoot, ref timeToChangeLocation, 28f, interval, EnemyShoot);
    }

    public override void Exit()
    {
        base.Exit();
        animator.SafeSetBool(AnimParams.Aim, false);
        StopAgent();
    }

    public void EnemyShoot()
    {
        if (burstLeft <= 0) burstLeft = Random.Range(3, 6);
        burstLeft--;
        Vector3 origin = EnemyShooting.Muzzle(enemy);
        Vector3 dir = ApplyBulletSpread((EnemyShooting.AimPoint(enemy) - origin).normalized, SpreadAngle);
        EnemyShooting.Fire(enemy, origin, dir, Damage, enemy.rifleSound);
    }

    Vector3 ApplyBulletSpread(Vector3 direction, float spreadAngle) => EnemyShooting.Spread(direction, spreadAngle);
}
