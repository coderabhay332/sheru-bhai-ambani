using UnityEngine;

/// <summary>Stores the local pose of a bike's wheels so they can be put back after a blast.</summary>
[CreateAssetMenu(fileName = "BikeBlastData", menuName = "ScriptableObjects/BikeBlastData", order = 4)]
public class BikeBlastData : ScriptableObject
{
    public Vector3[] wheelPositions = new Vector3[0];
    public Quaternion[] wheelRotations = new Quaternion[0];

    public void SaveWheelTransforms(Transform[] wheelTransforms)
    {
        int n = wheelTransforms != null ? wheelTransforms.Length : 0;
        wheelPositions = new Vector3[n];
        wheelRotations = new Quaternion[n];
        for (int i = 0; i < n; i++)
        {
            if (wheelTransforms[i] == null) continue;
            wheelPositions[i] = wheelTransforms[i].localPosition;
            wheelRotations[i] = wheelTransforms[i].localRotation;
        }
    }

    public void ApplyWheelTransforms(Transform[] wheelTransforms)
    {
        if (wheelTransforms == null) return;
        int n = Mathf.Min(wheelTransforms.Length, wheelPositions.Length, wheelRotations.Length);
        for (int i = 0; i < n; i++)
        {
            if (wheelTransforms[i] == null) continue;
            wheelTransforms[i].localPosition = wheelPositions[i];
            wheelTransforms[i].localRotation = wheelRotations[i];
        }
    }
}
