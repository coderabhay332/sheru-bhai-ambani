# SHERU BHAI GAME — FULL CLONE BRIEF
## Unity 2023.3.0b10 | Android | Open World GTA-style

You are working in `/root/projects/sheru-bhai-ambani` — an already scaffolded Unity project.
RE artifacts are at `/root/projects/sheru-bhai-re/`.

**Goal:** Implement ALL core game systems as working C# MonoBehaviour scripts based on the IL2CPP reverse-engineered class signatures. Build everything — real working code, no stubs, no TODOs.

---

## Package Info
- Package: `com.Skorax.SheruBhaiGame`
- Engine: Unity 2023.3.0b10
- Target: Android (IL2CPP, ASTC textures)
- Dependencies needed in Packages/manifest.json:
  - `com.unity.inputsystem` (new input system)
  - `com.unity.ai.navigation` (NavMesh agents)
  - `com.unity.textmeshpro`
  - `com.unity.vehicles` (WheelCollider physics)
  - `com.unity.cinemachine`

---

## Project Folder Structure

```
Assets/
  Scripts/
    Core/
      GameManager.cs
      SceneLoader.cs
    Player/
      PlayerController.cs
      PlayerHealth.cs
      PlayerCameraPos.cs
      PlayerImpactCheck.cs
      CharacterData.cs
      MovePlayerToCarLocation.cs
    Vehicles/
      CarController.cs
      BikeController.cs
      VehicleSongs.cs
      UiCarSpawner.cs
      StuntCarSpawner.cs
    NPC/
      NPCBase.cs
      NPCManager.cs
      PedNPCTree.cs
      AnimalNPCTree.cs
      NPCCustomize.cs
      NPCWaypoint.cs
    NPC/States/
      AttackState_NPC.cs
      DanceState_NPC.cs
      DeathState_NPC.cs
      DriveThrown_NPC.cs
      DriverIdle_NPC.cs
      GettingUPState_NPC.cs
      HitState_NPC.cs
      Idle_NPC.cs
      KissState_NPC.cs
      MoveState_NPC.cs
      PistolShootState_NPC.cs
      PrayState_NPC.cs
      ReadyToFollowState_NPC.cs
      RecoveryState_NPC.cs
      RifleShootState_NPC.cs
      RunState_NPC.cs
      SorryState_NPC.cs
      SwordAttackState_NPC.cs
      SwordRecoveryState_NPC.cs
    World/
      MapManager.cs
      WantedSystem.cs
    UI/
      GameplayModScreen.cs
      CartScreenUI.cs
      HUDController.cs
    Weapons/
      WeaponBase.cs
      WeaponPickup.cs
    Mods/
      ModMenuOptions.cs (enum)
      OnTapVehicleSpawn.cs
    Rendering/
      Render3DCharacter.cs
  Scenes/
    MainMenu.unity (already exists)
    GameWorld.unity (already exists)
  Prefabs/ (already exists)
  Textures/ (already exists)
  Audio/ (already exists)
  UI/ (already exists)
```

---

## Systems to Implement

### 1. GameManager.cs (Singleton)
```csharp
// From RE dump — exact fields:
public static GameManager Instance { get; set; }
public List<GameObject> characterList;
public CarSteeringIndexType carSteeringIndexType; // enum: 0=default
public Character character; // enum
public bool isFranklin;
public bool isPrefabCharacter;
public int uiCarIndex;
public int uiBikeIndex;
public GameObject Prefab;
// Persist across scenes with DontDestroyOnLoad
```

### 2. CarController.cs (Vehicle Physics)
Full WheelCollider-based car physics. From RE dump exact inner classes:
```csharp
// Wheel struct:
WheelCollider wheelCollider, Transform wheelTransform, Transform caliperTransform
bool steer, drive, brake, handbrake
float sidewaysForceFactor, sidewaysForceFactor_SpeedLimit

// WheelData:
Vector3 origin, bool grounded, WheelHit hit
float forceDistance, steerAngle, tiltAngle, suspensionCompression, downforce
Vector3 velocity; Vector2 localVelocity, localRigForce, tireSlip, tireForce, dragForce, rawTireForce
bool isBraking; float finalInput

// GroundMaterial: PhysicsMaterial physicMaterial, float grip, float drag, SurfaceType surfaceType, bool tireMarks

// NitroSettings: bool enabled, infiniteCharges; int maxCharges; float duration, speedForwardIncrement, sidewaysForceSpeedUpIncrement, tireFrictionBalanceIncrement

// SkidmarkSettings: bool enabled, Material material, TireMarkMode mode, int maxMarks, float minDistance, float groundOffset
// TireEffectsSettings: float tireWidth, minSlip, maxSlip, intensity, updateInterval
```
Implement: acceleration, braking, handbrake drift, steering, nitro boost, skidmarks, wheel spin visual, enter/exit vehicle logic.

### 3. PlayerController.cs
- Third-person character controller using CharacterController component
- Mobile joystick input (left joystick = move, right joystick = camera)
- Run, walk, jump, roll, punch, kick animations via Animator
- Enter/exit vehicle trigger (MovePlayerToCarLocation coroutine: smooth fluid move to car door point, then seat)
- Ragdoll on death

### 4. PlayerHealth.cs
- Max health 100, current health, armor
- TakeDamage(float amount), Heal(float amount)
- Death event → trigger ragdoll + respawn after 3s
- HUD health bar update via event

