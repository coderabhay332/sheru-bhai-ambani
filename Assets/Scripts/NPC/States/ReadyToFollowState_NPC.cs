using UnityEngine;

/// <summary>
/// Recruited gang member: follow the leader, and fight whoever attacks the leader
/// (or whatever the leader is attacking).
/// </summary>
public class ReadyToFollowState_NPC : NPCState
{
    public float followDistance = 2.5f;
    public float catchUpDistance = 7f;
    public float teleportDistance = 60f;
    float repathTime;

    public ReadyToFollowState_NPC(NPCBase owner) : base(owner) { }
    public override NPCStateId Id => NPCStateId.ReadyToFollow;

    public override void Tick()
    {
        var leader = npc.Leader;
        if (leader == null || !NPCBase.IsTargetAlive(leader)) { npc.StopFollowing(); return; }

        // Defend the leader.
        var lh = leader.GetComponent<PlayerHealth>();
        Transform threat = lh != null ? lh.LastAttacker : null;
        if (threat != null && threat != npc.transform && NPCBase.IsTargetAlive(threat) &&
            Vector3.Distance(threat.position, npc.transform.position) < npc.sightRange)
        {
            npc.Target = threat;
            npc.ChangeState(npc.CombatStateFor(npc.weaponType));
            return;
        }

        float dist = Vector3.Distance(npc.transform.position, leader.position);
        if (dist > teleportDistance)
        {
            npc.Warp(leader.position - leader.forward * 2f);
            return;
        }
        if (dist > followDistance)
        {
            if (Time.time >= repathTime)
            {
                repathTime = Time.time + 0.3f;
                Vector3 slot = leader.position - leader.forward * followDistance + leader.right * 1.2f;
                npc.MoveTo(slot, dist > catchUpDistance ? npc.runSpeed : npc.walkSpeed * 1.3f);
            }
        }
        else
        {
            npc.StopMoving();
            npc.FaceTowards(npc.transform.position + leader.forward);
        }
    }

    public override void Exit() => npc.StopMoving();
}
