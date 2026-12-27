using Akshat;
using UnityEngine;

/// <summary>
/// Third-person orbit camera (on-foot "ISB" camera). Orbits <see cref="mainTarget"/> from look input,
/// uses distance/height/right presets (<see cref="cameraPoses"/>), pulls in when geometry blocks the
/// view, adds walk/run/power distance, supports an aim offset and blending in from a start view.
/// </summary>
public class CameraController : MonoBehaviour
{
    [System.Serializable]
    public struct CameraPos
    {
        public float Distance;
        public float Height;
        public float Right;
    }

    public bool showGizmos;
    public Transform mainTarget;
    public float forward = 0f;
    public CameraPos[] cameraPoses =
    {
        new CameraPos { Distance = 3.2f, Height = 1.6f, Right = 0.35f },
        new CameraPos { Distance = 4.5f, Height = 1.9f, Right = 0.2f },
        new CameraPos { Distance = 6f, Height = 2.3f, Right = 0f },
    };
    public float cullingHeight = 0.2f;
    public float cullingMinDist = 0.4f;
    public float smooth = 10f;
    public float smoothDamp = 0.08f;
    public float smoothCameraRotation = 12f;
    public float smoothCameraRotationTouch = 18f;
    public float clipPlaneMargin = 0.2f;
    public float checkHeightRadius = 0.3f;
    public LayerMask cullingLayer = 1;
    public float xMouseSensitivity = 0.15f;
    public float yMouseSensitivity = 0.1f;
    public float yMinLimit = -35f;
    public float yMaxLimit = 70f;
    public float xMinLimit = -360f;
    public float xMaxLimit = 360f;
    public float distance = 3.2f;

    float currentZoom;
    Camera targetCamera;
    float cullingDistance;
    Transform targetLookAt;
    Vector3 current_cPos;
    protected Vector3 desired_cPos;
    Vector3 lookTargetAdjust;
    Vector3 cameraVelocityDamp;
    float currentHeight;
    float currentRight;
    public float mouseY;
    public float mouseX;
    Rigidbody selfRigidbody;
    Vector2 movementSpeed;
    bool cameraIsRotating;
    Quaternion lastCameraRotation;
    float _cullingHeight;
    float _smoothCameraRotation;
    Player player;
    float aimCameraDistance, aimCameraHeight, aimCameraRight;
    bool inAimCamera;
    float cameraDistance, cameraHeight, cameraRight;
    public int cameraPosIndex;
    public float followWait = 1.5f;
    bool inFollow;
    bool smoothFollow = true;
    Rigidbody targetBody;

    [Header("Walk / run camera distance")]
    public float walkExtraDistance = 0.3f;
    public float runExtraDistance = 0.9f;
    public float moveDistanceEaseSpeed = 2f;
    float moveExtraDistance;
    float powerExtraDistance;
    float powerExtraHeight;
    public float suitFlyExtraDistance = 2f;

    [Header("Getting off vehicles")]
    public float startFromViewTime = 0.6f;
    public float fieldOfViewEaseSpeed = 3f;
    float normalFieldOfView = 60f;
    bool easeFieldOfViewBack;
    float lastEasedFieldOfView;
    float startFromViewElapsed = float.MaxValue;
    Vector3 startViewPosition;
    Quaternion startViewRotation;

    float idleLookTime;
    bool hasLastRotation;

    void Start()
    {
        targetCamera = GetComponent<Camera>();
        if (targetCamera == null) targetCamera = Camera.main;
        if (targetCamera != null) normalFieldOfView = targetCamera.fieldOfView;
        selfRigidbody = GetComponent<Rigidbody>();
        player = Player.Instance != null ? Player.Instance : Player.Find();
        if (mainTarget == null && player != null) mainTarget = player.transform;
        _cullingHeight = cullingHeight;
        _smoothCameraRotation = smoothCameraRotation;
        SetCameraDistanceStep(cameraPosIndex);
        if (mainTarget != null)
        {
            mouseX = mainTarget.eulerAngles.y;
            mouseY = 10f;
            targetBody = mainTarget.GetComponentInParent<Rigidbody>();
            targetLookAt = new GameObject("CameraLookAt").transform;
            targetLookAt.position = mainTarget.position;
        }
        current_cPos = transform.position;
        currentHeight = cameraHeight;
        currentRight = cameraRight;
        currentZoom = cameraDistance;
        cullingDistance = cameraDistance;
    }

    void OnEnable()
    {
        startFromViewElapsed = float.MaxValue;
    }

    /// <summary>Cycles through the distance presets (camera button).</summary>
    public void SetCameraDistanceInLoop()
    {
        if (cameraPoses == null || cameraPoses.Length == 0) return;
        SetCameraDistanceStep((cameraPosIndex + 1) % cameraPoses.Length);
    }

