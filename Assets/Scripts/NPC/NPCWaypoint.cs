using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Node in a pedestrian/traffic path graph. NPCs walk from node to a random linked node.
/// Links are treated as bidirectional unless oneWay is set.
/// </summary>
public class NPCWaypoint : MonoBehaviour
{
    public List<NPCWaypoint> links = new List<NPCWaypoint>();
    [Tooltip("NPCs pick a random point within this radius of the node.")]
    public float radius = 2f;
    public bool oneWay;
    [Tooltip("Vehicle path node (true) or pedestrian (false).")]
    public bool forVehicles;

    static readonly List<NPCWaypoint> all = new List<NPCWaypoint>();
    public static IReadOnlyList<NPCWaypoint> All => all;

    void OnEnable()
    {
        all.Add(this);
        if (oneWay) return;
        foreach (var l in links)
            if (l != null && !l.links.Contains(this)) l.links.Add(this);
    }

    void OnDisable() => all.Remove(this);

    /// <summary>Random linked node, avoiding going straight back to <paramref name="previous"/> when possible.</summary>
    public NPCWaypoint GetNext(NPCWaypoint previous)
    {
        int count = 0;
        foreach (var l in links) if (l != null && l.isActiveAndEnabled && l != previous) count++;
        if (count == 0) return previous != null && previous.isActiveAndEnabled ? previous : null;
        int pick = Random.Range(0, count);
        foreach (var l in links)
        {
            if (l == null || !l.isActiveAndEnabled || l == previous) continue;
            if (pick-- == 0) return l;
        }
        return null;
    }

    public Vector3 GetRandomPointInside()
    {
        Vector2 r = Random.insideUnitCircle * radius;
        return transform.position + new Vector3(r.x, 0f, r.y);
    }

    public static NPCWaypoint FindNearest(Vector3 pos, float maxDistance, bool vehicles = false)
    {
        NPCWaypoint best = null;
        float bestSq = maxDistance * maxDistance;
        foreach (var w in all)
        {
            if (w.forVehicles != vehicles) continue;
            float d = (w.transform.position - pos).sqrMagnitude;
            if (d < bestSq) { bestSq = d; best = w; }
        }
        return best;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = forVehicles ? new Color(1f, 0.5f, 0f) : Color.cyan;
        Gizmos.DrawWireSphere(transform.position, radius);
        foreach (var l in links)
            if (l != null) Gizmos.DrawLine(transform.position, l.transform.position);
    }
}
