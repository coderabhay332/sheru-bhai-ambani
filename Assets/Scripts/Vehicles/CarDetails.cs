using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Local axis a car door hinges around.</summary>
public enum CarDoorRotateAxis { X = 0, Y = 1, Z = 2 }

namespace Akshat
{
    /// <summary>
    /// Per-car data and damage presentation: body parts for the blast, smoke/fire as health drops,
    /// door animation, camera framing and NavMesh obstacle toggling. Works alongside a
    /// <see cref="VehicleBase"/> (whose Health it mirrors) or standalone.
    /// </summary>
    public class CarDetails : MonoBehaviour
    {
        public bool isBeingControlled;
        public GameObject carArrowSinusoidal;
        public int carIndex;

        [Header("Two enter exit points")]
        public Transform carEnterPointLeft;
        public Transform extraEnterPoint1;
        public Transform extraEnterPoint2;
        public GameObject carDirectionArrow;

        [Header("Car Destroy")]
        public GameObject smoke;
        public GameObject fire;
        public List<GameObject> blastCarParts = new List<GameObject>();
        public List<GameObject> fallCarParts = new List<GameObject>();
        public Renderer[] carRenderers;
        public List<Renderer> carBodyRenderers = new List<Renderer>();
        public GameObject car;
        public GameObject carBody;
        public GameObject wheelsModelParent;
        public GameObject wheelsColliderParent;
        public Material carMat;
        public Light pointlight;
        public bool isPolice;
        public bool isPoliceCar;
        public bool isPersonalCar;
        public Transform driverPos;
        public float carHealth = 1000f;
        public Color skidColor = new Color(0.1f, 0.1f, 0.1f, 0.6f);
        [Tooltip("On: random traffic paint does not recolour this car, so it keeps its own design.")]
        public bool keepOwnLook;
        public List<ParticleSystem> wheelSmokeParticleList = new List<ParticleSystem>();

        [Header("Car Camera")]
        public float ModifiedDistance = 6f;
        public float ModifiedHeight = 2f;
        public float distance = 6f;
        public float height = 2f;
        public Vector3 lookAtOffset = new Vector3(0f, 1f, 0f);
        public Transform hoodCameraTransform;

        [Header("Car Enter Exit")]
        public Transform rightDoor;
        public Transform leftDoor;
        public float angleToOpenDoor = 60f;
        public float timeToOpenDoor = 0.4f;
        public CarDoorRotateAxis carDoorRotateAxis = CarDoorRotateAxis.Y;
        [Tooltip("Easing curve for door open/close. Leave default for linear.")]
        public AnimationCurve ease = AnimationCurve.Linear(0f, 0f, 1f, 1f);

        [Header("Car Driving NPC")]
        public GameObject carDrivingNPC;
        public bool isNPCDriving;

        [Header("Player")]
        public AudioSource audioSource;
        public bool isPlayerInCar;
        public NavMeshObstacle navMeshObstacle;

        [Header("Car Input")]
        public float throttleInput;
        public float brakeInput;
        public float steerInput;
        public float handbrakeInput;

        public Rigidbody rb { get; set; }
        public bool IsDrivenByNPC => isNPCDriving || (vehicle != null && vehicle.NPCDriver != null);
        public bool LeftDoorIsOpen => leftDoorIsOpen;

        VehicleBase vehicle;
        CarController controller;
        float maxHealth;
        bool isSmokeActive, isFireActive, isBlasted, leftDoorIsOpen;
        Quaternion closedRotationRight, closedRotationLeft;
        bool closedRotationsSaved;
        Coroutine openCoroutine, closeCoroutine, leftDoorCoroutine, fireCoroutine;

        void Awake()
        {
            rb = GetComponent<Rigidbody>();
            vehicle = GetComponent<VehicleBase>();
            controller = vehicle as CarController;
            if (car == null) car = gameObject;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            if (navMeshObstacle == null) navMeshObstacle = GetComponent<NavMeshObstacle>();
            maxHealth = vehicle != null ? vehicle.maxHealth : Mathf.Max(1f, carHealth);
            if (carRenderers == null || carRenderers.Length == 0) GetCarRenderers();
            if (carBodyRenderers.Count == 0) GetCarBodyRenderers();
        }

        void Start()
        {
            SetupDoors();
            if (controller != null && wheelsModelParent == null && controller.wheels.Length > 0 && controller.wheels[0].wheelTransform != null)
                wheelsModelParent = controller.wheels[0].wheelTransform.parent.gameObject;
        }

        void OnEnable()
        {
            isBlasted = false;
            carHealth = maxHealth > 0f ? maxHealth : carHealth;
            isSmokeActive = isFireActive = false;
            if (smoke != null) smoke.SetActive(false);
            if (fire != null) fire.SetActive(false);
            VehicleBase.OnAnyVehicleDestroyed += HandleVehicleDestroyed;
        }

