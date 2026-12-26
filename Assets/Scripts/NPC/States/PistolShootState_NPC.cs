/// <summary>Pistol combat: medium range, slow aimed shots.</summary>
public class PistolShootState_NPC : ShootStateBase
{
    public PistolShootState_NPC(NPCBase owner) : base(owner) { }
    public override NPCStateId Id => NPCStateId.PistolShoot;

    protected override float MinRange => 5f;
    protected override float MaxRange => 20f;
    protected override float ShotInterval => 0.55f;
    protected override int BurstSize => 3;
    protected override float BurstPause => 1.6f;
    protected override float Damage => 8f;
    protected override float Spread => 3f;
}
