using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// WheelCollider-based car physics: engine/gearbox, braking, handbrake drift, speed-sensitive
/// steering, ground-material grip, extra lateral tire force, downforce, nitro, skidmarks and
/// tire smoke. Enter/exit is handled by VehicleBase.
/// </summary>
public class CarController : VehicleBase
{
    [Serializable]
    public struct Wheel
    {
        public WheelCollider wheelCollider;
        public Transform wheelTransform;
        public Transform caliperTransform;
        public bool steer;
        public bool drive;
        public bool brake;
        public bool handbrake;
        [Tooltip("Lateral grip force multiplier applied on top of WheelCollider friction.")]
        public float sidewaysForceFactor;
        [Tooltip("Speed (km/h) above which the extra lateral force fades out.")]
        public float sidewaysForceFactor_SpeedLimit;
    }

    [Serializable]
    public class WheelData
    {
        public Vector3 origin;
        public bool grounded;
        public WheelHit hit;
        public float forceDistance;
        public float steerAngle;
        public float tiltAngle;
        public float suspensionCompression;
        public float downforce;
        public Vector3 velocity;
        public Vector2 localVelocity;
        public Vector2 localRigForce;
        public Vector2 tireSlip;
        public Vector2 tireForce;
        public Vector2 dragForce;
        public Vector2 rawTireForce;
        public bool isBraking;
        public float finalInput;

        // Runtime bookkeeping (not part of the physics model)
        [NonSerialized] public GroundMaterial ground;
        [NonSerialized] public bool hasMark;
        [NonSerialized] public Vector3 markLeft, markRight, lastMarkPos;
        [NonSerialized] public ParticleSystem smoke;
        [NonSerialized] public float spinAngle;
    }

    [Serializable]
    public class GroundMaterial
    {
        public PhysicsMaterial physicMaterial;
        [Range(0.1f, 2f)] public float grip = 1f;
        [Range(0f, 5f)] public float drag = 0.1f;
        public SurfaceType surfaceType = SurfaceType.Asphalt;
        public bool tireMarks = true;
    }

    [Serializable]
    public class NitroSettings
    {
        public bool enabled = true;
        public bool infiniteCharges;
        public int maxCharges = 3;
        public float duration = 3f;
        [Tooltip("Extra top speed (km/h) while nitro is active.")]
        public float speedForwardIncrement = 40f;
        [Tooltip("Extra lateral grip multiplier while boosting.")]
        public float sidewaysForceSpeedUpIncrement = 0.3f;
        [Tooltip("Extra WheelCollider friction stiffness while boosting.")]
        public float tireFrictionBalanceIncrement = 0.2f;
    }

    [Serializable]
    public class SkidmarkSettings
    {
        public bool enabled = true;
        public Material material;
        public TireMarkMode mode = TireMarkMode.Fading;
        public int maxMarks = 1024;
        public float minDistance = 0.25f;
        public float groundOffset = 0.02f;
    }

    [Serializable]
    public class TireEffectsSettings
    {
        public float tireWidth = 0.25f;
        public float minSlip = 0.35f;
        public float maxSlip = 1.2f;
        public float intensity = 1f;
        public float updateInterval = 0.05f;
    }

    public enum CenterOfMassMode { Transform = 0, Parametric = 1 }

    [Header("Wheels")]
    public Wheel[] wheels = new Wheel[0];

    [Header("Center of Mass")]
    [Tooltip("Transform: use the centerOfMass transform. Parametric: derive it from the wheel layout.")]
    public CenterOfMassMode centerOfMassMode = CenterOfMassMode.Transform;
    public Transform centerOfMass;
    [Tooltip("Parametric mode: 0 = on the rear axle, 1 = on the front axle.")]
    [Range(0.1f, 0.9f)] public float centerOfMassPosition = 0.5f;
    [Tooltip("Parametric mode: height offset in wheel radii relative to the wheel centres (negative = lower).")]
    [Range(-1f, 1f)] public float centerOfMassHeightOffset = -0.25f;

