/// <summary>Rifle combat: longer range, fast bursts, less accurate.</summary>
public class PedRifleShootState : ShootStateBase
{
    public PedRifleShootState(NPCBase owner) : base(owner) { }
    public override NPCStateId Id => NPCStateId.RifleShoot;

    protected override float MinRange => 8f;
    protected override float MaxRange => 32f;
    protected override float ShotInterval => 0.12f;
    protected override int BurstSize => 6;
    protected override float BurstPause => 1.4f;
    protected override float Damage => 6f;
    protected override float Spread => 4.5f;
}
