using UnityEngine;

/// <summary>Dance in place. Without an animation the NPC sways and spins slowly.</summary>
public class DanceState_NPC : AmbientAnimState
{
    public DanceState_NPC(NPCBase owner) : base(owner) { }
    public override NPCStateId Id => NPCStateId.DanceState;
    protected override int AnimBool => AnimParams.Dance;

    public override void Tick()
    {
        if (npc.Anim == null || !npc.Anim.HasParam(AnimParams.Dance))
            npc.transform.Rotate(0f, Mathf.Sin(Elapsed * 4f) * 120f * Time.deltaTime, 0f);
        base.Tick();
    }
}
