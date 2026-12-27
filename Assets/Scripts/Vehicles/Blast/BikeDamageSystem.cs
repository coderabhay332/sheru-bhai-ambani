using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lives on the pooled "blast" version of a bike. Throws the wheels and frame apart, then
/// reassembles and returns the wreck to <see cref="BikeDamageManager"/>'s pool.
/// </summary>
public class BikeDamageSystem : MonoBehaviour
{
    public BikeBlastData bikeBlastData;
    public List<Transform> wheels = new List<Transform>();
    public GameObject explosiveVehicleParent;
    public AudioClip blastClip;
    AudioSource audioSource;
    public Rigidbody _rigidbody;
    public float explosionForce = 500f;
    public float explosionRadius = 4f;
    public float torqueMultiplier = 2f;
    public Vector3 explosionOffset = new Vector3(0f, -0.3f, 0f);

    [Tooltip("Seconds the wreck stays before it is reassembled and pooled.")]
    public float reassembleDelay = 6f;

    readonly List<Transform> wheelParents = new List<Transform>();
    readonly List<bool> hadCollider = new List<bool>();
    bool blasted;

    void Start()
    {
        audioSource = GetComponent<AudioSource>();
        if (_rigidbody == null) _rigidbody = GetComponent<Rigidbody>();
        if (bikeBlastData == null) bikeBlastData = ScriptableObject.CreateInstance<BikeBlastData>();
        bikeBlastData.SaveWheelTransforms(wheels.ToArray());
        wheelParents.Clear();
        hadCollider.Clear();
        foreach (var w in wheels)
        {
            wheelParents.Add(w != null ? w.parent : null);
            hadCollider.Add(w != null && w.GetComponent<Collider>() != null);
        }
    }

    void OnEnable()
    {
        blasted = false;
        if (_rigidbody == null) _rigidbody = GetComponent<Rigidbody>();
        if (_rigidbody != null) { _rigidbody.isKinematic = false; _rigidbody.linearVelocity = Vector3.zero; _rigidbody.angularVelocity = Vector3.zero; }
    }

    public void BlastBike(int bikeID = 0)
    {
        if (blasted) return;
        blasted = true;
        if (explosiveVehicleParent != null) explosiveVehicleParent.SetActive(true);
        if (blastClip != null)
        {
            if (audioSource != null) audioSource.PlayOneShot(blastClip);
            else AudioSource.PlayClipAtPoint(blastClip, transform.position);
        }
        BlastUtility.SpawnExplosionFx(transform.position);
        BlastUtility.DamageArea(transform.TransformPoint(explosionOffset), explosionRadius, 80f, null, transform);
        HandleParentBody();
        ApplyForceToWheels(bikeID);
        StartCoroutine(ReAssambleCar(bikeID));
    }

    void HandleParentBody()
    {
        if (_rigidbody == null) return;
        _rigidbody.isKinematic = false;
        _rigidbody.AddForce(Vector3.up * _rigidbody.mass * 5f, ForceMode.Impulse);
        _rigidbody.AddTorque(Random.insideUnitSphere * _rigidbody.mass * torqueMultiplier, ForceMode.Impulse);
    }

    void ApplyForceToWheels(int bikeID = 0)
    {
        Vector3 center = transform.TransformPoint(explosionOffset);
        foreach (var w in wheels)
        {
            if (w == null) continue;
            w.SetParent(null, true);
            var rb = BlastUtility.MakePhysical(w.gameObject, 12f);
            rb.AddExplosionForce(explosionForce, center, explosionRadius, 1.5f, ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * torqueMultiplier * 10f, ForceMode.Impulse);
        }
    }

    IEnumerator ReAssambleCar(int bikeID = 0)
    {
        yield return new WaitForSeconds(reassembleDelay);
        ReAssambleWheels(bikeID);
    }

    public void ReAssambleWheels(int bikeID)
    {
        for (int i = 0; i < wheels.Count; i++)
        {
            var w = wheels[i];
            if (w == null) continue;
            var rb = w.GetComponent<Rigidbody>();
            if (rb != null) Destroy(rb);
            var col = w.GetComponent<Collider>();
            if (col != null && i < hadCollider.Count && !hadCollider[i]) Destroy(col);
            if (i < wheelParents.Count && wheelParents[i] != null) w.SetParent(wheelParents[i], false);
        }
        if (bikeBlastData != null) bikeBlastData.ApplyWheelTransforms(wheels.ToArray());
        if (explosiveVehicleParent != null) explosiveVehicleParent.SetActive(false);
        blasted = false;
        if (BikeDamageManager.Instance != null) BikeDamageManager.Instance.SavePrefabToPool(transform, bikeID);
        else gameObject.SetActive(false);
    }
}
