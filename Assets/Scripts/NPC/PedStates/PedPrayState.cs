/// <summary>Stand and pray for a while.</summary>
public class PedPrayState : AmbientAnimState
{
    public PedPrayState(NPCBase owner) : base(owner) { }
    public override NPCStateId Id => NPCStateId.PrayState;
    protected override int AnimBool => AnimParams.Pray;
    protected override float MinDuration => 6f;
    protected override float MaxDuration => 12f;
}
