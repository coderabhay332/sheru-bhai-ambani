using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Pools and streams pedestrians, animals, police and traffic around the player.
/// NPCs spawn in a ring outside the camera view and are recycled when far away.
/// </summary>
public class NPCManager : MonoBehaviour
{
    public static NPCManager Instance { get; private set; }

    [Header("Prefabs (procedural fallbacks used when empty)")]
    public List<GameObject> pedPrefabs = new List<GameObject>();
    public List<GameObject> gangPrefabs = new List<GameObject>();
    public List<GameObject> policePrefabs = new List<GameObject>();
    public List<GameObject> animalPrefabs = new List<GameObject>();
    public List<GameObject> trafficVehiclePrefabs = new List<GameObject>();

    [Header("Caps")]
    public int maxPeds = 20;
    public int maxVehicles = 10;
    public int maxAnimals = 5;
    public int maxPolice = 10;
    [Range(0f, 1f)] public float gangsterRatio = 0.1f;

    [Header("Streaming")]
    public float spawnRadiusMin = 35f;
    public float spawnRadiusMax = 70f;
    public float vehicleSpawnRadiusMin = 50f;
    public float vehicleSpawnRadiusMax = 90f;
    public float despawnRadius = 110f;
    public float tickInterval = 0.5f;
    public int spawnsPerTick = 2;
    public int prewarmPerType = 6;

    public Transform player;
    public IReadOnlyList<NPCBase> ActiveNPCs => active;
    public IReadOnlyList<VehicleBase> TrafficVehicles => traffic;
    public int ActivePolice { get; private set; }

    readonly List<NPCBase> active = new List<NPCBase>();
    readonly List<VehicleBase> traffic = new List<VehicleBase>();
    readonly Dictionary<string, Stack<NPCBase>> pool = new Dictionary<string, Stack<NPCBase>>();
    readonly Dictionary<string, Stack<VehicleBase>> vehiclePool = new Dictionary<string, Stack<VehicleBase>>();
    readonly Dictionary<VehicleBase, string> vehicleKeys = new Dictionary<VehicleBase, string>();
    Transform poolRoot;
    Coroutine manageRoutine;
    Camera cam;

    const string KeyPed = "ped_", KeyGang = "gang_", KeyPolice = "police_", KeyAnimal = "animal_", KeyCar = "car_";

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        poolRoot = new GameObject("NPCPool").transform;
        poolRoot.SetParent(transform, false);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Prewarms the pools and starts streaming around <paramref name="target"/>.</summary>
    public void Initialize(Transform target)
    {
        player = target;
        Prewarm();
        if (manageRoutine != null) StopCoroutine(manageRoutine);
        manageRoutine = StartCoroutine(ManageNPCsCoroutine());
    }

    void Prewarm()
    {
        for (int i = 0; i < prewarmPerType; i++)
        {
            Release(CreateNPC(KeyPed + Random.Range(0, Mathf.Max(1, pedPrefabs.Count))));
            if (i < 2) Release(CreateNPC(KeyAnimal + Random.Range(0, Mathf.Max(1, animalPrefabs.Count))));
            if (i < 3) Release(CreateNPC(KeyPolice + Random.Range(0, Mathf.Max(1, policePrefabs.Count))));
        }
    }

    // ---------------- Streaming ----------------

    IEnumerator ManageNPCsCoroutine()
    {
        var wait = new WaitForSeconds(tickInterval);
        while (true)
        {
            if (player != null)
            {
                if (cam == null) cam = Camera.main;
                DespawnFar();
                SpawnUnderCap();
            }
            yield return wait;
        }
    }

    void DespawnFar()
    {
        Vector3 p = player.position;
        float sq = despawnRadius * despawnRadius;
        for (int i = active.Count - 1; i >= 0; i--)
        {
            var n = active[i];
            if (n == null) { active.RemoveAt(i); continue; }
            if (n.Leader != null || n.Vehicle != null) continue;
            if ((n.transform.position - p).sqrMagnitude > sq) Despawn(n);
        }
        for (int i = traffic.Count - 1; i >= 0; i--)
        {
            var v = traffic[i];
            if (v == null) { traffic.RemoveAt(i); continue; }
            if (v.IsPlayerDriven) { traffic.RemoveAt(i); continue; } // stolen: no longer traffic
            if ((v.transform.position - p).sqrMagnitude > sq * 1.3f) DespawnVehicle(v);
        }
    }

