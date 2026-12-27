using System;
using UnityEngine;

/// <summary>
/// Shared enter/exit and occupancy logic for every drivable vehicle.
/// Input comes from the player (GameInput) when player-driven, or SetAIInput when NPC-driven.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public abstract class VehicleBase : MonoBehaviour, IOnHIt
{
    [Header("Seating")]
    [Tooltip("Where the player walks to before getting in (outside the driver door).")]
    public Transform enterPoint;
    [Tooltip("Optional intermediate path points walked through before the enter point.")]
    public Transform[] enterExtraPoints;
    [Tooltip("Where the driver sits.")]
    public Transform seatPoint;
    [Tooltip("Where the driver is placed on exit.")]
    public Transform exitPoint;
    [Tooltip("Camera follow target while driving.")]
    public Transform cameraTarget;

    [Header("Health")]
    public float maxHealth = 1000f;
    public float Health { get; protected set; }
    public bool IsDestroyed => Health <= 0f;

    [Header("Impact")]
    [Tooltip("Relative speed (m/s) above which hitting a character damages it.")]
    public float runOverSpeed = 4f;
    public float runOverDamagePerMs = 8f;

    public Rigidbody Body { get; private set; }
    public PlayerController PlayerDriver { get; private set; }
    public NPCBase NPCDriver { get; private set; }
    public bool IsOccupied => PlayerDriver != null || NPCDriver != null;
    public bool IsPlayerDriven => PlayerDriver != null;
    /// <summary>Set while the player walks to the door, so an NPC driver stops and waits.</summary>
    public bool HoldForEntry { get; set; }
    /// <summary>Set by AI controllers (CarAIControl, BikeDriving navigation) that drive without an NPC driver.</summary>
    public bool AIControlled { get; set; }

    /// <summary>Forward speed in km/h (absolute).</summary>
    public float SpeedKmh => Body != null ? Body.linearVelocity.magnitude * 3.6f : 0f;
    /// <summary>Signed forward speed in m/s.</summary>
    public float ForwardSpeed => Body != null ? Vector3.Dot(Body.linearVelocity, transform.forward) : 0f;
    /// <summary>Normalised engine RPM 0..1 for gauges and sound.</summary>
    public abstract float NormalizedRpm { get; }
    public abstract float MaxSpeedKmh { get; }

    public event Action<VehicleBase> OnPlayerEntered;
    public event Action<VehicleBase> OnPlayerExited;
    public static event Action<VehicleBase> OnAnyVehicleDestroyed;

    protected float aiThrottle, aiSteer, aiBrake;
    protected bool aiHandbrake;

    protected virtual void Awake()
    {
        Body = GetComponent<Rigidbody>();
        Health = maxHealth;
        EnsurePoints();
    }

    void EnsurePoints()
    {
        if (seatPoint == null) seatPoint = MakePoint("SeatPoint", new Vector3(-0.35f, 0.6f, 0f));
        if (enterPoint == null) enterPoint = MakePoint("EnterPoint", new Vector3(-1.6f, 0f, 0.2f));
        if (exitPoint == null) exitPoint = MakePoint("ExitPoint", new Vector3(-1.8f, 0.1f, 0f));
        if (cameraTarget == null) cameraTarget = MakePoint("CameraTarget", new Vector3(0f, 1.2f, 0f));
    }

    Transform MakePoint(string n, Vector3 local)
    {
        var t = new GameObject(n).transform;
        t.SetParent(transform, false);
        t.localPosition = local;
        return t;
    }

    // ---------- Occupancy ----------

    public virtual bool CanEnter(PlayerController player) => !IsDestroyed && PlayerDriver == null;

    /// <summary>Called by PlayerController once the enter animation is complete.</summary>
    public virtual void EnterPlayer(PlayerController player)
    {
        if (NPCDriver != null) EjectNPCDriver(player.transform.position);
        PlayerDriver = player;
        HoldForEntry = false;
        Body.isKinematic = false;
        ReleaseBrakesOnEnter();
        OnPlayerEntered?.Invoke(this);
    }

    public virtual void ExitPlayer()
    {
        if (PlayerDriver == null) return;
        PlayerDriver = null;
        aiThrottle = aiSteer = 0f;
        aiBrake = 1f;
        aiHandbrake = true;
        OnPlayerExited?.Invoke(this);
    }

    public void AssignNPCDriver(NPCBase npc)
    {
        NPCDriver = npc;
        aiHandbrake = false;
        aiBrake = 0f;
    }

    public void ClearNPCDriver(NPCBase npc)
    {
        if (NPCDriver != npc) return;
        NPCDriver = null;
        SetAIInput(0f, 0f, 1f, true);
    }

    /// <summary>Carjacking: throws the NPC driver out of the driver door.</summary>
    public void EjectNPCDriver(Vector3 fromPosition)
    {
        var npc = NPCDriver;
        if (npc == null) return;
        NPCDriver = null;
        Vector3 dir = (exitPoint.position - transform.position);
        dir.y = 0f;
        npc.ThrowFromVehicle(this, dir.normalized);
    }

    public void SetAIInput(float throttle, float steer, float brake, bool handbrake)
    {
        aiThrottle = Mathf.Clamp(throttle, -1f, 1f);
        aiSteer = Mathf.Clamp(steer, -1f, 1f);
        aiBrake = Mathf.Clamp01(brake);
        aiHandbrake = handbrake;
    }

    protected virtual void ReleaseBrakesOnEnter() { }

    /// <summary>Reads driver input into normalised values. throttle is -1 (reverse) .. 1.</summary>
    protected void ReadDriverInput(out float throttle, out float steer, out float brake, out bool handbrake, out bool nitro)
    {
        if (PlayerDriver != null)
        {
            float fwd = GameInput.ThrottleValue;
            float back = GameInput.BrakeValue;
            float speed = ForwardSpeed;
            // Brake-to-reverse: holding "back" brakes while moving forward, reverses when nearly stopped.
            if (back > 0.05f && speed < 1f) { throttle = -back; brake = 0f; }
            else { throttle = fwd; brake = back; }
            steer = GameInput.SteerValue;
            handbrake = GameInput.Held(GameInput.HandBrake);
            nitro = GameInput.Held(GameInput.Nitro);
        }
        else
        {
            throttle = aiThrottle;
            steer = aiSteer;
            brake = aiBrake;
            handbrake = aiHandbrake || (NPCDriver == null && !AIControlled);
            nitro = false;
        }
    }

    // ---------- Damage ----------

    public virtual void OnHit(float damage, Vector3 direction)
    {
        if (IsDestroyed) return;
        Health -= damage;
        if (Health <= 0f)
        {
            Health = 0f;
            OnDestroyed();
        }
    }

    protected virtual void OnDestroyed()
    {
        OnAnyVehicleDestroyed?.Invoke(this);
        if (PlayerDriver != null)
        {
            var p = PlayerDriver;
            p.ForceExitVehicle();
            p.Health?.TakeDamage(60f, Vector3.up);
        }
        if (NPCDriver != null) EjectNPCDriver(transform.position);
        Body.AddForce(Vector3.up * Body.mass * 6f, ForceMode.Impulse);
        Body.AddTorque(UnityEngine.Random.insideUnitSphere * Body.mass * 2f, ForceMode.Impulse);
        foreach (var r in GetComponentsInChildren<Renderer>())
            if (r.material.HasProperty("_Color")) r.material.color = Color.Lerp(r.material.color, Color.black, 0.8f);
    }

    public void Repair()
    {
        Health = maxHealth;
    }

    protected virtual void OnCollisionEnter(Collision collision)
    {
        float relSpeed = collision.relativeVelocity.magnitude;
        if (relSpeed > 12f) OnHit((relSpeed - 12f) * 5f, -collision.relativeVelocity);

        if (relSpeed < runOverSpeed) return;
        var victim = collision.collider.GetComponentInParent<IOnHIt>();
        if (victim == null || ReferenceEquals(victim, this)) return;
        if (victim is VehicleBase) return;
        float dmg = (relSpeed - runOverSpeed) * runOverDamagePerMs + 10f;
        Vector3 dir = Body.linearVelocity.sqrMagnitude > 0.1f ? Body.linearVelocity.normalized : transform.forward;
        if (IsPlayerDriven && victim is IAttackerAware aware) aware.SetLastAttacker(PlayerDriver.transform);
        victim.OnHit(dmg, dir + Vector3.up * 0.4f);
    }

    /// <summary>Rights the vehicle if it is upside down and almost stopped.</summary>
    public void ResetIfFlipped()
    {
        if (Vector3.Dot(transform.up, Vector3.up) > 0.3f) return;
        if (Body.linearVelocity.magnitude > 2f) return;
        transform.position += Vector3.up * 1.5f;
        transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        Body.linearVelocity = Vector3.zero;
        Body.angularVelocity = Vector3.zero;
    }
}
