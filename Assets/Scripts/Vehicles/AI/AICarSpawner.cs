using System.Collections;
using System.Collections.Generic;
using Akshat;
using UnityEngine;
using UnityStandardAssets.Vehicles.Car;

/// <summary>
/// Streams AI traffic around the player. Spawn points are colliders on
/// <see cref="spawnWayPointLayerMask"/> (falls back to vehicle <see cref="NPCWaypoint"/>s).
/// Vehicles come from a pool, are placed on free points out of sight at least
/// <see cref="minDistance"/> away, driven by <see cref="CarAIControl"/>/<see cref="BikeDriving"/>,
/// and returned to the pool beyond <see cref="deactivateDistance"/>.
/// </summary>
public class AICarSpawner : MonoBehaviour
{
    public VehicleType vehicleType = VehicleType.Combine;
    public int carSpawnNumber = 8;
    public List<GameObject> carPrefabs = new List<GameObject>();
    public List<GameObject> bikePrefabs = new List<GameObject>();
    public Player player;
    public int poolSize = 12;
    public float radius = 90f;
    public float checkInterval = 1.5f;
    public LayerMask spawnWayPointLayerMask;
    public float deactivateDistance = 130f;
    public float minDistance = 40f;
    public List<GameObject> vehiclePool = new List<GameObject>();
    public List<GameObject> activeVehicles = new List<GameObject>();
    public Dictionary<Vector3, bool> occupiedSpawnPoints = new Dictionary<Vector3, bool>();
    public Dictionary<GameObject, Vector3> vehicleSpawnPoints = new Dictionary<GameObject, Vector3>();
    int randomBikeIndex;
    int randomCarIndex;
    Vector3 playerPosition;
    Transform franklinTransform;
    bool initCars;
    Collider[] results = new Collider[64];
    public bool paused;
    public bool atHome;
    int vehicleSpawnCount;

    Transform poolRoot;
    Camera cam;
    readonly List<Transform> bikePath = new List<Transform>();

    void OnEnable() => Player.PlayerSetupCompleted += OnCompletePlayerSetup;

    void OnDisable() => Player.PlayerSetupCompleted -= OnCompletePlayerSetup;

    void OnCompletePlayerSetup(PlayerRequirements playerRequirements)
    {
        if (player == null) player = Player.Instance;
        franklinTransform = player != null ? player.transform : playerRequirements.transform;
        initCars = true;
    }

    void Start()
    {
        if (player == null) player = Player.Find();
        if (player != null) { franklinTransform = player.transform; initCars = true; }
        poolRoot = new GameObject("AIVehiclePool").transform;
        poolRoot.SetParent(transform, false);
        for (int i = vehiclePool.Count; i < poolSize; i++)
        {
            var v = GetVehicleRandomly();
            if (v == null) break;
        }
        StartCoroutine(ManageCarsCoroutine());
        StartCoroutine(ManagingSpawnedLocations());
    }

    void Update()
    {
        if (franklinTransform == null)
        {
            if (player == null) player = Player.Instance;
            if (player != null) { franklinTransform = player.transform; initCars = true; }
        }
        if (franklinTransform != null) playerPosition = franklinTransform.position;
        PutAwayDrivenCars();
    }

    /// <summary>Frees spawn points whose vehicle has left the area or was recycled.</summary>
    IEnumerator ManagingSpawnedLocations()
    {
        var wait = new WaitForSeconds(4f);
        while (true)
        {
            yield return wait;
            ClearList();
        }
    }

    void ClearList()
    {
        var toFree = new List<GameObject>();
        foreach (var kv in vehicleSpawnPoints)
        {
            var v = kv.Key;
            if (v == null || !v.activeInHierarchy || (v.transform.position - kv.Value).sqrMagnitude > 15f * 15f) toFree.Add(v);
        }
        foreach (var v in toFree)
        {
            if (v != null && vehicleSpawnPoints.TryGetValue(v, out var p)) occupiedSpawnPoints[p] = false;
            vehicleSpawnPoints.Remove(v);
        }
        var stale = new List<Vector3>();
        foreach (var kv in occupiedSpawnPoints) if (!kv.Value) stale.Add(kv.Key);
        foreach (var p in stale) occupiedSpawnPoints.Remove(p);
    }

