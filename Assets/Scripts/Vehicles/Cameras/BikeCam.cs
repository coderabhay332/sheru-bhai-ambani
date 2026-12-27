using UnityEngine;

/// <summary>
/// Smooth-follow camera for bikes: stays <see cref="distance"/> behind and <see cref="height"/>
/// above the bike, damped on yaw and height, and widens the field of view with speed.
/// </summary>
public class BikeCam : MonoBehaviour
{
    public Transform bikeParent;
    public GameObject camerai;
    public float distance = 5f;
    public float height = 1.8f;
    public float targetHeight = 1f;
    public float rotationDamping = 3f;
    public float heightDamping = 2f;
    [Tooltip("Extra FOV per m/s of speed.")]
    public float zoom = 0.4f;
    public float DefaultFOV = 60f;
    [Tooltip("Follow the travel direction instead of the bike's facing (swings round when reversing).")]
    public bool rotate = true;
    Vector3 rotationVector;
    public Rigidbody bikeRigid;
    public Vector3 lookAtOffset = Vector3.zero;

    Camera cam;

    void OnEnable()
    {
        if (camerai == null) camerai = gameObject;
        cam = camerai.GetComponent<Camera>();
        if (cam == null) cam = Camera.main;
        if (bikeRigid == null && bikeParent != null) bikeRigid = bikeParent.GetComponentInParent<Rigidbody>();
        if (bikeParent != null) rotationVector = new Vector3(0f, bikeParent.eulerAngles.y, 0f);
    }

    void OnDisable()
    {
        if (cam != null) cam.fieldOfView = DefaultFOV;
    }

    void LateUpdate()
    {
        if (bikeParent == null || camerai == null) return;
        Transform camT = camerai.transform;

        float wantedAngle = rotationVector.y;
        float wantedHeight = bikeParent.position.y + height;
        float currentAngle = camT.eulerAngles.y;
        float currentHeight = camT.position.y;

        currentAngle = Mathf.LerpAngle(currentAngle, wantedAngle, rotationDamping * Time.deltaTime);
        currentHeight = Mathf.Lerp(currentHeight, wantedHeight, heightDamping * Time.deltaTime);

        Quaternion rot = Quaternion.Euler(0f, currentAngle, 0f);
        Vector3 pos = bikeParent.position - rot * Vector3.forward * distance;
        pos.y = currentHeight;
        camT.position = pos;
        camT.LookAt(bikeParent.position + Vector3.up * targetHeight + bikeParent.TransformVector(lookAtOffset));

        if (cam != null && bikeRigid != null)
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, DefaultFOV + bikeRigid.linearVelocity.magnitude * zoom, Time.deltaTime * 2f);
    }

    void FixedUpdate()
    {
        if (bikeParent == null) return;
        if (!rotate || bikeRigid == null)
        {
            rotationVector.y = bikeParent.eulerAngles.y;
            return;
        }
        Vector3 local = bikeParent.InverseTransformDirection(bikeRigid.linearVelocity);
        // Reversing: look at the bike from the front so the player sees where they are going.
        rotationVector.y = local.z < -0.5f ? bikeParent.eulerAngles.y + 180f : bikeParent.eulerAngles.y;
    }
}
