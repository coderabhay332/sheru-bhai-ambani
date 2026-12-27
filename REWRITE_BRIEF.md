# Sheru Bhai Game — Script Rewrite Brief

## Context
This is a Unity 6 open-world GTA-style Android game called "Sheru Bhai". The game was reverse-engineered from an APK using Il2CppDumper + Ghidra. We have:
1. All class/field/method signatures from dump.cs (IL2CPP metadata dump)
2. 1,799 Ghidra-decompiled C pseudocode files at: https://github.com/coderabhay332/sheru-bhai-dump/tree/master/ghidra_decompiled
3. The Unity project at: /home/ubuntu/projects/sheru-bhai-ambani/

## Your Task
Rewrite ALL C# scripts in /home/ubuntu/projects/sheru-bhai-ambani/Assets/Scripts/ with REAL working logic.

**Rules:**
- Use the class signatures below as the EXACT field names, types, and method names
- Implement real working logic for every method — NO empty stubs, NO TODO comments
- All scripts must compile in Unity 6 (UnityEngine namespace, MonoBehaviour base classes)
- Use UnityEngine.AI.NavMeshAgent for NPC navigation
- Use Rigidbody physics for vehicles
- Use Unity's WheelCollider for car/bike wheels
- The game is a GTA-style Android game with cars, bikes, NPCs, wanted system, weapons

## Exact Class Signatures from IL2CPP Dump



// Namespace: Akshat
public class GameManager : MonoBehaviour // TypeDefIndex: 2068
{
	// Fields
	[CompilerGenerated]
	private static GameManager <Instance>k__BackingField; // 0x0
	[Header("Character List")]
	public List<GameObject> characterList; // 0x20
	[Space(30)]
	[Header("Data to pass to the next scene")]
	public CarSteeringIndexType carSteeringIndexType; // 0x28
	public Character character; // 0x2C
	public bool isFranklin; // 0x30
	public bool isPrefabCharacter; // 0x31
	public int uiCarIndex; // 0x34
	public int uiBikeIndex; // 0x38
	public GameObject Prefab; // 0x40

	// Properties
	public static GameManager Instance { get; set; }

	// Methods

	[CompilerGenerated]
	// RVA: 0x1AA63E8 Offset: 0x1AA23E8 VA: 0x1AA63E8
	public static GameManager get_Instance() { }

	[CompilerGenerated]
	// RVA: 0x1AA6430 Offset: 0x1AA2430 VA: 0x1AA6430
	private static void set_Instance(GameManager value) { }

	// RVA: 0x1AA6488 Offset: 0x1AA2488 VA: 0x1AA6488
	private void Awake() { }

	// RVA: 0x1AA65D4 Offset: 0x1AA25D4 VA: 0x1AA65D4
	public GameObject GetCharacterPrefab() { }

	// RVA: 0x1AA6668 Offset: 0x1AA2668 VA: 0x1AA6668
	public bool IsFranklin() { }

	// RVA: 0x1AA66DC Offset: 0x1AA26DC VA: 0x1AA66DC
	public void .ctor() { }
}

// Namespace: 
public class CarCam : MonoBehaviour // TypeDefIndex: 491
{
	// Fields
	private Transform rootNode; // 0x20
	private Transform carCam; // 0x28
	private Transform car; // 0x30
	private Rigidbody carPhysics; // 0x38
	[Tooltip("If car speed is below this value, then the camera will default to looking forwards.")]
	public float rotationThreshold; // 0x40
	[Tooltip("How closely the camera follows the car's position. The lower the value, the more the camera will lag behind.")]
	public float cameraStickiness; // 0x44
	[Tooltip("How closely the camera matches the car's velocity vector. The lower the value, the smoother the camera rotations, but too much results in not being able to see where you're going.")]
	public float cameraRotationSpeed; // 0x48
	[Tooltip("Time in seconds after which the camera returns to the default position.")]
	public float returnToDefaultTime; // 0x4C
	private float idleTime; // 0x50
	private bool isRotating; // 0x54
	private Quaternion initialRotation; // 0x58

	// Methods

	// RVA: 0x1AFD620 Offset: 0x1AF9620 VA: 0x1AFD620
	private void Awake() { }

	// RVA: 0x1AFD708 Offset: 0x1AF9708 VA: 0x1AFD708
	private void Start() { }

	// RVA: 0x1AFD748 Offset: 0x1AF9748 VA: 0x1AFD748
	private void Update() { }

	// RVA: 0x1AFD798 Offset: 0x1AF9798 VA: 0x1AFD798
	private void FixedUpdate() { }

	// RVA: 0x1AFDB20 Offset: 0x1AF9B20 VA: 0x1AFDB20
	public void .ctor() { }
}

// Namespace: 
public class CarBlast : MonoBehaviour // TypeDefIndex: 180
{
	// Fields
	private CarDetails carDetails; // 0x20
	private List<GameObject> blastCarParts; // 0x28
	private Player player; // 0x30
	public AudioClip blastClip; // 0x38
	public float explosionForce; // 0x40
	public float explosionRadius; // 0x44
	public float torqueMultiplier; // 0x48
	public Vector3 explosionOffset; // 0x4C

	// Methods

	// RVA: 0x19717E4 Offset: 0x196D7E4 VA: 0x19717E4
	private void OnEnable() { }

	// RVA: 0x1971930 Offset: 0x196D930 VA: 0x1971930
	private void Start() { }

	// RVA: 0x1971994 Offset: 0x196D994 VA: 0x1971994
	public void BlastCar(CarDetails carDetails) { }

	// RVA: 0x1971BC0 Offset: 0x196DBC0 VA: 0x1971BC0
	public void AddRigidbodyToCarParts() { }

	// RVA: 0x1971F7C Offset: 0x196DF7C VA: 0x1971F7C
	public void ExplodeCar() { }

	// RVA: 0x19720BC Offset: 0x196E0BC VA: 0x19720BC
	private void HandleParentBody() { }

	// RVA: 0x1972210 Offset: 0x196E210 VA: 0x1972210
	private void ApplyForceToWheels() { }

	// RVA: 0x19725EC Offset: 0x196E5EC VA: 0x19725EC
	private void OnDisable() { }

	// RVA: 0x1972738 Offset: 0x196E738 VA: 0x1972738
	public void .ctor() { }
}

// Namespace: 
public class Bullet : MonoBehaviour // TypeDefIndex: 28
{
	// Fields
	private Vector3 direction; // 0x20
	private float speed; // 0x2C
	private LayerMask targetLayer; // 0x30

	// Methods

