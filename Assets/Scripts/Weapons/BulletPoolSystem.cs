using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Pool of physical bullets. Each bullet returns to the pool a short time after being taken.</summary>
public class BulletPoolSystem : MonoBehaviour
{
    public GameObject bulletPrefab;
    public int poolSize = 30;
    List<GameObject> AvailableBullets = new List<GameObject>();
    int currentPoolSize;

    [Tooltip("Seconds a bullet stays alive after being fired.")]
    public float bulletLifeTime = 2f;

    /// <summary>Returns an active bullet (positioned by the caller) and schedules its return.</summary>
    public GameObject GetBullet()
    {
        if (currentPoolSize == 0)
            for (int i = 0; i < Mathf.Max(1, poolSize); i++) AddBulletToPool();
        if (AvailableBullets.Count == 0) AddBulletToPool();

        int last = AvailableBullets.Count - 1;
        var bullet = AvailableBullets[last];
        AvailableBullets.RemoveAt(last);
        if (bullet == null) return GetBullet();

        bullet.SetActive(true);
        var rb = bullet.GetComponent<Rigidbody>();
        if (rb != null && !rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
        StartCoroutine(BulletLife(bullet, rb));
        return bullet;
    }

    IEnumerator BulletLife(GameObject bullet, Rigidbody rb)
    {
        yield return new WaitForSeconds(bulletLifeTime);
        if (bullet == null) yield break;
        if (rb != null && !rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
        bullet.SetActive(false);
        bullet.transform.SetParent(transform, false);
        if (!AvailableBullets.Contains(bullet)) AvailableBullets.Add(bullet);
    }

    void AddBulletToPool()
    {
        GameObject b;
        if (bulletPrefab != null) b = Instantiate(bulletPrefab, transform);
        else
        {
            b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            b.name = "Bullet";
            b.transform.SetParent(transform, false);
            b.transform.localScale = Vector3.one * 0.06f;
            var rb = b.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }
        b.SetActive(false);
        AvailableBullets.Add(b);
        currentPoolSize++;
    }
}