    [Header("Engine")]
    public float maxMotorTorque = 1600f;
    public float maxReverseTorque = 900f;
    public float maxSpeed = 160f;
    public float maxReverseSpeed = 35f;
    public int gearCount = 5;
    public float idleRpm = 900f;
    public float maxRpm = 6800f;

    [Header("Brakes")]
    public float brakeTorque = 3500f;
    public float handbrakeTorque = 6000f;
    [Tooltip("Rear sideways friction multiplier while the handbrake is held (drift).")]
    [Range(0.1f, 1f)] public float handbrakeGripFactor = 0.35f;
    public float rollingResistanceTorque = 40f;

    [Header("Steering")]
    public float maxSteerAngle = 35f;
    public float highSpeedSteerAngle = 10f;
    public float steerSpeed = 3.5f;

    [Header("Aero")]
    public float downforceCoefficient = 3f;
    public float airDrag = 0.3f;

    [Header("Grip")]
    public float baseForwardStiffness = 1.5f;
    public float baseSidewaysStiffness = 1.8f;
    public GroundMaterial defaultGround = new GroundMaterial();
    public List<GroundMaterial> groundMaterials = new List<GroundMaterial>();

    [Header("Systems")]
    public NitroSettings nitro = new NitroSettings();
    public SkidmarkSettings skidmarks = new SkidmarkSettings();
    public TireEffectsSettings tireEffects = new TireEffectsSettings();
    public bool createTireSmoke = true;

    [Header("Audio")]
    public AudioSource engineAudio;
    public AudioSource skidAudio;
    public AudioSource nitroAudio;

    public WheelData[] wheelData { get; private set; }
    public int CurrentGear { get; private set; } = 1;
    public float Rpm { get; private set; }
    public bool IsNitroActive { get; private set; }
    public int NitroCharges { get; private set; }
    public float NitroRemaining01 => IsNitroActive ? Mathf.Clamp01(nitroTimer / Mathf.Max(0.01f, nitro.duration)) : 0f;
    public override float NormalizedRpm => Mathf.InverseLerp(idleRpm, maxRpm, Rpm);
    public override float MaxSpeedKmh => maxSpeed;

    public event Action<CarController> OnNitroStarted;
    public event Action<CarController> OnNitroEnded;

    float currentSteer;
    float nitroTimer;
    bool nitroWasHeld;
    float effectsTimer;
    TireMarksRenderer marks;
    readonly Dictionary<PhysicsMaterial, GroundMaterial> groundLookup = new Dictionary<PhysicsMaterial, GroundMaterial>();

    protected override void Awake()
    {
        base.Awake();
        ApplyCenterOfMass();
        Body.interpolation = RigidbodyInterpolation.Interpolate;
        Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        NitroCharges = nitro.maxCharges;
        foreach (var g in groundMaterials)
            if (g.physicMaterial != null) groundLookup[g.physicMaterial] = g;
        BuildWheelData();
    }

    /// <summary>Applies the centre of mass according to <see cref="centerOfMassMode"/>.</summary>
    public void ApplyCenterOfMass()
    {
        if (centerOfMassMode == CenterOfMassMode.Transform && centerOfMass != null)
        {
            Body.centerOfMass = transform.InverseTransformPoint(centerOfMass.position);
            return;
        }
        float frontZ = float.MinValue, rearZ = float.MaxValue, ySum = 0f, rSum = 0f;
        int n = 0;
        foreach (var w in wheels)
        {
            if (w.wheelCollider == null) continue;
            Vector3 local = transform.InverseTransformPoint(w.wheelCollider.transform.position);
            frontZ = Mathf.Max(frontZ, local.z);
            rearZ = Mathf.Min(rearZ, local.z);
            ySum += local.y;
            rSum += w.wheelCollider.radius;
            n++;
        }
        if (n == 0)
        {
            Body.centerOfMass = centerOfMass != null ? transform.InverseTransformPoint(centerOfMass.position) : new Vector3(0f, 0.4f, 0.05f);
            return;
        }
        float z = Mathf.Lerp(rearZ, frontZ, centerOfMassPosition);
        float y = ySum / n + centerOfMassHeightOffset * (rSum / n);
        Body.centerOfMass = new Vector3(0f, y, z);
    }