	// RVA: 0x188D194 Offset: 0x1889194 VA: 0x188D194
	public void Initialize(Vector3 direction, float speed, LayerMask targetLayer) { }

	// RVA: 0x188D23C Offset: 0x188923C VA: 0x188D23C
	private void Update() { }

	// RVA: 0x188D2D0 Offset: 0x18892D0 VA: 0x188D2D0
	private void OnTriggerEnter(Collider other) { }

	// RVA: 0x188D3E8 Offset: 0x18893E8 VA: 0x188D3E8
	public void .ctor() { }
}

// Namespace: 
[CompilerGenerated]
private sealed class BulletScript.<Start>d__2 : IEnumerator<object>, IEnumerator, IDisposable // TypeDefIndex: 2016
{
	// Fields
	private int <>1__state; // 0x10
	private object <>2__current; // 0x18
	public BulletScript <>4__this; // 0x20

	// Properties
	private object System.Collections.Generic.IEnumerator<System.Object>.Current { get; }
	private object System.Collections.IEnumerator.Current { get; }

	// Methods

	[DebuggerHidden]
	// RVA: 0x1A945C4 Offset: 0x1A905C4 VA: 0x1A945C4
	public void .ctor(int <>1__state) { }

	[DebuggerHidden]
	// RVA: 0x1A9497C Offset: 0x1A9097C VA: 0x1A9497C Slot: 5
	private void System.IDisposable.Dispose() { }

	// RVA: 0x1A94980 Offset: 0x1A90980 VA: 0x1A94980 Slot: 6
	private bool MoveNext() { }

	[DebuggerHidden]
	// RVA: 0x1A94A68 Offset: 0x1A90A68 VA: 0x1A94A68 Slot: 4
	private object System.Collections.Generic.IEnumerator<System.Object>.get_Current() { }

	[DebuggerHidden]
	// RVA: 0x1A94A70 Offset: 0x1A90A70 VA: 0x1A94A70 Slot: 8
	private void System.Collections.IEnumerator.Reset() { }

	[DebuggerHidden]
	// RVA: 0x1A94AA8 Offset: 0x1A90AA8 VA: 0x1A94AA8 Slot: 7
	private object System.Collections.IEnumerator.get_Current() { }
}

// Namespace: 
[CompilerGenerated]
private sealed class AICarSpawner.<ManageCarsCoroutine>d__28 : IEnumerator<object>, IEnumerator, IDisposable // TypeDefIndex: 834
{
	// Fields
	private int <>1__state; // 0x10
	private object <>2__current; // 0x18
	public AICarSpawner <>4__this; // 0x20
	private float <minDistanceSqr>5__2; // 0x28
	private WaitForSeconds <waitForInterval>5__3; // 0x30
	private int <i>5__4; // 0x38
	private int <i>5__5; // 0x3C

	// Properties
	private object System.Collections.Generic.IEnumerator<System.Object>.Current { get; }
	private object System.Collections.IEnumerator.Current { get; }

	// Methods

	[DebuggerHidden]
	// RVA: 0x18DA13C Offset: 0x18D613C VA: 0x18DA13C
	public void .ctor(int <>1__state) { }

	[DebuggerHidden]
	// RVA: 0x18DBDA0 Offset: 0x18D7DA0 VA: 0x18DBDA0 Slot: 5
	private void System.IDisposable.Dispose() { }

	// RVA: 0x18DBDA4 Offset: 0x18D7DA4 VA: 0x18DBDA4 Slot: 6
	private bool MoveNext() { }

	[DebuggerHidden]
	// RVA: 0x18DC35C Offset: 0x18D835C VA: 0x18DC35C Slot: 4
	private object System.Collections.Generic.IEnumerator<System.Object>.get_Current() { }

	[DebuggerHidden]
	// RVA: 0x18DC364 Offset: 0x18D8364 VA: 0x18DC364 Slot: 8
	private void System.Collections.IEnumerator.Reset() { }

	[DebuggerHidden]
	// RVA: 0x18DC39C Offset: 0x18D839C VA: 0x18DC39C Slot: 7
	private object System.Collections.IEnumerator.get_Current() { }
}

// Namespace: 
[RequireComponent(typeof(NpcHelper))]
public class Enemy : MonoBehaviour, IOnHIt, IOnAttackSword // TypeDefIndex: 52
{
	// Fields
	public StateMachine stateMachine; // 0x20
	public NavMeshAgent agent; // 0x28
	public Transform player; // 0x30
	public Animator animator; // 0x38
	public float turnSpeed; // 0x40
	public NPCRole nPCRole; // 0x44
	public NPCType nPCType; // 0x48
	public float health; // 0x4C
	public NPCManager nPCManager; // 0x50
	public GameObject pistol; // 0x58
	[HideInInspector]
	public NpcHelper npcHelper; // 0x60
	[Header("NPC States")]
	public Idle_NPC idleState; // 0x68
	public MoveState_NPC moveState; // 0x70
	public RunState_NPC runState; // 0x78
	public PrayState_NPC prayState; // 0x80
	public ReadyToFollowState_NPC readyToFollowState; // 0x88
	public DeathState_NPC deathState; // 0x90
	public RecoveryState_NPC recoveryState; // 0x98
	public HitState_NPC hitState; // 0xA0
	public AttackState_NPC attackState; // 0xA8
	public PistolShootState_NPC pistolShootState; // 0xB0
	public RifleShootState_NPC rifleShootState; // 0xB8
	public SwordAttackState_NPC swordAttackState; // 0xC0
	public SwordRecoveryState_NPC swordRecoveryState; // 0xC8
	public DanceState_NPC danceState; // 0xD0
	public KissState_NPC kissState; // 0xD8
	public SorryState_NPC sorryState; // 0xE0
	public DriverIdle_NPC driverIdleState; // 0xE8
	public DriveThrown_NPC driveThrownState; // 0xF0
	public GettingUPState_NPC gettingUpState; // 0xF8
	private float timeToFreeze; // 0x100
	private bool freezeAvaible; // 0x104
	private bool callUnfreezeOnce; // 0x105
	private bool isHit; // 0x106
	public Player playerScript; // 0x108
	private RBImplementation rBImplementation; // 0x110
	public LayerMask playerLayerMask; // 0x118
	public float distanceFromPlayer; // 0x11C
	private bool isFrozen; // 0x120
	public float npcScale; // 0x124
	private ModList modList; // 0x128
	public GameObject bulletTracerPrefab; // 0x130
	public Transform bulletTracerSpawnPoint; // 0x138
	[Header("Patrol Parameters")]
	public bool isPatrolling; // 0x140
	public Vector3[] patrolWaypoints; // 0x148
	public Vector3 p1; // 0x150
	public Vector3 p2; // 0x15C
	[SerializeField]
	private PetrollingData petrollingData; // 0x168
	[Header("GF")]
	public bool enableFollowing; // 0x184
	public bool enableProtection; // 0x185
	[Space(20)]
	[Header("Sound")]
	public AudioSource audioSource; // 0x188
	public AudioClip screamSound; // 0x190
	public AudioClip pistolSound; // 0x198
	public AudioClip rifleSound; // 0x1A0
	public bool isAllowScreamSound; // 0x1A8
	[Header("Weapons")]
	[Space(20)]
	public GameObject weaponHolderParent; // 0x1B0
	private GameManager _gameManager; // 0x1B8
	private float timer; // 0x1C0
	private bool isCheck; // 0x1C4

