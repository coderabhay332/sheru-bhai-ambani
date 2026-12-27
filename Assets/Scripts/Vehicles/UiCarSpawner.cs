using System;
using System.Collections.Generic;
using Akshat;
using UnityEngine;

/// <summary>
/// Vehicle catalogue + spawner. Spawns the selected car/bike next to the player
/// (from the mod menu, garage or at game start) and limits how many spawned vehicles exist.
/// </summary>
public class UiCarSpawner : MonoBehaviour
{
    [Serializable]
    public class VehicleEntry
    {
        public string name = "Car";
        [Tooltip("Leave empty to build a procedural vehicle.")]
        public GameObject prefab;
        public Sprite icon;
        public int price;
        public Color color = Color.red;
        [Tooltip("Procedural tuning (ignored for prefabs).")]
        public float topSpeed = 160f;
    }

    public static UiCarSpawner Instance { get; private set; }

    public List<VehicleEntry> cars = new List<VehicleEntry>();
    public List<VehicleEntry> bikes = new List<VehicleEntry>();
    public List<VehicleEntry> aircraft = new List<VehicleEntry>();
    public int maxSpawned = 3;
    public float spawnDistance = 5f;
    public Transform player;

    readonly List<VehicleBase> spawned = new List<VehicleBase>();
    public event Action<VehicleBase> OnVehicleSpawned;

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        EnsureDefaults();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void EnsureDefaults()
    {
        if (cars.Count == 0)
        {
            cars.Add(new VehicleEntry { name = "Maruti Hatch", price = 0, color = new Color(0.85f, 0.1f, 0.1f), topSpeed = 140f });
            cars.Add(new VehicleEntry { name = "Desi Taxi", price = 1500, color = new Color(0.95f, 0.8f, 0.1f), topSpeed = 150f });
            cars.Add(new VehicleEntry { name = "Thar 4x4", price = 4000, color = new Color(0.15f, 0.2f, 0.15f), topSpeed = 165f });
            cars.Add(new VehicleEntry { name = "Sports GT", price = 9000, color = new Color(0.1f, 0.35f, 0.9f), topSpeed = 220f });
        }
        if (bikes.Count == 0)
        {
            bikes.Add(new VehicleEntry { name = "Splendor", price = 0, color = new Color(0.1f, 0.1f, 0.1f), topSpeed = 110f });
            bikes.Add(new VehicleEntry { name = "Bullet 350", price = 3000, color = new Color(0.5f, 0.1f, 0.1f), topSpeed = 130f });
            bikes.Add(new VehicleEntry { name = "Superbike", price = 8000, color = new Color(0.1f, 0.8f, 0.3f), topSpeed = 200f });
        }
    }

    public List<VehicleEntry> GetList(ModMenuOptions category)
    {
        switch (category)
        {
            case ModMenuOptions.Car: return cars;
            case ModMenuOptions.Bike: return bikes;
            case ModMenuOptions.Aircraft: return aircraft;
            default: return null;
        }
    }

    public static string OwnershipKey(ModMenuOptions category, int index) => category + "_" + index;

    public bool IsOwned(ModMenuOptions category, int index)
    {
        var list = GetList(category);
        if (list == null || index < 0 || index >= list.Count) return false;
        var gm = GameManager.Instance;
        return list[index].price <= 0 || (gm != null && gm.IsOwned(OwnershipKey(category, index), false));
    }

    /// <summary>Spawns the player's selected car (GameManager.uiCarIndex).</summary>
    public VehicleBase SpawnSelectedCar()
    {
        int idx = GameManager.Instance != null ? GameManager.Instance.uiCarIndex : 0;
        return Spawn(ModMenuOptions.Car, Mathf.Clamp(idx, 0, cars.Count - 1));
    }

    public VehicleBase SpawnSelectedBike()
    {
        int idx = GameManager.Instance != null ? GameManager.Instance.uiBikeIndex : 0;
        return Spawn(ModMenuOptions.Bike, Mathf.Clamp(idx, 0, bikes.Count - 1));
    }

    public VehicleBase Spawn(ModMenuOptions category, int index)
    {
        var list = GetList(category);
        if (list == null || index < 0 || index >= list.Count) return null;
        var entry = list[index];
        if (category == ModMenuOptions.Aircraft && entry.prefab == null)
        {
            Debug.LogWarning($"[UiCarSpawner] Aircraft '{entry.name}' has no prefab assigned.");
            return null;
        }

        Vector3 pos;
        Quaternion rot;
        FindSpawnPose(out pos, out rot);

        GameObject go;
        if (entry.prefab != null) go = Instantiate(entry.prefab, pos, rot);
        else
        {
            go = category == ModMenuOptions.Bike ? PrimitiveFactory.CreateBike(entry.color) : PrimitiveFactory.CreateCar(entry.color);
            go.transform.SetPositionAndRotation(pos, rot);
            if (go.TryGetComponent<CarController>(out var car)) car.maxSpeed = entry.topSpeed;
            if (go.TryGetComponent<BikeController>(out var bike)) bike.maxSpeed = entry.topSpeed;
        }
        go.name = entry.name;
        var v = go.GetComponent<VehicleBase>();
        if (v == null) { Debug.LogError($"[UiCarSpawner] '{entry.name}' has no VehicleBase."); Destroy(go); return null; }

        spawned.Add(v);
        TrimSpawned();
        OnVehicleSpawned?.Invoke(v);
        return v;
    }

    void FindSpawnPose(out Vector3 pos, out Quaternion rot)
    {
        Transform p = player != null ? player : (FindAnyObjectByType<PlayerController>()?.transform);
        Vector3 basePos = p != null ? p.position : Vector3.zero;
        Vector3 fwd = p != null ? p.forward : Vector3.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
        fwd.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, fwd);

        Vector3[] tries = { fwd * spawnDistance, right * spawnDistance, -right * spawnDistance, -fwd * spawnDistance, fwd * spawnDistance * 2f };
        foreach (var off in tries)
        {
            Vector3 c = basePos + off;
            if (Physics.Raycast(c + Vector3.up * 20f, Vector3.down, out var hit, 40f, ~0, QueryTriggerInteraction.Ignore))
                c = hit.point;
            if (!Physics.CheckBox(c + Vector3.up * 1.3f, new Vector3(1.1f, 0.7f, 2.4f), Quaternion.LookRotation(right), ~0, QueryTriggerInteraction.Ignore))
            {
                pos = c + Vector3.up * 0.5f;
                rot = Quaternion.LookRotation(right); // side-on so the driver door faces the player
                return;
            }
        }
        pos = basePos + fwd * spawnDistance + Vector3.up * 2f;
        rot = Quaternion.LookRotation(fwd);
    }

    void TrimSpawned()
    {
        spawned.RemoveAll(v => v == null);
        while (spawned.Count > maxSpawned)
        {
            var old = spawned[0];
            spawned.RemoveAt(0);
            if (old != null && !old.IsPlayerDriven) Destroy(old.gameObject);
        }
    }
}