    public void SetCameraDistanceStep(int step)
    {
        if (cameraPoses == null || cameraPoses.Length == 0)
        {
            cameraDistance = distance;
            return;
        }
        cameraPosIndex = Mathf.Clamp(step, 0, cameraPoses.Length - 1);
        var p = cameraPoses[cameraPosIndex];
        cameraDistance = p.Distance;
        cameraHeight = p.Height;
        cameraRight = p.Right;
        distance = p.Distance;
    }

    /// <summary>Over-the-shoulder aim offset while aiming a gun.</summary>
    public void SetAimCamera(bool value, float dis = 0f, float height = 0f, float right = 0f)
    {
        inAimCamera = value;
        aimCameraDistance = dis > 0f ? dis : 1.6f;
        aimCameraHeight = height > 0f ? height : 1.55f;
        aimCameraRight = right != 0f ? right : 0.55f;
    }

    public void SetSmooth(bool on)
    {
        smoothFollow = on;
        smoothCameraRotation = on ? _smoothCameraRotation : _smoothCameraRotation * 3f;
    }

    /// <summary>Pull the camera back for powers / flying.</summary>
    public void SetPowerView(float extraDistance, float extraHeight)
    {
        powerExtraDistance = extraDistance;
        powerExtraHeight = extraHeight;
    }

    void UpdateMoveExtraDistance()
    {
        float target = 0f;
        if (player != null)
        {
            if (player.isRunning) target = runExtraDistance;
            else if (player.IsPlayerMoving()) target = walkExtraDistance;
        }
        moveExtraDistance = Mathf.MoveTowards(moveExtraDistance, target, moveDistanceEaseSpeed * Time.deltaTime);
    }

    void FixedUpdate()
    {
        if (targetBody != null && targetBody.interpolation == RigidbodyInterpolation.None) CameraMovement();
        if (selfRigidbody != null) selfRigidbody.linearVelocity = Vector3.zero;
    }

    /// <summary>Starts this camera from another view (e.g. the vehicle camera) and blends to the orbit.</summary>
    public void StartFromView(Vector3 viewPosition, Quaternion viewRotation, float fieldOfView, float lookYaw)
    {
        startViewPosition = viewPosition;
        startViewRotation = viewRotation;
        startFromViewElapsed = 0f;
        mouseX = lookYaw;
        if (targetCamera != null)
        {
            targetCamera.fieldOfView = fieldOfView;
            lastEasedFieldOfView = fieldOfView;
            easeFieldOfViewBack = !Mathf.Approximately(fieldOfView, normalFieldOfView);
        }
    }

    void LateUpdate()
    {
        if (mainTarget == null)
        {
            if (player == null) player = Player.Instance;
            if (player != null) mainTarget = player.transform;
            if (mainTarget == null) return;
        }
        if (targetLookAt == null)
        {
            targetLookAt = new GameObject("CameraLookAt").transform;
            targetLookAt.position = mainTarget.position;
        }
        Vector2 look = GameInput.Initialized ? GameInput.LookValue : Vector2.zero;
        RotateCamera(look.x, look.y);
        UpdateMoveExtraDistance();
        if (targetBody == null || targetBody.interpolation != RigidbodyInterpolation.None) CameraMovement();
        EaseFieldOfViewBack();
    }

    void EaseFieldOfViewBack()
    {
        if (!easeFieldOfViewBack || targetCamera == null) return;
        lastEasedFieldOfView = Mathf.Lerp(lastEasedFieldOfView, normalFieldOfView, fieldOfViewEaseSpeed * Time.deltaTime);
        targetCamera.fieldOfView = lastEasedFieldOfView;
        if (Mathf.Abs(lastEasedFieldOfView - normalFieldOfView) < 0.05f)
        {
            targetCamera.fieldOfView = normalFieldOfView;
            easeFieldOfViewBack = false;
        }
    }

