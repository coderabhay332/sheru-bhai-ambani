using UnityEngine;

/// <summary>Knocked down (ragdoll), lie for a moment, stand up, then Recovery.</summary>
public class GettingUPState_NPC : NPCState
{
    public float lieTime = 1.6f;
    public float getUpTime = 1.0f;
    bool standing;

    public GettingUPState_NPC(NPCBase owner) : base(owner) { }
    public override NPCStateId Id => NPCStateId.GettingUp;

    public override void Enter()
    {
        standing = false;
        if (!npc.IsRagdoll) npc.EnterRagdoll(npc.LastHitDirection * 4f + Vector3.up * 2f);
    }

    public override void Tick()
    {
        if (!standing)
        {
            // Wait until the body has settled and the lie time has passed.
            bool settled = npc.Body.isKinematic || npc.Body.linearVelocity.sqrMagnitude < 0.2f;
            if (Elapsed >= lieTime && settled)
            {
                npc.ExitRagdoll();
                npc.Anim.SafeSetTrigger(AnimParams.GetUp);
                standing = true;
                enterTime = Time.time;
            }
            else if (Elapsed > lieTime + 4f)
            {
                npc.ExitRagdoll();
                standing = true;
                enterTime = Time.time;
            }
            return;
        }
        if (Elapsed >= getUpTime) npc.ChangeState(NPCStateId.Recovery);
    }

    public override void Exit()
    {
        if (npc.IsRagdoll && !npc.IsDead) npc.ExitRagdoll();
    }
}
