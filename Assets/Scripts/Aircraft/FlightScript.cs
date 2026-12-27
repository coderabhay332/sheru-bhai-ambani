using UnityEngine;

namespace MGAssets
{
    /// <summary>
    /// Arcade aircraft flight model and the interface <see cref="AircraftPhysics.AircraftInput"/> drives.
    /// Thrust from throttle, lift/drag from forward airspeed, control torques from pitch/yaw/roll input,
    /// fly-by-wire auto levelling, landing gear, wheel brakes, flaps, fuel and camera switching.
    /// Subclasses can override any query/command.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class FlightScript : MonoBehaviour
    {
        public enum ControlType { Manual = 0, FlyByWire = 1, FlyByWireNavigation = 2, FlyByWireTargeting = 3 }

        public delegate void GearDelegate();
        public delegate void BrakeDelegate();
        public delegate void FlapsDelegate();
        public delegate void RecoverDelegate();

        public static FlightScript current;
        public GearDelegate gearDelegate;
        public BrakeDelegate brakeDelegate;
        public FlapsDelegate flapsDelegate;
        public RecoverDelegate recoverDelegate;

        [Header("Mode")]
        public ControlType mode = ControlType.FlyByWire;
        public bool engineOn = true;

        [Header("Engine")]
        [Tooltip("Thrust at full throttle, in newtons.")]
        public float maxThrust = 60000f;
        public float throttleResponse = 0.6f;

        [Header("Aerodynamics")]
        public float liftCoefficient = 0.9f;
        public float dragCoefficient = 0.02f;
        public float inducedDrag = 0.002f;
        public float flapsLiftBonus = 0.35f;
        public float flapsDragBonus = 0.04f;
        public float gearDrag = 0.01f;
        [Tooltip("Speed (m/s) at which control surfaces reach full authority.")]
        public float controlSpeed = 60f;

        [Header("Controls")]
        public Vector3 torqueFactor = new Vector3(1.2f, 0.5f, 2f);
        public float flyByWireLeveling = 1.5f;
        public float wheelBrakeForce = 0.6f;

        [Header("Flaps / Gear / Fuel")]
        public float[] flapsAngles = { 0f, 10f, 20f, 35f };
        public bool gearDown = true;
        public GameObject[] gearObjects = new GameObject[0];
        public float maxFuel = 1000f;
        public float fuelFlowAtFullThrottle = 4f;
        public float bingoFuelRatio = 0.15f;

        [Header("Cameras")]
        public Camera[] cameras = new Camera[0];

        [Header("Damage")]
        public float crashSpeed = 35f;

        protected Rigidbody rb;
        protected Vector3 inputTorque;
        protected Vector3 inputForce;
        protected float throttle;
        protected int flapsIndex;
        protected float fuel;
        protected bool braking;
        protected bool damaged;
        protected int camIndex;
        float recoverUntil;

        protected virtual void Awake()
        {
            rb = GetComponent<Rigidbody>();
            if (rb.mass < 100f) rb.mass = 5000f;
            rb.linearDamping = 0f;
            rb.angularDamping = 2f;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            fuel = maxFuel;
            current = this;
            ApplyGear();
            ApplyCamera();
        }

        protected virtual void OnEnable() => current = this;

        protected virtual void FixedUpdate()
        {
            updateInputs();
            float dt = Time.fixedDeltaTime;
            float targetThrottle = Mathf.Clamp01(inputForce.z);
            throttle = Mathf.MoveTowards(throttle, engineOn && fuel > 0f && !damaged ? targetThrottle : 0f, throttleResponse * dt);
            fuel = Mathf.Max(0f, fuel - getFuelFlow() * dt);

            Vector3 v = rb.linearVelocity;
            float fwdSpeed = Vector3.Dot(v, transform.forward);
            float authority = Mathf.Clamp01(Mathf.Abs(fwdSpeed) / Mathf.Max(1f, controlSpeed));
            float flaps01 = flapsAngles.Length > 1 ? getFlapsAngle() / Mathf.Max(1f, flapsAngles[flapsAngles.Length - 1]) : 0f;

            // Thrust and lateral thrust (VTOL style input on X).
            rb.AddForce(transform.forward * throttle * maxThrust, ForceMode.Force);
            if (Mathf.Abs(inputForce.x) > 0.01f) rb.AddForce(transform.right * inputForce.x * maxThrust * 0.1f, ForceMode.Force);

            // Lift grows with forward airspeed squared; drag opposes velocity.
            float lift = liftCoefficient * (1f + flaps01 * flapsLiftBonus) * fwdSpeed * fwdSpeed;
            rb.AddForce(transform.up * Mathf.Min(lift, rb.mass * 25f), ForceMode.Force);
            float cd = dragCoefficient + flaps01 * flapsDragBonus + (gearDown ? gearDrag : 0f) + inducedDrag * inputTorque.sqrMagnitude;
            rb.AddForce(-v * v.magnitude * cd * rb.mass * 0.01f, ForceMode.Force);

            // Control torques.
            Vector3 t = new Vector3(inputTorque.x * torqueFactor.x, inputTorque.y * torqueFactor.y, -inputTorque.z * torqueFactor.z);
            rb.AddRelativeTorque(t * authority * rb.mass, ForceMode.Force);

            // Fly-by-wire levels the wings when the stick is centred.
            bool fbw = mode != ControlType.Manual;
            if (fbw && Mathf.Abs(inputTorque.z) < 0.05f || Time.time < recoverUntil)
            {
                float roll = Vector3.SignedAngle(Vector3.ProjectOnPlane(transform.up, transform.forward), Vector3.up, transform.forward);
                rb.AddRelativeTorque(Vector3.forward * -roll * Mathf.Deg2Rad * flyByWireLeveling * rb.mass * Mathf.Max(authority, 0.3f), ForceMode.Force);
                if (Time.time < recoverUntil)
                {
                    float pitch = Vector3.SignedAngle(Vector3.ProjectOnPlane(transform.forward, Vector3.up), transform.forward, transform.right);
                    rb.AddRelativeTorque(Vector3.right * -pitch * Mathf.Deg2Rad * flyByWireLeveling * rb.mass, ForceMode.Force);
                }
            }

            // Wheel brakes on the ground.
            if (braking && getIsGrounded())
                rb.AddForce(-Vector3.ProjectOnPlane(v, transform.up) * rb.mass * wheelBrakeForce, ForceMode.Force);
        }

        protected virtual void OnCollisionEnter(Collision c)
        {
            if (c.relativeVelocity.magnitude > crashSpeed && (!gearDown || Vector3.Dot(c.GetContact(0).normal, transform.up) < 0.7f))
            {
                damaged = true;
                engineOn = false;
            }
        }

        public virtual ControlType getMode() => mode;
        public virtual int getCamIndex() => camIndex;
        public virtual bool getIsDamaged() => damaged;
        /// <summary>Hook for subclasses that poll their own inputs each physics step.</summary>
        public virtual void updateInputs() { inputTorque = Vector3.ClampMagnitude(inputTorque, 1.73f); }
        public virtual void setInputTorque(Vector3 inputValue) => inputTorque = inputValue;
        public virtual void setInputForce(Vector3 inputValue) => inputForce = inputValue;
        public virtual Vector3 getInputTorque() => inputTorque;
        public virtual Vector3 getInputForce() => inputForce;
        public virtual float getThrottle() => throttle;
        public virtual bool getEngineOn() => engineOn;
        public virtual float getFlapsAngle() => flapsAngles.Length > 0 ? flapsAngles[Mathf.Clamp(flapsIndex, 0, flapsAngles.Length - 1)] : 0f;
        public virtual float getFlaps() => flapsIndex;
        public virtual float getForwardSpeed() => rb != null ? Vector3.Dot(rb.linearVelocity, transform.forward) : 0f;
        public virtual Vector3 getSpeed() => rb != null ? rb.linearVelocity : Vector3.zero;
        public virtual Vector3 getAngularSpeed() => rb != null ? rb.angularVelocity : Vector3.zero;
        public virtual float getAltitude() => transform.position.y;
        public virtual float getFuel() => fuel;
        public virtual float getFuelFlow() => engineOn ? fuelFlowAtFullThrottle * Mathf.Lerp(0.05f, 1f, throttle) : 0f;
        public virtual void setFuel(float value) => fuel = Mathf.Clamp(value, 0f, maxFuel);
        public virtual void addFuel(float value) => setFuel(fuel + value);
        public virtual bool getIsGrounded() => Physics.Raycast(transform.position + transform.up * 0.5f, -transform.up, 2.5f, ~0, QueryTriggerInteraction.Ignore);
        public virtual bool getIsBraking() => braking;
        public virtual bool getIsGearDown() => gearDown;
        public virtual bool getIsBingoFuel() => fuel <= maxFuel * bingoFuelRatio;

        public virtual void toogleArcade() => mode = mode == ControlType.Manual ? ControlType.FlyByWire : ControlType.Manual;

        public virtual void recoverAttitude()
        {
            recoverUntil = Time.time + 2.5f;
            recoverDelegate?.Invoke();
        }

        public virtual void changeCamera()
        {
            if (cameras == null || cameras.Length == 0) return;
            camIndex = (camIndex + 1) % cameras.Length;
            ApplyCamera();
        }

        public virtual void flapsDown()
        {
            flapsIndex = Mathf.Min(flapsIndex + 1, Mathf.Max(0, flapsAngles.Length - 1));
            flapsDelegate?.Invoke();
        }

        public virtual void flapsUp()
        {
            flapsIndex = Mathf.Max(0, flapsIndex - 1);
            flapsDelegate?.Invoke();
        }

        public virtual void toogleGear()
        {
            // Gear can't be raised while sitting on it.
            if (gearDown && getIsGrounded()) return;
            gearDown = !gearDown;
            ApplyGear();
            gearDelegate?.Invoke();
        }

        public virtual void toogleBrake()
        {
            braking = !braking;
            brakeDelegate?.Invoke();
        }

        void ApplyGear()
        {
            foreach (var g in gearObjects) if (g != null) g.SetActive(gearDown);
        }

        void ApplyCamera()
        {
            for (int i = 0; i < cameras.Length; i++) if (cameras[i] != null) cameras[i].enabled = i == camIndex;
        }
    }
}
