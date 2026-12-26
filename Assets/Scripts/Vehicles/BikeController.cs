using UnityEngine;

/// <summary>
/// Two-wheel motorbike. Uses WheelColliders for suspension/traction and an active
/// stabiliser that keeps the bike upright while leaning into turns.
/// </summary>
public class BikeController : VehicleBase
{
    [Header("Wheels")]
    public WheelCollider frontWheel;
    public WheelCollider rearWheel;
    public Transform frontWheelMesh;
    public Transform rearWheelMesh;
    public Transform handlebar;
    public Transform centerOfMass;

    [Header("Engine")]
    public float maxMotorTorque = 650f;
    public float maxSpeed = 140f;
    public float maxReverseSpeed = 10f;
    public float brakeTorque = 2000f;
    public float handbrakeTorque = 2500f;
    public float idleRpm = 1200f;
    public float maxRpm = 9500f;
    public int gearCount = 6;

    [Header("Handling")]
    public float maxSteerAngle = 30f;
    public float highSpeedSteerAngle = 6f;
    public float steerSpeed = 3f;
    public float maxLeanAngle = 35f;
    [Tooltip("Spring torque keeping the bike at the target lean angle.")]
    public float stabilizerStrength = 60f;
    public float stabilizerDamping = 8f;
    public float wheelieTorque = 0f;
    public float downforce = 2f;
    [Tooltip("Lateral grip assist (higher = less sliding).")]
    public float lateralGrip = 2.5f;

    [Header("Audio")]
    public AudioSource engineAudio;

    public float CurrentLean { get; private set; }
    public float Rpm { get; private set; }
    public override float NormalizedRpm => Mathf.InverseLerp(idleRpm, maxRpm, Rpm);
    public override float MaxSpeedKmh => maxSpeed;

    float steer;
    float flippedTime;

    protected override void Awake()
    {
        base.Awake();
        Body.centerOfMass = centerOfMass != null
            ? transform.InverseTransformPoint(centerOfMass.position)
            : new Vector3(0f, 0.25f, 0f);
        Body.interpolation = RigidbodyInterpolation.Interpolate;
        Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        Body.maxAngularVelocity = 7f;
    }

    void Start()
    {
        if (engineAudio != null && engineAudio.clip != null) { engineAudio.loop = true; engineAudio.Play(); }
    }

    void FixedUpdate()
    {
        if (frontWheel == null || rearWheel == null) return;
        ReadDriverInput(out float throttle, out float steerInput, out float brake, out bool handbrake, out bool nitro);
        if (IsDestroyed) { throttle = 0f; brake = 1f; }

        float speedKmh = SpeedKmh;
        float speedFactor = Mathf.Clamp01(speedKmh / maxSpeed);

        steer = Mathf.MoveTowards(steer, steerInput, steerSpeed * Time.fixedDeltaTime);
        frontWheel.steerAngle = steer * Mathf.Lerp(maxSteerAngle, highSpeedSteerAngle, speedFactor);

        float top = maxSpeed * (nitro ? 1.2f : 1f);
        if (throttle > 0f) rearWheel.motorTorque = throttle * maxMotorTorque * (1f - Mathf.Clamp01(speedKmh / top));
        else if (throttle < 0f) rearWheel.motorTorque = throttle * maxMotorTorque * 0.4f * (1f - Mathf.Clamp01(-ForwardSpeed * 3.6f / maxReverseSpeed));
        else rearWheel.motorTorque = 0f;

        float bt = brake * brakeTorque;
        frontWheel.brakeTorque = bt * 0.6f;
        rearWheel.brakeTorque = bt * 0.4f + (handbrake ? handbrakeTorque : 0f);
        if (Mathf.Approximately(throttle, 0f) && bt <= 0f && !handbrake)
        {
            frontWheel.brakeTorque = 20f;
            rearWheel.brakeTorque = 20f;
        }

        Stabilize(speedFactor);
        ApplyLateralGrip();
        Body.AddForce(-transform.up * downforce * Body.linearVelocity.sqrMagnitude, ForceMode.Force);
        if (wheelieTorque > 0f && throttle > 0.9f && speedKmh < 40f)
            Body.AddTorque(-transform.right * wheelieTorque, ForceMode.Force);

        UpdateRpm(speedKmh, throttle);
    }

