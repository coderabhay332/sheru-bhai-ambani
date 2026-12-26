/// <summary>Bumped by the player: face them, apologise, carry on.</summary>
public class SorryState_NPC : NPCState
{
    public float duration = 1.6f;

    public SorryState_NPC(NPCBase owner) : base(owner) { }
    public override NPCStateId Id => NPCStateId.SorryState;
    public override bool IsAmbient => true;

    public override void Enter()
    {
        npc.StopMoving();
        npc.Anim.SafeSetTrigger(AnimParams.Sorry);
    }

    public override void Tick()
    {
        if (npc.Target != null) npc.FaceTowards(npc.Target.position);
        if (Elapsed >= duration)
        {
            npc.Target = null;
            npc.ChangeState(NPCStateId.Idle);
        }
    }
}
