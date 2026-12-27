using UnityEngine;

/// <summary>Pistol gunfight: keeps a firing distance, shoots aimed shots and periodically relocates.</summary>
public class PistolShootState_NPC : EnemyState
{
    float timeToShoot;
    float timeToChangeLocation;

    const float FireInterval = 0.9f;
    const float Damage = 6f;
    const float SpreadAngle = 4f;

    public PistolShootState_NPC(Enemy enemy, StateMachine stateMachine, string animBoolName) : base(enemy, stateMachine, animBoolName) { }

    public override void Enter()
    {
        base.Enter();
        enemy.npcHelper.isInAttackMode = true;
        if (enemy.pistol != null) enemy.pistol.SetActive(true);
        animator.SafeSetBool(AnimParams.Aim, true);
        timeToShoot = Random.Range(0.4f, 1f);
        timeToChangeLocation = Random.Range(4f, 7f);
    }

    public override void Update()
    {
        base.Update();
        EnemyShooting.Tick(enemy, stateMachine, this, ref timeToShoot, ref timeToChangeLocation, 18f, FireInterval, EnemyShoot);
    }

    public override void Exit()
    {
        base.Exit();
        animator.SafeSetBool(AnimParams.Aim, false);
        StopAgent();
    }

    public void EnemyShoot()
    {
        Vector3 origin = EnemyShooting.Muzzle(enemy);
        Vector3 aim = EnemyShooting.AimPoint(enemy);
        Vector3 dir = ApplyBulletSpread((aim - origin).normalized, SpreadAngle);
        EnemyShooting.Fire(enemy, origin, dir, Damage, enemy.pistolSound);
    }

    Vector3 ApplyBulletSpread(Vector3 direction, float spreadAngle) => EnemyShooting.Spread(direction, spreadAngle);
}

/// <summary>Shared hitscan logic for the Enemy gun states.</summary>
public static class EnemyShooting
{
    static readonly RaycastHit[] hits = new RaycastHit[8];

    public static Vector3 Muzzle(Enemy enemy) =>
        enemy.bulletTracerSpawnPoint != null ? enemy.bulletTracerSpawnPoint.position : enemy.transform.position + Vector3.up * 1.4f + enemy.transform.forward * 0.4f;

    /// <summary>The protector's chosen target, otherwise the player (or their vehicle).</summary>
    public static Vector3 AimPoint(Enemy enemy)
    {
        var t = enemy.npcHelper.targetToKill;
        if (t != null && t.activeInHierarchy)
        {
            var other = t.GetComponent<Enemy>();
            if (other == null || !other.IsDead) return t.transform.position + Vector3.up * 1.2f;
        }
        return enemy.GetActivePlayerTarget();
    }

    public static Vector3 Spread(Vector3 direction, float spreadAngle)
    {
        Quaternion q = Quaternion.Euler(Random.Range(-spreadAngle, spreadAngle), Random.Range(-spreadAngle, spreadAngle), 0f);
        return (Quaternion.LookRotation(direction) * q * Vector3.forward).normalized;
    }

