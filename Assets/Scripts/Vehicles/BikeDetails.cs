using System.Collections;
using Akshat;
using UnityEngine;

/// <summary>
/// Per-bike data: health and destruction, fall detection and righting, enter side, audio toggling
/// and leaning the seated rider with the bike. Mirrors the Health of a sibling VehicleBase if present.
/// </summary>
public class BikeDetails : MonoBehaviour
{
    public GameObject bikeDirectionArrow;
    public int bikeIndex;
    public LODGroup lodGroup;
    public bool isCycle;
    public bool isPersonalBike;

    [Header("Bike Blast")]
    public float bikeHealth = 400f;

    [Header("Bike Entry Points")]
    public Transform bikeEnterPointLeft;
    public Transform bikeEnterPointRight;

    [Header("Driver Positions")]
    public Transform frontDriverPosLeftEntry;
    public Transform frontDriverPosRightEntry;

    [Header("Handle IKs")]
    public Transform handleLeftHandIK;
    public Transform handleRightHandIK;

    [Header("LeanForward")]
    [Range(1f, 5f)] public float maxLeanAngle = 3f;
    public bool withoutDriver;
    public bool isBlasted;
    public float bikeTiltAngle;
    public bool isBeingControlled;
    public GameObject drivingNPC;
    public bool fallOnRightSide;
    public AudioSource[] audioSources = new AudioSource[0];
    public bool isBikeFallen;
    [Tooltip("Tilt (degrees from upright) above which the bike counts as fallen.")]
    public float fallenAngle = 60f;

    Rigidbody _bikeRigidbody;
    BikeDriving _bikeDriving;
    VehicleBase vehicle;
    Vector3 originalBikeScale;
    bool hasOriginalBikeScale;
    float maxHealth;
    Coroutine destroyRoutine;
    Vector3 seatBaseLocal;
    bool seatCached;

    public Vector3 OriginalBikeScale => hasOriginalBikeScale ? originalBikeScale : transform.localScale;
    public bool IsDrivenByNPC => drivingNPC != null && drivingNPC.activeInHierarchy || vehicle != null && vehicle.NPCDriver != null;
    public bool isOnRightSide => IsPlayerOnRightSide();
    public Rigidbody bikeRigidbody => _bikeRigidbody != null ? _bikeRigidbody : (_bikeRigidbody = GetComponent<Rigidbody>());
    public BikeDriving bikeDriving => _bikeDriving != null ? _bikeDriving : (_bikeDriving = GetComponent<BikeDriving>());

    public void Awake()
    {
        _bikeRigidbody = GetComponent<Rigidbody>();
        _bikeDriving = GetComponent<BikeDriving>();
        vehicle = GetComponent<VehicleBase>();
        if (!hasOriginalBikeScale) { originalBikeScale = transform.localScale; hasOriginalBikeScale = true; }
        maxHealth = vehicle != null ? vehicle.maxHealth : Mathf.Max(1f, bikeHealth);
        if (audioSources == null || audioSources.Length == 0) audioSources = GetComponentsInChildren<AudioSource>(true);
    }

    void OnEnable()
    {
        isBlasted = false;
        isBikeFallen = false;
        bikeHealth = maxHealth > 0f ? maxHealth : bikeHealth;
        VehicleBase.OnAnyVehicleDestroyed += HandleVehicleDestroyed;
    }

    void OnDisable()
    {
        VehicleBase.OnAnyVehicleDestroyed -= HandleVehicleDestroyed;
        destroyRoutine = null;
    }

    void Start()
    {
        EnableAudioSources(false);
        if (vehicle != null)
        {
            vehicle.OnPlayerEntered += _ => { isBeingControlled = true; EnableAudioSources(true); ReadyBikeForDriving(); };
            vehicle.OnPlayerExited += _ => { isBeingControlled = false; EnableAudioSources(false); };
        }
    }

    bool IsPlayerOnRightSide()
    {
        var p = Player.Instance;
        if (p == null) return false;
        return Vector3.Dot(p.transform.position - transform.position, transform.right) > 0f;
    }

    public void EnableAudioSources(bool enable)
    {
        foreach (var a in audioSources)
        {
            if (a == null) continue;
            // Engine loops stay controlled by the bike script; just mute/unmute here.
            a.mute = !enable && !IsDrivenByNPC;
        }
    }

    void HandleVehicleDestroyed(VehicleBase v)
    {
        if (v == vehicle) { bikeHealth = 0f; CheckBikeHealth(); }
    }

    public void CheckBikeHealth()
    {
        if (isBlasted) return;
        if (bikeHealth <= 0f) DestroyBike();
    }

