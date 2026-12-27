using System.Collections;
using UnityEngine;

/// <summary>
/// Explodes a car by throwing its wheels and lifting the chassis, then (after a delay)
/// lets <see cref="CarBlastManager"/> rebuild it and return it to the pool.
/// </summary>
public class CarBlastHandler : MonoBehaviour
{
    Rigidbody _rigidbody;
    public GameObject wheelParent;
    public float explosionForce = 800f;
    public float explosionRadius = 5f;
    public float torqueMultiplier = 3f;
    public Vector3 explosionOffset = new Vector3(0f, -0.4f, 0f);
    public GameObject explosiveVehicleParent;
    AudioSource audioSource;
    public AudioClip blastClip;
    CarBlastManager carBlastManager;

    [Tooltip("Seconds the wreck stays before it is reassembled and pooled.")]
    public float reassembleDelay = 8f;

    bool blasted;

    void Start()
    {
        _rigidbody = GetComponent<Rigidbody>();
        audioSource = GetComponent<AudioSource>();
        carBlastManager = GetComponent<CarBlastManager>();
        if (carBlastManager == null) carBlastManager = gameObject.AddComponent<CarBlastManager>();
        if ((carBlastManager.wheels == null || carBlastManager.wheels.Length == 0) && wheelParent != null)
        {
            var list = new Transform[wheelParent.transform.childCount];
            for (int i = 0; i < list.Length; i++) list[i] = wheelParent.transform.GetChild(i);
            carBlastManager.wheels = list;
        }
        carBlastManager.SaveWheelTransforms();
    }

    void OnEnable()
    {
        blasted = false;
        if (explosiveVehicleParent != null) explosiveVehicleParent.SetActive(false);
    }

    void Update()
    {
        // A wreck that fell out of the world is recycled immediately.
        if (blasted && transform.position.y < -100f)
        {
            StopAllCoroutines();
            carBlastManager.ReAssambleWheels(0);
        }
    }

    public void BlastCar(int carID = 0)
    {
        if (blasted) return;
        blasted = true;
        if (_rigidbody == null) _rigidbody = GetComponent<Rigidbody>();
        if (explosiveVehicleParent != null) explosiveVehicleParent.SetActive(true);
        if (blastClip != null)
        {
            if (audioSource != null) audioSource.PlayOneShot(blastClip);
            else AudioSource.PlayClipAtPoint(blastClip, transform.position);
        }
        BlastUtility.SpawnExplosionFx(transform.position);
        BlastUtility.DamageArea(transform.TransformPoint(explosionOffset), explosionRadius, 100f, null, transform);
        HandleParentBody();
        ApplyForceToWheels(carID);
        StartCoroutine(ReAssambleCar(carID));
    }

    void HandleParentBody()
    {
        if (_rigidbody == null) return;
        _rigidbody.isKinematic = false;
        _rigidbody.AddForce(Vector3.up * _rigidbody.mass * 6f, ForceMode.Impulse);
        _rigidbody.AddTorque(Random.insideUnitSphere * _rigidbody.mass * torqueMultiplier, ForceMode.Impulse);
    }

    void ApplyForceToWheels(int carID = 0)
    {
        if (carBlastManager == null || carBlastManager.wheels == null) return;
        Vector3 center = transform.TransformPoint(explosionOffset);
        foreach (var w in carBlastManager.wheels)
        {
            if (w == null) continue;
            w.SetParent(null, true);
            var rb = BlastUtility.MakePhysical(w.gameObject, 20f);
            rb.AddExplosionForce(explosionForce, center, explosionRadius, 2f, ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * torqueMultiplier * 15f, ForceMode.Impulse);
        }
    }

    IEnumerator ReAssambleCar(int carID = 0)
    {
        yield return new WaitForSeconds(reassembleDelay);
        if (explosiveVehicleParent != null) explosiveVehicleParent.SetActive(false);
        carBlastManager.ReAssambleWheels(carID);
        blasted = false;
    }
}