    IEnumerator ManageCarsCoroutine()
    {
        float minDistanceSqr = minDistance * minDistance;
        var waitForInterval = new WaitForSeconds(checkInterval);
        while (true)
        {
            if (!initCars || franklinTransform == null) { yield return waitForInterval; continue; }
            if (cam == null) cam = Camera.main;

            if (paused || atHome)
            {
                for (int i = activeVehicles.Count - 1; i >= 0; i--) DeactivateCar(activeVehicles[i]);
                yield return waitForInterval;
                continue;
            }

            DeactivateCars(playerPosition);

            int count = spawnWayPointLayerMask.value != 0
                ? Physics.OverlapSphereNonAlloc(playerPosition, radius, results, spawnWayPointLayerMask, QueryTriggerInteraction.Collide)
                : 0;
            for (int i = 0; i < count && activeVehicles.Count < carSpawnNumber; i++)
            {
                var c = results[i];
                if (c == null) continue;
                Vector3 p = c.transform.position;
                if ((p - playerPosition).sqrMagnitude < minDistanceSqr) continue;
                if (occupiedSpawnPoints.TryGetValue(p, out bool occ) && occ) continue;
                if (!addExtraCheckBeforeActivate(c)) continue;
                ActivateCar(p, c);
            }

            if (count == 0)
            {
                // No spawn colliders in this scene: use the vehicle waypoint graph.
                var nodes = NPCWaypoint.All;
                for (int i = 0; i < nodes.Count && activeVehicles.Count < carSpawnNumber; i++)
                {
                    var w = nodes[(i + vehicleSpawnCount) % nodes.Count];
                    if (w == null || !w.forVehicles) continue;
                    Vector3 p = w.transform.position;
                    float sq = (p - playerPosition).sqrMagnitude;
                    if (sq < minDistanceSqr || sq > radius * radius) continue;
                    if (occupiedSpawnPoints.TryGetValue(p, out bool occ) && occ) continue;
                    if (IsVisible(p) || CheckCarExistance(p)) continue;
                    ActivateAtWaypoint(p, w);
                }
            }
            yield return waitForInterval;
        }
    }

    bool addExtraCheckBeforeActivate(Collider collider)
    {
        Vector3 p = collider.transform.position;
        if (IsVisible(p)) return false;
        if (CheckCarExistance(p)) return false;
        // Something (a parked car, a wall) occupies the spot.
        int mask = ~spawnWayPointLayerMask.value;
        return !Physics.CheckBox(p + Vector3.up * 1.2f, new Vector3(1.1f, 0.8f, 2.4f), collider.transform.rotation, mask, QueryTriggerInteraction.Ignore);
    }

    bool IsVisible(Vector3 p)
    {
        if (cam == null) return false;
        Vector3 vp = cam.WorldToViewportPoint(p + Vector3.up);
        return vp.z > 0f && vp.z < radius && vp.x > -0.1f && vp.x < 1.1f && vp.y > -0.1f && vp.y < 1.1f;
    }

    void ActivateCar(Vector3 spawnPosition, Collider collider)
    {
        var vehicle = GetVehicle();
        if (vehicle == null) return;
        bool isBike = vehicle.GetComponent<BikeDetails>() != null || vehicle.GetComponent<BikeController>() != null || vehicle.GetComponent<BikeDriving>() != null;
        var wp = collider.GetComponent<NPCWaypoint>();
        if (isBike)
        {
            BuildPath(wp, collider.transform);
            SetupBike(vehicle, bikePath, 0);
        }
        else SetupCar(vehicle, collider, 0);
        Register(vehicle, spawnPosition);
    }

