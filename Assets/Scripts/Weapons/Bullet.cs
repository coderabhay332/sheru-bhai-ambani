using UnityEngine;

/// <summary>
/// Simple travelling projectile. Moves along <see cref="direction"/> each frame and damages the
/// first collider on <see cref="targetLayer"/> it touches. Used for NPC tracers and pooled shots.
/// </summary>
public class Bullet : MonoBehaviour
{
    Vector3 direction;
    float speed;
    LayerMask targetLayer;

    [Tooltip("Damage applied to an IOnHIt target on the target layer.")]
    public float damage = 10f;
    [Tooltip("Seconds before the bullet removes itself if it hits nothing.")]
    public float lifeTime = 3f;

    float age;
    Transform owner;

    public void Initialize(Vector3 direction, float speed, LayerMask targetLayer)
    {
        this.direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward;
        this.speed = speed;
        this.targetLayer = targetLayer;
        age = 0f;
        transform.rotation = Quaternion.LookRotation(this.direction);

        // Trigger callbacks need a collider plus a (kinematic) rigidbody on the moving object.
        var col = GetComponent<Collider>();
        if (col == null) { var s = gameObject.AddComponent<SphereCollider>(); s.radius = 0.05f; col = s; }
        col.isTrigger = true;
        var rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
    }

    /// <summary>Optional: the shooter, whose own colliders are ignored.</summary>
    public void SetOwner(Transform shooter) => owner = shooter;

    void Update()
    {
        float step = speed * Time.deltaTime;
        // Sweep ahead so fast bullets do not tunnel through thin colliders.
        if (Physics.Raycast(transform.position, direction, out var hit, step, ~0, QueryTriggerInteraction.Ignore) &&
            (owner == null || !hit.collider.transform.IsChildOf(owner)))
        {
            transform.position = hit.point;
            HandleHit(hit.collider);
            return;
        }
        transform.position += direction * step;
        age += Time.deltaTime;
        if (age >= lifeTime) Despawn();
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.isTrigger) return;
        if (owner != null && other.transform.IsChildOf(owner)) return;
        HandleHit(other);
    }

    void HandleHit(Collider other)
    {
        if (((1 << other.gameObject.layer) & targetLayer.value) != 0)
            HitUtility.TryHit(other, damage, direction, owner);
        Despawn();
    }

    void Despawn()
    {
        speed = 0f;
        if (GetComponentInParent<BulletPoolSystem>() != null) gameObject.SetActive(false);
        else Destroy(gameObject);
    }
}