    void Stabilize(float speedFactor)
    {
        // Lean into the turn proportionally to speed; stand upright when slow.
        float targetLean = -steer * maxLeanAngle * Mathf.Clamp01(speedFactor * 2.5f);
        Vector3 flatRight = Vector3.Cross(Vector3.up, transform.forward).normalized;
        if (flatRight.sqrMagnitude < 0.01f) return;
        float roll = Vector3.SignedAngle(flatRight, transform.right, transform.forward);
        CurrentLean = roll;

        float error = Mathf.DeltaAngle(roll, targetLean);
        float rollRate = Vector3.Dot(Body.angularVelocity, transform.forward) * Mathf.Rad2Deg;
        float torque = (error * stabilizerStrength - rollRate * stabilizerDamping) * Mathf.Deg2Rad;
        Body.AddTorque(transform.forward * torque * Body.mass, ForceMode.Force);

        // Yaw assist so leaning actually turns the bike at speed.
        bool grounded = frontWheel.isGrounded || rearWheel.isGrounded;
        if (grounded && SpeedKmh > 5f)
            Body.AddTorque(Vector3.up * steer * Body.mass * 0.8f * Mathf.Lerp(1f, 0.4f, speedFactor), ForceMode.Force);
    }

    void ApplyLateralGrip()
    {
        if (!rearWheel.isGrounded && !frontWheel.isGrounded) return;
        float side = Vector3.Dot(Body.linearVelocity, transform.right);
        Body.AddForce(-transform.right * side * lateralGrip * Body.mass * 0.5f, ForceMode.Force);
    }

    void UpdateRpm(float speedKmh, float throttle)
    {
        float perGear = maxSpeed / gearCount;
        int gear = Mathf.Clamp(Mathf.FloorToInt(speedKmh / perGear) + 1, 1, gearCount);
        float inGear = Mathf.Clamp01((speedKmh - (gear - 1) * perGear) / perGear);
        float target = speedKmh < 2f
            ? Mathf.Lerp(idleRpm, maxRpm * 0.5f, Mathf.Abs(throttle))
            : Mathf.Lerp(idleRpm, maxRpm, Mathf.Lerp(0.3f, 1f, inGear));
        Rpm = Mathf.Lerp(Rpm, target, Time.fixedDeltaTime * 8f);
    }

    void Update()
    {
        SyncWheel(frontWheel, frontWheelMesh);
        SyncWheel(rearWheel, rearWheelMesh);
        if (handlebar != null && frontWheel != null)
            handlebar.localRotation = Quaternion.Euler(0f, frontWheel.steerAngle, 0f);

        if (engineAudio != null)
        {
            engineAudio.pitch = Mathf.Lerp(0.8f, 2.4f, NormalizedRpm);
            engineAudio.volume = IsOccupied ? Mathf.Lerp(0.3f, 1f, NormalizedRpm) : 0.1f;
        }

        if (IsPlayerDriven && Vector3.Dot(transform.up, Vector3.up) < 0.4f)
        {
            flippedTime += Time.deltaTime;
            if (flippedTime > 2f) { ResetIfFlipped(); flippedTime = 0f; }
        }
        else flippedTime = 0f;
    }

    static void SyncWheel(WheelCollider wc, Transform mesh)
    {
        if (wc == null || mesh == null) return;
        wc.GetWorldPose(out var pos, out var rot);
        mesh.SetPositionAndRotation(pos, rot);
    }

    protected override void ReleaseBrakesOnEnter()
    {
        if (frontWheel != null) frontWheel.brakeTorque = 0f;
        if (rearWheel != null) rearWheel.brakeTorque = 0f;
    }

    public override void ExitPlayer()
    {
        base.ExitPlayer();
        // Parked bikes are kept upright by making them kinematic once stopped.
        StartCoroutine(ParkWhenStopped());
    }

    System.Collections.IEnumerator ParkWhenStopped()
    {
        while (!IsOccupied && Body.linearVelocity.magnitude > 0.3f) yield return new WaitForFixedUpdate();
        if (IsOccupied) yield break;
        Body.isKinematic = true;
        transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
    }
}
