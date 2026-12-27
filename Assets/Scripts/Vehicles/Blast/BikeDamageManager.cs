using System.Collections.Generic;
using Akshat;
using UnityEngine;

/// <summary>
/// Swaps a destroyed bike for a pooled "blast" copy (with <see cref="BikeDamageSystem"/>) and
/// triggers its explosion. Wrecks are recycled per bike ID.
/// </summary>
public class BikeDamageManager : MonoBehaviour
{
    public List<GameObject> blastBikePrefabs = new List<GameObject>();
    public CollisionCase collisionCase;
    public CarBlastHandler carBlastHandler;
    public CarBlastManager carBlastManager;
    public static BikeDamageManager Instance;

    readonly Dictionary<int, Stack<GameObject>> pool = new Dictionary<int, Stack<GameObject>>();

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        if (collisionCase == null) collisionCase = FindAnyObjectByType<CollisionCase>();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Hides the drivable bike at <paramref name="_transform"/> and blows up a wreck copy in its place.</summary>
    public void DestroyBike(Transform _transform, int bikeID)
    {
        if (_transform == null) return;
        var vehicle = _transform.GetComponent<VehicleBase>();
        if (vehicle != null && vehicle.PlayerDriver != null) vehicle.PlayerDriver.ForceExitVehicle();
        if (vehicle != null && vehicle.NPCDriver != null) vehicle.EjectNPCDriver(_transform.position);
        if (collisionCase != null) collisionCase.OnTriggerExitBike();

        var wreck = GetBike(bikeID);
        if (wreck == null)
        {
            // No wreck prefab: blast the bike itself.
            var details = _transform.GetComponent<BikeDetails>();
            var blast = _transform.GetComponent<BikeBlast>();
            if (blast != null && details != null) blast.BlastBike(details);
            return;
        }
        var srcRb = _transform.GetComponent<Rigidbody>();
        wreck.transform.SetPositionAndRotation(_transform.position, _transform.rotation);
        wreck.SetActive(true);
        var wreckRb = wreck.GetComponent<Rigidbody>();
        if (wreckRb != null && srcRb != null) wreckRb.linearVelocity = srcRb.linearVelocity;
        _transform.gameObject.SetActive(false);

        var system = wreck.GetComponent<BikeDamageSystem>();
        if (system == null) system = wreck.AddComponent<BikeDamageSystem>();
        system.BlastBike(bikeID);
    }

    /// <summary>Returns an inactive wreck for <paramref name="bikeID"/>, creating one if the pool is empty.</summary>
    public GameObject GetBike(int bikeID)
    {
        if (pool.TryGetValue(bikeID, out var stack))
            while (stack.Count > 0)
            {
                var g = stack.Pop();
                if (g != null) return g;
            }
        if (blastBikePrefabs == null || blastBikePrefabs.Count == 0) return null;
        var prefab = blastBikePrefabs[Mathf.Abs(bikeID) % blastBikePrefabs.Count];
        if (prefab == null) return null;
        var inst = Instantiate(prefab);
        inst.SetActive(false);
        return inst;
    }

    public void SavePrefabToPool(Transform _transform, int bikeID)
    {
        if (_transform == null) return;
        _transform.gameObject.SetActive(false);
        if (!pool.TryGetValue(bikeID, out var stack)) pool[bikeID] = stack = new Stack<GameObject>();
        if (!stack.Contains(_transform.gameObject)) stack.Push(_transform.gameObject);
    }
}