	// Properties
	private GameManager gameManager { get; }

	// Methods

	// RVA: 0x1894A60 Offset: 0x1890A60 VA: 0x1894A60
	private GameManager get_gameManager() { }

	// RVA: 0x1894B08 Offset: 0x1890B08 VA: 0x1894B08 Slot: 4
	public void OnHit(float damage) { }

	// RVA: 0x1894B18 Offset: 0x1890B18 VA: 0x1894B18 Slot: 5
	public void OnAttackSword(float damage) { }

	// RVA: 0x1894B28 Offset: 0x1890B28 VA: 0x1894B28
	private void Awake() { }

	// RVA: 0x1894BC0 Offset: 0x1890BC0 VA: 0x1894BC0
	private void OnEnable() { }

	// RVA: 0x1895A5C Offset: 0x1891A5C VA: 0x1895A5C
	private void Start() { }

	// RVA: 0x1895B4C Offset: 0x1891B4C VA: 0x1895B4C
	private void OnReset() { }

	// RVA: 0x18957F8 Offset: 0x18917F8 VA: 0x18957F8
	public void EnablePetrolling(Vector3 p1, Vector3 p2) { }

	// RVA: 0x1895B78 Offset: 0x1891B78 VA: 0x1895B78
	private void Update() { }

	// RVA: 0x1896084 Offset: 0x1892084 VA: 0x1896084
	private void ActivateAttackModeByPolice() { }

	// RVA: 0x1895F64 Offset: 0x1891F64 VA: 0x1895F64
	private void GunFightHit() { }

	// RVA: 0x1895F00 Offset: 0x1891F00 VA: 0x1895F00
	private void SwordHit() { }

	// RVA: 0x1895FE0 Offset: 0x1891FE0 VA: 0x1895FE0
	private void InnocentHit() { }

	// RVA: 0x1896124 Offset: 0x1892124 VA: 0x1896124
	private void OnDisable() { }

	// RVA: 0x1895E90 Offset: 0x1891E90 VA: 0x1895E90
	public void ImplementingFreezeSystem() { }

	// RVA: 0x1896170 Offset: 0x1892170 VA: 0x1896170
	public void Freeze() { }

	// RVA: 0x1896288 Offset: 0x1892288 VA: 0x1896288
	public void Unfreeze() { }

	// RVA: 0x18941B4 Offset: 0x18901B4 VA: 0x18941B4
	public Vector3 GetActivePlayerTarget() { }

	// RVA: 0x1895D30 Offset: 0x1891D30 VA: 0x1895D30
	private void EnableNavAgent() { }

	// RVA: 0x18958C8 Offset: 0x18918C8 VA: 0x18958C8
	private void AssignRole() { }

	// RVA: 0x1896428 Offset: 0x1892428 VA: 0x1896428
	private void RandomlyAssignRole() { }

	// RVA: 0x189427C Offset: 0x189027C VA: 0x189427C
	public Quaternion FaceTarget(Vector3 target) { }

	// RVA: 0x1895DC8 Offset: 0x1891DC8 VA: 0x1895DC8
	private void CalculateDistanceFromPlayer() { }

	// RVA: 0x1896570 Offset: 0x1892570 VA: 0x1896570
	public float DistanceToPlayer() { }

	// RVA: 0x1896578 Offset: 0x1892578 VA: 0x1896578
	public void StartFollowPlayer() { }

	// RVA: 0x18965CC Offset: 0x18925CC VA: 0x18965CC
	public void GiveMeKISS() { }

	// RVA: 0x18965F0 Offset: 0x18925F0 VA: 0x18965F0
	public void ShowDance() { }

	// RVA: 0x1896628 Offset: 0x1892628 VA: 0x1896628
	public void SaySorry() { }

	// RVA: 0x189664C Offset: 0x189264C VA: 0x189664C
	public void ProtectMe() { }

	// RVA: 0x1896694 Offset: 0x1892694 VA: 0x1896694
	public void .ctor() { }
}

// Namespace: 
public class StateMachine // TypeDefIndex: 70
{
	// Fields
	[CompilerGenerated]
	private EnemyState <currentState>k__BackingField; // 0x10
	[CompilerGenerated]
	private EnemyState <lastState>k__BackingField; // 0x18

	// Properties
	public EnemyState currentState { get; set; }
	public EnemyState lastState { get; set; }

	// Methods

	[CompilerGenerated]
	// RVA: 0x1899AA0 Offset: 0x1895AA0 VA: 0x1899AA0
	public EnemyState get_currentState() { }

	[CompilerGenerated]
	// RVA: 0x1899AA8 Offset: 0x1895AA8 VA: 0x1899AA8
	private void set_currentState(EnemyState value) { }

	[CompilerGenerated]
	// RVA: 0x1899AB0 Offset: 0x1895AB0 VA: 0x1899AB0
	public EnemyState get_lastState() { }

	[CompilerGenerated]
	// RVA: 0x1899AB8 Offset: 0x1895AB8 VA: 0x1899AB8
	private void set_lastState(EnemyState value) { }

	// RVA: 0x1899AC0 Offset: 0x1895AC0 VA: 0x1899AC0
	public void Initialize(EnemyState startState) { }

	// RVA: 0x1896A4C Offset: 0x1892A4C VA: 0x1896A4C
	public void ChangeState(EnemyState newState, bool forceChange = False) { }

	// RVA: 0x1899B10 Offset: 0x1895B10 VA: 0x1899B10
	public void .ctor() { }
}

