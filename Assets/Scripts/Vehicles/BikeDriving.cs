using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace Akshat
{
    /// <summary>
    /// Motorcycle controller. Builds front/rear WheelColliders from the wheel transforms, keeps the
    /// physics body upright while the visual <see cref="BikeSetting.MainBody"/> leans into turns,
    /// and supports gears, wheelies, stoppies, burnouts, brake lights, engine sounds and an AI mode
    /// that follows a NavMesh target or a list of waypoints. Player input comes through VehicleBase.
    /// </summary>
    public class BikeDriving : VehicleBase
    {
        public enum BikeAIState { Idle = 0, Driving = 1, Stopped = 2 }
        public enum ControlMode { Simple = 0, Touch = 1 }
        public enum NavigationType { Waypoints = 0, NavMeshTarget = 1 }

        [Serializable]
        public class BikeWheels
        {
            public ConnectWheel wheels = new ConnectWheel();
            public WheelSetting setting = new WheelSetting();
        }

        [Serializable]
        public class ConnectWheel
        {
            public Transform wheelFront;
            public Transform wheelBack;
            public Transform AxleFront;
            public Transform AxleBack;
        }

        [Serializable]
        public class WheelSetting
        {
            public float Radius = 0.32f;
            public float Weight = 20f;
            [Tooltip("Suspension distance.")]
            public float Distance = 0.15f;
        }

        [Serializable]
        public class BikeLights
        {
            public Light[] brakeLights = new Light[0];
        }

        [Serializable]
        public class BikeSounds
        {
            public AudioSource IdleEngine;
            public AudioSource LowEngine;
            public AudioSource HighEngine;
            public AudioSource lowCrash;
            public AudioSource nitro;
            public AudioSource switchGear;
        }

        [Serializable]
        public class BikeParticles
        {
            public GameObject brakeParticlePrefab;
            public ParticleSystem shiftParticle1;
            public ParticleSystem shiftParticle2;
        }

        [Serializable]
        public class HitGround
        {
            public string tag = "Untagged";
            public bool grounded;
            public AudioClip brakeSound;
            public AudioClip groundSound;
            public Color brakeColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
        }

        [Serializable]
        public class BikeSetting
        {
            public bool showNormalGizmos;
            public HitGround[] hitGround = new HitGround[0];
            public Transform bikerMan;
            public List<Transform> cameraSwitchView = new List<Transform>();
            public Transform MainBody;
            public Transform bikeSteer;
            public float maxWheelie = 40f;
            public float speedWheelie = 30f;
            public float maxStoppie = 25f;
            public float speedStoppie = 30f;
            public float slipBrake = 3f;
            public float springs = 35000f;
            public float dampers = 4000f;
            public float bikePower = 120f;
            public float shiftPower = 150f;
            public float brakePower = 8000f;
            public Vector3 shiftCentre = new Vector3(0f, -0.6f, 0f);
            public float maxSteerAngle = 30f;
            [Tooltip("Visual lean angle at full steer and speed.")]
            public float maxTurn = 30f;
            public float shiftDownRPM = 1500f;
            public float shiftUpRPM = 4000f;
            public float idleRPM = 700f;
            public float stiffness = 1.5f;
            public bool automaticGear = true;
            public float[] gears = { -10f, 9f, 6f, 4.5f, 3f, 2.5f };
            public float LimitBackwardSpeed = 30f;
            public float LimitForwardSpeed = 180f;
            public bool isFastStop;
        }

        class WheelComponent
        {
            public Transform wheel;
            public Transform axle;
            public WheelCollider collider;
            public Vector3 startPos;
            public float rotation;
            public float maxSteer;
            public bool drive;
            public float pos_y;
        }

        public GameObject bikeFPPCamera;
        public GameObject TriggerBlock;
        public BikeAIState bikeAIState = BikeAIState.Idle;
        public ControlMode controlMode = ControlMode.Simple;
        public NavigationType navigationType = NavigationType.NavMeshTarget;
        [Range(0.1f, 1f)] public float soundVolumeFactor = 1f;
        public bool activeControl;

        public BikeWheels bikeWheels = new BikeWheels();
        public BikeLights bikeLights = new BikeLights();
        public BikeSounds bikeSounds = new BikeSounds();
        public BikeParticles bikeParticles = new BikeParticles();
        GameObject[] Particle = new GameObject[0];
        public BikeSetting bikeSetting = new BikeSetting();

        Quaternion SteerRotation;
        [HideInInspector] public bool grounded = true;
        float MotorRotation;
        [HideInInspector] public bool crash;
        public float steer;
        public bool brake;
        float slip;
        [HideInInspector] public bool Backward;
        [HideInInspector] public float steer2;
        public float accel;
        bool shifmotor;
        [HideInInspector] public float curTorque = 100f;
        [HideInInspector] public float powerShift = 100f;
        [HideInInspector] public bool shift;
        float flipRotate;
        public float speed;
        [HideInInspector] public float wheelRadiusScale = 1f;
        float[] efficiencyTable = { 0.6f, 0.65f, 0.7f, 0.75f, 0.8f, 0.85f, 0.9f, 1.0f, 1.0f, 0.95f, 0.80f, 0.70f, 0.60f, 0.5f, 0.45f, 0.40f, 0.36f, 0.33f, 0.30f, 0.20f, 0.10f, 0.05f };
        float efficiencyTableStep = 250f;
        float shiftDelay;
        float Pitch;
        float PitchDelay;
        float shiftTime;
        [HideInInspector] public int currentGear = 1;
        [HideInInspector] public bool NeutralGear = true;
        [HideInInspector] public float motorRPM;
        float wantedRPM;
        float w_rotate;
        [HideInInspector] public Rigidbody myRigidbody;
        bool shifting;

        [Header("Wheelie and Stoppie")]
        public float Wheelie;
        public float stoppieRotation;
        [HideInInspector] public float accelFwd;
        [HideInInspector] public float accelBack;
        [HideInInspector] public float steerAmount;
        public float bikeMainYLocalPos;

        WheelComponent[] wheels = new WheelComponent[0];

        [Header("Navigation Settings")]
        NavMeshAgent _agent;
        public Transform target;
        public float maxNavSteerAngle = 35f;
        public float minDistanceToTarget = 4f;
        public List<Transform> waypointsContainer = new List<Transform>();
        public int currentWaypoint;
        public float tiltAngle;
        float settleTime;

        [Header("Debug")]
        public bool debugMode;
        public float horizontalInput;
        public float verticalInput;
        public bool wheelie;
        public bool handbrake;
        public bool stoppie;
        float elapsedTime;
        float maxWheelieTime = 3f;

        bool burnout;
        ParticleSystem burnoutSmoke;
        Quaternion mainBodyBaseRot = Quaternion.identity;

        public float getAccel => accel;
        public NavMeshAgent navMeshAgent => _agent;
        public override float NormalizedRpm => Mathf.InverseLerp(bikeSetting.idleRPM, bikeSetting.shiftUpRPM * 1.6f, motorRPM);
        public override float MaxSpeedKmh => bikeSetting.LimitForwardSpeed;

        WheelComponent SetWheelComponent(Transform wheel, Transform axle, bool drive, float maxSteer, float pos_y)
        {
            var result = new WheelComponent { wheel = wheel, axle = axle, drive = drive, maxSteer = maxSteer, pos_y = pos_y };
            var go = new GameObject(wheel.name + "_WheelCollider");
            go.transform.SetParent(transform, false);
            // Collider sits half a suspension travel above the wheel centre so the rest pose matches the model.
            go.transform.position = wheel.position + transform.up * bikeWheels.setting.Distance * 0.5f;
            go.transform.rotation = transform.rotation;
            var col = go.AddComponent<WheelCollider>();
            col.radius = bikeWheels.setting.Radius * wheelRadiusScale;
            col.mass = bikeWheels.setting.Weight;
            col.suspensionDistance = bikeWheels.setting.Distance;
            var spring = col.suspensionSpring;
            spring.spring = bikeSetting.springs;
            spring.damper = bikeSetting.dampers;
            spring.targetPosition = 0.5f;
            col.suspensionSpring = spring;
            col.forceAppPointDistance = 0.1f;
            var fwd = col.forwardFriction;
            fwd.stiffness = bikeSetting.stiffness;
            col.forwardFriction = fwd;
            var side = col.sidewaysFriction;
            side.stiffness = bikeSetting.stiffness;
            col.sidewaysFriction = side;
            result.collider = col;
            result.startPos = go.transform.localPosition;
            return result;
        }

        protected override void Awake()
        {
            base.Awake();
            myRigidbody = Body;
            myRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            myRigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            myRigidbody.maxAngularVelocity = 7f;
            myRigidbody.centerOfMass = bikeSetting.shiftCentre;
            _agent = GetComponent<NavMeshAgent>();
            if (_agent != null) { _agent.updatePosition = false; _agent.updateRotation = false; }

            var cw = bikeWheels.wheels;
            var list = new List<WheelComponent>();
            if (cw.wheelFront != null) list.Add(SetWheelComponent(cw.wheelFront, cw.AxleFront, false, bikeSetting.maxSteerAngle, cw.AxleFront != null ? cw.AxleFront.localPosition.y : 0f));
            if (cw.wheelBack != null) list.Add(SetWheelComponent(cw.wheelBack, cw.AxleBack, true, 0f, cw.AxleBack != null ? cw.AxleBack.localPosition.y : 0f));
            wheels = list.ToArray();

            if (bikeSetting.bikeSteer != null) SteerRotation = bikeSetting.bikeSteer.localRotation;
            if (bikeSetting.MainBody != null)
            {
                mainBodyBaseRot = bikeSetting.MainBody.localRotation;
                bikeMainYLocalPos = bikeSetting.MainBody.localPosition.y;
            }

            var particles = new List<GameObject>();
            if (bikeParticles.brakeParticlePrefab != null)
                foreach (var w in wheels)
                {
                    var p = Instantiate(bikeParticles.brakeParticlePrefab, w.collider.transform.position, Quaternion.identity, w.collider.transform);
                    particles.Add(p);
                    var ps = p.GetComponent<ParticleSystem>();
                    if (ps != null) { var em = ps.emission; em.enabled = false; }
                    if (w.drive && ps != null) burnoutSmoke = ps;
                }
            Particle = particles.ToArray();
        }

        void Start()
        {
            foreach (var src in new[] { bikeSounds.IdleEngine, bikeSounds.LowEngine, bikeSounds.HighEngine })
            {
                if (src == null || src.clip == null) continue;
                src.loop = true;
                src.volume = 0f;
                src.Play();
            }
        }

        protected override void ReleaseBrakesOnEnter()
        {
            activeControl = true;
            bikeAIState = BikeAIState.Driving;
            foreach (var w in wheels) w.collider.brakeTorque = 0f;
        }

        public override void ExitPlayer()
        {
            base.ExitPlayer();
            activeControl = false;
            ResetAllInputs();
            bikeAIState = BikeAIState.Stopped;
        }

        public void ShiftUp()
        {
            float now = Time.timeSinceLevelLoad;
            if (now < shiftDelay || currentGear >= bikeSetting.gears.Length - 1) return;
            if (currentGear == 0) { NeutralGear = !NeutralGear; if (NeutralGear) return; }
            currentGear++;
            shiftDelay = now + 0.3f;
            shiftTime = 1.5f;
            shifting = true;
            if (bikeSounds.switchGear != null) bikeSounds.switchGear.Play();
        }

        public void ShiftDown()
        {
            float now = Time.timeSinceLevelLoad;
            if (now < shiftDelay || currentGear <= 0) return;
            if (currentGear == 1 && !NeutralGear) { NeutralGear = true; shiftDelay = now + 0.3f; return; }
            currentGear--;
            shiftDelay = now + 0.1f;
            shiftTime = 2f;
            shifting = true;
            if (bikeSounds.switchGear != null) bikeSounds.switchGear.Play();
        }

        protected override void OnCollisionEnter(Collision collision)
        {
            base.OnCollisionEnter(collision);
            float impact = collision.relativeVelocity.magnitude;
            if (impact > 8f && collision.collider.transform.root != transform.root)
            {
                if (bikeSounds.lowCrash != null)
                {
                    bikeSounds.lowCrash.volume = Mathf.Clamp01(impact / 30f) * soundVolumeFactor;
                    bikeSounds.lowCrash.Play();
                }
                if (impact > 18f) crash = true;
            }
        }

        void Update()
        {
            ReadInputs();
            UpdateVisuals();
            UpdateSounds();
            UpdateLightsAndParticles();
            if (IsPlayerDriven && Vector3.Dot(transform.up, Vector3.up) < 0.4f)
            {
                flipRotate += Time.deltaTime;
                if (flipRotate > 2f) { ResetIfFlipped(); flipRotate = 0f; crash = false; }
            }
            else flipRotate = 0f;
        }

        void ReadInputs()
        {
            if (IsPlayerDriven)
            {
                ReadDriverInput(out float throttle, out float steerIn, out float brakeIn, out bool hand, out bool nitroHeld);
                verticalInput = throttle - (throttle >= 0f ? brakeIn : 0f);
                horizontalInput = steerIn;
                handbrake = hand;
                // Nitro button doubles as wheelie, brake + forward at speed is a stoppie.
                wheelie = nitroHeld && throttle > 0.5f;
                stoppie = brakeIn > 0.8f && speed > bikeSetting.speedStoppie;
            }
            else if (activeControl && bikeAIState == BikeAIState.Driving)
            {
                if (navigationType == NavigationType.Waypoints) NavigationInputs(waypointsContainer);
                else NavigateToTarget();
            }
            else if (!IsOccupied && !AIControlled)
            {
                ResetAllInputs();
            }
            else if (AIControlled || NPCDriver != null)
            {
                ReadDriverInput(out float throttle, out float steerIn, out float brakeIn, out bool hand, out _);
                verticalInput = throttle - brakeIn;
                horizontalInput = steerIn;
                handbrake = hand;
            }

            accelFwd = Mathf.Max(0f, verticalInput);
            accelBack = Mathf.Max(0f, -verticalInput);
            steerAmount = horizontalInput;
            if (crash) { accel = 0f; steer = 0f; brake = true; return; }
            steer = Mathf.MoveTowards(steer, horizontalInput, Time.deltaTime * 3f);
            accel = verticalInput;
            brake = handbrake || (accelBack > 0f && speed > 2f && !Backward);
            burnout = handbrake && accelFwd > 0.5f && speed < 10f;
        }

        void FixedUpdate()
        {
            if (wheels.Length == 0) return;
            speed = myRigidbody.linearVelocity.magnitude * 3.6f;
            float fwdSpeed = Vector3.Dot(myRigidbody.linearVelocity, transform.forward) * 3.6f;
            Backward = fwdSpeed < -1f;

            grounded = false;
            foreach (var w in wheels) if (w.collider.isGrounded) grounded = true;

            UpdateGearbox(fwdSpeed);
            ApplyDrive(fwdSpeed);
            ApplyBrakesAndSteer();
            KeepUpright();
            UpdateWheelieAndStoppie();

            // Speed limits.
            if (fwdSpeed > bikeSetting.LimitForwardSpeed || fwdSpeed < -bikeSetting.LimitBackwardSpeed)
                myRigidbody.linearVelocity *= 0.985f;
            if (grounded) myRigidbody.AddForce(-transform.up * myRigidbody.linearVelocity.sqrMagnitude * 1.5f);

            if (crash && speed < 2f)
            {
                settleTime += Time.fixedDeltaTime;
                if (settleTime > 1.5f) { crash = false; settleTime = 0f; }
            }
        }

        void UpdateGearbox(float fwdSpeed)
        {
            var gears = bikeSetting.gears;
            if (gears == null || gears.Length < 2) return;
            if (bikeSetting.automaticGear)
            {
                if (accelBack > 0f && fwdSpeed < 2f) { currentGear = 0; NeutralGear = false; }
                else if (currentGear == 0 && accelFwd > 0f) { currentGear = 1; NeutralGear = false; }
                else if (accelFwd > 0f && NeutralGear) NeutralGear = false;

                if (currentGear > 0 && motorRPM > bikeSetting.shiftUpRPM && currentGear < gears.Length - 1 && grounded) ShiftUp();
                else if (currentGear > 1 && motorRPM < bikeSetting.shiftDownRPM) ShiftDown();
            }

            float wheelRpm = 0f;
            int driven = 0;
            foreach (var w in wheels)
                if (w.drive) { wheelRpm += w.collider.rpm; driven++; }
            if (driven > 0) wheelRpm /= driven;

            if (NeutralGear || currentGear < 0) wantedRPM = bikeSetting.idleRPM + accelFwd * 5500f;
            else wantedRPM = Mathf.Abs(wheelRpm * gears[currentGear]) * 2f + bikeSetting.idleRPM;
            if (burnout) wantedRPM = bikeSetting.shiftUpRPM * 1.3f;
            motorRPM = Mathf.Lerp(motorRPM, Mathf.Clamp(wantedRPM, bikeSetting.idleRPM, bikeSetting.shiftUpRPM * 1.6f), Time.fixedDeltaTime * 6f);

            if (shifting)
            {
                shiftTime -= Time.fixedDeltaTime;
                if (shiftTime <= 0f) shifting = false;
            }
            shifmotor = shifting;
        }

        void ApplyDrive(float fwdSpeed)
        {
            var gears = bikeSetting.gears;
            int index = Mathf.Clamp((int)(motorRPM / efficiencyTableStep), 0, efficiencyTable.Length - 1);
            float efficiency = efficiencyTable[index];
            float power = shift ? bikeSetting.shiftPower : bikeSetting.bikePower;
            powerShift = Mathf.MoveTowards(powerShift, shift ? 100f : 0f, Time.fixedDeltaTime * 50f);
            curTorque = power * efficiency;

            foreach (var w in wheels)
            {
                if (!w.drive) continue;
                float torque = 0f;
                if (!NeutralGear && gears != null && gears.Length > currentGear && currentGear >= 0)
                {
                    float gearRatio = gears[currentGear];
                    if (currentGear == 0) torque = accelBack * curTorque * Mathf.Abs(gearRatio) * -1f;
                    else torque = accelFwd * curTorque * gearRatio;
                }
                if (burnout) torque = curTorque * gears[Mathf.Clamp(currentGear, 1, gears.Length - 1)] * 1.2f;
                if (crash) torque = 0f;
                w.collider.motorTorque = torque * (IsDestroyed ? 0f : 1f);
            }
        }

        void ApplyBrakesAndSteer()
        {
            float speedFactor = Mathf.Clamp01(speed / Mathf.Max(1f, bikeSetting.LimitForwardSpeed));
            foreach (var w in wheels)
            {
                float bt = 0f;
                if (burnout) bt = w.drive ? 0f : bikeSetting.brakePower; // hold the front, spin the back
                else if (brake) bt = bikeSetting.brakePower * (w.drive ? 0.5f : 1f) * (bikeSetting.isFastStop ? 1.5f : 1f);
                else if (Mathf.Approximately(accel, 0f)) bt = 30f;
                if (!IsOccupied && !AIControlled && !activeControl) bt = bikeSetting.brakePower;
                w.collider.brakeTorque = bt;

                var side = w.collider.sidewaysFriction;
                side.stiffness = brake && w.drive && speed > 15f ? bikeSetting.stiffness / Mathf.Max(1f, bikeSetting.slipBrake) : bikeSetting.stiffness;
                w.collider.sidewaysFriction = side;

                if (w.maxSteer > 0f)
                    w.collider.steerAngle = steer * Mathf.Lerp(w.maxSteer, w.maxSteer * 0.25f, speedFactor);
            }
        }

        /// <summary>Keeps the physics body near-upright (roll) and turns it from steering; visuals do the lean.</summary>
        void KeepUpright()
        {
            if (crash) return;
            Vector3 flatRight = Vector3.Cross(Vector3.up, transform.forward);
            if (flatRight.sqrMagnitude < 0.01f) return;
            flatRight.Normalize();
            float roll = Vector3.SignedAngle(flatRight, transform.right, transform.forward);
            tiltAngle = roll;
            float rollRate = Vector3.Dot(myRigidbody.angularVelocity, transform.forward) * Mathf.Rad2Deg;
            float torque = (-roll * 60f - rollRate * 8f) * Mathf.Deg2Rad;
            myRigidbody.AddTorque(transform.forward * torque * myRigidbody.mass, ForceMode.Force);
            if (grounded && speed > 3f)
            {
                float speedFactor = Mathf.Clamp01(speed / Mathf.Max(1f, bikeSetting.LimitForwardSpeed));
                float dir = Backward ? -1f : 1f;
                myRigidbody.AddTorque(Vector3.up * steer * dir * myRigidbody.mass * 0.8f * Mathf.Lerp(1f, 0.4f, speedFactor), ForceMode.Force);
                float side = Vector3.Dot(myRigidbody.linearVelocity, transform.right);
                myRigidbody.AddForce(-transform.right * side * myRigidbody.mass * 1.2f, ForceMode.Force);
            }
        }

        void UpdateWheelieAndStoppie()
        {
            float dt = Time.fixedDeltaTime;
            bool canWheelie = wheelie && grounded && speed > 5f && accelFwd > 0.5f && !crash;
            if (canWheelie && elapsedTime < maxWheelieTime)
            {
                elapsedTime += dt;
                Wheelie = Mathf.MoveTowards(Wheelie, bikeSetting.maxWheelie, bikeSetting.speedWheelie * dt);
                myRigidbody.AddTorque(-transform.right * myRigidbody.mass * 0.6f, ForceMode.Force);
            }
            else
            {
                if (!wheelie) elapsedTime = Mathf.Max(0f, elapsedTime - dt * 2f);
                Wheelie = Mathf.MoveTowards(Wheelie, 0f, bikeSetting.speedWheelie * 2f * dt);
            }

            bool canStoppie = stoppie && grounded && speed > bikeSetting.speedStoppie * 0.5f && !crash;
            stoppieRotation = Mathf.MoveTowards(stoppieRotation, canStoppie ? bikeSetting.maxStoppie : 0f, bikeSetting.speedStoppie * dt);
        }

        void UpdateVisuals()
        {
            float speedFactor = Mathf.Clamp01(speed / 60f);
            foreach (var w in wheels)
            {
                if (w.wheel == null) continue;
                w.collider.GetWorldPose(out Vector3 pos, out Quaternion _);
                // Spin: burnouts spin the rear wheel much faster than the road speed.
                float rpm = burnout && w.drive ? 900f : w.collider.rpm;
                float spin = rpm * 6f * Time.deltaTime;
                if (w.drive) w_rotate = spin;
                w.rotation = Mathf.Repeat(w.rotation + spin, 360f);
                w.wheel.position = pos;
                w.wheel.rotation = transform.rotation * Quaternion.Euler(w.rotation, w.collider.steerAngle, 0f);
                if (w.axle != null)
                {
                    Vector3 lp = w.axle.localPosition;
                    lp.y = w.pos_y + (transform.InverseTransformPoint(pos).y - transform.InverseTransformPoint(w.collider.transform.position).y);
                    w.axle.localPosition = lp;
                }
            }
            if (bikeSetting.bikeSteer != null)
                bikeSetting.bikeSteer.localRotation = SteerRotation * Quaternion.Euler(0f, steer * bikeSetting.maxSteerAngle, 0f);

            if (bikeSetting.MainBody != null)
            {
                float lean = -steer * bikeSetting.maxTurn * Mathf.Clamp01(speedFactor * 1.5f) * (Backward ? 0f : 1f);
                steer2 = Mathf.Lerp(steer2, lean, Time.deltaTime * 5f);
                bikeSetting.MainBody.localRotation = mainBodyBaseRot * Quaternion.Euler(-Wheelie + stoppieRotation, 0f, steer2);
                Vector3 lp = bikeSetting.MainBody.localPosition;
                lp.y = bikeMainYLocalPos + (Wheelie + stoppieRotation) * 0.004f;
                bikeSetting.MainBody.localPosition = lp;
            }
            MotorRotation = Mathf.Repeat(MotorRotation + motorRPM * Time.deltaTime, 360f);
        }

        void UpdateSounds()
        {
            float rpm01 = NormalizedRpm;
            float vol = (IsOccupied || AIControlled || activeControl ? 1f : 0.25f) * soundVolumeFactor;
            PitchDelay = shifmotor ? 2f : 8f; // pitch eases slower right after a gear change
            Pitch = Mathf.Lerp(Pitch, Mathf.Lerp(0.8f, 2.2f, rpm01), Time.deltaTime * PitchDelay);
            if (bikeSounds.IdleEngine != null) { bikeSounds.IdleEngine.volume = Mathf.Lerp(1f, 0f, rpm01 * 3f) * vol; bikeSounds.IdleEngine.pitch = Pitch; }
            if (bikeSounds.LowEngine != null) { bikeSounds.LowEngine.volume = Mathf.Clamp01(1f - Mathf.Abs(rpm01 - 0.35f) * 3f) * vol; bikeSounds.LowEngine.pitch = Pitch; }
            if (bikeSounds.HighEngine != null) { bikeSounds.HighEngine.volume = Mathf.Clamp01((rpm01 - 0.4f) * 2f) * vol; bikeSounds.HighEngine.pitch = Pitch; }
            if (bikeSounds.nitro != null)
            {
                bool on = wheelie && accelFwd > 0f;
                if (on && !bikeSounds.nitro.isPlaying) bikeSounds.nitro.Play();
                else if (!on && bikeSounds.nitro.isPlaying) bikeSounds.nitro.Stop();
            }
        }

        void UpdateLightsAndParticles()
        {
            bool lights = brake || accelBack > 0f;
            foreach (var l in bikeLights.brakeLights) if (l != null) l.intensity = lights ? 2f : 0.2f;

            for (int i = 0; i < Particle.Length && i < wheels.Length; i++)
            {
                var ps = Particle[i] != null ? Particle[i].GetComponent<ParticleSystem>() : null;
                if (ps == null) continue;
                slip = 0f;
                if (wheels[i].collider.GetGroundHit(out WheelHit hit)) slip = Mathf.Abs(hit.sidewaysSlip) + Mathf.Abs(hit.forwardSlip);
                bool emit = wheels[i].collider.isGrounded && (brake && speed > 15f || burnout && wheels[i].drive || slip > 0.6f && speed > 10f);
                var em = ps.emission;
                em.enabled = emit;
            }
            if (shifting && bikeParticles.shiftParticle1 != null && !bikeParticles.shiftParticle1.isPlaying) bikeParticles.shiftParticle1.Play();
            if (shifting && bikeParticles.shiftParticle2 != null && !bikeParticles.shiftParticle2.isPlaying) bikeParticles.shiftParticle2.Play();
        }

        void OnDrawGizmos()
        {
            if (bikeSetting != null && bikeSetting.showNormalGizmos) DrawGizmos();
        }

        public void DrawGizmos()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.TransformPoint(bikeSetting.shiftCentre), 0.1f);
            if (target != null) { Gizmos.color = Color.green; Gizmos.DrawLine(transform.position, target.position); }
            if (waypointsContainer != null)
                for (int i = 0; i + 1 < waypointsContainer.Count; i++)
                    if (waypointsContainer[i] != null && waypointsContainer[i + 1] != null)
                        Gizmos.DrawLine(waypointsContainer[i].position, waypointsContainer[i + 1].position);
        }

        /// <summary>AI: steer/throttle toward the current waypoint; advance when close.</summary>
        public void NavigationInputs(List<Transform> waypoints)
        {
            if (waypoints == null || waypoints.Count == 0) { ResetAllInputs(); return; }
            currentWaypoint = Mathf.Clamp(currentWaypoint, 0, waypoints.Count - 1);
            var wp = waypoints[currentWaypoint];
            if (wp == null) { currentWaypoint = (currentWaypoint + 1) % waypoints.Count; return; }
            DriveToward(wp.position);
            if (Vector3.Distance(transform.position, wp.position) < minDistanceToTarget)
                currentWaypoint = (currentWaypoint + 1) % waypoints.Count;
        }

        void NavigateToTarget()
        {
            if (target == null) { ResetAllInputs(); return; }
            Vector3 next = target.position;
            if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            {
                _agent.nextPosition = transform.position;
                _agent.SetDestination(target.position);
                if (_agent.hasPath && _agent.path.corners.Length > 1) next = _agent.path.corners[1];
            }
            if (Vector3.Distance(transform.position, target.position) < minDistanceToTarget) { ResetAllInputs(); handbrake = true; return; }
            DriveToward(next);
        }

        void DriveToward(Vector3 point)
        {
            Vector3 local = transform.InverseTransformPoint(point);
            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            horizontalInput = Mathf.Clamp(angle / Mathf.Max(1f, maxNavSteerAngle), -1f, 1f);
            float cornerSlow = Mathf.Lerp(1f, 0.35f, Mathf.Abs(horizontalInput));
            float wanted = bikeSetting.LimitForwardSpeed * 0.35f * cornerSlow;
            verticalInput = speed < wanted ? 1f : (speed > wanted + 10f ? -0.5f : 0.2f);
            handbrake = false;
            wheelie = false;
            stoppie = false;
        }

        public void ChangeBikeState(BikeAIState state)
        {
            bikeAIState = state;
            activeControl = state == BikeAIState.Driving;
            if (state != BikeAIState.Driving) ResetAllInputs();
        }

        public void ResetAllInputs()
        {
            horizontalInput = 0f;
            verticalInput = 0f;
            wheelie = false;
            stoppie = false;
            handbrake = false;
            burnout = false;
        }

        void OnDisable()
        {
            ResetAllInputs();
            crash = false;
            Wheelie = 0f;
            stoppieRotation = 0f;
            foreach (var w in wheels) if (w.collider != null) { w.collider.motorTorque = 0f; w.collider.brakeTorque = bikeSetting.brakePower; }
        }

        /// <summary>Triggers a short stoppie (used by NPC riders for show).</summary>
        public void AddStoppie()
        {
            stoppieRotation = bikeSetting.maxStoppie * 0.5f;
        }
    }
}
