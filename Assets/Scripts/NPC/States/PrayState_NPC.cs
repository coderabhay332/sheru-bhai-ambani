/// <summary>Stand and pray for a while.</summary>
public class PrayState_NPC : AmbientAnimState
{
    public PrayState_NPC(NPCBase owner) : base(owner) { }
    public override NPCStateId Id => NPCStateId.PrayState;
    protected override int AnimBool => AnimParams.Pray;
    protected override float MinDuration => 6f;
    protected override float MaxDuration => 12f;
}