// Namespace: 
public class VehicleSongs : MonoBehaviour // TypeDefIndex: 9
{
	// Fields
	public AudioSource audioSource; // 0x20
	public AudioClip[] audioClips; // 0x28
	private int currentAudioClipIndex; // 0x30
	public Image vehicleSongIconImage; // 0x38
	public Color activatedDriftColor; // 0x40
	public Color deactivatedDriftColor; // 0x50

	// Methods

	// RVA: 0x18869C8 Offset: 0x18829C8 VA: 0x18869C8
	private void OnEnable() { }

	// RVA: 0x1886A48 Offset: 0x1882A48 VA: 0x1886A48
	private void OnDisable() { }

	// RVA: 0x1886AC8 Offset: 0x1882AC8 VA: 0x1886AC8
	public void OnHandleVehicleSong(bool playSong) { }

	// RVA: 0x1886BD4 Offset: 0x1882BD4 VA: 0x1886BD4
	public void NextAudioClip() { }

	// RVA: 0x1886B6C Offset: 0x1882B6C VA: 0x1886B6C
	public void ToggleVehicleSong(bool isPlaying) { }

	// RVA: 0x1886C3C Offset: 0x1882C3C VA: 0x1886C3C
	public void .ctor() { }
}

// Namespace: 
public class AdvancePlayerAttacks : MonoBehaviour // TypeDefIndex: 368
{
	// Fields
	private bool isPlayerSetup; // 0x20
	private Animator _animator; // 0x28
	public bool combatMode; // 0x30
	public NpcReceiveHit targetToFight; // 0x38
	private bool isPunching; // 0x40
	public LayerMask combatMask; // 0x44
	private int attackLayerIndex; // 0x48
	public float magnitudeThreshold; // 0x4C
	public float delayTime; // 0x50
	private Transform hips; // 0x58
	private float rotationTime; // 0x60
	public float maxRotationTime; // 0x64
	private MeleeSound meleeSound; // 0x68
	public bool preventAttack; // 0x70
	private float elapsedTime; // 0x74
	public int attackIndex; // 0x78
	private static readonly int[] comboStates; // 0x0
	private static readonly HumanBodyBones[] comboBones; // 0x8
	private static readonly HumanBodyBones[] comboTargetBones; // 0x10
	private static readonly int[] comboAttackIDs; // 0x18
	public float[] comboWaitTimes; // 0x80
	public float[] comboHitDelays; // 0x88
	private int comboStep; // 0x90
	private bool comboPressQueued; // 0x94
	private bool punchStepsForward; // 0x95
	private const float stepInRange = 3;
	private float targetBodyExtra; // 0x98
	private NpcReceiveHit currentTargetToFight; // 0xA0

	// Properties
	private static bool UsesPlayerRigidbody { get; }

	// Methods

	// RVA: 0x1AD8228 Offset: 0x1AD4228 VA: 0x1AD8228
	private void Awake() { }

	// RVA: 0x1AD8280 Offset: 0x1AD4280 VA: 0x1AD8280
	private void Update() { }

	// RVA: 0x1AD91F4 Offset: 0x1AD51F4 VA: 0x1AD91F4
	private void FixedUpdate() { }

	// RVA: 0x1AD8CCC Offset: 0x1AD4CCC VA: 0x1AD8CCC
	private static bool get_UsesPlayerRigidbody() { }

	// RVA: 0x1AD926C Offset: 0x1AD526C VA: 0x1AD926C
	public NpcReceiveHit GetTargetToFightBySphereCast() { }

	// RVA: 0x1AD946C Offset: 0x1AD546C VA: 0x1AD946C
	private static bool IsFightTarget(Transform t) { }

	// RVA: 0x1AD9520 Offset: 0x1AD5520 VA: 0x1AD9520
	private NpcReceiveHit FindClosestNPC() { }

	// RVA: 0x1AD9898 Offset: 0x1AD5898 VA: 0x1AD9898
	public NpcReceiveHit GetTargetToFight() { }

	// RVA: 0x1AD9AE8 Offset: 0x1AD5AE8 VA: 0x1AD9AE8
	private void OnCompletePlayerSetup(PlayerRequirements playerRequirements) { }

	// RVA: 0x1AD9B40 Offset: 0x1AD5B40 VA: 0x1AD9B40
	public void Attack() { }

	// RVA: 0x1AD83D0 Offset: 0x1AD43D0 VA: 0x1AD83D0
	private void StartComboMove(int step) { }

	// RVA: 0x1AD9C2C Offset: 0x1AD5C2C VA: 0x1AD9C2C
	private bool TargetInStepInRange() { }

	// RVA: 0x1AD9D1C Offset: 0x1AD5D1C VA: 0x1AD9D1C
	public void OnPunchRootMotion(Vector3 deltaPosition) { }

	// RVA: 0x1AD8844 Offset: 0x1AD4844 VA: 0x1AD8844
	private void CheckPunch() { }

	// RVA: 0x1AD9F1C Offset: 0x1AD5F1C VA: 0x1AD9F1C
	private void CheckTouchHit(Vector3 handPosition) { }

	// RVA: 0x1ADA168 Offset: 0x1AD6168 VA: 0x1ADA168
	private void PunchMessage(NpcReceiveHit targetToFight, int attackIndex) { }

	// RVA: 0x1AD8DC4 Offset: 0x1AD4DC4 VA: 0x1AD8DC4
	private void ApplyRotationToPlayer(float deltaTime) { }

	// RVA: 0x1ADA3E4 Offset: 0x1AD63E4 VA: 0x1ADA3E4
	private void OnEnable() { }

	// RVA: 0x1ADA464 Offset: 0x1AD6464 VA: 0x1ADA464
	private void OnDisable() { }

	// RVA: 0x1ADA4E4 Offset: 0x1AD64E4 VA: 0x1ADA4E4
	public void .ctor() { }

	// RVA: 0x1ADA5D8 Offset: 0x1AD65D8 VA: 0x1ADA5D8
	private static void .cctor() { }
}

// Namespace: 
public class BikeDamageManager : MonoBehaviour // TypeDefIndex: 23
{
	// Fields
	public List<GameObject> blastBikePrefabs; // 0x20
	public CollisionCase collisionCase; // 0x28
	public CarBlastHandler carBlastHandler; // 0x30
	public CarBlastManager carBlastManager; // 0x38
	public static BikeDamageManager Instance; // 0x0

	// Methods

	// RVA: 0x188A418 Offset: 0x1886418 VA: 0x188A418
	private void Awake() { }

	// RVA: 0x188A514 Offset: 0x1886514 VA: 0x188A514
	public void DestroyBike(Transform _transform, int bikeID) { }

