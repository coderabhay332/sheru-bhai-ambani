using Akshat;
using UnityEngine;

/// <summary>
/// Lives on the character body (the GameObject with the Animator). Collects bones, sockets and
/// camera follow points other systems need, and moves the weapon holder between the idle and
/// zoomed (aiming) sockets.
/// </summary>
public class PlayerRequirements : MonoBehaviour
{
    [HideInInspector] public GameObject franklin;
    public Transform hips;
    [HideInInspector] public Animator TPS_animator;
    [HideInInspector] public AudioSource audioSource;
    public GameObject Spine;
    public Avatar TPS_Avatar;
    public Transform cameraLookAt;

    [Header("Weapon Holder")]
    public Transform WeaponHolderSocketZoomed;
    public Transform WeaponHolderSocketIdle;
    public float weaponScale = 1f;
    public GameObject mobile;
    bool isZoomed;
    GameObject _TPS_WeaponHolder;
    public Transform birdDestination;

    [Header("Camera Follow Points")]
    [Tooltip("Used while the player sits on a vehicle: the camera follows these points.")]
    public Transform cameraFollowPoint;
    public Transform cameraFollowPointRight;
    public Transform PlayerFollowPointRight;
    public Transform PlayerFollowPointLeft;
    public static bool isFollowingRight;

    GameObject TPS_WeaponHolder
    {
        get
        {
            if (_TPS_WeaponHolder == null)
            {
                var pc = GetComponentInParent<PlayerController>();
                if (pc != null && pc.weaponHoldPoint != null) _TPS_WeaponHolder = pc.weaponHoldPoint.gameObject;
            }
            return _TPS_WeaponHolder;
        }
    }

    void Awake()
    {
        franklin = gameObject;
        if (TPS_animator == null) TPS_animator = GetComponent<Animator>();
        if (TPS_animator == null) TPS_animator = GetComponentInChildren<Animator>();
        if (TPS_animator != null && TPS_Avatar == null) TPS_Avatar = TPS_animator.avatar;
        if (audioSource == null) audioSource = GetComponentInParent<AudioSource>();

        bool human = TPS_animator != null && TPS_animator.isHuman;
        if (hips == null) hips = human ? TPS_animator.GetBoneTransform(HumanBodyBones.Hips) : transform;
        if (Spine == null)
        {
            var spine = human ? TPS_animator.GetBoneTransform(HumanBodyBones.Spine) : null;
            Spine = spine != null ? spine.gameObject : gameObject;
        }
        if (cameraLookAt == null)
        {
            var head = human ? TPS_animator.GetBoneTransform(HumanBodyBones.Head) : null;
            cameraLookAt = head != null ? head : MakePoint("CameraLookAt", new Vector3(0f, 1.6f, 0f));
        }
        if (cameraFollowPoint == null) cameraFollowPoint = MakePoint("CameraFollowPoint", new Vector3(-0.6f, 1.6f, -2.5f));
        if (cameraFollowPointRight == null) cameraFollowPointRight = MakePoint("CameraFollowPointRight", new Vector3(0.6f, 1.6f, -2.5f));
        if (PlayerFollowPointLeft == null) PlayerFollowPointLeft = MakePoint("PlayerFollowPointLeft", new Vector3(-0.8f, 0f, -1f));
        if (PlayerFollowPointRight == null) PlayerFollowPointRight = MakePoint("PlayerFollowPointRight", new Vector3(0.8f, 0f, -1f));
    }

    Transform MakePoint(string n, Vector3 local)
    {
        var t = new GameObject(n).transform;
        t.SetParent(transform, false);
        t.localPosition = local;
        return t;
    }

    void OnEnable() => Player.PlayerSetupCompleted += OnCompletePlayerSetup;

    void OnDisable() => Player.PlayerSetupCompleted -= OnCompletePlayerSetup;

    public void OnCompletePlayerSetup(PlayerRequirements playerRequirements)
    {
        if (playerRequirements != this) return;
        InitializeWeapons();
    }

    /// <summary>Creates the idle/zoomed sockets on the right hand if they were not authored.</summary>
    public void InitializeWeapons()
    {
        Transform hand = TPS_animator != null && TPS_animator.isHuman ? TPS_animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
        Transform parent = hand != null ? hand : transform;
        if (WeaponHolderSocketIdle == null)
        {
            WeaponHolderSocketIdle = new GameObject("WeaponHolderSocketIdle").transform;
            WeaponHolderSocketIdle.SetParent(parent, false);
            if (hand == null) WeaponHolderSocketIdle.localPosition = new Vector3(0.35f, 1.1f, 0.35f);
        }
        if (WeaponHolderSocketZoomed == null)
        {
            WeaponHolderSocketZoomed = new GameObject("WeaponHolderSocketZoomed").transform;
            WeaponHolderSocketZoomed.SetParent(parent, false);
            WeaponHolderSocketZoomed.localPosition = WeaponHolderSocketIdle.localPosition + new Vector3(0f, 0.05f, 0.1f);
        }
        // The holder is only moved between sockets on explicit WeaponZoomed/WeaponSwitch calls,
        // so the authored hold point is left untouched until a weapon system asks for it.
    }

    public void WeaponZoomed(bool isZoomed)
    {
        if (this.isZoomed == isZoomed) return;
        this.isZoomed = isZoomed;
        var pc = GetComponentInParent<PlayerController>();
        ApplyWeaponTransform(pc != null && pc.CurrentWeapon != null ? pc.CurrentWeapon.weaponType : WeaponType.Unarmed);
    }

    public void WeaponSwitch(WeaponType weaponName) => ApplyWeaponTransform(weaponName);

    void ApplyWeaponTransform(WeaponType weaponName)
    {
        var holder = TPS_WeaponHolder;
        if (holder == null) return;
        Transform socket = isZoomed ? WeaponHolderSocketZoomed : WeaponHolderSocketIdle;
        if (socket == null || holder.transform == socket || socket.IsChildOf(holder.transform)) return;
        // Only re-parent holders that already live on this body; procedural hold points stay where they are.
        if (!holder.transform.IsChildOf(transform)) return;
        holder.transform.SetParent(socket, false);
        holder.transform.localPosition = Vector3.zero;
        holder.transform.localRotation = Quaternion.identity;
        float s = weaponName == WeaponType.Rifle ? weaponScale * 1.1f : weaponScale;
        holder.transform.localScale = Vector3.one * Mathf.Max(0.01f, s);
    }
}
