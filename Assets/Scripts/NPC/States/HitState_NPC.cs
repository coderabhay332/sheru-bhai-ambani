using UnityEngine;

/// <summary>Short stagger with knockback, then Recovery.</summary>
public class HitState_NPC : NPCState
{
    public float staggerTime = 0.5f;

    public HitState_NPC(NPCBase owner) : base(owner) { }
    public override NPCStateId Id => NPCStateId.Hit;

    public override void Enter()
    {
        npc.StopMoving();
        npc.Anim.SafeSetTrigger(AnimParams.Hit);
        Vector3 push = npc.LastHitDirection;
        push.y = 0f;
        if (push.sqrMagnitude > 0.001f && npc.AgentReady)
        {
            Vector3 dest = npc.transform.position + push.normalized * 0.6f;
            Quaternion face = Quaternion.LookRotation(-push.normalized);
            npc.SmoothMoveToFinalPosition(dest, face, 0.2f);
        }
    }

    public override void Tick()
    {
        if (Elapsed >= staggerTime) npc.ChangeState(NPCStateId.Recovery);
    }
}