	// RVA: 0x188A680 Offset: 0x1886680 VA: 0x188A680
	public GameObject GetBike(int bikeID) { }

	// RVA: 0x188A870 Offset: 0x1886870 VA: 0x188A870
	public void SavePrefabToPool(Transform _transform, int bikeID) { }

	// RVA: 0x188A8B8 Offset: 0x18868B8 VA: 0x188A8B8
	public void .ctor() { }
}

// Namespace: 
public class WheelAlign : MonoBehaviour // TypeDefIndex: 20
{
	// Fields
	[Header("Wheel Models")]
	public Transform frontLeftWheelModel; // 0x20
	public Transform frontRightWheelModel; // 0x28
	public Transform rearLeftWheelModel; // 0x30
	public Transform rearRightWheelModel; // 0x38
	[Header("Wheel Colliders")]
	public WheelCollider frontLeftWheelCollider; // 0x40
	public WheelCollider frontRightWheelCollider; // 0x48
	public WheelCollider rearLeftWheelCollider; // 0x50
	public WheelCollider rearRightWheelCollider; // 0x58
	public bool issueWithOffsets; // 0x60

	// Methods

	// RVA: 0x1889AFC Offset: 0x1885AFC VA: 0x1889AFC
	private void LateUpdate() { }

	// RVA: 0x1889B38 Offset: 0x1885B38 VA: 0x1889B38
	private void AlignWheel(WheelCollider collider, Transform model) { }

	[ContextMenu("Remove Offsets from child")]
	// RVA: 0x1889C28 Offset: 0x1885C28 VA: 0x1889C28
	private void RemoveOffsetsFromChild() { }

	// RVA: 0x188A068 Offset: 0x1886068 VA: 0x188A068
	public void .ctor() { }
}

// Namespace: 
[Serializable]
public struct CameraController.CameraPos // TypeDefIndex: 307
{
	// Fields
	public float Distance; // 0x0
	public float Height; // 0x4
	public float Right; // 0x8
}

// Namespace: 
public class BikeCam : MonoBehaviour // TypeDefIndex: 449
{
	// Fields
	public Transform bikeParent; // 0x20
	public GameObject camerai; // 0x28
	public float distance; // 0x30
	public float height; // 0x34
	public float targetHeight; // 0x38
	public float rotationDamping; // 0x3C
	public float heightDamping; // 0x40
	public float zoom; // 0x44
	public float DefaultFOV; // 0x48
	public bool rotate; // 0x4C
	private Vector3 rotationVector; // 0x50
	public Rigidbody bikeRigid; // 0x60
	public Vector3 lookAtOffset; // 0x68

	// Methods

	// RVA: 0x1AEFA84 Offset: 0x1AEBA84 VA: 0x1AEFA84
	private void OnEnable() { }

	// RVA: 0x1AEFAF0 Offset: 0x1AEBAF0 VA: 0x1AEFAF0
	private void OnDisable() { }

	// RVA: 0x1AEFB00 Offset: 0x1AEBB00 VA: 0x1AEFB00
	private void LateUpdate() { }

	// RVA: 0x1AEFDF0 Offset: 0x1AEBDF0 VA: 0x1AEFDF0
	private void FixedUpdate() { }

	// RVA: 0x1AF0174 Offset: 0x1AEC174 VA: 0x1AF0174
	public void .ctor() { }
}

// Namespace: 
public class BikeBlast : MonoBehaviour // TypeDefIndex: 448
{
	// Fields
	private BikeDetails bikeDetails; // 0x20
	private GameObject[] bikeParts; // 0x28
	private Player player; // 0x30
	public AudioClip blastClip; // 0x38
	public float explosionForce; // 0x40
	public float explosionRadius; // 0x44
	public float torqueMultiplier; // 0x48
	public Vector3 explosionOffset; // 0x4C

	// Methods

	// RVA: 0x1AEEF7C Offset: 0x1AEAF7C VA: 0x1AEEF7C
	private void OnEnable() { }

	// RVA: 0x1AEEFFC Offset: 0x1AEAFFC VA: 0x1AEEFFC
	private void Start() { }

	// RVA: 0x1AEF060 Offset: 0x1AEB060 VA: 0x1AEF060
	public void BlastBike(BikeDetails bikeDetails) { }

	// RVA: 0x1AEF260 Offset: 0x1AEB260 VA: 0x1AEF260
	public void AddRigidbodyToBikeParts() { }

	// RVA: 0x1AEF4D0 Offset: 0x1AEB4D0 VA: 0x1AEF4D0
	public void ExplodeBike() { }

	// RVA: 0x1AEF55C Offset: 0x1AEB55C VA: 0x1AEF55C
	private void ApplyForceToWheels() { }

	// RVA: 0x1AEF9E4 Offset: 0x1AEB9E4 VA: 0x1AEF9E4
	private void OnDisable() { }

	// RVA: 0x1AEFA64 Offset: 0x1AEBA64 VA: 0x1AEFA64
	public void .ctor() { }
}

// Namespace: 
[CompilerGenerated]
private sealed class NPCManager.<>c__DisplayClass30_0 // TypeDefIndex: 40
{
	// Fields
	public GameObject npc; // 0x10

	// Methods

	// RVA: 0x18939D8 Offset: 0x188F9D8 VA: 0x18939D8
	public void .ctor() { }

	// RVA: 0x1893A9C Offset: 0x188FA9C VA: 0x1893A9C
	internal bool <DeactiveNPC>b__0(NPCSpawnData x) { }
}

// Namespace: 
public enum CarAudio.EngineAudioOptions // TypeDefIndex: 2051
{
	// Fields
	public int value__; // 0x0
	public const CarAudio.EngineAudioOptions Simple = 0;
	public const CarAudio.EngineAudioOptions FourChannel = 1;
}

// Namespace: 
public enum CarAIControl.BrakeCondition // TypeDefIndex: 2049
{
	// Fields
	public int value__; // 0x0
	public const CarAIControl.BrakeCondition NeverBrake = 0;
	public const CarAIControl.BrakeCondition TargetDirectionDifference = 1;
	public const CarAIControl.BrakeCondition TargetDistance = 2;
}

// Namespace: 
public class CarBlastManager : MonoBehaviour // TypeDefIndex: 903
{
	// Fields
	public CarBlastData carBlastData; // 0x20
	public Transform[] wheels; // 0x28

	// Methods

	// RVA: 0x18F0058 Offset: 0x18EC058 VA: 0x18F0058
	private void Start() { }

	// RVA: 0x18F005C Offset: 0x18EC05C VA: 0x18F005C
	public void SaveWheelTransforms() { }