    public static void Fire(Enemy enemy, Vector3 origin, Vector3 dir, float damage, AudioClip clip)
    {
        if (clip != null)
        {
            if (enemy.audioSource != null) enemy.audioSource.PlayOneShot(clip);
            else AudioSource.PlayClipAtPoint(clip, origin);
        }
        enemy.animator.SafeSetTrigger(AnimParams.Shoot);

        float range = 80f;
        Vector3 end = origin + dir * range;
        int n = Physics.RaycastNonAlloc(origin, dir, hits, range, ~0, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        Collider bestCol = null;
        for (int i = 0; i < n; i++)
        {
            if (hits[i].collider.transform.IsChildOf(enemy.transform)) continue;
            if (hits[i].distance < best) { best = hits[i].distance; bestCol = hits[i].collider; end = hits[i].point; }
        }
        if (bestCol != null)
        {
            var ps = enemy.playerScript;
            var victimPlayer = bestCol.GetComponentInParent<Akshat.Player>();
            if (victimPlayer != null) victimPlayer.TakeDamage(damage, enemy, false, enemy.transform);
            else
            {
                var vehicle = bestCol.GetComponentInParent<VehicleBase>();
                if (vehicle != null) vehicle.OnHit(damage * 0.5f, dir);
                else HitUtility.TryHit(bestCol, damage, dir, enemy.transform);
            }
            if (ps == null) enemy.playerScript = Akshat.Player.Find();
        }
        SpawnTracer(enemy, origin, dir, Vector3.Distance(origin, end));
        if (enemy.npcHelper.targetToKill == null)
            WantedSystem.ReportCrime(CrimeType.Gunshot, origin, enemy.transform);
    }

    static void SpawnTracer(Enemy enemy, Vector3 origin, Vector3 dir, float distance)
    {
        if (enemy.bulletTracerPrefab == null) return;
        var go = Object.Instantiate(enemy.bulletTracerPrefab, origin, Quaternion.LookRotation(dir));
        var bullet = go.GetComponent<Bullet>();
        if (bullet != null) bullet.Initialize(dir, 120f, 0); // visual only; damage was applied by the raycast
        Object.Destroy(go, Mathf.Clamp(distance / 120f, 0.05f, 1.5f));
    }

    /// <summary>Common gunfight loop: chase into range, face, fire on interval, relocate periodically.</summary>
    public static void Tick(Enemy enemy, StateMachine sm, EnemyState self, ref float timeToShoot, ref float timeToChangeLocation,
        float preferredRange, float fireInterval, System.Action shoot)
    {
        var ps = enemy.playerScript;
        bool protecting = enemy.npcHelper.targetToKill != null && enemy.npcHelper.targetToKill.activeInHierarchy;
        if (protecting)
        {
            var other = enemy.npcHelper.targetToKill.GetComponent<Enemy>();
            if (other != null && other.IsDead) { enemy.npcHelper.targetToKill = null; enemy.npcHelper.targetSelected = false; protecting = false; }
        }
        if (!protecting && (enemy.player == null || ps != null && ps.died || enemy.distanceFromPlayer > 70f))
        {
            enemy.npcHelper.isInAttackMode = false;
            enemy.npcHelper.targetToKill = null;
            sm.ChangeState(enemy.enableFollowing ? (EnemyState)enemy.readyToFollowState : enemy.idleState);
            return;
        }
        if (!protecting && enemy.enableFollowing && enemy.npcHelper.targetToKill == null && enemy.nPCRole == NPCRole.GF)
        {
            sm.ChangeState(enemy.readyToFollowState);
            return;
        }

        Vector3 aim = AimPoint(enemy);
        float dist = Vector3.Distance(enemy.transform.position, aim);
        var agent = enemy.agent;
        bool agentOk = agent != null && agent.enabled && agent.isOnNavMesh;

        if (dist > preferredRange * 1.6f)
        {
            if (agentOk) { agent.isStopped = false; agent.speed = 4.5f; agent.SetDestination(aim); }
        }
        else if (agentOk && !agent.pathPending && agent.remainingDistance <= agent.stoppingDistance + 0.5f)
        {
            agent.isStopped = true;
        }

        enemy.FaceTarget(aim);
        timeToChangeLocation -= Time.deltaTime;
        if (timeToChangeLocation <= 0f && !protecting && (enemy.nPCRole == NPCRole.GunFight || enemy.nPCRole == NPCRole.Military || enemy.nPCRole == NPCRole.Police))
        {
            sm.ChangeState(enemy.moveState); // GunFightMoveState repositions then returns here
            return;
        }

        timeToShoot -= Time.deltaTime;
        if (timeToShoot > 0f) return;
        timeToShoot = fireInterval * Random.Range(0.85f, 1.25f);
        if (dist <= preferredRange * 1.8f && HasLineOfSight(enemy, Muzzle(enemy), aim)) shoot();
    }

    static bool HasLineOfSight(Enemy enemy, Vector3 from, Vector3 to)
    {
        Vector3 d = to - from;
        float len = d.magnitude;
        if (len < 0.01f) return true;
        int n = Physics.RaycastNonAlloc(from, d / len, hits, len, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var t = hits[i].collider.transform;
            if (t.IsChildOf(enemy.transform)) continue;
            if (t.GetComponentInParent<Akshat.Player>() != null || t.GetComponentInParent<VehicleBase>() != null || t.GetComponentInParent<Enemy>() != null) continue;
            if (hits[i].distance < len - 0.6f) return false;
        }
        return true;
    }
}
