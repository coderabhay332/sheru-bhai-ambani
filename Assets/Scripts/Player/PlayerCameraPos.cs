using System.Collections;

using UnityEngine;

/// <summary>
/// Drives a Cinemachine FreeLook camera from GameInput.Look, swaps orbit presets between
/// on-foot and vehicle, follows the door approach while entering a vehicle, and uses
/// CinemachineCollider for collision avoidance. Creates the camera rig if none is assigned.
/// </summary>
public class PlayerCameraPos : MonoBehaviour
{
    [System.Serializable]
    public struct OrbitPreset
    {
        public float topHeight, topRadius, midHeight, midRadius, bottomHeight, bottomRadius;
        public OrbitPreset(float th, float tr, float mh, float mr, float bh, float br)
        { topHeight = th; topRadius = tr; midHeight = mh; midRadius = mr; bottomHeight = bh; bottomRadius = br; }
    }

    public Unity.Cinemachine.CinemachineFreeLook freeLook;
    public PlayerController player;
    [Tooltip("Follow point on the player (created at chest height if null).")]
    public Transform followTarget;

    [Header("Sensitivity")]
    public float horizontalSpeed = 180f;
    public float verticalSpeed = 1.2f;
    public bool invertY;
    [Tooltip("Seconds without look input before the camera re-centres behind a vehicle.")]
    public float vehicleRecenterDelay = 1.5f;

    [Header("Orbits")]
    public OrbitPreset onFoot = new OrbitPreset(4.2f, 2.2f, 1.8f, 4.2f, 0.3f, 2.4f);
    public OrbitPreset inCar = new OrbitPreset(5.5f, 4.5f, 2.6f, 7.5f, 0.8f, 5.5f);
    public OrbitPreset onBike = new OrbitPreset(4.5f, 3.2f, 2f, 5.5f, 0.6f, 4f);
    public float orbitBlendTime = 0.5f;

    [Header("Collision")]
    public LayerMask collideAgainst = ~0;
    public float cameraRadius = 0.25f;

    [Header("Enter vehicle")]
    public float reachDuration = 0.9f;

    Transform proxy;           // the object the FreeLook actually follows
    Transform currentTarget;   // what the proxy tracks
    Coroutine orbitRoutine, reachRoutine;
    float lastLookTime;
    bool inVehicle;

    void Awake()
    {
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        proxy = new GameObject("CameraFollowProxy").transform;
    }

    void Start()
    {
        if (player == null) { Debug.LogWarning("[PlayerCameraPos] No PlayerController found."); return; }
        if (followTarget == null)
        {
            followTarget = new GameObject("CameraTarget").transform;
            followTarget.SetParent(player.transform, false);
            followTarget.localPosition = new Vector3(0f, 1.5f, 0f);
        }
        currentTarget = followTarget;
        proxy.position = followTarget.position;
        EnsureRig();
        ApplyOrbit(onFoot);

        player.OnVehicleEnterStarted += HandleEnterStarted;
        player.OnVehicleEntered += HandleEntered;
        player.OnVehicleExited += HandleExited;
    }

    void OnDestroy()
    {
        if (player != null)
        {
            player.OnVehicleEnterStarted -= HandleEnterStarted;
            player.OnVehicleEntered -= HandleEntered;
            player.OnVehicleExited -= HandleExited;
        }
        if (proxy != null) Destroy(proxy.gameObject);
    }

    void EnsureRig()
    {
        var cam = Camera.main;
        if (cam == null)
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<AudioListener>();
        }
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 1000f;
        if (cam.GetComponent<Unity.Cinemachine.CinemachineBrain>() == null) cam.gameObject.AddComponent<Unity.Cinemachine.CinemachineBrain>();
        player.cameraTransform = cam.transform;