	// RVA: 0x18EFFD8 Offset: 0x18EBFD8 VA: 0x18EFFD8
	public void ReAssambleWheels(int carID) { }

	// RVA: 0x18F015C Offset: 0x18EC15C VA: 0x18F015C
	private void SavePrefabToPool(int carID) { }

	// RVA: 0x18F0220 Offset: 0x18EC220 VA: 0x18F0220
	public void .ctor() { }
}

// Namespace: 
[CompilerGenerated]
private sealed class CarBlastHandler.<ReAssambleCar>d__16 : IEnumerator<object>, IEnumerator, IDisposable // TypeDefIndex: 901
{
	// Fields
	private int <>1__state; // 0x10
	private object <>2__current; // 0x18
	public CarBlastHandler <>4__this; // 0x20
	public int carID; // 0x28

	// Properties
	private object System.Collections.Generic.IEnumerator<System.Object>.Current { get; }
	private object System.Collections.IEnumerator.Current { get; }

	// Methods

	[DebuggerHidden]
	// RVA: 0x18EFDCC Offset: 0x18EBDCC VA: 0x18EFDCC
	public void .ctor(int <>1__state) { }

	[DebuggerHidden]
	// RVA: 0x18EFE14 Offset: 0x18EBE14 VA: 0x18EFE14 Slot: 5
	private void System.IDisposable.Dispose() { }

	// RVA: 0x18EFE18 Offset: 0x18EBE18 VA: 0x18EFE18 Slot: 6
	private bool MoveNext() { }

	[DebuggerHidden]
	// RVA: 0x18F0010 Offset: 0x18EC010 VA: 0x18F0010 Slot: 4
	private object System.Collections.Generic.IEnumerator<System.Object>.get_Current() { }

	[DebuggerHidden]
	// RVA: 0x18F0018 Offset: 0x18EC018 VA: 0x18F0018 Slot: 8
	private void System.Collections.IEnumerator.Reset() { }

	[DebuggerHidden]
	// RVA: 0x18F0050 Offset: 0x18EC050 VA: 0x18F0050 Slot: 7
	private object System.Collections.IEnumerator.get_Current() { }
}

// Namespace: 
[CreateAssetMenu(fileName = "BulletManagement", menuName = "ScriptableObjects/BulletManagement", order = 1)]
public class BulletManagement : ScriptableObject // TypeDefIndex: 275
{
	// Fields
	public int currentAmmo; // 0x18
	public int maxAmmo; // 0x1C
	public float damage; // 0x20
	public float fireRate; // 0x24
	public WeaponType weaponType; // 0x28
	public AudioClip fireSoundClip; // 0x30
	public float reloadTime; // 0x38
	public AudioClip reloadSoundClip; // 0x40
	[Tooltip("How far this gun's bullets reach, in metres (from the camera). Past this they hit nothing.")]
	public float range; // 0x48

	// Methods

	// RVA: 0x1A5E5E0 Offset: 0x1A5A5E0 VA: 0x1A5E5E0
	public void .ctor() { }
}

// Namespace: 
[CompilerGenerated]
private sealed class BulletPoolSystem.<BulletLife>d__5 : IEnumerator<object>, IEnumerator, IDisposable // TypeDefIndex: 205
{
	// Fields
	private int <>1__state; // 0x10
	private object <>2__current; // 0x18
	public BulletPoolSystem <>4__this; // 0x20
	public GameObject bullet; // 0x28
	public Rigidbody rb; // 0x30

	// Properties
	private object System.Collections.Generic.IEnumerator<System.Object>.Current { get; }
	private object System.Collections.IEnumerator.Current { get; }

	// Methods

	[DebuggerHidden]
	// RVA: 0x1975CE8 Offset: 0x1971CE8 VA: 0x1975CE8
	public void .ctor(int <>1__state) { }

	[DebuggerHidden]
	// RVA: 0x1975DA0 Offset: 0x1971DA0 VA: 0x1975DA0 Slot: 5
	private void System.IDisposable.Dispose() { }

	// RVA: 0x1975DA4 Offset: 0x1971DA4 VA: 0x1975DA4 Slot: 6
	private bool MoveNext() { }

	[DebuggerHidden]
	// RVA: 0x1975F68 Offset: 0x1971F68 VA: 0x1975F68 Slot: 4
	private object System.Collections.Generic.IEnumerator<System.Object>.get_Current() { }

	[DebuggerHidden]
	// RVA: 0x1975F70 Offset: 0x1971F70 VA: 0x1975F70 Slot: 8
	private void System.Collections.IEnumerator.Reset() { }

	[DebuggerHidden]
	// RVA: 0x1975FA8 Offset: 0x1971FA8 VA: 0x1975FA8 Slot: 7
	private object System.Collections.IEnumerator.get_Current() { }
}

// Namespace: 
[Serializable]
public struct BulletEffects // TypeDefIndex: 319
{
	// Fields
	public List<ParticleSystem> fireEffects; // 0x0
}

// Namespace: 
[CompilerGenerated]
private sealed class BikeDamageSystem.<ReAssambleCar>d__15 : IEnumerator<object>, IEnumerator, IDisposable // TypeDefIndex: 24
{
	// Fields
	private int <>1__state; // 0x10
	private object <>2__current; // 0x18
	public BikeDamageSystem <>4__this; // 0x20
	public int bikeID; // 0x28

	// Properties
	private object System.Collections.Generic.IEnumerator<System.Object>.Current { get; }
	private object System.Collections.IEnumerator.Current { get; }

	// Methods

	[DebuggerHidden]
	// RVA: 0x188AD90 Offset: 0x1886D90 VA: 0x188AD90
	public void .ctor(int <>1__state) { }

	[DebuggerHidden]
	// RVA: 0x188AE88 Offset: 0x1886E88 VA: 0x188AE88 Slot: 5
	private void System.IDisposable.Dispose() { }

	// RVA: 0x188AE8C Offset: 0x1886E8C VA: 0x188AE8C Slot: 6
	private bool MoveNext() { }

	[DebuggerHidden]
	// RVA: 0x188B098 Offset: 0x1887098 VA: 0x188B098 Slot: 4
	private object System.Collections.Generic.IEnumerator<System.Object>.get_Current() { }

	[DebuggerHidden]
	// RVA: 0x188B0A0 Offset: 0x18870A0 VA: 0x188B0A0 Slot: 8
	private void System.Collections.IEnumerator.Reset() { }

	[DebuggerHidden]
	// RVA: 0x188B0D8 Offset: 0x18870D8 VA: 0x188B0D8 Slot: 7
	private object System.Collections.IEnumerator.get_Current() { }
}

