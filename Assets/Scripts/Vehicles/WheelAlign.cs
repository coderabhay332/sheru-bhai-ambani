using UnityEngine;

/// <summary>Copies WheelCollider world poses onto the visual wheel meshes every frame.</summary>
public class WheelAlign : MonoBehaviour
{
    [Header("Wheel Models")]
    public Transform frontLeftWheelModel;
    public Transform frontRightWheelModel;
    public Transform rearLeftWheelModel;
    public Transform rearRightWheelModel;

    [Header("Wheel Colliders")]
    public WheelCollider frontLeftWheelCollider;
    public WheelCollider frontRightWheelCollider;
    public WheelCollider rearLeftWheelCollider;
    public WheelCollider rearRightWheelCollider;

    [Tooltip("Set when the wheel meshes are offset from their pivots (run 'Remove Offsets from child' to fix).")]
    public bool issueWithOffsets;

    void LateUpdate()
    {
        AlignWheel(frontLeftWheelCollider, frontLeftWheelModel);
        AlignWheel(frontRightWheelCollider, frontRightWheelModel);
        AlignWheel(rearLeftWheelCollider, rearLeftWheelModel);
        AlignWheel(rearRightWheelCollider, rearRightWheelModel);
    }

    void AlignWheel(WheelCollider collider, Transform model)
    {
        if (collider == null || model == null || !collider.enabled) return;
        collider.GetWorldPose(out Vector3 pos, out Quaternion rot);
        if (issueWithOffsets && model.childCount > 0)
        {
            // Pivot is off-centre: move the model so its first child (the mesh) lands on the pose.
            Transform mesh = model.GetChild(0);
            model.rotation = rot;
            model.position += pos - mesh.position;
            return;
        }
        model.SetPositionAndRotation(pos, rot);
    }

    /// <summary>
    /// Re-centres each wheel model's pivot on its mesh bounds: the model moves to the mesh centre
    /// and the children are shifted back so nothing moves visually.
    /// </summary>
    [ContextMenu("Remove Offsets from child")]
    void RemoveOffsetsFromChild()
    {
        foreach (var model in new[] { frontLeftWheelModel, frontRightWheelModel, rearLeftWheelModel, rearRightWheelModel })
        {
            if (model == null) continue;
            var renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) continue;
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            Vector3 offset = b.center - model.position;
            if (offset.sqrMagnitude < 1e-6f) continue;
            var children = new Transform[model.childCount];
            for (int i = 0; i < children.Length; i++) children[i] = model.GetChild(i);
            foreach (var c in children) c.position -= offset;
            model.position += offset;
        }
        issueWithOffsets = false;
    }
}