    void SpawnUnderCap()
    {
        int peds = 0, animals = 0, police = 0;
        foreach (var n in active)
        {
            if (n.role == NPCRole.Animal) animals++;
            else if (n.role == NPCRole.Police) police++;
            else if (n.Vehicle == null && n.role != NPCRole.Follower) peds++;
        }
        ActivePolice = police;

        int budget = spawnsPerTick;
        while (budget > 0 && peds < maxPeds)
        {
            string key = Random.value < gangsterRatio
                ? KeyGang + Random.Range(0, Mathf.Max(1, gangPrefabs.Count))
                : KeyPed + Random.Range(0, Mathf.Max(1, pedPrefabs.Count));
            if (SpawnAt(key, spawnRadiusMin, spawnRadiusMax) == null) break;
            peds++; budget--;
        }
        if (budget > 0 && animals < maxAnimals && Random.value < 0.3f)
        {
            if (SpawnAt(KeyAnimal + Random.Range(0, Mathf.Max(1, animalPrefabs.Count)), spawnRadiusMin, spawnRadiusMax) != null) budget--;
        }
        if (budget > 0 && traffic.Count < maxVehicles) SpawnTrafficVehicle();
    }

    NPCBase SpawnAt(string key, float rMin, float rMax)
    {
        if (!TryFindSpawnPoint(rMin, rMax, out Vector3 pos)) return null;
        return Spawn(key, pos);
    }

    bool TryFindSpawnPoint(float rMin, float rMax, out Vector3 pos)
    {
        for (int i = 0; i < 10; i++)
        {
            Vector2 dir = Random.insideUnitCircle.normalized;
            float r = Random.Range(rMin, rMax);
            Vector3 candidate = player.position + new Vector3(dir.x, 0f, dir.y) * r;
            if (!NavMesh.SamplePosition(candidate, out var hit, 6f, NavMesh.AllAreas)) continue;
            if (IsVisible(hit.position) && i < 7) continue; // prefer off-screen spawns
            pos = hit.position;
            return true;
        }
        pos = Vector3.zero;
        return false;
    }

    bool IsVisible(Vector3 p)
    {
        if (cam == null) return false;
        Vector3 vp = cam.WorldToViewportPoint(p + Vector3.up);
        return vp.z > 0f && vp.x > -0.1f && vp.x < 1.1f && vp.y > -0.1f && vp.y < 1.1f;
    }

    // ---------------- Spawning API ----------------

    public NPCBase Spawn(string key, Vector3 position)
    {
        NPCBase npc = null;
        if (pool.TryGetValue(key, out var stack))
            while (stack.Count > 0 && npc == null) npc = stack.Pop();
        if (npc == null) npc = CreateNPC(key);
        if (npc == null) return null;

        npc.transform.SetParent(null);
        npc.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        npc.gameObject.SetActive(true);
        npc.ResetNPC(position);
        active.Add(npc);
        return npc;
    }

    /// <summary>Spawns a police officer out of sight near <paramref name="near"/>.</summary>
    public NPCBase SpawnPolice(Vector3 near)
    {
        if (ActivePolice >= maxPolice) return null;
        Vector3 pos = near;
        for (int i = 0; i < 10; i++)
        {
            Vector2 d = Random.insideUnitCircle.normalized * Random.Range(30f, 50f);
            Vector3 c = near + new Vector3(d.x, 0f, d.y);
            if (NavMesh.SamplePosition(c, out var hit, 6f, NavMesh.AllAreas) && (!IsVisible(hit.position) || i >= 7))
            {
                pos = hit.position;
                break;
            }
        }
        var npc = Spawn(KeyPolice + Random.Range(0, Mathf.Max(1, policePrefabs.Count)), pos);
        if (npc != null) ActivePolice++;
        return npc;
    }

    public void DespawnAllPolice(bool onlyOutOfSight)
    {
        for (int i = active.Count - 1; i >= 0; i--)
        {
            var n = active[i];
            if (n == null || n.role != NPCRole.Police) continue;
            if (onlyOutOfSight && IsVisible(n.transform.position)) continue;
            Despawn(n);
        }
    }

    public void Despawn(NPCBase npc)
    {
        if (npc == null) return;
        active.Remove(npc);
        if (npc.Vehicle != null)
        {
            var v = npc.Vehicle;
            v.ClearNPCDriver(npc);
        }
        Release(npc);
    }

    void Release(NPCBase npc)
    {
        if (npc == null) return;
        npc.gameObject.SetActive(false);
        npc.transform.SetParent(poolRoot, false);
        if (!pool.TryGetValue(npc.poolKey, out var stack)) pool[npc.poolKey] = stack = new Stack<NPCBase>();
        stack.Push(npc);
    }