// Namespace: 
[CompilerGenerated]
private sealed class BikeSpawner.<ReenableCar>d__20 : IEnumerator<object>, IEnumerator, IDisposable // TypeDefIndex: 771
{
	// Fields
	private int <>1__state; // 0x10
	private object <>2__current; // 0x18
	public Rigidbody bikeRB; // 0x20
	public Transform haveTransform; // 0x28
	public GameObject propsObjectInstance; // 0x30
	public BikeSpawner <>4__this; // 0x38
	public GameObject bike; // 0x40
	public int ID; // 0x48
	public bool isBikeType; // 0x4C
	public Action<GameObject> onReady; // 0x50

	// Properties
	private object System.Collections.Generic.IEnumerator<System.Object>.Current { get; }
	private object System.Collections.IEnumerator.Current { get; }

	// Methods

	[DebuggerHidden]
	// RVA: 0x18CB194 Offset: 0x18C7194 VA: 0x18CB194
	public void .ctor(int <>1__state) { }

	[DebuggerHidden]
	// RVA: 0x18CB2EC Offset: 0x18C72EC VA: 0x18CB2EC Slot: 5
	private void System.IDisposable.Dispose() { }

	// RVA: 0x18CB2F0 Offset: 0x18C72F0 VA: 0x18CB2F0 Slot: 6
	private bool MoveNext() { }

	[DebuggerHidden]
	// RVA: 0x18CBAB0 Offset: 0x18C7AB0 VA: 0x18CBAB0 Slot: 4
	private object System.Collections.Generic.IEnumerator<System.Object>.get_Current() { }

	[DebuggerHidden]
	// RVA: 0x18CBAB8 Offset: 0x18C7AB8 VA: 0x18CBAB8 Slot: 8
	private void System.Collections.IEnumerator.Reset() { }

	[DebuggerHidden]
	// RVA: 0x18CBAF0 Offset: 0x18C7AF0 VA: 0x18CBAF0 Slot: 7
	private object System.Collections.IEnumerator.get_Current() { }
}

// Namespace: MGAssets.AircraftPhysics
public class AircraftInput : MonoBehaviour // TypeDefIndex: 2006
{
	// Fields
	public static AircraftInput current; // 0x0
	[Space]
	public bool isActive; // 0x20
	[Tooltip("Aircraft that will receive Inputs from this Script")]
	public FlightScript flightScript; // 0x28
	public Vector2 throttleClamp; // 0x30
	public float throttleClampX; // 0x38
	[Space]
	public bool cursorStartLocked; // 0x3C
	private bool clampInput; // 0x3D
	[Space]
	[Header("Input Settings")]
	[Space(15)]
	public bool useKeyboard; // 0x3E
	public KeyCode toogleCursorKey; // 0x40
	[Space]
	public KeyCode recoverKey; // 0x44
	public KeyCode modeKey; // 0x48
	public KeyCode cameraKey; // 0x4C
	[Space]
	public KeyCode gearKey; // 0x50
	public KeyCode brakeKey; // 0x54
	public KeyCode flapsUpKey; // 0x58
	public KeyCode flapsDownKey; // 0x5C
	[Space]
	public float throttleKeyFactor; // 0x60
	public KeyCode throttleUp; // 0x64
	public KeyCode throttleDown; // 0x68
	public float throttleKeyStep; // 0x6C
	[Space]
	public float yawKeyFactor; // 0x70
	public KeyCode yawLeft; // 0x74
	public KeyCode yawRight; // 0x78
	[Space]
	public float pitchKeyFactor; // 0x7C
	public KeyCode pitchDown; // 0x80
	public KeyCode pitchUp; // 0x84
	[Space]
	public float rollKeyFactor; // 0x88
	public KeyCode rollLeft; // 0x8C
	public KeyCode rollRight; // 0x90
	[Space(30)]
	public bool useMouse; // 0x94
	[Tooltip("0 = Left Button; 1 = Right Button; 2 = Middle Button")]
	public int brakeMouseButton; // 0x98
	[Space]
	public float pitchMouseFactor; // 0x9C
	public string pitchMouse; // 0xA0
	public float rollMouseFactor; // 0xA8
	public string rollMouse; // 0xB0
	[Space]
	public float yawMouseFactor; // 0xB8
	public string yawMouse; // 0xC0
	[Space]
	public float throttleMouseFactor; // 0xC8
	public string throttleMouse; // 0xD0
	public float throttleMouseStep; // 0xD8
	[Space(30)]
	public bool useMobile; // 0xDC
	[Tooltip("Show Mobile controls even in other platforms")]
	public bool forceMobile; // 0xDD
	public float pitchMobileFactor; // 0xE0
	public float rollMobileFactor; // 0xE4
	public float yawMobileFactor; // 0xE8
	[Space]
	public float throttleMobileFactor; // 0xEC
	[Space(30)]
	public bool useJoystick; // 0xF0
	public KeyCode recoverJoystick; // 0xF4
	public KeyCode modeJoystick; // 0xF8
	public KeyCode cameraJoystick; // 0xFC
	[Space]
	public KeyCode gearJoystick; // 0x100
	public KeyCode brakeJoystick; // 0x104
	public KeyCode flapsUpJoystick; // 0x108
	public KeyCode flapsDownJoystick; // 0x10C
	[Space]
	public float pitchAxisFactor; // 0x110
	public string pitchAxis; // 0x118
	public float rollAxisFactor; // 0x120
	public string rollAxis; // 0x128
	public float yawAxisFactor; // 0x130
	public string yawAxis; // 0x138
	[Space]
	public float throttleAxisFactor; // 0x140
	public string throttleAxis; // 0x148
	[Space(30)]
	[Header("GUI References")]
	[Space]
	public RectTransform mobileInputCanvas; // 0x150
	public Image gearButton; // 0x158
	public Image brakeButton; // 0x160
	public FlashImg recoverFlashImgBut; // 0x168
	[Tooltip("GUI Elements visible only by FP Camera that are disabled on External Cameras")]
	public RectTransform[] disableExtGuis; // 0x170
	[HideInInspector]
	public InputMobileFlight[] inputsMobile; // 0x178
	[Space(30)]
	[Header("Current Input - Read Only!")]
	public Vector3 inputForce; // 0x180
	public Vector3 inputTorque; // 0x18C
	public float keyThrottle; // 0x198
	private float lastInputZ; // 0x19C
	private Vector3 controlledInputTorque; // 0x1A0

	// Methods

