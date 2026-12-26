using UnityEngine;

/// <summary>Charge the target and land a heavy sword swing, then SwordRecovery.</summary>
public class SwordAttackState_NPC : NPCState
{
    public float swingRange = 1.9f;
    public float swingDamage = 25f;
    float repathTime;
    bool swung;

    public SwordAttackState_NPC(NPCBase owner) : base(owner) { }
    public override NPCStateId Id => NPCStateId.SwordAttack;

    public override void Enter() => swung = false;

    public override void Tick()
    {
        var t = npc.Target;
        if (!NPCBase.IsTargetAlive(t)) { npc.Target = null; npc.ChangeState(NPCStateId.Idle); return; }

        if (swung)
        {
            if (Elapsed > 0.6f) npc.ChangeState(NPCStateId.SwordRecovery);
            return;
        }

        float dist = Vector3.Distance(npc.transform.position, t.position);
        if (dist > npc.loseTargetRange) { npc.Target = null; npc.ChangeState(NPCStateId.Idle); return; }

        if (dist > swingRange)
        {
            if (Time.time >= repathTime)
            {
                repathTime = Time.time + 0.25f;
                npc.MoveTo(t.position, npc.runSpeed * 1.05f);
            }
            return;
        }

        npc.StopMoving();
        npc.FaceTowards(t.position);
        if (!npc.AttackReady) return;

        npc.ConsumeAttack(npc.attackCooldown);
        npc.Anim.SafeSetTrigger(AnimParams.Sword);
        float dmg = npc.weapon != null ? npc.weapon.damage : swingDamage;
        npc.DoMeleeHit(dmg, 0.35f, 1.3f, 1.0f);
        swung = true;
        enterTime = Time.time;
    }

    public override void Exit() => npc.StopMoving();
}
