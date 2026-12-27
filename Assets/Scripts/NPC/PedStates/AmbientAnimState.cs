using UnityEngine;

/// <summary>Shared logic for stand-in-place ambient loops (dance, pray, kiss).</summary>
public abstract class AmbientAnimState : NPCState
{
    protected float duration;
    protected abstract int AnimBool { get; }
    protected virtual float MinDuration => 4f;
    protected virtual float MaxDuration => 9f;

    protected AmbientAnimState(NPCBase owner) : base(owner) { }
    public override bool IsAmbient => true;

    public override void Enter()
    {
        npc.StopMoving();
        duration = Random.Range(MinDuration, MaxDuration);
        npc.Anim.SafeSetBool(AnimBool, true);
    }

    public override void Tick()
    {
        if (Elapsed >= duration) npc.ChangeState(NPCStateId.Idle);
    }

    public override void Exit() => npc.Anim.SafeSetBool(AnimBool, false);
}
