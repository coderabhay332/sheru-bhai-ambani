using System;
using UnityEngine;

namespace Akshat
{
    /// <summary>
    /// Shared player hub used by NPCs, vehicles and weapons (original "Player" class).
    /// Sits next to <see cref="PlayerController"/>/<see cref="PlayerHealth"/> and exposes the
    /// state and services other systems query: position, vehicle, damage, bullets, freeze mod.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class Player : MonoBehaviour
    {
        public static Player Instance;

        /// <summary>Raised once the character body is ready (PlayerRequirements found or created).</summary>
        public static event Action<PlayerRequirements> PlayerSetupCompleted;

        [Header("Scripts For Reference")]
        public CollisionCase collisionCase;
        public NPCManager nPCManager;
        public PlayerRequirements playerRequirements;
        public ModList modList;
        public MeleeSound meleeSound;
        public BulletPoolSystem bulletPoolSystem;
        public PlayerCameraPos playerCameraPos;
        public GameManager gameManager;

        [Header("Player Characteristics")]
        public LayerMask playerLayer;
        public LayerMask playerLayerMask;
        public LayerMask groundMask = ~0;
        public float groundDistance = 0.3f;
        public float moveSpeed = 2f;
        public float runSpeed = 6f;
        public float currSpeed;
        public bool isRunning;
        public bool isPlayerGrounded;
        public bool playerInsideCar;
        public bool isUnlimitedHealth;

        [Header("Assigned in Inspector")]
        public Camera playerCam;
        public Transform groundCheck;
        public Transform carCam;
        public Transform bikeCam;
        public GameObject bloodFx;

        [Header("Audio Sources and Clips")]
        public AudioSource mainAudioSource;
        public AudioClip punchClip;
        public AudioClip policeShootClip;
        public AudioClip maleScreamClip;
        public AudioClip femaleScreamClip;
        public AudioClip[] hitSounds;

        [Header("Hidden In Inspector")]
        public Animator TPS_animator;
        public Transform hips;
        public CarDetails carDetails;
        public BikeDetails bikeDetails;
        public bool freezeNPC;
        public bool loseControl;
        public bool died;
        public bool controlable = true;
        public bool hasControl = true;

        public PlayerController Controller { get; private set; }
        public PlayerHealth Health { get; private set; }

        Vector3 lastPosition;
        bool setupDone;

        /// <summary>Finds (or attaches) the Player component on the scene's PlayerController.</summary>
        public static Player Find()
        {
            if (Instance != null) return Instance;
            var pc = FindAnyObjectByType<PlayerController>();
            if (pc == null) return null;
            var p = pc.GetComponent<Player>();
            if (p == null) p = pc.gameObject.AddComponent<Player>();
            Instance = p;
            return p;
        }

        void Awake()
        {
            if (Instance != null && Instance != this && Instance.isActiveAndEnabled)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            Controller = GetComponent<PlayerController>();
            Health = GetComponent<PlayerHealth>();
            if (mainAudioSource == null) mainAudioSource = GetComponent<AudioSource>();
            if (mainAudioSource == null)
            {
                mainAudioSource = gameObject.AddComponent<AudioSource>();
                mainAudioSource.playOnAwake = false;
                mainAudioSource.spatialBlend = 0.8f;
            }
            if (meleeSound == null) meleeSound = GetComponent<MeleeSound>();
            if (playerLayerMask.value == 0) playerLayerMask = 1 << gameObject.layer;
            if (playerLayer.value == 0) playerLayer = playerLayerMask;
            lastPosition = transform.position;
        }

        void OnEnable()
        {
            if (Instance == null) Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            gameManager = GameManager.Instance;
            if (nPCManager == null) nPCManager = NPCManager.Instance;
            if (bulletPoolSystem == null) bulletPoolSystem = FindAnyObjectByType<BulletPoolSystem>();
            if (playerCameraPos == null) playerCameraPos = FindAnyObjectByType<PlayerCameraPos>();
            if (collisionCase == null) collisionCase = GetComponent<CollisionCase>();
            if (playerCam == null) playerCam = Camera.main;
            SetupBody();
        }

        /// <summary>Caches the animator/hips of the active character body and announces the setup.</summary>
        void SetupBody()
        {
            Animator anim = Controller != null ? Controller.BodyAnimator : GetComponentInChildren<Animator>();
            if (anim == null) return;
            var req = anim.GetComponent<PlayerRequirements>();
            if (req == null) req = anim.gameObject.AddComponent<PlayerRequirements>();
            OnCompletePlayerSetup(req);
        }

        public void OnCompletePlayerSetup(PlayerRequirements playerRequirements)
        {
            this.playerRequirements = playerRequirements;
            TPS_animator = playerRequirements.TPS_animator != null ? playerRequirements.TPS_animator : playerRequirements.GetComponent<Animator>();
            hips = playerRequirements.hips;
            setupDone = true;
            PlayerSetupCompleted?.Invoke(playerRequirements);
        }

        /// <summary>True once <see cref="OnCompletePlayerSetup"/> ran for the current body.</summary>
        public bool IsSetupComplete => setupDone && playerRequirements != null;

        void Update()
        {
            if (Controller == null) Controller = GetComponent<PlayerController>();
            if (Health == null) Health = GetComponent<PlayerHealth>();

            // Re-run setup if the character body was swapped.
            Animator anim = Controller != null ? Controller.BodyAnimator : null;
            if (anim != null && (playerRequirements == null || playerRequirements.gameObject != anim.gameObject)) SetupBody();

            died = Health != null && Health.IsDead;
            playerInsideCar = Controller != null && Controller.IsInVehicle;
            var v = Controller != null ? Controller.CurrentVehicle : null;
            carDetails = v != null ? v.GetComponent<CarDetails>() : null;
            bikeDetails = v != null ? v.GetComponent<BikeDetails>() : null;

            float dt = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 delta = transform.position - lastPosition;
            delta.y = 0f;
            currSpeed = delta.magnitude / dt;
            lastPosition = transform.position;
            isRunning = !playerInsideCar && currSpeed > (moveSpeed + runSpeed) * 0.5f;

            Vector3 probe = groundCheck != null ? groundCheck.position : transform.position + Vector3.up * 0.1f;
            isPlayerGrounded = OnlyGroundCheck(probe);
            hasControl = controlable && !loseControl && !died;
        }

        /// <summary>Damage dealt by an Enemy NPC (bullet, punch, sword...).</summary>
        public void TakeDamage(float damage, Enemy enemy, bool fromRagdoll = false, Transform attacker = null, bool npcPunch = false)
        {
            if (died || isUnlimitedHealth || Health == null) return;
            Transform src = attacker != null ? attacker : (enemy != null ? enemy.transform : null);
            Vector3 dir = src != null ? transform.position - src.position : -transform.forward;
            dir.y = 0f;
            if (src != null) Health.SetLastAttacker(src);
            Health.TakeDamage(damage, dir.sqrMagnitude > 0.001f ? dir.normalized : -transform.forward);

            AudioClip clip = npcPunch ? punchClip : null;
            if (clip == null && hitSounds != null && hitSounds.Length > 0) clip = hitSounds[UnityEngine.Random.Range(0, hitSounds.Length)];
            if (clip != null && mainAudioSource != null) mainAudioSource.PlayOneShot(clip);
            if (npcPunch && meleeSound != null) meleeSound.PlaySound(SoundType.PunchFace);

            if (bloodFx != null && !playerInsideCar)
            {
                var fx = Instantiate(bloodFx, transform.position + Vector3.up * 1.3f, Quaternion.LookRotation(dir.sqrMagnitude > 0.001f ? -dir : transform.forward));
                Destroy(fx, 2f);
            }
            if (fromRagdoll && Controller != null && !playerInsideCar) Controller.Knockdown(dir.normalized);
        }

        public bool IsPlayerMoving() => currSpeed > 0.2f || (GameInput.Initialized && GameInput.MoveValue.sqrMagnitude > 0.01f);

        public float GetRunSpeed() => runSpeed;

        public float RunSpeedNow() => isRunning ? runSpeed : moveSpeed;

        public bool OnlyGroundCheck(Vector3 groundCheck) =>
            Physics.CheckSphere(groundCheck, groundDistance, groundMask, QueryTriggerInteraction.Ignore);

        public float GetDistanceFromGround()
        {
            if (Physics.Raycast(transform.position + Vector3.up * 0.5f, Vector3.down, out var hit, 200f, groundMask, QueryTriggerInteraction.Ignore))
                return Mathf.Max(0f, hit.distance - 0.5f);
            return 200f;
        }

        public Transform GetCameraTransform()
        {
            if (playerCam == null) playerCam = Camera.main;
            return playerCam != null ? playerCam.transform : transform;
        }

        /// <summary>Takes a pooled bullet and places it at <paramref name="bulletSpawnPoint"/>.</summary>
        public GameObject GetBullet(Transform bulletSpawnPoint)
        {
            if (bulletPoolSystem == null) bulletPoolSystem = FindAnyObjectByType<BulletPoolSystem>();
            if (bulletPoolSystem == null || bulletSpawnPoint == null) return null;
            var b = bulletPoolSystem.GetBullet();
            if (b == null) return null;
            b.transform.SetPositionAndRotation(bulletSpawnPoint.position, bulletSpawnPoint.rotation);
            return b;
        }

        /// <summary>Stops NPC-relevant player motion (used by cut-scenes and arrests).</summary>
        public void StopMovementOfPlayer()
        {
            controlable = false;
            currSpeed = 0f;
            if (TPS_animator != null) TPS_animator.SafeSetFloat(AnimParams.Speed, 0f);
        }

        public void EnableIdleMode()
        {
            controlable = true;
            loseControl = false;
            if (TPS_animator != null) TPS_animator.SafeSetFloat(AnimParams.Speed, 0f);
        }

        /// <summary>World position NPCs should aim at: the vehicle when driving, else the chest.</summary>
        public Vector3 GetTargetPoint()
        {
            var v = Controller != null ? Controller.CurrentVehicle : null;
            if (playerInsideCar && v != null) return v.transform.position + Vector3.up * 0.8f;
            return transform.position + Vector3.up * 1.2f;
        }
    }
}
