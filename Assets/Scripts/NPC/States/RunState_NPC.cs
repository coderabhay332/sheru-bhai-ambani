using UnityEngine;

/// <summary>Flee from NPCBase.ThreatPosition until NPCBase.RunUntil.</summary>
public class RunState_NPC : NPCState
{
    float repathTime;

    public RunState_NPC(NPCBase owner) : base(owner) { }
    public override NPCStateId Id => NPCStateId.Run;

    public override void Enter()
    {
        if (npc.RunUntil < Time.time) npc.RunForTime(6f);
        Repath();
    }

    void Repath()
    {
        repathTime = Time.time + 2.5f;
        npc.MoveTo(npc.FleePoint(npc.ThreatPosition, 18f), npc.runSpeed);
    }

    public override void Tick()
    {
        if (!npc.AgentReady) { if (Time.time > npc.RunUntil) npc.ChangeState(NPCStateId.Idle); return; }
        if (Time.time >= npc.RunUntil)
        {
            npc.ChangeState(NPCStateId.Idle);
            return;
        }
        if (npc.LastAttacker != null) npc.ThreatPosition = npc.LastAttacker.position;
        if (npc.ReachedDestination(1f) || Time.time >= repathTime) Repath();
    }

    public override void Exit() => npc.StopMoving();
}
