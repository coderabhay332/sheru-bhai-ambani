using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Third-person on-foot controller (CharacterController based): camera-relative movement,
/// walk/run/sprint, jump, roll, punch/kick combo, weapons, entering/exiting vehicles,
/// carjacking and ragdoll on death.
/// </summary>
[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(PlayerHealth))]
[RequireComponent(typeof(MovePlayerToCarLocation))]
public class PlayerController : MonoBehaviour
{
    public enum PlayerState { OnFoot, Rolling, EnteringVehicle, InVehicle, KnockedDown, Dead }

    [Header("Movement")]
    public float walkSpeed = 2.2f;
    public float runSpeed = 5.5f;
    public float sprintSpeed = 7.5f;
    [Tooltip("Stick magnitude above which the character runs instead of walking.")]
    [Range(0f, 1f)] public float runThreshold = 0.6f;
    public float acceleration = 12f;
    public float rotationSpeed = 720f;
    public float jumpHeight = 1.3f;
    public float gravity = -20f;
    public float airControl = 0.4f;

    [Header("Roll")]
    public float rollSpeed = 8f;
    public float rollDuration = 0.55f;
    public float rollCooldown = 0.6f;

    [Header("Melee")]
    public float punchDamage = 12f;
    public float kickDamage = 18f;
    public float meleeRange = 1.1f;
    public float meleeRadius = 0.7f;
    public float comboResetTime = 0.9f;
    public float meleeCooldown = 0.35f;

    [Header("Vehicles")]
    public float enterVehicleRadius = 3.5f;
    [Tooltip("Hide the character mesh inside cars (bikes always show the rider).")]
    public bool hideInCars = true;

    [Header("Weapons")]
    public Transform weaponHoldPoint;
    public LayerMask aimMask = ~0;

    [Header("References")]
    public Transform cameraTransform;

    public PlayerState State { get; private set; } = PlayerState.OnFoot;
    public PlayerHealth Health { get; private set; }
    public CharacterController Controller { get; private set; }
    public VehicleBase CurrentVehicle { get; private set; }
    public bool IsInVehicle => State == PlayerState.InVehicle;
    public float VerticalVelocity => velocity.y;
    public bool IsGrounded => Controller != null && Controller.enabled && Controller.isGrounded;
    public float PlanarSpeed => new Vector3(velocity.x, 0f, velocity.z).magnitude;
    public WeaponBase CurrentWeapon => weaponIndex >= 0 && weaponIndex < weapons.Count ? weapons[weaponIndex] : null;
    public IReadOnlyList<WeaponBase> Weapons => weapons;
    public CharacterData Data { get; private set; }

    public event Action<VehicleBase> OnVehicleEntered;
    public event Action<VehicleBase> OnVehicleExited;
    /// <summary>Null means unarmed.</summary>
    public event Action<WeaponBase> OnWeaponChanged;
    /// <summary>Raised while entering so the camera can follow the door approach.</summary>
    public event Action<VehicleBase> OnVehicleEnterStarted;

    Animator animator;
    MovePlayerToCarLocation mover;
    VehicleBase enteringVehicle;
    Vector3 velocity;
    float rollEndTime, nextRollTime;
    Vector3 rollDir;
    int comboStep;
    float lastMeleeTime = -10f;
    readonly List<WeaponBase> weapons = new List<WeaponBase>();
    int weaponIndex = -1;
    Renderer[] bodyRenderers;
    Rigidbody[] ragdollBodies;
    Collider[] ragdollColliders;
    Rigidbody fallbackRagdoll;
    CapsuleCollider fallbackCollider;
    AdvancePlayerAttacks advancedAttacks;
    /// <summary>Animator of the current character body.</summary>
    public Animator BodyAnimator => animator;
    static readonly Collider[] overlap = new Collider[32];

    void Awake()
    {
        Controller = GetComponent<CharacterController>();
        Health = GetComponent<PlayerHealth>();
        mover = GetComponent<MovePlayerToCarLocation>();
        animator = GetComponentInChildren<Animator>();
        CacheBody();
        if (GetComponent<Akshat.Player>() == null) gameObject.AddComponent<Akshat.Player>();
        if (weaponHoldPoint == null) weaponHoldPoint = FindHoldPoint();
    }

    void Start()
    {
        GameInput.Initialize();
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
    }

