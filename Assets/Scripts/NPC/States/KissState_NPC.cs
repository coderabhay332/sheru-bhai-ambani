using UnityEngine;

/// <summary>Two civilians walk up to each other, face each other and kiss.</summary>
public class KissState_NPC : AmbientAnimState
{
    const float meetDistance = 0.7f;
    bool met;

    public KissState_NPC(NPCBase owner) : base(owner) { }
    public override NPCStateId Id => NPCStateId.KissState;
    protected override int AnimBool => AnimParams.Kiss;
    protected override float MinDuration => 4f;
    protected override float MaxDuration => 6f;

    public override void Enter()
    {
        met = false;
        duration = Random.Range(MinDuration, MaxDuration);
        if (npc.SocialPartner == null) { npc.ChangeState(NPCStateId.Idle); return; }
    }

    public override void Tick()
    {
        var partner = npc.SocialPartner;
        if (partner == null || partner.IsDead || partner.CurrentStateId != NPCStateId.KissState)
        {
            npc.ChangeState(NPCStateId.Idle);
            return;
        }

        Vector3 to = partner.transform.position - npc.transform.position;
        to.y = 0f;
        if (!met)
        {
            if (to.magnitude > meetDistance + 0.1f)
            {
                // Each partner walks halfway.
                npc.MoveTo(npc.transform.position + to * 0.5f - to.normalized * (meetDistance * 0.5f), npc.walkSpeed);
                if (Elapsed > 6f) npc.ChangeState(NPCStateId.Idle);
                return;
            }
            met = true;
            npc.StopMoving();
            npc.Anim.SafeSetBool(AnimBool, true);
            enterTime = Time.time;
        }
        npc.FaceTowards(partner.transform.position);
        if (Elapsed >= duration) npc.ChangeState(NPCStateId.Idle);
    }

    public override void Exit()
    {
        base.Exit();
        npc.StopMoving();
        var partner = npc.SocialPartner;
        npc.SocialPartner = null;
        if (partner != null && partner.SocialPartner == npc) partner.SocialPartner = null;
    }
}
