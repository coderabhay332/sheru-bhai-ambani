using System.Collections;
using UnityEngine;

namespace AirplaneControllerwithShooting
{
    /// <summary>Airplane gun round. Ignores the shooter's collider, explodes on impact, self-destructs after 5 s.</summary>
    public class BulletScript : MonoBehaviour
    {
        public GameObject explosionPrefab;
        public int DamagePower = 25;
        [Tooltip("Shooter collider to ignore.")]
        public Collider collider;

        IEnumerator Start()
        {
            var own = GetComponent<Collider>();
            if (own != null && collider != null && own != collider) Physics.IgnoreCollision(own, collider, true);
            yield return new WaitForSeconds(5f);
            Destroy(gameObject);
        }

        void OnCollisionEnter(Collision collision)
        {
            if (collider != null && collision.collider == collider) return;
            Vector3 point = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            if (explosionPrefab != null)
            {
                var fx = Instantiate(explosionPrefab, point, Quaternion.identity);
                Destroy(fx, 3f);
            }
            var rb = GetComponent<Rigidbody>();
            Vector3 dir = rb != null && rb.linearVelocity.sqrMagnitude > 0.01f ? rb.linearVelocity.normalized : transform.forward;
            HitUtility.TryHit(collision.collider, DamagePower, dir, null);
            Destroy(gameObject);
        }
    }
}
