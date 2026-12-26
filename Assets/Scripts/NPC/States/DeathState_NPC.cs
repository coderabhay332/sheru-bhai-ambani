using UnityEngine;

/// <summary>Ragdoll and return to the pool after NPCBase.despawnDelay.</summary>
public class DeathState_NPC : NPCState
{
    public DeathState_NPC(NPCBase owner) : base(owner) { }
    public override NPCStateId Id => NPCStateId.Death;

    public override void Enter()
    {
        npc.Target = null;
        npc.Anim.SafeSetBool(AnimParams.Dead, true);
        Vector3 dir = npc.LastHitDirection;
        npc.EnterRagdoll(dir * 3f + Vector3.up * 1.5f);
        npc.BeginDespawn(npc.despawnDelay);
    }
}
