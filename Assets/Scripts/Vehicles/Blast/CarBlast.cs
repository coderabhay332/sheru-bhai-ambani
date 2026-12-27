using System.Collections.Generic;
using Akshat;
using UnityEngine;

/// <summary>
/// Blows a car apart: body parts get rigidbodies and an explosion impulse, wheels fly off,
/// nearby characters take blast damage. Restores the parts when the car is re-enabled from the pool.
/// </summary>
public class CarBlast : MonoBehaviour
{
    CarDetails carDetails;
    List<GameObject> blastCarParts = new List<GameObject>();
    Player player;
    public AudioClip blastClip;
    public float explosionForce = 900f;
    public float explosionRadius = 6f;
    public float torqueMultiplier = 3f;
    public Vector3 explosionOffset = new Vector3(0f, -0.5f, 0f);

    readonly BlastUtility.PartSnapshot snapshot = new BlastUtility.PartSnapshot();
    bool blasted;

    void OnEnable()
    {
        player = Player.Instance != null ? Player.Instance : Player.Find();
        if (blasted) { snapshot.Restore(); blasted = false; }
    }

    void Start()
    {
        if (carDetails == null) carDetails = GetComponent<CarDetails>();
    }

    public void BlastCar(CarDetails carDetails)
    {
        if (blasted) return;
        this.carDetails = carDetails != null ? carDetails : GetComponent<CarDetails>();
        blasted = true;

        blastCarParts.Clear();
        if (this.carDetails != null && this.carDetails.blastCarParts != null)
            foreach (var p in this.carDetails.blastCarParts) if (p != null) blastCarParts.Add(p);
        if (blastCarParts.Count == 0) BlastUtility.CollectBodyParts(transform, blastCarParts, 8);

        snapshot.Capture(blastCarParts);
        if (this.carDetails != null && this.carDetails.wheelsModelParent != null) snapshot.CaptureChildren(this.carDetails.wheelsModelParent.transform);

        AddRigidbodyToCarParts();
        ExplodeCar();
        BlastUtility.PlayBlast(transform.position, blastClip);
        BlastUtility.DamageArea(transform.position + explosionOffset, explosionRadius, 120f, null, transform);
        WantedSystem.ReportCrime(CrimeType.Gunshot, transform.position, null);
        if (NPCManager.Instance != null) NPCManager.Instance.BroadcastPanic(transform.position, 40f);
    }

    public void AddRigidbodyToCarParts()
    {
        foreach (var part in blastCarParts)
        {
            if (part == null || part == gameObject) continue;
            part.transform.SetParent(null, true);
            BlastUtility.MakePhysical(part, 40f);
        }
    }

    public void ExplodeCar()
    {
        Vector3 center = transform.TransformPoint(explosionOffset);
        foreach (var part in blastCarParts)
        {
            if (part == null) continue;
            var rb = part.GetComponent<Rigidbody>();
            if (rb == null) continue;
            rb.AddExplosionForce(explosionForce, center, explosionRadius, 1.5f, ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * explosionForce * 0.01f * torqueMultiplier, ForceMode.Impulse);
        }
        HandleParentBody();
        ApplyForceToWheels();
    }

    /// <summary>The chassis itself jumps and spins.</summary>
    void HandleParentBody()
    {
        var rb = GetComponent<Rigidbody>();
        if (rb == null) return;
        rb.isKinematic = false;
        rb.AddForce(Vector3.up * rb.mass * 7f, ForceMode.Impulse);
        rb.AddTorque(new Vector3(Random.Range(-1f, 1f), Random.Range(-0.3f, 0.3f), Random.Range(-1f, 1f)) * rb.mass * torqueMultiplier, ForceMode.Impulse);
    }

    void ApplyForceToWheels()
    {
        if (carDetails == null || carDetails.wheelsModelParent == null) return;
        Vector3 center = transform.TransformPoint(explosionOffset);
        var wheels = new List<Transform>();
        foreach (Transform w in carDetails.wheelsModelParent.transform) wheels.Add(w);
        foreach (var w in wheels)
        {
            w.SetParent(null, true);
            var rb = BlastUtility.MakePhysical(w.gameObject, 25f);
            rb.AddExplosionForce(explosionForce * 0.6f, center, explosionRadius, 2f, ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * torqueMultiplier * 20f, ForceMode.Impulse);
        }
        // Wheel colliders are useless once the wheels are gone.
        if (carDetails.wheelsColliderParent != null) carDetails.wheelsColliderParent.SetActive(false);
    }

    void OnDisable()
    {
        if (!blasted) return;
        snapshot.Restore();
        if (carDetails != null && carDetails.wheelsColliderParent != null) carDetails.wheelsColliderParent.SetActive(true);
        blasted = false;
    }
}