    /// <summary>Last throttle input applied (-1 reverse .. 1 forward).</summary>
    public float AccelInput { get; private set; }
    /// <summary>Last brake input applied (0..1).</summary>
    public float BrakeInput { get; private set; }
    /// <summary>Last steering input applied (-1..1).</summary>
    public float SteerInput { get; private set; }
    /// <summary>Whether the handbrake was held during the last physics step.</summary>
    public bool HandbrakeInput { get; private set; }
    /// <summary>Current speed in km/h.</summary>
    public float CurrentSpeed => SpeedKmh;

    public void BuildWheelData()
    {
        wheelData = new WheelData[wheels.Length];
        for (int i = 0; i < wheels.Length; i++)
        {
            wheelData[i] = new WheelData { ground = defaultGround };
            if (createTireSmoke && wheels[i].wheelCollider != null)
                wheelData[i].smoke = CreateSmoke(wheels[i].wheelCollider.transform);
        }
    }

    void Start()
    {
        if (skidmarks.enabled) marks = TireMarksRenderer.Get(skidmarks.material, skidmarks.maxMarks, skidmarks.mode);
        if (engineAudio != null) { engineAudio.loop = true; if (!engineAudio.isPlaying && engineAudio.clip != null) engineAudio.Play(); }
        if (skidAudio != null) { skidAudio.loop = true; skidAudio.volume = 0f; if (skidAudio.clip != null) skidAudio.Play(); }
    }

    void FixedUpdate()
    {
        if (wheelData == null || wheelData.Length != wheels.Length) BuildWheelData();

        ReadDriverInput(out float throttle, out float steerInput, out float brakeInput, out bool handbrake, out bool nitroHeld);
        if (IsDestroyed) { throttle = 0f; brakeInput = 1f; }
        AccelInput = throttle;
        BrakeInput = brakeInput;
        SteerInput = steerInput;
        HandbrakeInput = handbrake;

        UpdateNitro(nitroHeld && throttle > 0.1f);

        float speedKmh = Body.linearVelocity.magnitude * 3.6f;
        float fwdSpeed = ForwardSpeed;
        float topSpeed = maxSpeed + (IsNitroActive ? nitro.speedForwardIncrement : 0f);

        // Speed-sensitive steering with smoothing.
        float speedFactor = Mathf.Clamp01(speedKmh / Mathf.Max(1f, maxSpeed));
        float steerLimit = Mathf.Lerp(maxSteerAngle, highSpeedSteerAngle, speedFactor);
        currentSteer = Mathf.MoveTowards(currentSteer, steerInput, steerSpeed * Time.fixedDeltaTime);

        // Engine torque falls off approaching top speed.
        float motor = 0f;
        if (throttle > 0f)
        {
            float headroom = 1f - Mathf.Clamp01(speedKmh / topSpeed);
            motor = throttle * maxMotorTorque * headroom * (IsNitroActive ? 1.6f : 1f);
        }
        else if (throttle < 0f)
        {
            float headroom = 1f - Mathf.Clamp01(Mathf.Max(0f, -fwdSpeed * 3.6f) / maxReverseSpeed);
            motor = throttle * maxReverseTorque * headroom;
        }

        int driven = 0;
        foreach (var w in wheels) if (w.drive) driven++;
        driven = Mathf.Max(1, driven);

        for (int i = 0; i < wheels.Length; i++)
        {
            var w = wheels[i];
            var wc = w.wheelCollider;
            if (wc == null) continue;
            var d = wheelData[i];

            d.finalInput = w.drive ? motor / driven : 0f;
            wc.motorTorque = d.finalInput;

            if (w.steer)
            {
                d.steerAngle = currentSteer * steerLimit;
                wc.steerAngle = d.steerAngle;
            }

            float bt = 0f;
            if (w.brake && brakeInput > 0f) bt += brakeInput * brakeTorque;
            if (w.handbrake && handbrake) bt += handbrakeTorque;
            if (Mathf.Approximately(throttle, 0f) && bt <= 0f) bt = rollingResistanceTorque;
            wc.brakeTorque = bt;
            d.isBraking = bt > rollingResistanceTorque;

            SampleWheel(wc, d);
            ApplyGrip(w, d, handbrake);
            ApplyTireForces(w, d, speedKmh);
        }

        // Air drag and downforce.
        Vector3 v = Body.linearVelocity;
        Body.AddForce(-v * v.magnitude * airDrag, ForceMode.Force);
        float down = downforceCoefficient * v.sqrMagnitude;
        Body.AddForce(-transform.up * down, ForceMode.Force);

        // Nitro push.
        if (IsNitroActive && fwdSpeed * 3.6f < topSpeed)
            Body.AddForce(transform.forward * Body.mass * 6f, ForceMode.Force);

        UpdateGearbox(Mathf.Abs(fwdSpeed) * 3.6f, throttle);
    }

