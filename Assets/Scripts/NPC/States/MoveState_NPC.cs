using UnityEngine;

/// <summary>Walk to the next waypoint (or a random NavMesh point) and go idle on arrival.</summary>
public class MoveState_NPC : NPCState
{
    float stuckTimer;
    float timeout;

    public MoveState_NPC(NPCBase owner) : base(owner) { }
    public override NPCStateId Id => NPCStateId.Move;
    public override bool IsAmbient => true;

    public override void Enter()
    {
        stuckTimer = 0f;
        timeout = 30f;
        if (!npc.AgentReady) { npc.ChangeState(NPCStateId.Idle); return; }
        npc.MoveTo(npc.GetNextWanderPoint(), npc.walkSpeed);
    }

    public override void Tick()
    {
        if (!npc.AgentReady) { npc.ChangeState(NPCStateId.Idle); return; }
        if (npc.ReachedDestination() || Elapsed > timeout)
        {
            npc.ChangeState(NPCStateId.Idle);
            return;
        }
        if (npc.Agent.velocity.sqrMagnitude < 0.05f && !npc.Agent.pathPending) stuckTimer += Time.deltaTime;
        else stuckTimer = 0f;
        if (stuckTimer > 3f) npc.ChangeState(NPCStateId.Idle);
    }

    public override void Exit() => npc.StopMoving();
}