    void ActivateAtWaypoint(Vector3 spawnPosition, NPCWaypoint wp)
    {
        var vehicle = GetVehicle();
        if (vehicle == null) return;
        bool isBike = vehicle.GetComponent<BikeDetails>() != null || vehicle.GetComponent<BikeController>() != null || vehicle.GetComponent<BikeDriving>() != null;
        var next = wp.GetNext(null);
        Quaternion rot = next != null ? Quaternion.LookRotation(Flat(next.transform.position - wp.transform.position)) : wp.transform.rotation;
        Place(vehicle, spawnPosition, rot);
        if (isBike)
        {
            BuildPath(wp, wp.transform);
            ConfigureBikeAI(vehicle, bikePath);
        }
        else ConfigureCarAI(vehicle, next != null ? next.transform : wp.transform);
        Register(vehicle, spawnPosition);
    }

    void Register(GameObject vehicle, Vector3 spawnPosition)
    {
        if (!activeVehicles.Contains(vehicle)) activeVehicles.Add(vehicle);
        occupiedSpawnPoints[spawnPosition] = true;
        vehicleSpawnPoints[vehicle] = spawnPosition;
        vehicleSpawnCount++;
    }

    void BuildPath(NPCWaypoint start, Transform fallback)
    {
        bikePath.Clear();
        if (start == null) { bikePath.Add(fallback); return; }
        NPCWaypoint prev = null, cur = start;
        for (int i = 0; i < 12 && cur != null; i++)
        {
            bikePath.Add(cur.transform);
            var next = cur.GetNext(prev);
            prev = cur;
            cur = next;
        }
    }

    void DeactivateCars(Vector3 playerPosition)
    {
        float sq = deactivateDistance * deactivateDistance;
        for (int i = activeVehicles.Count - 1; i >= 0; i--)
        {
            var v = activeVehicles[i];
            if (v == null) { activeVehicles.RemoveAt(i); continue; }
            var vb = v.GetComponent<VehicleBase>();
            if (vb != null && vb.IsPlayerDriven) continue;
            if ((v.transform.position - playerPosition).sqrMagnitude > sq) DeactivateCar(v);
        }
    }

    void SetupCar(GameObject vehicle, Collider collider, int waypointIndex)
    {
        Transform spawn = collider.transform;
        var wp = collider.GetComponent<NPCWaypoint>();
        Transform target = spawn;
        if (wp != null)
        {
            var next = wp.GetNext(null);
            if (next != null) target = next.transform;
        }
        Quaternion rot = target != spawn ? Quaternion.LookRotation(Flat(target.position - spawn.position)) : spawn.rotation;
        Place(vehicle, spawn.position, rot);
        ConfigureCarAI(vehicle, target);
    }

    void SetupBike(GameObject vehicle, List<Transform> path, int waypointIndex)
    {
        Transform start = path.Count > 0 ? path[Mathf.Clamp(waypointIndex, 0, path.Count - 1)] : null;
        if (start == null) return;
        Transform next = path.Count > waypointIndex + 1 ? path[waypointIndex + 1] : null;
        Quaternion rot = next != null ? Quaternion.LookRotation(Flat(next.position - start.position)) : start.rotation;
        Place(vehicle, start.position, rot);
        ConfigureBikeAI(vehicle, path);
    }

    void Place(GameObject vehicle, Vector3 position, Quaternion rotation)
    {
        vehicle.transform.SetParent(null);
        vehicle.transform.SetPositionAndRotation(position + Vector3.up * 0.5f, rotation);
        vehicle.SetActive(true);
        var vb = vehicle.GetComponent<VehicleBase>();
        if (vb != null) vb.Repair();
        var rb = vehicle.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
    }

