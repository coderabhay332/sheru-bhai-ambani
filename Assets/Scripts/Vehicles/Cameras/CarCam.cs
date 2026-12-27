using UnityEngine;

/// <summary>
/// Chase camera for cars. The rig (this transform) is detached from the car and follows it with
/// lag; above <see cref="rotationThreshold"/> it turns toward the velocity vector, otherwise toward
/// the car's forward. Player look input orbits the rig; after <see cref="returnToDefaultTime"/>
/// seconds without input it eases back behind the car.
/// </summary>
public class CarCam : MonoBehaviour
{
    Transform rootNode;
    Transform carCam;
    Transform car;
    Rigidbody carPhysics;

    [Tooltip("If car speed is below this value, then the camera will default to looking forwards.")]
    public float rotationThreshold = 1f;
    [Tooltip("How closely the camera follows the car's position. The lower the value, the more the camera will lag behind.")]
    public float cameraStickiness = 10f;
    [Tooltip("How closely the camera matches the car's velocity vector. The lower the value, the smoother the camera rotations, but too much results in not being able to see where you're going.")]
    public float cameraRotationSpeed = 5f;
    [Tooltip("Time in seconds after which the camera returns to the default position.")]
    public float returnToDefaultTime = 2f;

    float idleTime;
    bool isRotating;
    Quaternion initialRotation;

    [Tooltip("Degrees per unit of look input when orbiting manually.")]
    public float lookSensitivity = 0.15f;
    float orbitYaw;

    void Awake()
    {
        rootNode = transform;
        var cam = GetComponentInChildren<Camera>(true);
        carCam = cam != null ? cam.transform : (transform.childCount > 0 ? transform.GetChild(0) : transform);
        car = rootNode.parent;
        if (car != null) carPhysics = car.GetComponentInParent<Rigidbody>();
    }

    void Start()
    {
        initialRotation = carCam.localRotation;
        rootNode.parent = null; // follow with lag instead of being rigidly attached
    }

    /// <summary>Retargets the rig to another car at runtime.</summary>
    public void SetTarget(Transform target)
    {
        car = target;
        carPhysics = target != null ? target.GetComponentInParent<Rigidbody>() : null;
        if (car != null) rootNode.SetPositionAndRotation(car.position, Quaternion.LookRotation(Flat(car.forward)));
    }

    void Update()
    {
        Vector2 look = GameInput.Initialized ? GameInput.LookValue : Vector2.zero;
        if (look.sqrMagnitude > 0.01f)
        {
            isRotating = true;
            idleTime = 0f;
            orbitYaw += look.x * lookSensitivity;
        }
        else
        {
            idleTime += Time.deltaTime;
            if (idleTime >= returnToDefaultTime) isRotating = false;
        }
        if (!isRotating) orbitYaw = Mathf.LerpAngle(orbitYaw, 0f, Time.deltaTime * cameraRotationSpeed);
        carCam.localRotation = initialRotation;
    }

    void FixedUpdate()
    {
        if (car == null) return;
        rootNode.position = Vector3.Lerp(rootNode.position, car.position, cameraStickiness * Time.fixedDeltaTime);

        Vector3 dir = Flat(car.forward);
        if (carPhysics != null)
        {
            Vector3 v = Flat(carPhysics.linearVelocity);
            // Above the threshold the camera looks along the travel direction.
            if (v.magnitude > rotationThreshold) dir = v.normalized;
        }
        if (dir.sqrMagnitude < 0.0001f) return;
        Quaternion target = Quaternion.LookRotation(dir) * Quaternion.Euler(0f, orbitYaw, 0f);
        rootNode.rotation = Quaternion.Slerp(rootNode.rotation, target, cameraRotationSpeed * Time.fixedDeltaTime);
    }

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v;
    }
}