    void SampleWheel(WheelCollider wc, WheelData d)
    {
        d.origin = wc.transform.position;
        d.grounded = wc.GetGroundHit(out d.hit);
        if (!d.grounded)
        {
            d.suspensionCompression = 0f;
            d.tireSlip = Vector2.zero;
            d.ground = defaultGround;
            return;
        }
        d.forceDistance = wc.forceAppPointDistance;
        float travel = Vector3.Dot(d.origin - d.hit.point, wc.transform.up) - wc.radius;
        d.suspensionCompression = 1f - Mathf.Clamp01(travel / Mathf.Max(0.01f, wc.suspensionDistance));
        d.velocity = Body.GetPointVelocity(d.hit.point);
        d.localVelocity = new Vector2(Vector3.Dot(d.velocity, d.hit.sidewaysDir), Vector3.Dot(d.velocity, d.hit.forwardDir));
        d.tireSlip = new Vector2(d.hit.sidewaysSlip, d.hit.forwardSlip);
        d.downforce = d.hit.force;
        d.ground = LookupGround(d.hit.collider);
    }

    GroundMaterial LookupGround(Collider c)
    {
        if (c == null) return defaultGround;
        var pm = c.sharedMaterial;
        if (pm != null && groundLookup.TryGetValue(pm, out var g)) return g;
        return defaultGround;
    }

    void ApplyGrip(Wheel w, WheelData d, bool handbrake)
    {
        var wc = w.wheelCollider;
        float grip = d.ground != null ? d.ground.grip : 1f;
        float nitroBonus = IsNitroActive ? nitro.tireFrictionBalanceIncrement : 0f;

        var fwd = wc.forwardFriction;
        fwd.stiffness = baseForwardStiffness * grip * (1f + nitroBonus);
        wc.forwardFriction = fwd;

        var side = wc.sidewaysFriction;
        float sideMul = (w.handbrake && handbrake) ? handbrakeGripFactor : 1f;
        side.stiffness = baseSidewaysStiffness * grip * sideMul * (1f + nitroBonus);
        wc.sidewaysFriction = side;
    }

    void ApplyTireForces(Wheel w, WheelData d, float speedKmh)
    {
        if (!d.grounded) { d.tireForce = d.rawTireForce = d.dragForce = Vector2.zero; return; }

        float load = Mathf.Max(0f, d.hit.force);
        float grip = d.ground != null ? d.ground.grip : 1f;

        // Extra lateral force that resists sideways sliding (keeps arcade handling planted).
        float factor = w.sidewaysForceFactor;
        if (IsNitroActive) factor *= 1f + nitro.sidewaysForceSpeedUpIncrement;
        if (w.sidewaysForceFactor_SpeedLimit > 0f)
            factor *= 1f - Mathf.Clamp01(speedKmh / w.sidewaysForceFactor_SpeedLimit) * 0.5f;
        bool drifting = w.handbrake && GameInputHandbrakeActive();
        if (drifting) factor *= handbrakeGripFactor;

        d.rawTireForce = new Vector2(-d.localVelocity.x * factor * Body.mass * 0.25f, 0f);
        float limit = load * grip * 1.2f;
        d.tireForce = Vector2.ClampMagnitude(d.rawTireForce, limit);

        // Surface rolling drag (sand/grass slow the car down).
        float drag = d.ground != null ? d.ground.drag : 0f;
        d.dragForce = new Vector2(0f, -d.localVelocity.y * drag * Body.mass * 0.05f);

        d.localRigForce = d.tireForce + d.dragForce;
        Vector3 force = d.hit.sidewaysDir * d.localRigForce.x + d.hit.forwardDir * d.localRigForce.y;
        Body.AddForceAtPosition(force, d.hit.point, ForceMode.Force);
    }