/// <summary>Helpers shared by the car and bike blast components.</summary>
public static class BlastUtility
{
    /// <summary>Remembers parent/local pose of parts so a blasted vehicle can be reassembled.</summary>
    public class PartSnapshot
    {
        struct Entry
        {
            public Transform t, parent;
            public Vector3 pos;
            public Quaternion rot;
            public bool hadRigidbody, hadCollider;
        }

        readonly List<Entry> entries = new List<Entry>();

        public void Capture(IEnumerable<GameObject> parts)
        {
            entries.Clear();
            foreach (var p in parts) if (p != null) Add(p.transform);
        }

        public void CaptureChildren(Transform parent)
        {
            foreach (Transform c in parent) Add(c);
        }

        public void CaptureSingle(Transform t)
        {
            if (t != null) Add(t);
        }

        void Add(Transform t) => entries.Add(new Entry
        {
            t = t, parent = t.parent, pos = t.localPosition, rot = t.localRotation,
            hadRigidbody = t.GetComponent<Rigidbody>() != null, hadCollider = t.GetComponent<Collider>() != null
        });

        public void Restore()
        {
            foreach (var e in entries)
            {
                if (e.t == null) continue;
                var rb = e.t.GetComponent<Rigidbody>();
                if (rb != null && !e.hadRigidbody) Object.Destroy(rb);
                else if (rb != null) { rb.isKinematic = true; }
                var col = e.t.GetComponent<Collider>();
                if (col != null && !e.hadCollider) Object.Destroy(col);
                e.t.SetParent(e.parent, false);
                e.t.localPosition = e.pos;
                e.t.localRotation = e.rot;
                e.t.gameObject.SetActive(true);
            }
            entries.Clear();
        }
    }

    public static void CollectBodyParts(Transform root, List<GameObject> into, int max)
    {
        foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
        {
            if (into.Count >= max) break;
            if (r.transform == root) continue;
            string n = r.name.ToLowerInvariant();
            if (n.Contains("wheel") || n.Contains("tyre") || n.Contains("tire")) continue;
            if (r.bounds.size.sqrMagnitude < 0.05f) continue;
            into.Add(r.gameObject);
        }
    }

    public static Rigidbody MakePhysical(GameObject part, float mass)
    {
        if (part.GetComponent<Collider>() == null)
        {
            var mf = part.GetComponent<MeshFilter>();
            if (mf != null && mf.sharedMesh != null)
            {
                var mc = part.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                mc.convex = true;
            }
            else part.AddComponent<BoxCollider>();
        }
        var rb = part.GetComponent<Rigidbody>();
        if (rb == null) rb = part.AddComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.mass = mass;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        return rb;
    }

    public static void PlayBlast(Vector3 position, AudioClip clip)
    {
        if (clip != null) AudioSource.PlayClipAtPoint(clip, position, 1f);
        SpawnExplosionFx(position);
    }

    /// <summary>Runtime fireball + smoke particle burst (no prefab needed).</summary>
    public static void SpawnExplosionFx(Vector3 position)
    {
        var go = new GameObject("ExplosionFx");
        go.transform.position = position;
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.duration = 1f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.6f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 9f);
        main.startSize = new ParticleSystem.MinMaxCurve(1f, 3f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.1f), new Color(0.25f, 0.25f, 0.25f));
        main.gravityModifier = -0.15f;
        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 60) });
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 1f;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.8f, 0.3f), 0f), new GradientColorKey(new Color(0.2f, 0.2f, 0.2f), 0.5f) },
                     new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;
        var r = go.GetComponent<ParticleSystemRenderer>();
        Shader shader = null;
        foreach (var n in new[] { "Universal Render Pipeline/Particles/Unlit", "Particles/Standard Unlit", "Sprites/Default" })
        {
            shader = Shader.Find(n);
            if (shader != null) break;
        }
        if (shader != null) r.material = new Material(shader);
        var light = go.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = new Color(1f, 0.6f, 0.2f);
        light.range = 15f;
        light.intensity = 6f;
        ps.Play();
        Object.Destroy(light, 0.4f);
        Object.Destroy(go, 3f);
    }

    /// <summary>Damages every IOnHIt inside <paramref name="radius"/> with linear falloff.</summary>
    public static void DamageArea(Vector3 center, float radius, float maxDamage, Transform attacker, Transform ignoreRoot)
    {
        var done = new HashSet<IOnHIt>();
        foreach (var c in Physics.OverlapSphere(center, radius, ~0, QueryTriggerInteraction.Ignore))
        {
            if (ignoreRoot != null && c.transform.IsChildOf(ignoreRoot)) continue;
            var target = c.GetComponentInParent<IOnHIt>();
            if (target == null || !done.Add(target)) continue;
            float d = Vector3.Distance(center, c.ClosestPoint(center));
            float dmg = maxDamage * Mathf.Clamp01(1f - d / radius);
            if (dmg <= 1f) continue;
            Vector3 dir = (c.transform.position - center).normalized + Vector3.up * 0.5f;
            HitUtility.TryHit(c, dmg, dir, attacker);
        }
    }
}
