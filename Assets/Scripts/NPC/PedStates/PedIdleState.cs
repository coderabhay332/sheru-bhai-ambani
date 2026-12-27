using UnityEngine;

/// <summary>Stand still for a few seconds, then pick an ambient activity.</summary>
public class PedIdleState : NPCState
{
    float duration;

    public PedIdleState(NPCBase owner) : base(owner) { }
    public override NPCStateId Id => NPCStateId.Idle;
    public override bool IsAmbient => true;

    public override void Enter()
    {
        npc.StopMoving();
        duration = Random.Range(1.5f, 5f);
    }

    public override void Tick()
    {
        if (npc.Vehicle != null) { npc.ChangeState(NPCStateId.DriverIdle); return; }
        if (npc.Leader != null) { npc.ChangeState(NPCStateId.ReadyToFollow); return; }
        if (npc.Target != null && NPCBase.IsTargetAlive(npc.Target) && npc.CanSee(npc.Target))
        {
            npc.EngageTarget(npc.Target);
            return;
        }
        if (Elapsed >= duration) npc.ChangeState(npc.ChooseAmbientState());
    }
}
