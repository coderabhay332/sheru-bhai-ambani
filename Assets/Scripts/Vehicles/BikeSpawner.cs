using System;
using System.Collections;
using System.Collections.Generic;
using Akshat;
using UnityEngine;

/// <summary>
/// Spawns a chosen bike next to the player (or at a given transform). The previous spawned bike is
/// removed unless someone is riding it. Bikes are placed kinematic for a frame, then physics is
/// re-enabled so they never spawn inside the ground.
/// </summary>
public class BikeSpawner : MonoBehaviour
{
    Player player;
    [Tooltip("Resources paths of spawnable bikes (used when allBikesList is empty).")]
    public List<string> allBikeNames = new List<string>();
    [Tooltip("Spawnable bike prefabs.")]
    public List<GameObject> allBikesList = new List<GameObject>();
    GameObject currentBike;
    float spawnHeight = 0.6f;
    public float spawnDistance = 4f;
    public LayerMask groundLayer = ~0;
    Material bikeBodyMaterial;
    Renderer[] bikeRenderers;
    public Vector3 bikeSpawnPoint;
    public Quaternion bikeSpawnRotation = Quaternion.identity;
    public List<GameObject> npcDriverPrefabs = new List<GameObject>();

    public int BikeCount => allBikesList.Count > 0 ? allBikesList.Count : allBikeNames.Count;

    public GameObject BikePrefab(int index)
    {
        if (allBikesList.Count > 0) return allBikesList[Mathf.Clamp(index, 0, allBikesList.Count - 1)];
        if (allBikeNames.Count > 0) return Resources.Load<GameObject>(allBikeNames[Mathf.Clamp(index, 0, allBikeNames.Count - 1)]);
        return null;
    }

    void Start()
    {
        player = Player.Instance != null ? Player.Instance : Player.Find();
    }

    /// <summary>Spawns bike <paramref name="index"/>. With <paramref name="isBikeType"/> it is placed exactly at <paramref name="haveTransform"/>.</summary>
    public void SpawnBikeByIndex(int index, Transform haveTransform, bool isBikeType = false, GameObject propsObjectInstance = null, int ID = -1)
    {
        var prefab = BikePrefab(index);
        if (prefab == null)
        {
            Debug.LogWarning($"[BikeSpawner] No bike prefab at index {index}.");
            return;
        }
        SpawnBike(prefab, haveTransform, isBikeType, propsObjectInstance, ID < 0 ? index : ID, null);
    }

    /// <summary>Spawns <paramref name="template"/> and replaces its body mesh/material with <paramref name="body"/>'s.</summary>
    public bool SpawnCustomBike(GameObject template, GameObject body, Action<GameObject> onReady)
    {
        if (template == null) return false;
        SpawnBike(template, null, false, null, -1, bike =>
        {
            if (body != null)
            {
                var srcRenderer = body.GetComponentInChildren<MeshRenderer>();
                var srcFilter = body.GetComponentInChildren<MeshFilter>();
                bikeRenderers = bike.GetComponentsInChildren<MeshRenderer>();
                Renderer largest = null;
                float size = 0f;
                foreach (var r in bikeRenderers)
                {
                    float s = r.bounds.size.sqrMagnitude;
                    if (s > size) { size = s; largest = r; }
                }
                if (largest != null && srcRenderer != null)
                {
                    bikeBodyMaterial = srcRenderer.sharedMaterial;
                    largest.sharedMaterial = bikeBodyMaterial;
                    var dstFilter = largest.GetComponent<MeshFilter>();
                    if (dstFilter != null && srcFilter != null) dstFilter.sharedMesh = srcFilter.sharedMesh;
                }
            }
            onReady?.Invoke(bike);
        });
        return true;
    }