    public void CacheBody()
    {
        bodyRenderers = GetComponentsInChildren<Renderer>(true);
        var bodies = new List<Rigidbody>();
        var cols = new List<Collider>();
        foreach (var rb in GetComponentsInChildren<Rigidbody>(true))
        {
            if (rb.gameObject == gameObject) continue;
            if (rb.GetComponentInParent<WeaponBase>() != null) continue;
            bodies.Add(rb);
            var c = rb.GetComponent<Collider>();
            if (c != null) cols.Add(c);
        }
        ragdollBodies = bodies.ToArray();
        ragdollColliders = cols.ToArray();
        SetRagdoll(false, Vector3.zero);
    }

    Transform FindHoldPoint()
    {
        if (animator != null && animator.isHuman)
        {
            var hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (hand != null) return hand;
        }
        var t = transform.Find("Body/HoldPoint");
        if (t != null) return t;
        var hp = new GameObject("HoldPoint").transform;
        hp.SetParent(transform, false);
        hp.localPosition = new Vector3(0.35f, 1.1f, 0.35f);
        return hp;
    }

    public void ApplyCharacterData(CharacterData data)
    {
        if (data == null) return;
        Data = data;
        walkSpeed = data.walkSpeed;
        runSpeed = data.runSpeed;
        sprintSpeed = data.sprintSpeed;
        jumpHeight = data.jumpHeight;
        punchDamage = data.punchDamage;
        kickDamage = data.kickDamage;
        Health.maxHealth = data.maxHealth;
        Health.Heal(data.maxHealth);
    }

    void Update()
    {
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;

        switch (State)
        {
            case PlayerState.OnFoot: UpdateOnFoot(); break;
            case PlayerState.Rolling: UpdateRoll(); break;
            case PlayerState.InVehicle: UpdateInVehicle(); break;
        }
        UpdateAnimator();
    }

    // ---------------- On foot ----------------

    void UpdateOnFoot()
    {
        if (!Controller.enabled) return;
        Vector2 input = GameInput.MoveValue;
        Vector3 move = CameraRelative(input);
        float mag = Mathf.Clamp01(input.magnitude);

        bool sprint = GameInput.Held(GameInput.Sprint) || mag > 0.95f;
        float target = mag < 0.05f ? 0f : (mag < runThreshold ? walkSpeed : (sprint ? sprintSpeed : runSpeed));
        bool armedRanged = CurrentWeapon != null && !CurrentWeapon.IsMelee;
        if (armedRanged && GameInput.Held(GameInput.Attack)) target = Mathf.Min(target, runSpeed * 0.6f);

        Vector3 planar = new Vector3(velocity.x, 0f, velocity.z);
        Vector3 desired = move.normalized * target;
        float accel = Controller.isGrounded ? acceleration : acceleration * airControl;
        planar = Vector3.MoveTowards(planar, desired, accel * Time.deltaTime);

        // Face movement, or face camera forward while shooting.
        Vector3 face = move;
        if (armedRanged && GameInput.Held(GameInput.Attack) && cameraTransform != null)
        {
            face = cameraTransform.forward;
            face.y = 0f;
        }
        if (face.sqrMagnitude > 0.001f)
        {
            var targetRot = Quaternion.LookRotation(face.normalized);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }

        if (Controller.isGrounded)
        {
            if (velocity.y < 0f) velocity.y = -2f;
            if (GameInput.Pressed(GameInput.Jump))
            {
                velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
                animator.SafeSetTrigger(AnimParams.Jump);
            }
            else if (GameInput.Pressed(GameInput.Roll) && Time.time >= nextRollTime)
            {
                StartRoll(move.sqrMagnitude > 0.01f ? move.normalized : transform.forward);
                return;
            }
        }
        velocity.y += gravity * Time.deltaTime;
        velocity.x = planar.x;
        velocity.z = planar.z;
        Controller.Move(velocity * Time.deltaTime);

        if (GameInput.Pressed(GameInput.NextWeapon)) CycleWeapon();
        HandleAttack();
        if (GameInput.Pressed(GameInput.EnterVehicle)) TryEnterNearestVehicle();
    }

    Vector3 CameraRelative(Vector2 input)
    {
        if (cameraTransform == null) return new Vector3(input.x, 0f, input.y);
        Vector3 f = cameraTransform.forward; f.y = 0f; f.Normalize();
        Vector3 r = cameraTransform.right; r.y = 0f; r.Normalize();
        return f * input.y + r * input.x;
    }