    bool lastHandbrake;
    float flippedTime;
    bool GameInputHandbrakeActive() => lastHandbrake;

    void UpdateNitro(bool held)
    {
        if (!nitro.enabled) { IsNitroActive = false; return; }

        if (held && !nitroWasHeld && !IsNitroActive && (nitro.infiniteCharges || NitroCharges > 0))
        {
            IsNitroActive = true;
            nitroTimer = nitro.duration;
            if (!nitro.infiniteCharges) NitroCharges--;
            if (nitroAudio != null && nitroAudio.clip != null) nitroAudio.Play();
            OnNitroStarted?.Invoke(this);
        }
        nitroWasHeld = held;

        if (!IsNitroActive) return;
        nitroTimer -= Time.fixedDeltaTime;
        if (nitroTimer <= 0f || !held)
        {
            IsNitroActive = false;
            if (nitroAudio != null) nitroAudio.Stop();
            OnNitroEnded?.Invoke(this);
        }
    }

    public void RefillNitro() => NitroCharges = nitro.maxCharges;

    void UpdateGearbox(float speedKmh, float throttle)
    {
        float top = Mathf.Max(1f, maxSpeed);
        float perGear = top / Mathf.Max(1, gearCount);
        if (ForwardSpeed < -0.5f) { CurrentGear = -1; }
        else CurrentGear = Mathf.Clamp(Mathf.FloorToInt(speedKmh / perGear) + 1, 1, gearCount);

        float inGear = CurrentGear < 0
            ? Mathf.Clamp01(speedKmh / Mathf.Max(1f, maxReverseSpeed))
            : Mathf.Clamp01((speedKmh - (CurrentGear - 1) * perGear) / perGear);
        float target = Mathf.Lerp(idleRpm, maxRpm, Mathf.Lerp(0.25f, 1f, inGear));
        if (speedKmh < 2f) target = Mathf.Lerp(idleRpm, maxRpm * 0.6f, Mathf.Abs(throttle));
        Rpm = Mathf.Lerp(Rpm, target, Time.fixedDeltaTime * 6f);
    }

    void Update()
    {
        if (IsPlayerDriven)
        {
            lastHandbrake = GameInput.Held(GameInput.HandBrake);
            // Auto-recover when stuck on the roof for a couple of seconds.
            if (Vector3.Dot(transform.up, Vector3.up) < 0.3f) { flippedTime += Time.deltaTime; if (flippedTime > 2.5f) { ResetIfFlipped(); flippedTime = 0f; } }
            else flippedTime = 0f;
        }
        else lastHandbrake = aiHandbrake;

        UpdateWheelVisuals();

        effectsTimer -= Time.deltaTime;
        if (effectsTimer <= 0f)
        {
            effectsTimer = tireEffects.updateInterval;
            UpdateTireEffects();
        }

        if (engineAudio != null)
        {
            engineAudio.pitch = Mathf.Lerp(0.7f, 2.1f, NormalizedRpm);
            engineAudio.volume = IsOccupied ? Mathf.Lerp(0.35f, 1f, NormalizedRpm) : 0.15f;
        }
    }