### 5. WantedSystem.cs (Police/Wanted Stars)
- 0–5 star wanted level
- IncreaseWanted(), DecreaseWanted() 
- Police NPCs spawn and chase player above 1 star
- Wanted level decays after hiding for 10s with no LoS
- HUD star display

### 6. NPCBase.cs (State Machine Base)
Full state machine with these states (all already listed):
`Idle, Move, Run, Attack, Hit, Death, GettingUp, Recovery, DanceState, KissState, PrayState, SorryState, PistolShoot, RifleShoot, SwordAttack, SwordRecovery, DriveThrown, DriverIdle, ReadyToFollow`
- NavMeshAgent locomotion
- IOnHIt interface: `OnHit(float damage, Vector3 direction)`
- SmoothMoveToMovingTarget, SmoothMoveToFinalPosition coroutines
- DestroyIenum: pool-return after death delay
- RunForTime coroutine

### 7. NPCManager.cs
- Pool of NPCs, spawn/despawn based on player distance
- ManageNPCsCoroutine: stream NPCs in/out as player moves
- Max active NPCs cap (20 peds, 10 vehicles)

### 8. PedNPCTree.cs extends NPCBase
- Civilian pedestrians
- React to player: flee on attack, panic, call police at 2+ star
- DisableNPCAfterDelay coroutine

### 9. AnimalNPCTree.cs extends NPCBase
- Animal NPCs (dogs, cows — Indian open world)
- HitNPCCoroutine on being struck

### 10. MapManager.cs
- Open world chunk streaming
- Check coroutine: load/unload map sections by player position
- Minimap marker management

### 11. MovePlayerToCarLocation.cs
```
// Two coroutines from RE:
FluidMoveToCar(d__12): smooth lerp player to car enter point
FluidMoveToCarExtraPoint1(d__13): handle multi-point enter path
// Fields: target car, enter point transforms, duration
```

### 12. PlayerCameraPos.cs
- Cinemachine FreeLook camera
- ReachToCarEnterPointCoroutine: camera smoothly follows during car enter animation
- Camera collision avoidance

### 13. VehicleSongs.cs
- In-car radio system
- AudioSource per station, cycle stations with button
- Fade in/out on enter/exit vehicle

### 14. GameplayModScreen.cs
```csharp
public enum ModMenuOptions { Car=0, Bike=1, Aircraft=2, Character=3 }
// ShowCars(), ShowBikes(), ShowAircraft(), CloseScreen()
// goldTabs: highlight selected tab
// MobileEnableDisable component reference
```

### 15. HUDController.cs
- Health bar (slider)
- Armor bar
- Wanted stars (5 star images, fill based on wanted level)
- Minimap (RenderTexture)
- Current weapon icon + ammo count
- Speed/RPM gauge when in vehicle
- Mobile joysticks (left move, right camera)
- Action buttons: punch, jump, enter vehicle, shoot

### 16. WeaponBase.cs
- Pistol, Rifle, Sword base class
- Ammo, fire rate, damage
- Shoot() with raycast or projectile
- Melee swing hitbox

---

## Mobile Input
Use Unity'\''s new Input System. Create `InputActions.inputactions` asset with:
- `Move` (Vector2, left joystick)
- `Look` (Vector2, right joystick / touch delta)  
- `Jump` (button)
- `Attack` (button)
- `EnterVehicle` (button)
- `Nitro` (button, hold)
- `HandBrake` (button)
- `NextWeapon` (button)

---

## Scenes

### GameWorld scene setup (configure in script, not editor):
Create a `WorldSetup.cs` that on Awake:
1. Instantiates GameManager singleton
2. Spawns player at world origin
3. Initialises NPCManager pool
4. Starts MapManager chunk streaming
5. Connects HUD to PlayerHealth and WantedSystem events

---

## Asset References
Copy these from RE artifacts into project:
- Textures: `/root/projects/sheru-bhai-re/texture_pack/` → `Assets/Textures/`
- Audio: `/root/projects/sheru-bhai-re/assets_extracted/` → scan for .wav/.ogg → `Assets/Audio/`

Add shell commands at the end to copy assets:
```bash
cp -r /root/projects/sheru-bhai-re/texture_pack/* /root/projects/sheru-bhai-ambani/Assets/Textures/ 2>/dev/null || true
find /root/projects/sheru-bhai-re/assets_extracted -name '\''*.wav'\'' -o -name '\''*.ogg'\'' -o -name '\''*.mp3'\'' | xargs -I{} cp {} /root/projects/sheru-bhai-ambani/Assets/Audio/ 2>/dev/null || true
```

---

## Quality Gates
After writing all scripts, run:
```bash
HOME=/root /root/.local/bin/unity run -p /root/projects/sheru-bhai-ambani --headless --batchmode -- -quit -nographics -logFile /tmp/unity_compile.log 2>&1 | tail -20
cat /tmp/unity_compile.log | grep -E '\''error|Error|warning'\'' | head -30
```

Fix any compile errors before finishing. Do NOT leave broken imports or missing references.

---

## Final Note
Build EVERYTHING — real working C# code with full logic, not empty method bodies. Every MonoBehaviour needs Awake/Start/Update implemented where relevant. State machine transitions must be wired. This is a production game clone, not a prototype.