        if (freeLook == null)
        {
            // Build inactive so FreeLook never polls legacy Input axes before we clear them.
            var go = new GameObject("PlayerFreeLook");
            go.SetActive(false);
            freeLook = go.AddComponent<Unity.Cinemachine.CinemachineFreeLook>();
            var col = go.AddComponent<Unity.Cinemachine.CinemachineCollider>();
            col.m_CollideAgainst = collideAgainst;
            col.m_IgnoreTag = "Player";
            col.m_AvoidObstacles = true;
            col.m_CameraRadius = cameraRadius;
            col.m_Strategy = Unity.Cinemachine.CinemachineCollider.ResolutionStrategy.PullCameraForward;
            col.m_MinimumDistanceFromTarget = 0.6f;
            col.m_Damping = 0.3f;
            col.m_DampingWhenOccluded = 0.1f;
            ConfigureAxes();
            freeLook.Follow = proxy;
            freeLook.LookAt = proxy;
            go.SetActive(true);
        }
        else
        {
            ConfigureAxes();
            freeLook.Follow = proxy;
            freeLook.LookAt = proxy;
        }
        if (player.CompareTag("Untagged")) TrySetTag(player.gameObject, "Player");
    }

    static void TrySetTag(GameObject go, string tag)
    {
        try { go.tag = tag; } catch (UnityException) { }
    }

    void ConfigureAxes()
    {
        freeLook.m_XAxis.m_InputAxisName = string.Empty;
        freeLook.m_YAxis.m_InputAxisName = string.Empty;
        freeLook.m_XAxis.m_MaxSpeed = horizontalSpeed;
        freeLook.m_YAxis.m_MaxSpeed = verticalSpeed;
        freeLook.m_YAxis.Value = 0.45f;
        freeLook.m_BindingMode = Unity.Cinemachine.TargetTracking.BindingMode.WorldSpace;
        freeLook.m_Lens.FieldOfView = 55f;
    }

    void Update()
    {
        if (freeLook == null) return;
        Vector2 look = GameInput.LookValue;
        freeLook.m_XAxis.m_InputAxisValue = look.x;
        freeLook.m_YAxis.m_InputAxisValue = invertY ? look.y : -look.y;
        if (look.sqrMagnitude > 0.0001f) lastLookTime = Time.time;

        if (inVehicle && player.CurrentVehicle != null && Time.time - lastLookTime > vehicleRecenterDelay)
        {
            var v = player.CurrentVehicle;
            if (v.SpeedKmh > 10f)
            {
                float targetYaw = v.transform.eulerAngles.y;
                freeLook.m_XAxis.Value = Mathf.MoveTowardsAngle(freeLook.m_XAxis.Value, targetYaw, 90f * Time.deltaTime);
            }
        }
    }

    void LateUpdate()
    {
        if (proxy == null || currentTarget == null || reachRoutine != null) return;
        proxy.position = currentTarget.position;
    }

    // ---------- Vehicle transitions ----------

    void HandleEnterStarted(VehicleBase v)
    {
        if (reachRoutine != null) StopCoroutine(reachRoutine);
        reachRoutine = StartCoroutine(ReachToCarEnterPointCoroutine(v));
    }

    void HandleEntered(VehicleBase v)
    {
        inVehicle = true;
        currentTarget = v.cameraTarget != null ? v.cameraTarget : v.transform;
        BlendOrbit(v is BikeController ? onBike : inCar);
    }

    void HandleExited(VehicleBase v)
    {
        inVehicle = false;
        if (reachRoutine != null) { StopCoroutine(reachRoutine); reachRoutine = null; }
        currentTarget = followTarget;
        BlendOrbit(onFoot);
    }

    /// <summary>
    /// Smoothly slides the camera focus from the player to the vehicle's camera target while the
    /// player walks to the door, so there is no snap when control switches to the vehicle.
    /// </summary>
    IEnumerator ReachToCarEnterPointCoroutine(VehicleBase v)
    {
        Vector3 start = proxy.position;
        float t = 0f;
        while (t < reachDuration && v != null)
        {
            t += Time.deltaTime;
            float k = Mathf.SmoothStep(0f, 1f, t / reachDuration);
            Vector3 playerPos = followTarget.position;
            Vector3 carPos = v.cameraTarget != null ? v.cameraTarget.position : v.transform.position;
            proxy.position = Vector3.Lerp(Vector3.Lerp(start, playerPos, Mathf.Clamp01(t * 4f)), carPos, k);
            yield return null;
        }
        reachRoutine = null;
    }

    void BlendOrbit(OrbitPreset target)
    {
        if (orbitRoutine != null) StopCoroutine(orbitRoutine);
        orbitRoutine = StartCoroutine(BlendOrbitRoutine(target));
    }

    IEnumerator BlendOrbitRoutine(OrbitPreset target)
    {
        var from = CurrentOrbit();
        float t = 0f;
        while (t < orbitBlendTime)
        {
            t += Time.deltaTime;
            ApplyOrbit(Lerp(from, target, Mathf.SmoothStep(0f, 1f, t / orbitBlendTime)));
            yield return null;
        }
        ApplyOrbit(target);
        orbitRoutine = null;
    }

    OrbitPreset CurrentOrbit()
    {
        var o = freeLook.m_Orbits;
        return new OrbitPreset(o[0].m_Height, o[0].m_Radius, o[1].m_Height, o[1].m_Radius, o[2].m_Height, o[2].m_Radius);
    }

    void ApplyOrbit(OrbitPreset p)
    {
        if (freeLook == null) return;
        freeLook.m_Orbits[0] = new Unity.Cinemachine.CinemachineFreeLook.Orbit(p.topHeight, p.topRadius);
        freeLook.m_Orbits[1] = new Unity.Cinemachine.CinemachineFreeLook.Orbit(p.midHeight, p.midRadius);
        freeLook.m_Orbits[2] = new Unity.Cinemachine.CinemachineFreeLook.Orbit(p.bottomHeight, p.bottomRadius);
    }

    static OrbitPreset Lerp(OrbitPreset a, OrbitPreset b, float k) => new OrbitPreset(
        Mathf.Lerp(a.topHeight, b.topHeight, k), Mathf.Lerp(a.topRadius, b.topRadius, k),
        Mathf.Lerp(a.midHeight, b.midHeight, k), Mathf.Lerp(a.midRadius, b.midRadius, k),
        Mathf.Lerp(a.bottomHeight, b.bottomHeight, k), Mathf.Lerp(a.bottomRadius, b.bottomRadius, k));
}
