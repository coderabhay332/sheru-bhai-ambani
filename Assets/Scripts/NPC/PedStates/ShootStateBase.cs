using UnityEngine;

/// <summary>
/// Ranged combat: close in until within preferred range and in line of sight,
/// then stop, face and fire bursts. Shared by pistol and rifle states.
/// </summary>
public abstract class ShootStateBase : NPCState
{
    protected abstract float MinRange { get; }
    protected abstract float MaxRange { get; }
    protected abstract float ShotInterval { get; }
    protected abstract int BurstSize { get; }
    protected abstract float BurstPause { get; }
    protected abstract float Damage { get; }
    protected abstract float Spread { get; }

    float nextShot;
    int shotsInBurst;
    float repathTime;
    float lostSightTime;

    protected ShootStateBase(NPCBase owner) : base(owner) { }

    public override void Enter()
    {
        nextShot = Time.time + Random.Range(0.3f, 0.8f);
        shotsInBurst = 0;
        lostSightTime = 0f;
        npc.Anim.SafeSetBool(AnimParams.Aim, true);
    }

    public override void Tick()
    {
        var t = npc.Target;
        if (!NPCBase.IsTargetAlive(t)) { npc.Target = null; npc.ChangeState(NPCStateId.Idle); return; }

        float dist = Vector3.Distance(npc.transform.position, t.position);
        if (dist > npc.loseTargetRange) { npc.Target = null; npc.ChangeState(NPCStateId.Idle); return; }

        bool sees = npc.CanSee(t);
        lostSightTime = sees ? 0f : lostSightTime + Time.deltaTime;

        if (dist > MaxRange || !sees)
        {
            Chase(t.position);
            return;
        }
        if (dist < MinRange)
        {
            // Back off to keep a firing distance.
            if (Time.time >= repathTime)
            {
                repathTime = Time.time + 0.6f;
                npc.MoveTo(npc.FleePoint(t.position, MinRange), npc.walkSpeed);
            }
        }
        else npc.StopMoving();

        npc.FaceTowards(t.position);
        if (Time.time < nextShot) return;

        npc.FireAt(t, Damage, Spread);
        npc.Anim.SafeSetTrigger(AnimParams.Shoot);
        shotsInBurst++;
        if (shotsInBurst >= BurstSize)
        {
            shotsInBurst = 0;
            nextShot = Time.time + BurstPause;
        }
        else nextShot = Time.time + ShotInterval;
    }

    void Chase(Vector3 pos)
    {
        if (Time.time < repathTime) return;
        repathTime = Time.time + 0.3f;
        npc.MoveTo(pos, npc.runSpeed);
    }

    public override void Exit()
    {
        npc.StopMoving();
        npc.Anim.SafeSetBool(AnimParams.Aim, false);
    }
}