    public void OnHit(float damage)
    {
        if (isBlasted || damage <= 0f) return;
        if (vehicle != null)
        {
            vehicle.OnHit(damage, Vector3.zero);
            bikeHealth = vehicle.Health;
        }
        else bikeHealth = Mathf.Max(0f, bikeHealth - damage);
        CheckBikeHealth();
    }

    public void DestroyBike()
    {
        if (isBlasted) return;
        isBlasted = true;
        if (destroyRoutine == null) destroyRoutine = StartCoroutine(DestroyBikeCoroutine());
    }

    IEnumerator DestroyBikeCoroutine()
    {
        if (BikeDamageManager.Instance != null && BikeDamageManager.Instance.blastBikePrefabs.Count > 0)
        {
            BikeDamageManager.Instance.DestroyBike(transform, bikeIndex);
            yield break;
        }
        var blast = GetComponent<BikeBlast>();
        if (blast == null) blast = gameObject.AddComponent<BikeBlast>();
        blast.BlastBike(this);
        yield return new WaitForSeconds(12f);
        destroyRoutine = null;
        RemoveBikeFromPool();
    }

    public void RemoveBikeFromPool()
    {
        var spawner = FindAnyObjectByType<AICarSpawner>();
        if (spawner != null && spawner.vehiclePool.Contains(gameObject)) spawner.RemoveVehicleFromPool(gameObject);
        else gameObject.SetActive(false);
    }

    public bool IfBikeFallen()
    {
        isBikeFallen = Vector3.Angle(transform.up, Vector3.up) > fallenAngle;
        return isBikeFallen;
    }

    /// <summary>Stands the bike upright so it can be ridden.</summary>
    public void ReadyBikeForDriving()
    {
        if (!IfBikeFallen() && Mathf.Abs(bikeTiltAngle) < 30f) return;
        transform.position += Vector3.up * 0.4f;
        transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        var rb = bikeRigidbody;
        if (rb != null && !rb.isKinematic) { rb.linearVelocity = Vector3.zero; rb.angularVelocity = Vector3.zero; }
        isBikeFallen = false;
    }

    /// <summary>Knocks a parked/NPC bike over to one side.</summary>
    public void OnBikeHit(bool hitRightSide)
    {
        fallOnRightSide = !hitRightSide;
        var rb = bikeRigidbody;
        if (rb == null || rb.isKinematic) return;
        Vector3 side = hitRightSide ? -transform.right : transform.right;
        rb.AddForceAtPosition(side * rb.mass * 2.5f, transform.position + Vector3.up * 1f, ForceMode.Impulse);
    }

    void Update()
    {
        Vector3 euler = transform.localEulerAngles;
        bikeTiltAngle = Mathf.DeltaAngle(0f, euler.z);
        if (vehicle != null) isBeingControlled = vehicle.IsOccupied;
        if (bikeDirectionArrow != null) bikeDirectionArrow.SetActive(isPersonalBike && !isBeingControlled);
        IfBikeFallen();
        UpDownPlayerOnBike();
        LeanPlayerOnBike();
    }

    /// <summary>Rider sits a little lower while braking / higher while accelerating.</summary>
    void UpDownPlayerOnBike()
    {
        if (vehicle == null || !vehicle.IsPlayerDriven || vehicle.seatPoint == null) return;
        var rb = bikeRigidbody;
        if (rb == null) return;
        float accel = Vector3.Dot(rb.linearVelocity, transform.forward);
        float y = Mathf.Clamp(accel * 0.002f, -0.03f, 0.03f);
        var seat = vehicle.seatPoint;
        if (!seatCached) { seatBaseLocal = seat.localPosition; seatCached = true; }
        Vector3 lp = seat.localPosition;
        lp.y = Mathf.Lerp(lp.y, seatBaseLocal.y + y, Time.deltaTime * 2f);
        seat.localPosition = lp;
    }

    /// <summary>Tilts the seated rider forward with speed, up to maxLeanAngle.</summary>
    void LeanPlayerOnBike()
    {
        if (vehicle == null || !vehicle.IsPlayerDriven || vehicle.seatPoint == null) return;
        var rb = bikeRigidbody;
        float speed = rb != null ? rb.linearVelocity.magnitude : 0f;
        float lean = Mathf.Clamp01(speed / 30f) * maxLeanAngle * 3f;
        Quaternion target = Quaternion.Euler(lean, 0f, 0f);
        vehicle.seatPoint.localRotation = Quaternion.Slerp(vehicle.seatPoint.localRotation, target, Time.deltaTime * 4f);
    }
}