        void OnDisable()
        {
            VehicleBase.OnAnyVehicleDestroyed -= HandleVehicleDestroyed;
            if (fireCoroutine != null) { StopCoroutine(fireCoroutine); fireCoroutine = null; }
        }

        void Update()
        {
            if (vehicle != null)
            {
                isPlayerInCar = vehicle.IsPlayerDriven;
                isBeingControlled = vehicle.IsOccupied;
                isNPCDriving = vehicle.NPCDriver != null;
                if (!isBlasted && !Mathf.Approximately(carHealth, vehicle.Health))
                {
                    carHealth = vehicle.Health;
                    OnReduceHealth();
                }
            }
            if (controller != null)
            {
                throttleInput = Mathf.Max(0f, controller.AccelInput);
                brakeInput = controller.BrakeInput;
                steerInput = controller.SteerInput;
                handbrakeInput = controller.HandbrakeInput ? 1f : 0f;
            }
            if (carDirectionArrow != null) carDirectionArrow.SetActive(!isPlayerInCar && isPersonalCar);
            EnableDisableNavMeshObstacle(!isBeingControlled);
        }

        // ---------------- Damage ----------------

        /// <summary>Applies damage (bullets, explosions, crashes).</summary>
        public void CarOnHit(float damage, bool fromCollision = false)
        {
            if (isBlasted || damage <= 0f) return;
            if (vehicle != null)
            {
                vehicle.OnHit(damage, fromCollision && rb != null ? -rb.linearVelocity : Vector3.zero);
                carHealth = vehicle.Health;
            }
            else carHealth = Mathf.Max(0f, carHealth - damage);
            OnReduceHealth();
        }

        /// <summary>Shows smoke below half health and fire below a quarter; fire burns down to the blast.</summary>
        public void OnReduceHealth()
        {
            float ratio = maxHealth > 0f ? carHealth / maxHealth : 0f;
            if (!isSmokeActive && ratio < 0.5f)
            {
                isSmokeActive = true;
                if (smoke != null) smoke.SetActive(true);
            }
            if (!isFireActive && ratio < 0.25f && carHealth > 0f)
            {
                isFireActive = true;
                if (fire != null) fire.SetActive(true);
                fireCoroutine = StartCoroutine(FireCoroutine());
            }
            if (carHealth <= 0f) HealthOver();
        }

        IEnumerator FireCoroutine()
        {
            // A burning car explodes a few seconds later unless it is already destroyed.
            yield return new WaitForSeconds(5f);
            fireCoroutine = null;
            if (!isBlasted)
            {
                if (vehicle != null && !vehicle.IsDestroyed) vehicle.OnHit(vehicle.Health + 1f, Vector3.up);
                else { carHealth = 0f; HealthOver(); }
            }
        }

        void HandleVehicleDestroyed(VehicleBase v)
        {
            if (v == vehicle) { carHealth = 0f; HealthOver(); }
        }

        public void HealthOver()
        {
            if (isBlasted) return;
            isBlasted = true;
            if (fire != null) fire.SetActive(true);
            DestroyCar();
        }

        public void DestroyCar() => StartCoroutine(DestroyCarCoroutine());

        IEnumerator DestroyCarCoroutine()
        {
            var blast = GetComponent<CarBlast>();
            var handler = GetComponent<CarBlastHandler>();
            if (blast != null) blast.BlastCar(this);
            else if (handler != null) handler.BlastCar(carIndex);
            else DropAllParts();
            yield return new WaitForSeconds(15f);
            if (!isPlayerInCar) RemoveCarFromPool();
        }

        /// <summary>Detaches the loose parts (bumpers, doors) so they fall off.</summary>
        public void DropAllParts()
        {
            foreach (var part in fallCarParts)
            {
                if (part == null) continue;
                part.transform.SetParent(null, true);
                var prb = part.GetComponent<Rigidbody>();
                if (prb == null) prb = part.AddComponent<Rigidbody>();
                prb.isKinematic = false;
                prb.mass = 20f;
                if (part.GetComponent<Collider>() == null) part.AddComponent<BoxCollider>();
                Destroy(part, 12f);
            }
        }

        public void RemoveCarFromPool()
        {
            var spawner = FindAnyObjectByType<AICarSpawner>();
            if (spawner != null && spawner.vehiclePool.Contains(gameObject)) spawner.RemoveVehicleFromPool(gameObject);
            else gameObject.SetActive(false);
        }

        void OnCollisionEnter(Collision other)
        {
            if (vehicle != null) return; // VehicleBase already handles crash damage
            float rel = other.relativeVelocity.magnitude;
            if (rel > 12f) CarOnHit((rel - 12f) * 5f, true);
        }