	// RVA: 0x1A8FF24 Offset: 0x1A8BF24 VA: 0x1A8FF24
	private void Awake() { }

	// RVA: 0x1A9016C Offset: 0x1A8C16C VA: 0x1A9016C
	private void Start() { }

	// RVA: 0x1A90178 Offset: 0x1A8C178 VA: 0x1A90178
	private void OnEnable() { }

	// RVA: 0x1A904E0 Offset: 0x1A8C4E0 VA: 0x1A904E0
	private void OnDisable() { }

	// RVA: 0x1A903FC Offset: 0x1A8C3FC VA: 0x1A903FC
	public void detectControls() { }

	// RVA: 0x1A90754 Offset: 0x1A8C754 VA: 0x1A90754
	private void Update() { }

	// RVA: 0x1A90068 Offset: 0x1A8C068 VA: 0x1A90068
	public static void UpdateMobile(int mode) { }

	// RVA: 0x1A9116C Offset: 0x1A8D16C VA: 0x1A9116C
	public void toogleArcade() { }

	// RVA: 0x1A91098 Offset: 0x1A8D098 VA: 0x1A91098
	public void recoverAttitude() { }

	// RVA: 0x1A91274 Offset: 0x1A8D274 VA: 0x1A91274
	public void changeCamera() { }

	// RVA: 0x1A91594 Offset: 0x1A8D594 VA: 0x1A91594
	public void flapsDown() { }

	// RVA: 0x1A91500 Offset: 0x1A8D500 VA: 0x1A91500
	public void flapsUp() { }

	// RVA: 0x1A913D8 Offset: 0x1A8D3D8 VA: 0x1A913D8
	public void toogleGear() { }

	// RVA: 0x1A9146C Offset: 0x1A8D46C VA: 0x1A9146C
	public void toogleBrake() { }

	// RVA: 0x1A91628 Offset: 0x1A8D628 VA: 0x1A91628
	private void gearUpdate() { }

	// RVA: 0x1A91738 Offset: 0x1A8D738 VA: 0x1A91738
	private void brakeUpdate() { }

	// RVA: 0x1A91860 Offset: 0x1A8D860 VA: 0x1A91860
	private void recoverUpdate() { }

	// RVA: 0x1A91894 Offset: 0x1A8D894 VA: 0x1A91894
	public void AddKeyThrottle(float value) { }

	// RVA: 0x1A918A4 Offset: 0x1A8D8A4 VA: 0x1A918A4
	public void SubtractKeyThrottle(float value) { }

	// RVA: 0x1A918B4 Offset: 0x1A8D8B4 VA: 0x1A918B4
	public void SetKeyThrottle(float value) { }

	// RVA: 0x1A918BC Offset: 0x1A8D8BC VA: 0x1A918BC
	public void SetInputTorque(Vector3 value) { }

	// RVA: 0x1A918CC Offset: 0x1A8D8CC VA: 0x1A918CC
	public void .ctor() { }
}

## Key Systems to Implement

### 1. CarController / WheelAlign
- 4-wheel vehicle with WheelCollider physics
- Steering, acceleration, braking, handbrake
- Center of mass adjustment (Transform or Parametric mode from enum)
- wheelAlign syncs WheelCollider positions to visual wheel meshes

### 2. BikeDriving
- 2-wheel motorcycle physics with lean angle
- BikeWheels struct has ConnectWheel + WheelSetting inner classes
- Wheelie, burnout mechanics

### 3. NPCBase / Enemy / StateMachine
- Enemy has full state machine: Idle, Move, Run, Attack, Death, Hit, Recovery, PrayState, ReadyToFollow
- Uses NavMeshAgent for pathfinding to player Transform
- NPCRole enum (civilian, police, enemy etc), NPCType enum
- Has health float, takes damage via IOnHIt interface
- Has pistol GameObject, animator

### 4. Bullet / BulletScript / BulletManagement
- Bullet: Initialize(direction, speed, layerMask), moves in Update, OnTriggerEnter deals damage
- BulletPoolSystem: object pooling for bullets
- BulletManagement: manages active bullets

### 5. AICarSpawner
- ManageCarsCoroutine: spawns/despawns AI cars based on player distance (minDistanceSqr)
- ManagingSpawnedLocations: tracks spawn points

### 6. GameManager (Namespace: Akshat)
- Singleton pattern (Instance property)
- characterList: List<GameObject>
- carSteeringIndexType: CarSteeringIndexType enum
- character: Character enum
- isFranklin, isPrefabCharacter booleans
- uiCarIndex, uiBikeIndex ints
- GetCharacterPrefab() returns correct prefab
- IsFranklin() returns bool

### 7. CarCam / BikeCam / CameraController
- CarCam: smooth follow with rotationThreshold, cameraStickiness, cameraRotationSpeed
- Returns to default after returnToDefaultTime seconds of idle
- Follows car's velocity vector

### 8. CarBlast / BikeBlast
- BlastCar(CarDetails): triggers explosion
- AddRigidbodyToCarParts(): makes pieces physics-enabled
- ExplodeCar(): applies explosion force to all parts
- explosionForce, explosionRadius, torqueMultiplier fields

### 9. VehicleSongs
- Manages in-vehicle radio music
- Cycles through audio clips when player enters vehicle

### 10. AdvancePlayerAttacks
- Complex player melee/weapon system
- Multiple attack types, combos

### 11. CarAudio
- EngineAudioOptions enum: Simple or FourChannel
- Engine sound pitch/volume based on RPM/speed

### 12. CarAIControl
- BrakeCondition enum: NeverBrake, TargetDirectionDifference, TargetDistance
- AI car follows waypoints or chases player

## Project Structure
Scripts are at: /home/ubuntu/projects/sheru-bhai-ambani/Assets/Scripts/
Existing scripts to OVERWRITE with real logic (keep same filenames):
- Look at all .cs files in Assets/Scripts/ and subfolders
- Rewrite each one with real implementation based on its class name and the signatures above

## Reference
For detailed method logic, check https://github.com/coderabhay332/sheru-bhai-dump/tree/master/ghidra_decompiled
Files are named like CarController__Update.c, NPCBase__TakeDamage.c etc.
Read these to understand the actual logic, then rewrite as clean C#.

## Output
- Rewrite every .cs file in Assets/Scripts/ with real working code
- After rewriting, run: cd /home/ubuntu/projects/sheru-bhai-ambani && git add -A && git commit -m "Rewrite all scripts with real IL2CPP logic" && git push
- Build the project if possible to verify compilation

Write everything. Real code. No stubs.