    void UpdateWheelVisuals()
    {
        for (int i = 0; i < wheels.Length; i++)
        {
            var w = wheels[i];
            if (w.wheelCollider == null) continue;
            w.wheelCollider.GetWorldPose(out Vector3 pos, out Quaternion rot);
            if (w.wheelTransform != null)
            {
                w.wheelTransform.SetPositionAndRotation(pos, rot);
            }
            if (w.caliperTransform != null)
            {
                // Caliper follows suspension and steering but does not spin.
                w.caliperTransform.position = pos;
                w.caliperTransform.rotation = w.wheelCollider.transform.rotation * Quaternion.Euler(0f, w.wheelCollider.steerAngle, 0f);
            }
            if (wheelData != null && i < wheelData.Length)
            {
                var d = wheelData[i];
                d.spinAngle = (d.spinAngle + w.wheelCollider.rpm * 6f * Time.deltaTime) % 360f;
                d.tiltAngle = -currentSteer * Mathf.Clamp01(SpeedKmh / 60f) * 4f;
            }
        }
    }

    void UpdateTireEffects()
    {
        if (wheelData == null) return;
        float strongestSlip = 0f;
        for (int i = 0; i < wheels.Length; i++)
        {
            var w = wheels[i];
            var d = wheelData[i];
            if (w.wheelCollider == null) continue;

            float slip = d.grounded ? Mathf.Max(Mathf.Abs(d.tireSlip.x), Mathf.Abs(d.tireSlip.y)) : 0f;
            float intensity = Mathf.InverseLerp(tireEffects.minSlip, tireEffects.maxSlip, slip) * tireEffects.intensity;
            strongestSlip = Mathf.Max(strongestSlip, intensity);

            if (d.smoke != null)
            {
                var em = d.smoke.emission;
                bool smokeSurface = d.ground == null || d.ground.surfaceType == SurfaceType.Asphalt;
                em.rateOverTime = (intensity > 0f && smokeSurface) ? intensity * 60f : 0f;
                if (d.grounded) d.smoke.transform.position = d.hit.point + Vector3.up * 0.1f;
            }

            bool marksAllowed = skidmarks.enabled && marks != null && d.grounded && (d.ground == null || d.ground.tireMarks);
            if (marksAllowed && intensity > 0f)
            {
                Vector3 p = d.hit.point + d.hit.normal * skidmarks.groundOffset;
                Vector3 side = d.hit.sidewaysDir;
                if (!d.hasMark)
                {
                    Vector3 half = side * (tireEffects.tireWidth * 0.5f);
                    d.markLeft = p - half;
                    d.markRight = p + half;
                    d.lastMarkPos = p;
                    d.hasMark = true;
                }
                else if ((p - d.lastMarkPos).sqrMagnitude >= skidmarks.minDistance * skidmarks.minDistance)
                {
                    marks.AddSegment(d.markLeft, d.markRight, p, d.hit.normal, side, tireEffects.tireWidth, intensity,
                        out d.markLeft, out d.markRight);
                    d.lastMarkPos = p;
                }
            }
            else d.hasMark = false;
        }

        if (skidAudio != null)
            skidAudio.volume = Mathf.Lerp(skidAudio.volume, strongestSlip * 0.8f, 0.5f);
    }

    ParticleSystem CreateSmoke(Transform parent)
    {
        var go = new GameObject("TireSmoke");
        go.transform.SetParent(parent, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.startLifetime = 1.2f;
        main.startSpeed = 0.6f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.6f, 1.4f);
        main.startColor = new Color(0.85f, 0.85f, 0.85f, 0.35f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 120;
        main.gravityModifier = -0.05f;
        var em = ps.emission;
        em.rateOverTime = 0f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.2f;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0.4f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;
        var r = go.GetComponent<ParticleSystemRenderer>();
        var shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader != null) r.sharedMaterial = new Material(shader);
        ps.Play();
        return ps;
    }

    protected override void ReleaseBrakesOnEnter()
    {
        foreach (var w in wheels) if (w.wheelCollider != null) w.wheelCollider.brakeTorque = 0f;
    }

    public override void ExitPlayer()
    {
        base.ExitPlayer();
        IsNitroActive = false;
    }
}
