/// <summary>Brief pause after a hit, then the NPC decides how to respond (flee or fight).</summary>
public class PedRecoveryState : NPCState
{
    public float recoverTime = 0.4f;

    public PedRecoveryState(NPCBase owner) : base(owner) { }
    public override NPCStateId Id => NPCStateId.Recovery;

    public override void Enter() => npc.StopMoving();

    public override void Tick()
    {
        if (Elapsed >= recoverTime) npc.ChangeState(npc.OnHitResponse());
    }
}