    void ConfigureCarAI(GameObject vehicle, Transform target)
    {
        var ai = vehicle.GetComponent<CarAIControl>();
        if (ai == null) ai = vehicle.AddComponent<CarAIControl>();
        ai.enabled = true;
        ai.SetTarget(target);
    }

    void ConfigureBikeAI(GameObject vehicle, List<Transform> path)
    {
        var bd = vehicle.GetComponent<BikeDriving>();
        if (bd != null)
        {
            bd.waypointsContainer = new List<Transform>(path);
            bd.currentWaypoint = Mathf.Min(1, path.Count - 1);
            bd.navigationType = BikeDriving.NavigationType.Waypoints;
            bd.ChangeBikeState(BikeDriving.BikeAIState.Driving);
            return;
        }
        // BikeController (or other VehicleBase) bikes use the generic AI driver toward the next node.
        ConfigureCarAI(vehicle, path.Count > 1 ? path[1] : path[0]);
    }

    public void SetPaused(bool value) => paused = value;

    public void SetAtHome(bool value) => atHome = value;

    /// <summary>A car the player drives stops being traffic (it is never pooled while in use).</summary>
    void PutAwayDrivenCars()
    {
        for (int i = activeVehicles.Count - 1; i >= 0; i--)
        {
            var v = activeVehicles[i];
            if (v == null) continue;
            var vb = v.GetComponent<VehicleBase>();
            if (vb == null || !vb.IsPlayerDriven) continue;
            var ai = v.GetComponent<CarAIControl>();
            if (ai != null) ai.enabled = false;
            var bd = v.GetComponent<BikeDriving>();
            if (bd != null && bd.bikeAIState == BikeDriving.BikeAIState.Driving) bd.bikeAIState = BikeDriving.BikeAIState.Idle;
            activeVehicles.RemoveAt(i);
            vehiclePool.Remove(v);
            if (vehicleSpawnPoints.TryGetValue(v, out var p)) { occupiedSpawnPoints[p] = false; vehicleSpawnPoints.Remove(v); }
        }
    }

    /// <summary>Permanently removes a vehicle (destroyed/stolen) and replaces it in the pool.</summary>
    public void RemoveVehicleFromPool(GameObject vehicle)
    {
        if (vehicle == null) return;
        DeactivateCar(vehicle);
        vehiclePool.Remove(vehicle);
        Destroy(vehicle);
        if (vehiclePool.Count < poolSize) GetVehicleRandomly();
    }

    public void DeactivateCar(GameObject vehicle)
    {
        if (vehicle == null) return;
        var vb = vehicle.GetComponent<VehicleBase>();
        if (vb != null && vb.IsPlayerDriven) return;
        if (vb != null && vb.NPCDriver != null) vb.EjectNPCDriver(vehicle.transform.position);
        var ai = vehicle.GetComponent<CarAIControl>();
        if (ai != null) ai.SetTarget(null);
        var bd = vehicle.GetComponent<BikeDriving>();
        if (bd != null) bd.ChangeBikeState(BikeDriving.BikeAIState.Idle);
        vehicle.SetActive(false);
        if (poolRoot != null) vehicle.transform.SetParent(poolRoot, false);
        activeVehicles.Remove(vehicle);
        if (vehicleSpawnPoints.TryGetValue(vehicle, out var p))
        {
            occupiedSpawnPoints[p] = false;
            vehicleSpawnPoints.Remove(vehicle);
        }
    }

    bool CheckCarExistance(Vector3 spawnPosition)
    {
        foreach (var v in activeVehicles)
            if (v != null && (v.transform.position - spawnPosition).sqrMagnitude < 8f * 8f) return true;
        return false;
    }

