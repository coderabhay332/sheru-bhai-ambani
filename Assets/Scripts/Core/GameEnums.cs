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

/// <summary>Broad NPC role, drives reaction logic.</summary>
public enum NPCRole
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
