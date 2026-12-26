using System;
using UnityEngine;

public enum CrimeType
{
    Gunshot,
    Assault,
    Murder,
    AssaultPolice,
    KillPolice,
    VehicleTheft
}

/// <summary>
/// 0–5 star wanted level. Crimes by the player add "heat"; heat thresholds map to stars.
/// Above 1 star, police units are dispatched toward the player's last known position.
/// The level drops one star after the player has been out of police sight for decayDelay seconds.
/// </summary>
public class WantedSystem : MonoBehaviour
{
    public static WantedSystem Instance { get; private set; }
    public static int Level => Instance != null ? Instance.level : 0;

    public const int MaxStars = 5;

    [Header("Heat")]
    [Tooltip("Heat required for 1..5 stars.")]
    public float[] starThresholds = { 10f, 50f, 150f, 300f, 500f };
    public float heatAssault = 12f;
    public float heatGunshotNearPolice = 15f;
    public float heatMurder = 40f;
    public float heatAssaultPolice = 50f;
    public float heatKillPolice = 120f;
    public float heatVehicleTheft = 12f;
    [Tooltip("Crimes only count when police are within this radius or civilians within witnessRadius.")]
    public float policeAwarenessRadius = 45f;
    public float witnessRadius = 25f;

    [Header("Decay")]
    [Tooltip("Seconds without police line of sight before losing a star.")]
    public float decayDelay = 10f;

    [Header("Dispatch")]
    public int policePerStar = 2;
    public float dispatchInterval = 3f;

    /// <summary>Fired for every crime (anyone can commit one).</summary>
    public static event Action<CrimeType, Vector3, Transform> OnCrimeCommitted;
    /// <summary>Static mirror of OnWantedLevelChanged for objects that may exist before the instance.</summary>
    public static event Action<int> LevelChanged;
    public event Action<int> OnWantedLevelChanged;
    /// <summary>True while police have lost sight (HUD blinks the stars).</summary>
    public event Action<bool> OnSearchingChanged;

    public int CurrentLevel => level;
    public float Heat => heat;
    public bool IsSearching { get; private set; }
    public Vector3 LastKnownPlayerPosition { get; private set; }
    public float SecondsUntilDecay => level > 0 ? Mathf.Max(0f, decayDelay - (Time.time - lastSeenTime)) : 0f;

    int level;
    float heat;
    float lastSeenTime;
    float nextDispatch;
    float nextLosCheck;
    PlayerController player;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void SetPlayer(PlayerController p) => player = p;

    // ---------------- Crime intake ----------------

    /// <summary>Report a crime from anywhere. Only crimes by the player affect the wanted level.</summary>
    public static void ReportCrime(CrimeType crime, Vector3 position, Transform perpetrator)
    {
        OnCrimeCommitted?.Invoke(crime, position, perpetrator);
        if (Instance == null || perpetrator == null) return;
        if (perpetrator.GetComponentInParent<PlayerController>() == null) return;
        Instance.HandlePlayerCrime(crime, position);
    }

    void HandlePlayerCrime(CrimeType crime, Vector3 position)
    {
        bool policeNear = AnyPoliceWithin(position, policeAwarenessRadius);
        bool witnessed = policeNear || AnyCivilianWithin(position, witnessRadius);
        if (!witnessed) return;

        float add = 0f;
        switch (crime)
        {
            case CrimeType.Gunshot: add = policeNear ? heatGunshotNearPolice : 0f; break;
            case CrimeType.Assault: add = heatAssault; break;
            case CrimeType.Murder: add = heatMurder; break;
            case CrimeType.AssaultPolice: add = heatAssaultPolice; break;
            case CrimeType.KillPolice: add = heatKillPolice; break;
            case CrimeType.VehicleTheft: add = policeNear ? heatVehicleTheft * 2f : heatVehicleTheft; break;
        }
        if (add <= 0f) return;
        LastKnownPlayerPosition = position;
        AddHeat(add);
        if (policeNear) MarkSeen(position);
    }

    /// <summary>A civilian phoned it in. Murder calls escalate to at least 2 stars.</summary>
    public void PoliceCalled(CrimeType crime, Vector3 position)
    {
        LastKnownPlayerPosition = position;
        int minLevel = (crime == CrimeType.Murder || crime == CrimeType.KillPolice) ? 2 : 1;
        if (level < minLevel) SetLevel(minLevel);
        else if (level >= 2) nextDispatch = 0f; // send backup immediately
        lastSeenTime = Time.time;
    }

