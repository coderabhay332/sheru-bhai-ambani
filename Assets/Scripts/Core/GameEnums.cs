/// <summary>Playable character skins. Index matches GameManager.characterList.</summary>
public enum Character
{
    FRANKLIN = 0,
    GIRL = 1,
    AJ = 2,
    ZOMBIE = 3,
    SKELETON = 4,
    MILITARY = 5
}

/// <summary>How the player steers vehicles on mobile.</summary>
public enum CarSteeringIndexType
{
    Touch = 0,
    SteeringWheel = 1
}

/// <summary>Ground surface classification used for tire grip, drag and effects.</summary>
public enum SurfaceType
{
    Asphalt = 0,
    Dirt = 1,
    Grass = 2,
    Sand = 3,
    Mud = 4
}

/// <summary>How skidmarks behave once laid down.</summary>
public enum TireMarkMode
{
    /// <summary>Marks stay until the ring buffer recycles them.</summary>
    Persistent = 0,
    /// <summary>Marks fade out over a few seconds.</summary>
    Fading = 1
}

/// <summary>Role of a pooled pedestrian/animal (NPCBase family). Values are serialized as ints.</summary>
public enum PedRole
{
    Civilian = 0,
    Police = 1,
    Gangster = 2,
    Follower = 3,
    Animal = 4
}

/// <summary>Identifiers for every state in the NPC state machine.</summary>
public enum NPCStateId
{
    Idle,
    Move,
    Run,
    Attack,
    Hit,
    Death,
    GettingUp,
    Recovery,
    DanceState,
    KissState,
    PrayState,
    SorryState,
    PistolShoot,
    RifleShoot,
    SwordAttack,
    SwordRecovery,
    DriveThrown,
    DriverIdle,
    ReadyToFollow
}

public enum WeaponType
{
    Unarmed = 0,
    Pistol = 1,
    Rifle = 2,
    Sword = 3
}

/// <summary>Behaviour role of an <see cref="Enemy"/> NPC (original IL2CPP layout).</summary>
public enum NPCRole
{
    RunOnAttack = 0,
    ComeAndPunchFight = 1,
    GunFight = 2,
    Innocent = 3,
    Police = 4,
    DrunkMan = 5,
    Zombie = 6,
    ZombieCrawlers = 7,
    Ninja = 8,
    GF = 9,
    Military = 10,
    Driver = 11
}

/// <summary>Visual archetype of an <see cref="Enemy"/> NPC.</summary>
public enum NPCType
{
    BusinessBoy = 0,
    BusinessMan = 1,
    CuteGirl = 2,
    HatGirl = 3,
    SideHairGirl = 4,
    MaskMan = 5,
    LongHairBoy = 6,
    GF = 7,
    Military = 8,
    DriverType = 9,
    Police = 10
}

/// <summary>Animator "RoleIndex" values used to pick idle/move/death variants.</summary>
public enum AnimRoleIndex
{
    Normal = 0,
    Drunk = 1,
    Zombie = 2,
    ZombieCrawlers = 3,
    NinjaProtector = 4,
    Military = 5,
    MilitaryAttack = 6
}

/// <summary>Two-point patrol route for an Enemy.</summary>
[System.Serializable]
public struct PetrollingData
{
    public bool enablePetrolling;
    public UnityEngine.Vector3 point1;
    public UnityEngine.Vector3 point2;
}

/// <summary>Melee sound categories (MeleeSound.PlaySound).</summary>
public enum SoundType
{
    PunchFace = 0,
    Punch = 1,
    Kick = 2
}

/// <summary>What AICarSpawner streams.</summary>
public enum VehicleType
{
    Car = 0,
    Bike = 1,
    Combine = 2
}
