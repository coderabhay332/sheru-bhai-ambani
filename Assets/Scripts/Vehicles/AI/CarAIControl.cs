using UnityEngine;

namespace UnityStandardAssets.Vehicles.Car
{
    /// <summary>
    /// Waypoint/target-following AI driver (Standard Assets design) for <see cref="CarController"/>
    /// and any other <see cref="VehicleBase"/>. Slows for corners or the target, wanders laterally,
    /// avoids other AI cars it touches, and advances along an <see cref="NPCWaypoint"/> graph.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class CarAIControl : MonoBehaviour
    {
        public enum BrakeCondition
        {
            NeverBrake = 0,
            TargetDirectionDifference = 1,
            TargetDistance = 2
        }

        [SerializeField] [Range(0f, 1f)] float m_CautiousSpeedFactor = 0.05f;
        [SerializeField] [Range(0f, 180f)] float m_CautiousMaxAngle = 50f;
        [SerializeField] float m_CautiousMaxDistance = 100f;
        [SerializeField] float m_CautiousAngularVelocityFactor = 30f;
        [SerializeField] float m_SteerSensitivity = 0.05f;
        [SerializeField] float m_AccelSensitivity = 0.04f;
        [SerializeField] float m_BrakeSensitivity = 1f;
        [SerializeField] float m_LateralWanderDistance = 1.5f;
        [SerializeField] float m_LateralWanderSpeed = 0.1f;
        [SerializeField] [Range(0f, 1f)] float m_AccelWanderAmount = 0.1f;
        [SerializeField] float m_AccelWanderSpeed = 0.1f;
        [SerializeField] BrakeCondition m_BrakeCondition = BrakeCondition.TargetDistance;
        [SerializeField] bool m_Driving = true;
        [SerializeField] Transform m_Target;
        [SerializeField] bool m_StopWhenTargetReached;
        [SerializeField] float m_ReachTargetThreshold = 4f;
        [Tooltip("Cruise speed in km/h (capped by the vehicle's top speed).")]
        [SerializeField] float m_CruiseSpeed = 50f;

        float m_RandomPerlin;
        CarController m_CarController;
        float m_AvoidOtherCarTime;
        float m_AvoidOtherCarSlowdown;
        float m_AvoidPathOffset;
        Rigidbody m_Rigidbody;

        VehicleBase m_Vehicle;
        NPCWaypoint m_PreviousWaypoint;

        public bool Driving
        {
            get => m_Driving;
            set
            {
                m_Driving = value;
                if (m_Vehicle != null) m_Vehicle.AIControlled = value && m_Vehicle.PlayerDriver == null;
            }
        }

        public Transform Target => m_Target;

        void Awake()
        {
            m_CarController = GetComponent<CarController>();
            m_Vehicle = GetComponent<VehicleBase>();
            m_Rigidbody = GetComponent<Rigidbody>();
            m_RandomPerlin = Random.value * 100f;
        }

        void OnEnable()
        {
            if (m_Vehicle != null) m_Vehicle.AIControlled = m_Driving;
        }

        void OnDisable()
        {
            if (m_Vehicle == null) return;
            m_Vehicle.AIControlled = false;
            m_Vehicle.SetAIInput(0f, 0f, 1f, true);
        }

        float CurrentSpeed => m_Vehicle != null ? m_Vehicle.SpeedKmh : m_Rigidbody.linearVelocity.magnitude * 3.6f;
        float MaxSpeed => Mathf.Min(m_CruiseSpeed, m_Vehicle != null ? m_Vehicle.MaxSpeedKmh : m_CruiseSpeed);

        void FixedUpdate()
        {
            if (m_Vehicle == null) return;
            if (m_Vehicle.PlayerDriver != null)
            {
                // The player stole the car: hand control over.
                m_Driving = false;
                m_Vehicle.AIControlled = false;
                return;
            }
            if (m_Vehicle.HoldForEntry || m_Vehicle.IsDestroyed) { m_Vehicle.SetAIInput(0f, 0f, 1f, true); return; }

            if (m_Target == null || !m_Driving)
            {
                m_Vehicle.SetAIInput(0f, 0f, 1f, true);
                return;
            }

            Vector3 fwd = transform.forward;
            if (m_Rigidbody.linearVelocity.magnitude * 3.6f > MaxSpeed * 0.1f) fwd = m_Rigidbody.linearVelocity;

            float desiredSpeed = MaxSpeed;
            switch (m_BrakeCondition)
            {
                case BrakeCondition.TargetDirectionDifference:
                {
                    float approachingCornerAngle = Vector3.Angle(m_Target.forward, fwd);
                    float spinningAngle = m_Rigidbody.angularVelocity.magnitude * m_CautiousAngularVelocityFactor;
                    float cautiousnessRequired = Mathf.InverseLerp(0f, m_CautiousMaxAngle, Mathf.Max(spinningAngle, approachingCornerAngle));
                    desiredSpeed = Mathf.Lerp(MaxSpeed, MaxSpeed * m_CautiousSpeedFactor, cautiousnessRequired);
                    break;
                }
                case BrakeCondition.TargetDistance:
                {
                    Vector3 delta = m_Target.position - transform.position;
                    float distanceCautiousFactor = Mathf.InverseLerp(m_CautiousMaxDistance, 0f, delta.magnitude);
                    float spinningAngle = m_Rigidbody.angularVelocity.magnitude * m_CautiousAngularVelocityFactor;
                    float cornerAngle = Vector3.Angle(fwd, delta);
                    float cautiousnessRequired = Mathf.Max(Mathf.InverseLerp(0f, m_CautiousMaxAngle, Mathf.Max(spinningAngle, cornerAngle)), distanceCautiousFactor);
                    desiredSpeed = Mathf.Lerp(MaxSpeed, MaxSpeed * Mathf.Max(m_CautiousSpeedFactor, 0.25f), cautiousnessRequired);
                    break;
                }
                case BrakeCondition.NeverBrake:
                    break;
            }

            Vector3 offsetTargetPos = m_Target.position;
            if (Time.time < m_AvoidOtherCarTime)
            {
                desiredSpeed *= m_AvoidOtherCarSlowdown;
                offsetTargetPos += m_Target.right * m_AvoidPathOffset;
            }
            else
            {
                offsetTargetPos += m_Target.right * (Mathf.PerlinNoise(Time.time * m_LateralWanderSpeed, m_RandomPerlin) * 2f - 1f) * m_LateralWanderDistance;
            }

            // Slow down for pedestrians / obstacles right ahead.
            if (Physics.SphereCast(transform.position + Vector3.up * 0.8f, 0.8f, transform.forward, out var hit, 8f + CurrentSpeed * 0.15f, ~0, QueryTriggerInteraction.Ignore) &&
                !hit.collider.transform.IsChildOf(transform) && hit.rigidbody != null)
                desiredSpeed = Mathf.Min(desiredSpeed, hit.distance < 4f ? 0f : MaxSpeed * 0.3f);

            float accelBrakeSensitivity = desiredSpeed < CurrentSpeed ? m_BrakeSensitivity : m_AccelSensitivity;
            float accel = Mathf.Clamp((desiredSpeed - CurrentSpeed) * accelBrakeSensitivity, -1f, 1f);
            accel *= (1f - m_AccelWanderAmount) + Mathf.PerlinNoise(Time.time * m_AccelWanderSpeed, m_RandomPerlin) * m_AccelWanderAmount;

            Vector3 localTarget = transform.InverseTransformPoint(offsetTargetPos);
            float targetAngle = Mathf.Atan2(localTarget.x, localTarget.z) * Mathf.Rad2Deg;
            float signedSpeed = m_Vehicle.ForwardSpeed;
            float steer = Mathf.Clamp(targetAngle * m_SteerSensitivity, -1f, 1f) * (signedSpeed < -0.5f ? -1f : 1f);

            float throttle = accel > 0f ? accel : 0f;
            float brake = accel < 0f ? -accel : 0f;
            m_Vehicle.SetAIInput(throttle, steer, brake, desiredSpeed <= 0.01f && CurrentSpeed < 2f);

            if (localTarget.magnitude < m_ReachTargetThreshold) OnTargetReached();
        }

        void OnTargetReached()
        {
            var wp = m_Target != null ? m_Target.GetComponent<NPCWaypoint>() : null;
            if (wp != null && !m_StopWhenTargetReached)
            {
                var next = wp.GetNext(m_PreviousWaypoint);
                m_PreviousWaypoint = wp;
                if (next != null) { m_Target = next.transform; return; }
            }
            if (m_StopWhenTargetReached) m_Driving = false;
        }

        void OnCollisionStay(Collision col)
        {
            if (col.rigidbody == null) return;
            var otherAI = col.rigidbody.GetComponent<CarAIControl>();
            if (otherAI == null) return;
            m_AvoidOtherCarTime = Time.time + 1f;
            m_AvoidOtherCarSlowdown = Vector3.Angle(transform.forward, otherAI.transform.position - transform.position) < 90f ? 0.5f : 1f;
            Vector3 otherCarLocalDelta = transform.InverseTransformPoint(otherAI.transform.position);
            float otherCarAngle = Mathf.Atan2(otherCarLocalDelta.x, otherCarLocalDelta.z);
            m_AvoidPathOffset = m_LateralWanderDistance * -Mathf.Sign(otherCarAngle);
        }

        public void SetTarget(Transform target)
        {
            m_Target = target;
            m_PreviousWaypoint = null;
            Driving = target != null;
        }
    }
}
