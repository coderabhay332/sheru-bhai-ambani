using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Stunt park: keeps a stunt car parked at each spawn point (infinite nitro) and respawns
/// cars that are destroyed, flipped, or abandoned far from their pad. Builds a ramp course
/// if no spawn points are assigned.
/// </summary>
public class StuntCarSpawner : MonoBehaviour
{
    public GameObject stuntCarPrefab;
    public Transform[] spawnPoints;
    public float respawnDelay = 5f;
    [Tooltip("Abandoned cars farther than this from their pad are returned.")]
    public float abandonDistance = 80f;
    public float checkInterval = 2f;
    public bool buildRampCourse = true;
    public Color[] colors = { new Color(1f, 0.4f, 0f), new Color(0.9f, 0f, 0.6f), new Color(0f, 0.8f, 0.9f) };

    readonly Dictionary<Transform, CarController> cars = new Dictionary<Transform, CarController>();
    readonly HashSet<Transform> pending = new HashSet<Transform>();

    void Start()
    {
        if ((spawnPoints == null || spawnPoints.Length == 0) && buildRampCourse) BuildCourse();
        foreach (var p in spawnPoints) if (p != null) SpawnAt(p);
        StartCoroutine(Monitor());
    }

    void BuildCourse()
    {
        var pads = new List<Transform>();
        for (int i = 0; i < 3; i++)
        {
            var pad = new GameObject("StuntPad_" + i).transform;
            pad.SetParent(transform, false);
            pad.localPosition = new Vector3(-8f + i * 8f, 0.5f, -30f);
            pads.Add(pad);
        }
        spawnPoints = pads.ToArray();

        // Ramps of increasing height and a landing platform.
        for (int i = 0; i < 3; i++)
        {
            var ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.name = "Ramp_" + i;
            ramp.transform.SetParent(transform, false);
            float h = 1.5f + i * 1.2f;
            ramp.transform.localPosition = new Vector3(-8f + i * 8f, h * 0.5f, 10f);
            ramp.transform.localRotation = Quaternion.Euler(-15f - i * 4f, 0f, 0f);
            ramp.transform.localScale = new Vector3(6f, 0.5f, 14f);
            PrimitiveFactory.Tint(ramp, new Color(0.9f, 0.75f, 0.1f));
        }
        var landing = GameObject.CreatePrimitive(PrimitiveType.Cube);
        landing.name = "Landing";
        landing.transform.SetParent(transform, false);
        landing.transform.localPosition = new Vector3(0f, 1.5f, 45f);
        landing.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
        landing.transform.localScale = new Vector3(30f, 0.5f, 30f);
        PrimitiveFactory.Tint(landing, new Color(0.4f, 0.4f, 0.45f));
    }

    void SpawnAt(Transform pad)
    {
        GameObject go = stuntCarPrefab != null
            ? Instantiate(stuntCarPrefab, pad.position, pad.rotation)
            : PrimitiveFactory.CreateCar(colors[Random.Range(0, colors.Length)]);
        go.transform.SetPositionAndRotation(pad.position, pad.rotation);
        go.name = "StuntCar_" + pad.name;
        var car = go.GetComponent<CarController>();
        if (car == null) { Destroy(go); return; }
        car.nitro.enabled = true;
        car.nitro.infiniteCharges = true;
        car.maxSpeed = Mathf.Max(car.maxSpeed, 200f);
        car.maxMotorTorque *= 1.3f;
        cars[pad] = car;
    }

    IEnumerator Monitor()
    {
        var wait = new WaitForSeconds(checkInterval);
        while (true)
        {
            yield return wait;
            foreach (var pad in spawnPoints)
            {
                if (pad == null || pending.Contains(pad)) continue;
                cars.TryGetValue(pad, out var car);
                bool needs = car == null || car.IsDestroyed ||
                             (!car.IsOccupied && Vector3.Dot(car.transform.up, Vector3.up) < 0.2f) ||
                             (!car.IsOccupied && Vector3.Distance(car.transform.position, pad.position) > abandonDistance);
                if (needs) StartCoroutine(Respawn(pad, car));
            }
        }
    }

    IEnumerator Respawn(Transform pad, CarController old)
    {
        pending.Add(pad);
        yield return new WaitForSeconds(respawnDelay);
        if (old != null && !old.IsOccupied) Destroy(old.gameObject);
        else if (old != null && old.IsOccupied) { pending.Remove(pad); yield break; }
        SpawnAt(pad);
        pending.Remove(pad);
    }
}