    void StartRoll(Vector3 dir)
    {
        State = PlayerState.Rolling;
        rollDir = dir;
        rollEndTime = Time.time + rollDuration;
        nextRollTime = Time.time + rollDuration + rollCooldown;
        transform.rotation = Quaternion.LookRotation(dir);
        animator.SafeSetTrigger(AnimParams.Roll);
        Controller.height *= 0.6f;
        Controller.center = new Vector3(0f, Controller.height * 0.5f, 0f);
    }

    void UpdateRoll()
    {
        float k = 1f - Mathf.Clamp01((rollEndTime - Time.time) / rollDuration);
        Vector3 v = rollDir * Mathf.Lerp(rollSpeed, runSpeed * 0.5f, k);
        velocity.y = Controller.isGrounded ? -2f : velocity.y + gravity * Time.deltaTime;
        Controller.Move((v + Vector3.up * velocity.y) * Time.deltaTime);
        if (Time.time >= rollEndTime)
        {
            Controller.height /= 0.6f;
            Controller.center = new Vector3(0f, Controller.height * 0.5f, 0f);
            velocity.x = v.x; velocity.z = v.z;
            State = PlayerState.OnFoot;
        }
    }

    // ---------------- Combat ----------------

    void HandleAttack()
    {
        var w = CurrentWeapon;
        if (w == null)
        {
            if (GameInput.Pressed(GameInput.Attack))
            {
                if (advancedAttacks == null) advancedAttacks = GetComponent<AdvancePlayerAttacks>();
                if (advancedAttacks != null && advancedAttacks.isActiveAndEnabled) advancedAttacks.Attack();
                else Melee();
            }
            return;
        }

        bool wants = w.automatic ? GameInput.Held(GameInput.Attack) : GameInput.Pressed(GameInput.Attack);
        if (!wants) return;
        GetAim(out Vector3 origin, out Vector3 dir);
        if (w.TryAttack(origin, dir))
            animator.SafeSetTrigger(w.IsMelee ? AnimParams.Sword : AnimParams.Shoot);
    }

    /// <summary>Aim from the screen centre; direction is corrected so the shot leaves the character.</summary>
    void GetAim(out Vector3 origin, out Vector3 dir)
    {
        Vector3 chest = transform.position + Vector3.up * 1.4f;
        if (cameraTransform == null)
        {
            origin = chest; dir = transform.forward; return;
        }
        Ray ray = new Ray(cameraTransform.position, cameraTransform.forward);
        Vector3 aimPoint = ray.GetPoint(100f);
        int n = Physics.RaycastNonAlloc(ray, hitScratch, 150f, aimMask, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            var h = hitScratch[i];
            if (h.collider.transform.IsChildOf(transform)) continue;
            // Ignore things between the camera and the player.
            if (Vector3.Dot(h.point - chest, cameraTransform.forward) < 0f) continue;
            if (h.distance < best) { best = h.distance; aimPoint = h.point; }
        }
        origin = chest;
        dir = (aimPoint - chest).normalized;
    }
    static readonly RaycastHit[] hitScratch = new RaycastHit[16];

    void Melee()
    {
        if (Time.time - lastMeleeTime < meleeCooldown) return;
        if (Time.time - lastMeleeTime > comboResetTime) comboStep = 0;
        lastMeleeTime = Time.time;

        bool kick = comboStep == 2;
        animator.SafeSetTrigger(kick ? AnimParams.Kick : AnimParams.Punch);
        comboStep = (comboStep + 1) % 3;

        // Soft lock onto the nearest target in front.
        Transform target = FindMeleeTarget();
        if (target != null)
        {
            Vector3 to = target.position - transform.position; to.y = 0f;
            if (to.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(to);
        }
        StartCoroutine(MeleeHit(kick ? kickDamage : punchDamage, kick ? 0.22f : 0.12f, kick));
    }

    Transform FindMeleeTarget()
    {
        int n = Physics.OverlapSphereNonAlloc(transform.position, 2.5f, overlap, ~0, QueryTriggerInteraction.Ignore);
        Transform best = null;
        float bestScore = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            var npc = overlap[i].GetComponentInParent<NPCBase>();
            if (npc == null || npc.IsDead) continue;
            Vector3 to = npc.transform.position - transform.position;
            float angle = Vector3.Angle(transform.forward, to);
            if (angle > 75f) continue;
            float score = to.magnitude + angle * 0.02f;
            if (score < bestScore) { bestScore = score; best = npc.transform; }
        }
        return best;
    }