    public void ReportPoliceSighting(Vector3 playerPosition) => MarkSeen(playerPosition);

    void MarkSeen(Vector3 pos)
    {
        LastKnownPlayerPosition = pos;
        lastSeenTime = Time.time;
        SetSearching(false);
    }

    // ---------------- Level control ----------------

    public void IncreaseWanted()
    {
        if (level >= MaxStars) return;
        SetLevel(level + 1);
    }

    public void DecreaseWanted()
    {
        if (level <= 0) return;
        SetLevel(level - 1);
    }

    public void ClearWanted() => SetLevel(0);

    public void SetLevel(int newLevel)
    {
        newLevel = Mathf.Clamp(newLevel, 0, MaxStars);
        heat = newLevel == 0 ? 0f : starThresholds[newLevel - 1];
        if (newLevel > level) lastSeenTime = Time.time;
        ApplyLevel(newLevel);
    }

    void AddHeat(float amount)
    {
        heat = Mathf.Min(heat + amount, starThresholds[MaxStars - 1]);
        int newLevel = 0;
        for (int i = 0; i < starThresholds.Length; i++) if (heat >= starThresholds[i]) newLevel = i + 1;
        if (newLevel > level) lastSeenTime = Time.time;
        ApplyLevel(Mathf.Max(newLevel, level));
    }

    void ApplyLevel(int newLevel)
    {
        if (newLevel == level) return;
        level = newLevel;
        if (level == 0)
        {
            SetSearching(false);
            if (NPCManager.Instance != null) NPCManager.Instance.DespawnAllPolice(true);
        }
        OnWantedLevelChanged?.Invoke(level);
        LevelChanged?.Invoke(level);
    }

    void SetSearching(bool searching)
    {
        if (IsSearching == searching) return;
        IsSearching = searching;
        OnSearchingChanged?.Invoke(searching);
    }

    // ---------------- Update ----------------

    void Update()
    {
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (level == 0 || player == null) return;
        if (player.Health != null && player.Health.IsDead) return;

        if (Time.time >= nextLosCheck)
        {
            nextLosCheck = Time.time + 0.5f;
            if (AnyPoliceSeesPlayer()) MarkSeen(player.transform.position);
            else SetSearching(Time.time - lastSeenTime > 1.5f);
        }

        if (Time.time - lastSeenTime >= decayDelay)
        {
            lastSeenTime = Time.time;
            DecreaseWanted();
            if (level == 0) return;
        }

        if (level > 1 && Time.time >= nextDispatch && NPCManager.Instance != null)
        {
            nextDispatch = Time.time + dispatchInterval;
            int target = Mathf.Min(level * policePerStar, NPCManager.Instance.maxPolice);
            if (NPCManager.Instance.ActivePolice < target)
            {
                var cop = NPCManager.Instance.SpawnPolice(LastKnownPlayerPosition);
                if (cop != null)
                {
                    cop.IsHostileToPlayer = true;
                    cop.Target = player.transform;
                    cop.MoveTo(LastKnownPlayerPosition, cop.runSpeed);
                }
            }
        }
    }

    bool AnyPoliceSeesPlayer()
    {
        var mgr = NPCManager.Instance;
        if (mgr == null) return false;
        Transform pt = player.transform;
        foreach (var n in mgr.ActiveNPCs)
        {
            if (n == null || n.role != NPCRole.Police || n.IsDead || n.IsRagdoll) continue;
            if (n.CanSee(pt)) return true;
        }
        return false;
    }

    static bool AnyPoliceWithin(Vector3 pos, float radius) => AnyRoleWithin(NPCRole.Police, pos, radius);
    static bool AnyCivilianWithin(Vector3 pos, float radius) => AnyRoleWithin(NPCRole.Civilian, pos, radius);

    static bool AnyRoleWithin(NPCRole role, Vector3 pos, float radius)
    {
        var mgr = NPCManager.Instance;
        if (mgr == null) return false;
        float sq = radius * radius;
        foreach (var n in mgr.ActiveNPCs)
            if (n != null && !n.IsDead && n.role == role && (n.transform.position - pos).sqrMagnitude < sq) return true;
        return false;
    }
}
