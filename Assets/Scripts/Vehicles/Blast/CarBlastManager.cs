using UnityEngine;

/// <summary>Remembers wheel poses of a pooled "blast" car and reassembles it before it goes back to the pool.</summary>
public class CarBlastManager : MonoBehaviour
{
    public CarBlastData carBlastData;
    public Transform[] wheels = new Transform[0];

    Transform[] wheelParents;
    bool[] hadCollider;

    void Start()
    {
        // Wheel poses are captured by CarBlastHandler.Start before the first blast.
    }

    public void SaveWheelTransforms()
    {
        if (carBlastData == null) carBlastData = ScriptableObject.CreateInstance<CarBlastData>();
        carBlastData.SaveWheelTransforms(wheels);
        wheelParents = new Transform[wheels.Length];
        hadCollider = new bool[wheels.Length];
        for (int i = 0; i < wheels.Length; i++)
        {
            wheelParents[i] = wheels[i] != null ? wheels[i].parent : null;
            hadCollider[i] = wheels[i] != null && wheels[i].GetComponent<Collider>() != null;
        }
    }

    /// <summary>Removes blast physics from the wheels, puts them back and pools the car.</summary>
    public void ReAssambleWheels(int carID)
    {
        for (int i = 0; i < wheels.Length; i++)
        {
            var w = wheels[i];
            if (w == null) continue;
            var rb = w.GetComponent<Rigidbody>();
            if (rb != null) Destroy(rb);
            var col = w.GetComponent<Collider>();
            if (col != null && hadCollider != null && i < hadCollider.Length && !hadCollider[i]) Destroy(col);
            if (wheelParents != null && i < wheelParents.Length && wheelParents[i] != null) w.SetParent(wheelParents[i], false);
            w.gameObject.SetActive(true);
        }
        if (carBlastData != null) carBlastData.ApplyWheelTransforms(wheels);
        SavePrefabToPool(carID);
    }

    void SavePrefabToPool(int carID)
    {
        var rb = GetComponent<Rigidbody>();
        if (rb != null && !rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
        var vehicle = GetComponent<VehicleBase>();
        if (vehicle != null) vehicle.Repair();
        var spawner = FindAnyObjectByType<AICarSpawner>();
        if (spawner != null && spawner.vehiclePool.Contains(gameObject)) spawner.DeactivateCar(gameObject);
        else gameObject.SetActive(false);
    }
}
