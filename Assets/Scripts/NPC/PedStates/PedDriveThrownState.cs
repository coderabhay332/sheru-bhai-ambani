using UnityEngine;

/// <summary>Pulled out of a vehicle by the player: tumble out of the door, then get up.</summary>
public class PedDriveThrownState : NPCState
{
    public float throwForce = 4f;
    public float tumbleTime = 1.2f;

    public PedDriveThrownState(NPCBase owner) : base(owner) { }
    public override NPCStateId Id => NPCStateId.DriveThrown;

    public override void Enter()
    {
        npc.Anim.SafeSetTrigger(AnimParams.Thrown);
        Vector3 dir = npc.LastHitDirection.sqrMagnitude > 0.01f ? npc.LastHitDirection : -npc.transform.right;
        npc.EnterRagdoll(dir.normalized * throwForce + Vector3.up * 2f);
        // Victims remember the carjacker.
        var player = Object.FindAnyObjectByType<PlayerController>();
        if (player != null) { npc.SetLastAttacker(player.transform); npc.ThreatPosition = player.transform.position; }
    }

    public override void Tick()
    {
        if (Elapsed >= tumbleTime) npc.ChangeState(NPCStateId.GettingUp);
    }
}