    IEnumerator MeleeHit(float damage, float delay, bool heavy)
    {
        yield return new WaitForSeconds(delay);
        if (State != PlayerState.OnFoot) yield break;
        Vector3 center = transform.position + Vector3.up * 1f + transform.forward * meleeRange;
        int n = Physics.OverlapSphereNonAlloc(center, meleeRadius, overlap, ~0, QueryTriggerInteraction.Ignore);
        var done = new HashSet<IOnHIt>();
        for (int i = 0; i < n; i++)
        {
            var c = overlap[i];
            if (c.transform.IsChildOf(transform)) continue;
            var t = c.GetComponentInParent<IOnHIt>();
            if (t == null || !done.Add(t)) continue;
            Vector3 dir = (transform.forward + Vector3.up * (heavy ? 0.35f : 0.1f)).normalized;
            HitUtility.TryHit(c, damage, dir, transform);
        }
    }

    public void GiveWeapon(WeaponType type, int ammo)
    {
        if (type == WeaponType.Unarmed) return;
        foreach (var w in weapons)
        {
            if (w.weaponType != type) continue;
            w.AddAmmo(ammo);
            return;
        }
        var go = PrimitiveFactory.CreateWeaponVisual(type);
        go.transform.SetParent(weaponHoldPoint, false);
        var weapon = go.GetComponent<WeaponBase>();
        if (weapon == null) { weapon = go.AddComponent<WeaponBase>(); weapon.ApplyPreset(type); }
        weapon.Owner = transform;
        if (!weapon.IsMelee) weapon.reserveAmmo = Mathf.Max(0, ammo);
        weapons.Add(weapon);
        EquipWeapon(weapons.Count - 1);
    }

    public void CycleWeapon()
    {
        // -1 (fists) -> 0 -> 1 ... -> -1
        int next = weaponIndex + 1;
        if (next >= weapons.Count) next = -1;
        EquipWeapon(next);
    }

    public void EquipWeapon(int index)
    {
        weaponIndex = Mathf.Clamp(index, -1, weapons.Count - 1);
        for (int i = 0; i < weapons.Count; i++) weapons[i].gameObject.SetActive(i == weaponIndex);
        animator.SafeSetInteger(AnimParams.WeaponType, CurrentWeapon != null ? (int)CurrentWeapon.weaponType : 0);
        OnWeaponChanged?.Invoke(CurrentWeapon);
    }

    // ---------------- Vehicles ----------------