    void SpawnBike(GameObject prefab, Transform haveTransform, bool isBikeType, GameObject propsObjectInstance, int ID, Action<GameObject> onReady)
    {
        if (player == null) player = Player.Find();
        if (currentBike != null)
        {
            var vb = currentBike.GetComponent<VehicleBase>();
            if (vb == null || !vb.IsOccupied) Destroy(currentBike);
        }

        Vector3 pos;
        Quaternion rot;
        if (isBikeType && haveTransform != null)
        {
            pos = haveTransform.position;
            rot = haveTransform.rotation;
        }
        else
        {
            Transform origin = haveTransform != null ? haveTransform : player != null ? player.transform : transform;
            pos = GetValidSpawnPosition(origin.forward);
            rot = Quaternion.LookRotation(Vector3.ProjectOnPlane(origin.right, Vector3.up).normalized);
        }
        bikeSpawnPoint = pos;
        bikeSpawnRotation = rot;

        var bike = Instantiate(prefab, pos, rot);
        bike.SetActive(true);
        currentBike = bike;
        var rb = bike.GetComponent<Rigidbody>();
        StartCoroutine(ReenableCar(bike, rb, haveTransform, isBikeType, propsObjectInstance, ID, onReady));
    }

    /// <summary>Ground point <see cref="spawnDistance"/> in front of the player, avoiding obstacles.</summary>
    Vector3 GetValidSpawnPosition(Vector3 forward)
    {
        Vector3 origin = player != null ? player.transform.position : transform.position;
        forward = Vector3.ProjectOnPlane(forward, Vector3.up);
        if (forward.sqrMagnitude < 0.01f) forward = Vector3.forward;
        forward.Normalize();
        Vector3[] dirs = { forward, Quaternion.Euler(0f, 45f, 0f) * forward, Quaternion.Euler(0f, -45f, 0f) * forward, -forward };
        foreach (var d in dirs)
        {
            Vector3 p = origin + d * spawnDistance + Vector3.up * 5f;
            if (!Physics.Raycast(p, Vector3.down, out var hit, 15f, groundLayer, QueryTriggerInteraction.Ignore)) continue;
            Vector3 candidate = hit.point + Vector3.up * spawnHeight;
            if (Physics.CheckBox(candidate + Vector3.up * 0.4f, new Vector3(0.4f, 0.5f, 1.1f), Quaternion.LookRotation(d), ~groundLayer.value, QueryTriggerInteraction.Ignore)) continue;
            return candidate;
        }
        return origin + forward * spawnDistance + Vector3.up * spawnHeight;
    }

    IEnumerator ReenableCar(GameObject bike, Rigidbody bikeRB, Transform haveTransform, bool isBikeType = false, GameObject propsObjectInstance = null, int ID = -1, Action<GameObject> onReady = null)
    {
        if (bikeRB != null)
        {
            bikeRB.isKinematic = true;
            bikeRB.linearVelocity = Vector3.zero;
            bikeRB.angularVelocity = Vector3.zero;
        }
        yield return new WaitForFixedUpdate();
        if (bike == null) yield break;
        SetBikeTransform(bike, bikeSpawnPoint, bikeSpawnRotation, ID);

        if (propsObjectInstance != null)
        {
            propsObjectInstance.transform.SetParent(bike.transform, false);
            propsObjectInstance.transform.localPosition = Vector3.up * 0.8f;
            propsObjectInstance.transform.localRotation = Quaternion.identity;
            propsObjectInstance.SetActive(true);
        }

        // Optional NPC rider for bikes placed as world props.
        if (isBikeType && npcDriverPrefabs.Count > 0 && haveTransform != null)
        {
            var vb = bike.GetComponent<VehicleBase>();
            var driverPrefab = npcDriverPrefabs[UnityEngine.Random.Range(0, npcDriverPrefabs.Count)];
            if (vb != null && driverPrefab != null)
            {
                var driverGo = Instantiate(driverPrefab, bike.transform.position, bike.transform.rotation);
                var ped = driverGo.GetComponent<NPCBase>();
                if (ped != null) ped.EnterVehicleAsDriver(vb);
            }
        }

        yield return new WaitForFixedUpdate();
        if (bike == null) yield break;
        if (bikeRB != null) bikeRB.isKinematic = false;
        var details = bike.GetComponent<BikeDetails>();
        if (details != null) details.ReadyBikeForDriving();
        onReady?.Invoke(bike);
    }

    public void SetBikeTransform(GameObject bike, Vector3 bikeSpawnPosition, Quaternion bikeSpawnRotation, int ID = -1)
    {
        if (bike == null) return;
        bike.transform.SetPositionAndRotation(bikeSpawnPosition, bikeSpawnRotation);
        var details = bike.GetComponent<BikeDetails>();
        if (details != null && ID >= 0) details.bikeIndex = ID;
    }
}
