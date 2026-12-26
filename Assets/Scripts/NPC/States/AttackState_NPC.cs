using UnityEngine;

/// <summary>Chase the target and punch when in range.</summary>
public class AttackState_NPC : NPCState
{
    float repathTime;

    public AttackState_NPC(NPCBase owner) : base(owner) { }
    public override NPCStateId Id => NPCStateId.Attack;

    public override void Tick()
    {
        var t = npc.Target;
        if (!NPCBase.IsTargetAlive(t)) { npc.Target = null; npc.ChangeState(NPCStateId.Idle); return; }

        Vector3 to = t.position - npc.transform.position;
        float dist = to.magnitude;
        if (dist > npc.loseTargetRange) { npc.Target = null; npc.ChangeState(NPCStateId.Idle); return; }

        if (dist > npc.attackRange)
        {
            if (Time.time >= repathTime)
            {
                repathTime = Time.time + 0.25f;
                npc.MoveTo(t.position, npc.runSpeed);
            }
            return;
        }

        npc.StopMoving();
        npc.FaceTowards(t.position);
        if (npc.AttackReady && Vector3.Angle(npc.transform.forward, new Vector3(to.x, 0f, to.z)) < 30f)
        {
            npc.ConsumeAttack(npc.attackCooldown);
            npc.Anim.SafeSetTrigger(AnimParams.Attack);
            npc.DoMeleeHit(npc.meleeDamage, 0.3f, npc.attackRange * 0.7f, 0.8f);
        }
    }

    public override void Exit() => npc.StopMoving();
}