    public VehicleBase FindNearestVehicle()
    {
        int n = Physics.OverlapSphereNonAlloc(transform.position, enterVehicleRadius, overlap, ~0, QueryTriggerInteraction.Ignore);
        VehicleBase best = null;
        float bestDist = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            var v = overlap[i].GetComponentInParent<VehicleBase>();
            if (v == null || !v.CanEnter(this)) continue;
            float d = (v.enterPoint.position - transform.position).sqrMagnitude;
            if (d < bestDist) { bestDist = d; best = v; }
        }
        return best;
    }

    public bool TryEnterNearestVehicle()
    {
        var v = FindNearestVehicle();
        if (v == null)
        {
            TryRecruitNearby();
            return false;
        }
        BeginEnterVehicle(v);
        return true;
    }

    void TryRecruitNearby()
    {
        int n = Physics.OverlapSphereNonAlloc(transform.position, 3f, overlap, ~0, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < n; i++)
        {
            var npc = overlap[i].GetComponentInParent<NPCBase>();
            if (npc != null && npc.CanBeRecruited) { npc.StartFollowing(transform); return; }
        }
    }

    public void BeginEnterVehicle(VehicleBase v)
    {
        if (State != PlayerState.OnFoot || v == null) return;
        State = PlayerState.EnteringVehicle;
        velocity = Vector3.zero;
        if (v.NPCDriver != null) WantedSystem.ReportCrime(CrimeType.VehicleTheft, v.transform.position, transform);
        v.HoldForEntry = true;
        enteringVehicle = v;
        OnVehicleEnterStarted?.Invoke(v);
        mover.Begin(v, () => CompleteEnterVehicle(v));
    }

    void CompleteEnterVehicle(VehicleBase v)
    {
        if (v == null || !v.CanEnter(this)) { CancelEnter(); return; }
        enteringVehicle = null;
        CurrentVehicle = v;
        State = PlayerState.InVehicle;
        Controller.enabled = false;
        transform.SetParent(v.seatPoint, true);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
        if (hideInCars && v is CarController) SetBodyVisible(false);
        SetWeaponsVisible(false);
        animator.SafeSetBool(AnimParams.Driving, true);
        v.EnterPlayer(this);
        OnVehicleEntered?.Invoke(v);
    }

    void CancelEnter()
    {
        if (enteringVehicle != null) enteringVehicle.HoldForEntry = false;
        enteringVehicle = null;
        mover.Cancel();
        Controller.enabled = true;
        State = PlayerState.OnFoot;
    }

    void UpdateInVehicle()
    {
        if (CurrentVehicle == null) { ForceExitVehicle(); return; }
        if (GameInput.Pressed(GameInput.EnterVehicle)) ExitVehicle();
    }

    public void ExitVehicle()
    {
        if (State != PlayerState.InVehicle || CurrentVehicle == null) return;
        var v = CurrentVehicle;
        Vector3 pos = FindExitPosition(v);
        v.ExitPlayer();
        LeaveVehicle(v, pos);
    }

    /// <summary>Exit immediately (vehicle destroyed, player died, etc.).</summary>
    public void ForceExitVehicle()
    {
        if (State == PlayerState.EnteringVehicle) { CancelEnter(); return; }
        var v = CurrentVehicle;
        if (v == null)
        {
            if (transform.parent != null) transform.SetParent(null, true);
            if (State == PlayerState.InVehicle) { State = PlayerState.OnFoot; Controller.enabled = true; SetBodyVisible(true); }
            return;
        }
        Vector3 pos = FindExitPosition(v);
        v.ExitPlayer();
        LeaveVehicle(v, pos);
    }

    void LeaveVehicle(VehicleBase v, Vector3 pos)
    {
        transform.SetParent(null, true);
        transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, v.transform.eulerAngles.y, 0f));
        CurrentVehicle = null;
        State = PlayerState.OnFoot;
        Controller.enabled = true;
        velocity = v.Body != null ? v.Body.linearVelocity * 0.3f : Vector3.zero;
        velocity.y = 0f;
        SetBodyVisible(true);
        SetWeaponsVisible(true);
        animator.SafeSetBool(AnimParams.Driving, false);
        OnVehicleExited?.Invoke(v);
    }

    Vector3 FindExitPosition(VehicleBase v)
    {
        float r = Controller.radius, h = Controller.height;
        Vector3[] candidates =
        {
            v.exitPoint.position,
            v.transform.position + v.transform.right * 2f,
            v.transform.position - v.transform.forward * 3f,
            v.transform.position + v.transform.forward * 3f,
            v.transform.position + Vector3.up * 2.5f
        };
        foreach (var c in candidates)
        {
            Vector3 bottom = c + Vector3.up * (r + 0.1f);
            Vector3 top = c + Vector3.up * (h - r);
            if (!Physics.CheckCapsule(bottom, top, r, ~0, QueryTriggerInteraction.Ignore)) return GroundSnap(c);
        }
        return v.transform.position + Vector3.up * 3f;
    }

    static Vector3 GroundSnap(Vector3 p)
    {
        if (Physics.Raycast(p + Vector3.up * 1.5f, Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore))
            return hit.point + Vector3.up * 0.05f;
        return p;
    }

    // ---------------- Damage / death ----------------

    public void PlayHitReaction(Vector3 direction)
    {
        animator.SafeSetTrigger(AnimParams.Hit);
        if (State == PlayerState.OnFoot && direction.sqrMagnitude > 0.01f)
        {
            Vector3 push = direction; push.y = 0f;
            velocity += push.normalized * 2f;
        }
    }

    public void OnPlayerDied(Vector3 direction)
    {
        if (State == PlayerState.InVehicle || State == PlayerState.EnteringVehicle) ForceExitVehicle();
        State = PlayerState.Dead;
        animator.SafeSetBool(AnimParams.Dead, true);
        SetRagdoll(true, direction);
    }

    /// <summary>Temporary ragdoll (e.g. hit by a car) followed by getting up.</summary>
    public void Knockdown(Vector3 direction, float duration = 1.6f)
    {
        if (State != PlayerState.OnFoot && State != PlayerState.Rolling) return;
        StartCoroutine(KnockdownRoutine(direction, duration));
    }

    IEnumerator KnockdownRoutine(Vector3 direction, float duration)
    {
        State = PlayerState.KnockedDown;
        SetRagdoll(true, direction);
        yield return new WaitForSeconds(duration);
        if (State != PlayerState.KnockedDown) yield break;
        Vector3 pos = ragdollBodies.Length > 0 ? ragdollBodies[0].position : (fallbackRagdoll != null ? fallbackRagdoll.position : transform.position);
        SetRagdoll(false, Vector3.zero);
        transform.SetPositionAndRotation(GroundSnap(new Vector3(pos.x, transform.position.y, pos.z)), Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
        animator.SafeSetTrigger(AnimParams.GetUp);
        State = PlayerState.OnFoot;
    }

    public void Respawn(Vector3 position, Quaternion rotation)
    {
        StopAllCoroutines();
        if (enteringVehicle != null) { enteringVehicle.HoldForEntry = false; enteringVehicle = null; }
        mover.Cancel();
        SetRagdoll(false, Vector3.zero);
        if (transform.parent != null) transform.SetParent(null);
        CurrentVehicle = null;
        Controller.enabled = false;
        transform.SetPositionAndRotation(position, rotation);
        Controller.enabled = true;
        velocity = Vector3.zero;
        SetBodyVisible(true);
        SetWeaponsVisible(true);
        animator.SafeSetBool(AnimParams.Dead, false);
        animator.SafeSetBool(AnimParams.Driving, false);
        State = PlayerState.OnFoot;
    }

    void SetRagdoll(bool on, Vector3 direction)
    {
        if (ragdollBodies != null && ragdollBodies.Length > 0)
        {
            foreach (var rb in ragdollBodies)
            {
                rb.isKinematic = !on;
                if (on) rb.AddForce(direction * 6f + Vector3.up * 2f, ForceMode.VelocityChange);
            }
            foreach (var c in ragdollColliders) c.enabled = on;
            if (animator != null) animator.enabled = !on;
            Controller.enabled = !on;
            return;
        }

        if (on)
        {
            // Procedural fallback: the whole body becomes one physics capsule and topples.
            Controller.enabled = false;
            if (fallbackCollider == null)
            {
                fallbackCollider = gameObject.AddComponent<CapsuleCollider>();
                fallbackCollider.height = Controller.height;
                fallbackCollider.radius = Controller.radius;
                fallbackCollider.center = Controller.center;
            }
            fallbackCollider.enabled = true;
            if (fallbackRagdoll == null) fallbackRagdoll = gameObject.AddComponent<Rigidbody>();
            fallbackRagdoll.isKinematic = false;
            fallbackRagdoll.mass = 70f;
            fallbackRagdoll.AddForce(direction * 4f + Vector3.up * 1.5f, ForceMode.VelocityChange);
            fallbackRagdoll.AddTorque(Vector3.Cross(Vector3.up, direction.sqrMagnitude > 0.01f ? direction : transform.forward) * 6f, ForceMode.VelocityChange);
        }
        else
        {
            if (fallbackRagdoll != null) { Destroy(fallbackRagdoll); fallbackRagdoll = null; }
            if (fallbackCollider != null) fallbackCollider.enabled = false;
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            if (State != PlayerState.InVehicle) Controller.enabled = true;
        }
    }

    void SetBodyVisible(bool visible)
    {
        if (bodyRenderers == null) return;
        foreach (var r in bodyRenderers)
            if (r != null && r.GetComponentInParent<WeaponBase>() == null) r.enabled = visible;
    }

    void SetWeaponsVisible(bool visible)
    {
        for (int i = 0; i < weapons.Count; i++)
            weapons[i].gameObject.SetActive(visible && i == weaponIndex);
    }

    void UpdateAnimator()
    {
        if (animator == null) return;
        animator.SafeSetFloat(AnimParams.Speed, State == PlayerState.OnFoot ? PlanarSpeed : 0f, 0.1f, Time.deltaTime);
        animator.SafeSetBool(AnimParams.Grounded, State != PlayerState.OnFoot || Controller.isGrounded);
    }

    void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (State != PlayerState.OnFoot) return;
        var npc = hit.collider.GetComponentInParent<NPCBase>();
        if (npc != null && PlanarSpeed > runSpeed * 0.8f) npc.OnBumpedByPlayer(this);

        var rb = hit.collider.attachedRigidbody;
        if (rb != null && !rb.isKinematic && hit.moveDirection.y > -0.3f)
            rb.AddForceAtPosition(hit.moveDirection * 2f, hit.point, ForceMode.Impulse);
    }
}