    void BlendFromStartView(ref Vector3 cameraPosition, ref Quaternion cameraRotation)
    {
        if (startFromViewElapsed >= startFromViewTime) return;
        startFromViewElapsed += Time.deltaTime;
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(startFromViewElapsed / Mathf.Max(0.01f, startFromViewTime)));
        cameraPosition = Vector3.Lerp(startViewPosition, cameraPosition, k);
        cameraRotation = Quaternion.Slerp(startViewRotation, cameraRotation, k);
    }

    public void RotateCamera(float x, float y)
    {
        mouseX += x * xMouseSensitivity;
        mouseY -= y * yMouseSensitivity;
        movementSpeed = new Vector2(x, -y);
        mouseY = ClampAngle(mouseY, yMinLimit, yMaxLimit);
        mouseX = xMinLimit > -360f || xMaxLimit < 360f ? ClampAngle(mouseX, xMinLimit, xMaxLimit) : Mathf.Repeat(mouseX, 360f);
        CheckCameraIsRotating();
    }

    /// <summary>After <see cref="followWait"/> seconds without look input the camera drifts behind a moving player.</summary>
    void CheckCameraIsRotating()
    {
        cameraIsRotating = movementSpeed.sqrMagnitude > 0.0001f;
        if (cameraIsRotating) { idleLookTime = 0f; inFollow = false; return; }
        idleLookTime += Time.deltaTime;
        inFollow = smoothFollow && idleLookTime > followWait && player != null && player.IsPlayerMoving() && !inAimCamera;
        if (inFollow)
            mouseX = Mathf.LerpAngle(mouseX, mainTarget.eulerAngles.y, Time.deltaTime * 1.5f);
    }

    void CameraMovement()
    {
        float targetDistance = inAimCamera ? aimCameraDistance : cameraDistance + moveExtraDistance + powerExtraDistance;
        float targetHeight = inAimCamera ? aimCameraHeight : cameraHeight + powerExtraHeight;
        float targetRight = inAimCamera ? aimCameraRight : cameraRight;

        float dt = Time.deltaTime;
        currentZoom = Mathf.Lerp(currentZoom, targetDistance, smooth * dt);
        currentHeight = Mathf.Lerp(currentHeight, targetHeight, smooth * dt);
        currentRight = Mathf.Lerp(currentRight, targetRight, smooth * dt);

        // Look target follows the player with optional damping.
        Vector3 targetPos = mainTarget.position + mainTarget.forward * forward;
        targetLookAt.position = smoothFollow
            ? Vector3.SmoothDamp(targetLookAt.position, targetPos, ref cameraVelocityDamp, smoothDamp)
            : targetPos;

        Quaternion rot = Quaternion.Euler(mouseY, mouseX, 0f);
        lookTargetAdjust = targetLookAt.position + Vector3.up * currentHeight + rot * Vector3.right * currentRight;
        desired_cPos = lookTargetAdjust - rot * Vector3.forward * currentZoom;

        // Culling: shorten the distance when something is between the target and the camera.
        cullingDistance = currentZoom;
        if (CullingRayCast(lookTargetAdjust, desired_cPos, out RaycastHit hit, currentZoom + clipPlaneMargin, cullingLayer))
            cullingDistance = Mathf.Max(cullingMinDist, hit.distance - clipPlaneMargin);
        // Keep the camera from dipping under the ground.
        Vector3 camPos = lookTargetAdjust - rot * Vector3.forward * cullingDistance;
        if (Physics.SphereCast(camPos + Vector3.up * 2f, checkHeightRadius, Vector3.down, out RaycastHit ground, 2f + _cullingHeight, cullingLayer, QueryTriggerInteraction.Ignore))
            camPos.y = Mathf.Max(camPos.y, ground.point.y + _cullingHeight);

        float rotSmooth = Input.touchSupported ? smoothCameraRotationTouch : smoothCameraRotation;
        current_cPos = cullingDistance < currentZoom ? camPos : Vector3.Lerp(current_cPos, camPos, smooth * dt);
        Quaternion lookRot = Quaternion.LookRotation(lookTargetAdjust - current_cPos);
        Quaternion finalRot = hasLastRotation ? Quaternion.Slerp(lastCameraRotation, lookRot, rotSmooth * dt) : lookRot;
        Vector3 finalPos = current_cPos;
        BlendFromStartView(ref finalPos, ref finalRot);
        transform.SetPositionAndRotation(finalPos, finalRot);
        lastCameraRotation = finalRot;
        hasLastRotation = true;
    }

    bool CullingRayCast(Vector3 from, Vector3 to, out RaycastHit hitInfo, float distance, LayerMask cullingLayer)
    {
        Vector3 dir = to - from;
        if (dir.sqrMagnitude < 0.0001f) { hitInfo = default; return false; }
        dir.Normalize();
        float radius = targetCamera != null ? Mathf.Max(0.1f, targetCamera.nearClipPlane * 2f) : 0.2f;
        var hits = Physics.SphereCastAll(from, radius, dir, distance, cullingLayer, QueryTriggerInteraction.Ignore);
        hitInfo = default;
        float best = float.MaxValue;
        foreach (var h in hits)
        {
            if (mainTarget != null && h.collider.transform.IsChildOf(mainTarget.root)) continue;
            if (h.distance < best) { best = h.distance; hitInfo = h; }
        }
        return best < float.MaxValue;
    }

    static float ClampAngle(float angle, float min, float max)
    {
        angle = Mathf.Repeat(angle + 180f, 360f) - 180f;
        return Mathf.Clamp(angle, min, max);
    }

    void OnDrawGizmos()
    {
        if (!showGizmos) return;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(desired_cPos, 0.2f);
        Gizmos.DrawLine(lookTargetAdjust, desired_cPos);
    }

    void OnDestroy()
    {
        if (targetLookAt != null) Destroy(targetLookAt.gameObject);
    }
}
