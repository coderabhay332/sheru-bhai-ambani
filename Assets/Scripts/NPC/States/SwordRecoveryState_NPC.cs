using UnityEngine;

/// <summary>After a sword swing: step back, circle briefly, then attack again.</summary>
public class SwordRecoveryState_NPC : NPCState
{
    public float recoverTime = 0.9f;
    float side;

    public SwordRecoveryState_NPC(NPCBase owner) : base(owner) { }
    public override NPCStateId Id => NPCStateId.SwordRecovery;

    public override void Enter()
    {
        side = Random.value < 0.5f ? -1f : 1f;
        var t = npc.Target;
        if (t == null) return;
        Vector3 away = npc.transform.position - t.position;
        away.y = 0f;
        Vector3 strafe = Vector3.Cross(Vector3.up, away.normalized) * side;
        npc.MoveTo(npc.transform.position + away.normalized * 1.5f + strafe * 1.5f, npc.walkSpeed);
    }

    public override void Tick()
    {
        var t = npc.Target;
        if (!NPCBase.IsTargetAlive(t)) { npc.Target = null; npc.ChangeState(NPCStateId.Idle); return; }
        npc.FaceTowards(t.position);
        if (Elapsed >= recoverTime) npc.ChangeState(NPCStateId.SwordAttack);
    }

    public override void Exit() => npc.StopMoving();
}
