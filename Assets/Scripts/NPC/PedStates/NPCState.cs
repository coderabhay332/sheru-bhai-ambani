using UnityEngine;

/// <summary>Base class for every NPC state. States are plain objects owned by an NPCBase.</summary>
public abstract class NPCState
{
    protected readonly NPCBase npc;
    protected float enterTime;

    protected NPCState(NPCBase owner) { npc = owner; }

    public abstract NPCStateId Id { get; }

    /// <summary>States that ambient/panic logic may interrupt (idle, wandering, dancing...).</summary>
    public virtual bool IsAmbient => false;

    /// <summary>Seconds since Enter.</summary>
    protected float Elapsed => Time.time - enterTime;

    public void InternalEnter()
    {
        enterTime = Time.time;
        Enter();
    }

    public virtual void Enter() { }
    public virtual void Tick() { }
    public virtual void Exit() { }
}