    NPCBase CreateNPC(string key)
    {
        GameObject go = null;
        int idx = ParseIndex(key);
        if (key.StartsWith(KeyPed)) go = FromList(pedPrefabs, idx) ?? PrimitiveFactory.CreatePed(NPCRole.Civilian);
        else if (key.StartsWith(KeyGang)) go = FromList(gangPrefabs, idx) ?? PrimitiveFactory.CreatePed(NPCRole.Gangster);
        else if (key.StartsWith(KeyPolice)) go = FromList(policePrefabs, idx) ?? PrimitiveFactory.CreatePed(NPCRole.Police);
        else if (key.StartsWith(KeyAnimal)) go = FromList(animalPrefabs, idx) ?? PrimitiveFactory.CreateAnimal((AnimalNPCTree.AnimalKind)Random.Range(0, 3));
        if (go == null) return null;
        go.SetActive(false);
        go.transform.SetParent(poolRoot, false);
        var npc = go.GetComponent<NPCBase>();
        if (npc == null) { Debug.LogError($"[NPCManager] Prefab for {key} has no NPCBase."); Destroy(go); return null; }
        npc.poolKey = key;
        return npc;
    }

    GameObject FromList(List<GameObject> list, int idx)
    {
        if (list == null || list.Count == 0) return null;
        var prefab = list[Mathf.Clamp(idx, 0, list.Count - 1)];
        return prefab != null ? Instantiate(prefab) : null;
    }

    static int ParseIndex(string key)
    {
        int u = key.LastIndexOf('_');
        return u >= 0 && int.TryParse(key.Substring(u + 1), out int i) ? i : 0;
    }

    // ---------------- Traffic ----------------

    void SpawnTrafficVehicle()
    {
        if (!TryFindSpawnPoint(vehicleSpawnRadiusMin, vehicleSpawnRadiusMax, out Vector3 pos)) return;
        // Avoid spawning inside something.
        if (Physics.CheckBox(pos + Vector3.up * 1.2f, new Vector3(1.2f, 0.8f, 2.5f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) return;

        string key = KeyCar + Random.Range(0, Mathf.Max(1, trafficVehiclePrefabs.Count));
        VehicleBase v = null;
        if (vehiclePool.TryGetValue(key, out var stack))
            while (stack.Count > 0 && v == null) v = stack.Pop();
        if (v == null)
        {
            var prefabGo = FromList(trafficVehiclePrefabs, ParseIndex(key));
            var go = prefabGo != null ? prefabGo : PrimitiveFactory.CreateCar(PrimitiveFactory.RandomCarColor());
            v = go.GetComponent<VehicleBase>();
            if (v == null) { Destroy(go); return; }
        }
        vehicleKeys[v] = key;

        Vector3 toPlayer = player.position - pos; toPlayer.y = 0f;
        Quaternion rot = Quaternion.LookRotation(Quaternion.Euler(0f, Random.Range(-90f, 90f), 0f) * (toPlayer.sqrMagnitude > 0.1f ? toPlayer.normalized : Vector3.forward));
        v.transform.SetParent(null);
        v.transform.SetPositionAndRotation(pos + Vector3.up * 0.6f, rot);
        v.gameObject.SetActive(true);
        v.Repair();
        v.Body.isKinematic = false;
        v.Body.linearVelocity = Vector3.zero;
        v.Body.angularVelocity = Vector3.zero;

        var driver = Spawn(KeyPed + Random.Range(0, Mathf.Max(1, pedPrefabs.Count)), pos);
        if (driver != null) driver.EnterVehicleAsDriver(v);
        traffic.Add(v);
    }

    void DespawnVehicle(VehicleBase v)
    {
        traffic.Remove(v);
        if (v.NPCDriver != null) Despawn(v.NPCDriver);
        v.gameObject.SetActive(false);
        v.transform.SetParent(poolRoot, false);
        string key = vehicleKeys.TryGetValue(v, out var k) ? k : KeyCar + "0";
        if (!vehiclePool.TryGetValue(key, out var stack)) vehiclePool[key] = stack = new Stack<VehicleBase>();
        stack.Push(v);
    }

    /// <summary>Notify nearby NPCs of a loud event (gunshot, explosion).</summary>
    public void BroadcastPanic(Vector3 source, float radius)
    {
        float sq = radius * radius;
        foreach (var n in active)
            if (n != null && n.role == NPCRole.Civilian && (n.transform.position - source).sqrMagnitude < sq)
                n.Panic(source);
    }
}