    /// <summary>An inactive pooled vehicle matching <see cref="vehicleType"/> (creates one if the pool allows).</summary>
    public GameObject GetVehicle()
    {
        bool wantBike = vehicleType == VehicleType.Bike || vehicleType == VehicleType.Combine && Random.value < 0.3f;
        GameObject fallback = null;
        foreach (var v in vehiclePool)
        {
            if (v == null || v.activeInHierarchy) continue;
            bool isBike = v.GetComponent<BikeDetails>() != null || v.GetComponent<BikeController>() != null || v.GetComponent<BikeDriving>() != null;
            if (isBike == wantBike) return v;
            if (fallback == null && vehicleType == VehicleType.Combine) fallback = v;
        }
        if (fallback != null) return fallback;
        if (vehiclePool.Count < poolSize) return wantBike ? InstantiateAndCustomizeBike() : InstantiateAndCustomizeCar();
        return null;
    }

    public GameObject GetVehicleRandomly()
    {
        bool bike = vehicleType == VehicleType.Bike || vehicleType == VehicleType.Combine && Random.value < 0.3f;
        var v = bike ? InstantiateAndCustomizeBike() : InstantiateAndCustomizeCar();
        if (v == null) v = bike ? InstantiateAndCustomizeCar() : InstantiateAndCustomizeBike();
        return v;
    }

    GameObject InstantiateAndCustomizeCar()
    {
        GameObject go;
        if (carPrefabs != null && carPrefabs.Count > 0)
        {
            randomCarIndex = Random.Range(0, carPrefabs.Count);
            var prefab = carPrefabs[randomCarIndex];
            if (prefab == null) return null;
            go = Instantiate(prefab);
        }
        else go = PrimitiveFactory.CreateCar(PrimitiveFactory.RandomCarColor());
        go.SetActive(false);
        if (poolRoot != null) go.transform.SetParent(poolRoot, false);
        CustomizeMaterials(go, null, go.GetComponent<CarDetails>(), true);
        vehiclePool.Add(go);
        return go;
    }

    GameObject InstantiateAndCustomizeBike()
    {
        GameObject go;
        if (bikePrefabs != null && bikePrefabs.Count > 0)
        {
            randomBikeIndex = Random.Range(0, bikePrefabs.Count);
            var prefab = bikePrefabs[randomBikeIndex];
            if (prefab == null) return null;
            go = Instantiate(prefab);
        }
        else if (vehicleType == VehicleType.Bike) go = PrimitiveFactory.CreateBike(PrimitiveFactory.RandomCarColor());
        else return null;
        go.SetActive(false);
        if (poolRoot != null) go.transform.SetParent(poolRoot, false);
        CustomizeMaterials(go, go.GetComponent<BikeDetails>(), null, false);
        vehiclePool.Add(go);
        return go;
    }

    /// <summary>Gives each pooled vehicle a random paint colour on its body renderers.</summary>
    void CustomizeMaterials(GameObject vehicle, BikeDetails bikeDetails, CarDetails carDetails, bool isCar = false)
    {
        if (carDetails != null && carDetails.keepOwnLook) return;
        Color c = PrimitiveFactory.RandomCarColor();
        var block = new MaterialPropertyBlock();
        IEnumerable<Renderer> renderers;
        if (isCar && carDetails != null && carDetails.carBodyRenderers != null && carDetails.carBodyRenderers.Count > 0) renderers = carDetails.carBodyRenderers;
        else
        {
            // Largest mesh is almost always the body shell.
            Renderer best = null;
            float bestSize = 0f;
            foreach (var r in vehicle.GetComponentsInChildren<MeshRenderer>(true))
            {
                float s = r.bounds.size.sqrMagnitude;
                if (s > bestSize) { bestSize = s; best = r; }
            }
            renderers = best != null ? new[] { best } : new Renderer[0];
        }
        foreach (var r in renderers)
        {
            if (r == null) continue;
            r.GetPropertyBlock(block);
            block.SetColor("_BaseColor", c);
            block.SetColor("_Color", c);
            r.SetPropertyBlock(block);
        }
    }

    static Vector3 Flat(Vector3 v)
    {
        v.y = 0f;
        return v.sqrMagnitude > 0.0001f ? v : Vector3.forward;
    }
}
