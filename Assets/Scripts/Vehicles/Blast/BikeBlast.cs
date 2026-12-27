using Akshat;
using UnityEngine;

/// <summary>Blows a bike apart in place (no wreck prefab needed): parts and wheels become rigidbodies.</summary>
public class BikeBlast : MonoBehaviour
{
    BikeDetails bikeDetails;
    GameObject[] bikeParts = new GameObject[0];
    Player player;
    public AudioClip blastClip;
    public float explosionForce = 450f;
    public float explosionRadius = 4f;
    public float torqueMultiplier = 2f;
    public Vector3 explosionOffset = new Vector3(0f, -0.3f, 0f);

    readonly BlastUtility.PartSnapshot snapshot = new BlastUtility.PartSnapshot();
    bool blasted;

    void OnEnable()
    {
        player = Player.Instance != null ? Player.Instance : Player.Find();
        if (blasted) { snapshot.Restore(); blasted = false; }
    }

    void Start()
    {
        if (bikeDetails == null) bikeDetails = GetComponent<BikeDetails>();
    }

    public void BlastBike(BikeDetails bikeDetails)
    {
        if (blasted) return;
        blasted = true;
        this.bikeDetails = bikeDetails != null ? bikeDetails : GetComponent<BikeDetails>();
        var list = new System.Collections.Generic.List<GameObject>();
        BlastUtility.CollectBodyParts(transform, list, 6);
        bikeParts = list.ToArray();
        snapshot.Capture(list);
        AddWheelsToSnapshot();
        if (player != null && player.Controller != null && player.Controller.CurrentVehicle != null &&
            player.Controller.CurrentVehicle.transform == transform)
            player.Controller.ForceExitVehicle();

        AddRigidbodyToBikeParts();
        ExplodeBike();
        BlastUtility.PlayBlast(transform.position, blastClip);
        BlastUtility.DamageArea(transform.TransformPoint(explosionOffset), explosionRadius, 80f, null, transform);
        if (NPCManager.Instance != null) NPCManager.Instance.BroadcastPanic(transform.position, 30f);
    }

    void AddWheelsToSnapshot()
    {
        var bike = GetComponent<BikeController>();
        if (bike == null) return;
        var parts = new System.Collections.Generic.List<GameObject>();
        if (bike.frontWheelMesh != null) parts.Add(bike.frontWheelMesh.gameObject);
        if (bike.rearWheelMesh != null) parts.Add(bike.rearWheelMesh.gameObject);
        foreach (var p in parts) snapshot.CaptureSingle(p.transform);
    }

    public void AddRigidbodyToBikeParts()
    {
        foreach (var part in bikeParts)
        {
            if (part == null || part == gameObject) continue;
            part.transform.SetParent(null, true);
            BlastUtility.MakePhysical(part, 15f);
        }
    }

    public void ExplodeBike()
    {
        Vector3 center = transform.TransformPoint(explosionOffset);
        foreach (var part in bikeParts)
        {
            var rb = part != null ? part.GetComponent<Rigidbody>() : null;
            if (rb == null) continue;
            rb.AddExplosionForce(explosionForce, center, explosionRadius, 1.5f, ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * torqueMultiplier * 5f, ForceMode.Impulse);
        }
        var body = GetComponent<Rigidbody>();
        if (body != null)
        {
            body.isKinematic = false;
            body.AddForce(Vector3.up * body.mass * 5f, ForceMode.Impulse);
            body.AddTorque(Random.insideUnitSphere * body.mass * torqueMultiplier, ForceMode.Impulse);
        }
        ApplyForceToWheels();
    }

    void ApplyForceToWheels()
    {
        var bike = GetComponent<BikeController>();
        if (bike == null) return;
        Vector3 center = transform.TransformPoint(explosionOffset);
        foreach (var w in new[] { bike.frontWheelMesh, bike.rearWheelMesh })
        {
            if (w == null) continue;
            w.SetParent(null, true);
            var rb = BlastUtility.MakePhysical(w.gameObject, 10f);
            rb.AddExplosionForce(explosionForce, center, explosionRadius, 2f, ForceMode.Impulse);
        }
        if (bike.frontWheel != null) bike.frontWheel.enabled = false;
        if (bike.rearWheel != null) bike.rearWheel.enabled = false;
    }

    void OnDisable()
    {
        if (!blasted) return;
        snapshot.Restore();
        var bike = GetComponent<BikeController>();
        if (bike != null)
        {
            if (bike.frontWheel != null) bike.frontWheel.enabled = true;
            if (bike.rearWheel != null) bike.rearWheel.enabled = true;
        }
        blasted = false;
    }
}