        // ---------------- Visual helpers ----------------

        public void ChangeSmokeColor(Color color)
        {
            foreach (var p in wheelSmokeParticleList)
            {
                if (p == null) continue;
                var main = p.main;
                main.startColor = color;
            }
        }

        public void DisableWheelSmoke()
        {
            foreach (var p in wheelSmokeParticleList) if (p != null) p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        public void UpdateWheelSkidColor(Color color) => skidColor = color;

        public void EnableDisableNavMeshObstacle(bool enable)
        {
            if (navMeshObstacle != null && navMeshObstacle.enabled != enable) navMeshObstacle.enabled = enable;
        }

        public bool isPlayerOnRightSide()
        {
            var p = Player.Instance;
            if (p == null) return false;
            return Vector3.Dot(p.transform.position - transform.position, transform.right) > 0f;
        }

        [ContextMenu("Get Car Body Renderers")]
        void GetCarBodyRenderers()
        {
            carBodyRenderers.Clear();
            var root = carBody != null ? carBody.transform : transform;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                if (!(r is ParticleSystemRenderer) && !(r is TrailRenderer) && !IsWheel(r.transform)) carBodyRenderers.Add(r);
        }

        [ContextMenu("Get Car Renderers")]
        void GetCarRenderers() => carRenderers = GetComponentsInChildren<MeshRenderer>(true);

        bool IsWheel(Transform t)
        {
            if (controller == null) return t.name.ToLowerInvariant().Contains("wheel");
            foreach (var w in controller.wheels)
                if (w.wheelTransform != null && t.IsChildOf(w.wheelTransform)) return true;
            return false;
        }

        // ---------------- Doors ----------------

        public void SetupDoors()
        {
            if (closedRotationsSaved) return;
            if (rightDoor != null) closedRotationRight = rightDoor.localRotation;
            if (leftDoor != null) closedRotationLeft = leftDoor.localRotation;
            closedRotationsSaved = true;
        }

        public void OpenDoor() => StartOpenDoor();
        public void CloseDoor() => StartCloseDoor();

        public void ToggleDoor()
        {
            if (rightDoor == null) return;
            if (Quaternion.Angle(rightDoor.localRotation, closedRotationRight) < 1f) StartOpenDoor();
            else StartCloseDoor();
        }

        public void StartOpenDoor()
        {
            if (rightDoor == null) return;
            SetupDoors();
            if (closeCoroutine != null) { StopCoroutine(closeCoroutine); closeCoroutine = null; }
            if (openCoroutine != null) StopCoroutine(openCoroutine);
            openCoroutine = StartCoroutine(TurnDoor(rightDoor, closedRotationRight * AngleToQuaternion(angleToOpenDoor, carDoorRotateAxis), timeToOpenDoor));
        }

        public void StartCloseDoor()
        {
            if (rightDoor == null) return;
            SetupDoors();
            if (openCoroutine != null) { StopCoroutine(openCoroutine); openCoroutine = null; }
            if (closeCoroutine != null) StopCoroutine(closeCoroutine);
            closeCoroutine = StartCoroutine(TurnDoor(rightDoor, closedRotationRight, timeToOpenDoor));
        }

        public void OpenLeftDoor()
        {
            if (leftDoor == null) return;
            SetupDoors();
            leftDoorIsOpen = true;
            TurnLeftDoorTo(closedRotationLeft * AngleToQuaternion(-angleToOpenDoor, carDoorRotateAxis));
        }

        public void CloseLeftDoor()
        {
            if (leftDoor == null) return;
            SetupDoors();
            leftDoorIsOpen = false;
            TurnLeftDoorTo(closedRotationLeft);
        }

        void TurnLeftDoorTo(Quaternion target)
        {
            if (leftDoorCoroutine != null) StopCoroutine(leftDoorCoroutine);
            leftDoorCoroutine = StartCoroutine(TurnDoor(leftDoor, target, timeToOpenDoor));
        }

        IEnumerator TurnDoor(Transform door, Quaternion target, float duration)
        {
            Quaternion start = door.localRotation;
            float t = 0f;
            duration = Mathf.Max(0.01f, duration);
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = ease != null && ease.length > 0 ? ease.Evaluate(Mathf.Clamp01(t / duration)) : t / duration;
                door.localRotation = Quaternion.SlerpUnclamped(start, target, k);
                yield return null;
            }
            door.localRotation = target;
        }

        static Quaternion AngleToQuaternion(float angle, CarDoorRotateAxis axis)
        {
            switch (axis)
            {
                case CarDoorRotateAxis.X: return Quaternion.Euler(angle, 0f, 0f);
                case CarDoorRotateAxis.Z: return Quaternion.Euler(0f, 0f, angle);
                default: return Quaternion.Euler(0f, angle, 0f);
            }
        }
    }
}
