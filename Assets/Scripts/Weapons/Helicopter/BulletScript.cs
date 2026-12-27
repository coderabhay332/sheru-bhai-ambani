using System.Collections;
using UnityEngine;

namespace AdvancedHelicopterControllerwithShooting
{
    /// <summary>Helicopter gun round: explodes on impact and damages what it hits; self-destructs after 5 s.</summary>
    public class BulletScript : MonoBehaviour
    {
        public GameObject explosionPrefab;
        public int DamagePower = 20;

        IEnumerator Start()
        {
            yield return new WaitForSeconds(5f);
            Destroy(gameObject);
        }

        void OnCollisionEnter(Collision collision)
        {
            Vector3 point = collision.contactCount > 0 ? collision.GetContact(0).point : transform.position;
            Vector3 normal = collision.contactCount > 0 ? collision.GetContact(0).normal : -transform.forward;
            if (explosionPrefab != null)
            {
                var fx = Instantiate(explosionPrefab, point, Quaternion.LookRotation(normal));
                Destroy(fx, 3f);
            }
            var rb = GetComponent<Rigidbody>();
            Vector3 dir = rb != null && rb.linearVelocity.sqrMagnitude > 0.01f ? rb.linearVelocity.normalized : transform.forward;
            HitUtility.TryHit(collision.collider, DamagePower, dir, null);
            Destroy(gameObject);
        }
    }
}
