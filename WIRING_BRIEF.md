# SHERU BHAI — FULL ASSET WIRING BRIEF
## Reference-based wiring of all 66 scripts to ripped game assets

You are working in `/home/ubuntu/projects/sheru-bhai-ambani/`.
Ripped original game assets are in `/root/sheru_ripped/ExportedProject/Assets/`.
Original prefabs/GameObjects are in `/root/sheru_ripped/ExportedProject/Assets/GameObject/`.
Original scene is `/root/sheru_ripped/ExportedProject/Assets/Scenes/level1.unity`.

Your job: wire EVERY script to its assets. Write Unity Editor scripts (in Assets/Editor/) that programmatically:
1. Copy ripped prefabs/assets into the project (already done in Assets/ subfolders)
2. Attach the correct scripts to the correct prefabs
3. Assign meshes, materials, animators, audio to the correct fields
4. Build the GameWorld scene from scratch using the original level1.unity as reference
5. Create a fully playable scene

---

## Available Assets (already in project)

### Prefabs (from /root/sheru_ripped/ExportedProject/Assets/GameObject/)
Copy ALL .prefab files to Assets/Prefabs/ first:
```
Cars: AMG, Buggati Chiron, CTR, Coupe, Ferrari Laferrari, Ferrari SF90, F1, F1 Gold,
      Jeep, Koenigsegg Agera, Koenigsegg Jesko, Koenigsegg Jesko Absolut, Lamborghini Huracan,
      Lamborghini Terzo, M3_E36, M3_E46_New, M5_E30, Mclaren 765LT, Model_Skyline,
      Pickup, Police Sedan, Porsche GT3 RS, Rolls Royce, SVJ, Sian, Truck, Van

Bikes: BMW M1000RR, BMW R1200GS, Ducati Diavel, Ducati V4r Fixed, Ghost Rider Bike,
       GTA 5 Brinjal Fixed, GTA 5 Tron, Harley Davidson Fatboy 1, Hayabusa Gen 2,
       Hayabusa Gen 3 Red, Hero Splendor 1, KTM Dirt Bike, KTM Duke 200, KTM Duke 690 Orange,
       KTM Duke 690 White, KTM RC 200, KTM RC8, MotoGP Redbull, MotoGP Yahama,
       Ninja H2r Fixed, Ninja Z1000, Ninja ZX10R, Pulsar 150, Royal Enfield Classic 350 1,
       Royal Enfield Hunter 350 1, Tomahawk, Yahama R1, Cycle

Aircraft: Aircraft ArcadePropelled, Aircraft B2, Aircraft Rocket, Airplane BIGBOSS Blast Plane,
          Apache, F22A Blast Plane, Helicopter

NPCs (Pedestrians): Old Man NPC, School Person Casual Man, School Person Red Dress Woman,
                    School Person Sporty Woman, School Person Striped Man, School Person Suit Man,
                    Thief NPC, Rhino Bodyguard, Black Panther Bodyguard, Tiger Bodyguard, Wolf Bodyguard,
                    Combat_business04_m BikeDriver, Combat_business19_f BikeDriver,
                    Combat_sportive01_f BikeDriver, Flee_casual07_m BikeDriver,
                    Model_Sofie@Driving by BUMSTRUM

Animals: Deer NPC, Donkey NPC, Fox NPC, Poodle NPC, Snake NPC, Bullet NPC

Police: Police Sedan, Police Dog Car Driver, Police Dog Sitting, Police Dog Standing, Police Dog Walking

Weapons: RPG -7, GrenadeModel, Sticky bomb, Bullet, Missile, WeaponHolderIdle, WeaponHolderZoom

FX: BloodFx, BloodFxHit, BrakeLight, BulletHole, Bullet_Muzzle, Explosion, Explosion2,
    Helicopter_Explosion_Particle, ISB_NitroSpeedLine, IndicatorLight, Nitro Exhaust Flame,
    Particle_Missile_Explosion, RCCContactSparkles, RCCExhaust, RCCSratchSparkles,
    RCCSkidmarksManager, RCCSkidmarks_Asphalt, RCCSkidmarks_Grass, RCCSkidmarks_Sand,
    RCCWheelSlipAsphalt, RCCWheelSlipGrass, RCCWheelSlipSand, RCCWheelSparkles, WheelParticle(Brake)

Camera: RCCCamera, HoodCamera, CameraLookAt, Cinematic Camera System

UI: RCCCanvas, RCCModificationCanvas, Mod Tile, Paints, Spoilers, Upgrades

Misc: Sirens, Mirrors, LightTrailer, HeadLight, ReverseLight
```

### Animator Controllers (Assets/AnimatorController/)
```
NPCController.controller          → PedNPCTree, NPCBase
NPCBikeController.controller      → NPC on bikes
CustomNPCController.controller    → special NPCs
Police_AnimatorController.controller → Police NPCs
SimplePoliceAnimator.controller   → SimplePolice NPCs
SimplePoliceAnimatorStand.controller → standing police
ThiefAnimator.controller          → Thief NPC
CT_Alex.controller                → player character (main)
CarDriverController.controller    → NPCs in cars
School People.controller          → school pedestrians
Stadium People.controller         → crowd NPCs
ShowroomStaff.controller          → showroom staff
FigtherDelta.controller           → fighter NPCs
BoingUltimate.controller          → animal NPCs
B2Animator.controller             → B2 aircraft
RCC Cinematic Animator.controller → cinematic camera
Camera.controller                 → camera animations
MuzzleFlash_mesh.controller       → weapon muzzle flash
Door_AnimatorController.controller → car doors
```

### Audio Clips (Assets/Audio/)
```
Engine sounds: E36_High/Med/Low/Idle/Off, Buggy_High/Med/Low/Idle/Off, DieselLocomotiveMotor
Vehicle: EngineStart, Brakes, Brake2, AsphaltSkid, DoorOpen, Bump, CarBreakSound, ExhaustFire1-4
Combat: BodyHit, ELBOW_3, ELBOW_5, FACE_1/2/7/Break, GunShot sounds
Helicopter: Audio_Helicopter_Propeller, Audio_JetEngine, Audio_Missile_Explosion
Ambient: Ambient, Applause
Music: Cyberpunk Sport Gaming .ogg, Azteca tracks (0x05FB25DE etc.)
```

---

## Wiring Tasks — Write These Editor Scripts

### 1. `Assets/Editor/SheruAssetImporter.cs`
On menu "Sheru Bhai → Import All Assets":
```
- Copy all .prefab files from /root/sheru_ripped/ExportedProject/Assets/GameObject/ 
  to Assets/Prefabs/ using FileUtil.CopyFileOrDirectory
- Copy AnimatorControllers to Assets/AnimatorController/
- Refresh AssetDatabase
```

### 2. `Assets/Editor/SheruPrefabWirer.cs`
On menu "Sheru Bhai → Wire All Prefabs":
Wire EVERY prefab by loading it, adding scripts, assigning fields, saving:

**Car Prefabs (AMG, Ferrari, Koenigsegg, Police Sedan, etc.):**
```csharp
// Load prefab, add components:
CarController carCtrl = prefab.AddComponent<CarController>();
VehicleSongs songs = prefab.AddComponent<VehicleSongs>();
PlayerHealth health = prefab.AddComponent<PlayerHealth>(); // for damageable cars

// Assign animator if has driver seat:
Animator anim = prefab.GetComponentInChildren<Animator>();
// anim.runtimeAnimatorController = CarDriverController

// Find WheelColliders by name pattern "Wheel_*" or "Tyre*" child objects
// Assign to carCtrl.wheels array

// Find child named "CarEnterPoint" → assign to MovePlayerToCarLocation
MovePlayerToCarLocation mptcl = prefab.AddComponent<MovePlayerToCarLocation>();

// Add Rigidbody if missing
Rigidbody rb = prefab.GetComponent<Rigidbody>() ?? prefab.AddComponent<Rigidbody>();
rb.mass = 1500f;

// Add audio sources for engine
AudioSource engineAudio = prefab.AddComponent<AudioSource>();
// assign E36_High.ogg or matching engine sound

// Add Sirens child prefab to Police Sedan
// Add BrakeLight child prefab
// Add HeadLight child prefab
```

**NPC Pedestrian Prefabs (Old Man NPC, School Person *, Thief NPC, etc.):**
```csharp
PedNPCTree npc = prefab.AddComponent<PedNPCTree>();
Animator anim = prefab.GetComponent<Animator>() ?? prefab.AddComponent<Animator>();
// Assign NPCController.controller
NavMeshAgent agent = prefab.AddComponent<NavMeshAgent>();
agent.radius = 0.3f; agent.height = 1.8f; agent.speed = 3.5f;
CapsuleCollider col = prefab.AddComponent<CapsuleCollider>();
col.height = 1.8f; col.radius = 0.3f; col.center = new Vector3(0, 0.9f, 0);
Rigidbody rb = prefab.AddComponent<Rigidbody>();
rb.isKinematic = true;
```

**Animal Prefabs (Deer NPC, Donkey NPC, Fox NPC, Poodle NPC, Snake NPC):**
```csharp
AnimalNPCTree npc = prefab.AddComponent<AnimalNPCTree>();
Animator anim = prefab.AddComponent<Animator>();
// Assign BoingUltimate.controller
NavMeshAgent agent = prefab.AddComponent<NavMeshAgent>();
```

**Police NPC Prefab:**
```csharp
PedNPCTree npc = prefab.AddComponent<PedNPCTree>();
// Assign Police_AnimatorController.controller
// isPolice = true field
```

**Weapon Prefabs (RPG-7, GrenadeModel, Sticky bomb):**
```csharp
WeaponBase weapon = prefab.AddComponent<WeaponBase>();
WeaponPickup pickup = prefab.AddComponent<WeaponPickup>();
// Add BoxCollider trigger for pickup
BoxCollider col = prefab.AddComponent<BoxCollider>();
col.isTrigger = true;
```

**Bike Prefabs:**
```csharp
BikeController bike = prefab.AddComponent<BikeController>();
VehicleSongs songs = prefab.AddComponent<VehicleSongs>();
MovePlayerToCarLocation enter = prefab.AddComponent<MovePlayerToCarLocation>();
```

### 3. `Assets/Editor/SheruSceneBuilder.cs`
On menu "Sheru Bhai → Build GameWorld Scene":

Create `/home/ubuntu/projects/sheru-bhai-ambani/Assets/Scenes/GameWorld.unity` by:

```csharp
// 1. Create new scene
Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

// 2. Apply lighting settings from level1.unity reference:
RenderSettings.fog = true;
RenderSettings.fogColor = new Color(0.735f, 0.813f, 0.905f);
RenderSettings.fogMode = FogMode.ExponentialSquared;
RenderSettings.fogDensity = 0.001f;
RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
RenderSettings.ambientSkyColor = Color.white;
RenderSettings.ambientEquatorColor = new Color(0.84f, 0.84f, 0.85f);
RenderSettings.ambientGroundColor = new Color(0.28f, 0.27f, 0.25f);

// 3. Create Directional Light (Sun)
GameObject sun = new GameObject("Directional Light");
Light sunLight = sun.AddComponent<Light>();
sunLight.type = LightType.Directional;
sunLight.intensity = 1f;
sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

// 4. Spawn GameManager
GameObject gm = new GameObject("GameManager");
gm.AddComponent<GameManager>();
gm.AddComponent<SceneLoader>();

// 5. Spawn WorldSetup
GameObject ws = new GameObject("WorldSetup");
ws.AddComponent<WorldSetup>();

// 6. Spawn Player at origin
// Load player prefab or create from scratch:
GameObject player = new GameObject("Player");
player.transform.position = new Vector3(0, 1, 0);
PlayerController pc = player.AddComponent<PlayerController>();
PlayerHealth ph = player.AddComponent<PlayerHealth>();
PlayerImpactCheck pic = player.AddComponent<PlayerImpactCheck>();
CharacterController cc = player.AddComponent<CharacterController>();
cc.height = 1.8f; cc.radius = 0.3f; cc.center = new Vector3(0, 0.9f, 0);
Animator anim = player.AddComponent<Animator>();
// Assign CT_Alex.controller

// 7. Spawn Camera rig
GameObject camRig = new GameObject("PlayerCamera");
PlayerCameraPos camScript = camRig.AddComponent<PlayerCameraPos>();
Camera cam = camRig.AddComponent<Camera>();
camRig.transform.position = new Vector3(0, 3, -6);

// 8. Spawn NPCManager
GameObject npcMgr = new GameObject("NPCManager");
NPCManager nm = npcMgr.AddComponent<NPCManager>();
// nm.npcPrefabs = load array of all NPC prefabs from Assets/Prefabs/
// nm.maxActiveNPCs = 20

// 9. Spawn WantedSystem
GameObject wanted = new GameObject("WantedSystem");
wanted.AddComponent<WantedSystem>();

// 10. Spawn MapManager
GameObject mapMgr = new GameObject("MapManager");
mapMgr.AddComponent<MapManager>();

// 11. Create basic ground plane (until full world mesh is available)
GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
ground.name = "Ground";
ground.transform.localScale = new Vector3(100, 1, 100);
// Assign a material from Assets/Materials/

// 12. Place a few sample car prefabs around spawn point
// Load AMG.prefab, place at (10, 0, 5), (20, 0, 10) etc.
string[] sampleCars = { "AMG", "Police Sedan", "M3_E36", "Pickup" };
// Instantiate and place them

// 13. Place sample NPC prefabs
string[] sampleNPCs = { "Old Man NPC", "School Person Casual Man", "Thief NPC" };

// 14. Add HUD Canvas
GameObject hud = new GameObject("HUD");
Canvas hudCanvas = hud.AddComponent<Canvas>();
hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
hud.AddComponent<HUDController>();

// 15. Save scene
EditorSceneManager.SaveScene(scene, "Assets/Scenes/GameWorld.unity");
AssetDatabase.SaveAssets();
```

### 4. `Assets/Editor/SheruAudioWirer.cs`
On menu "Sheru Bhai → Wire Audio":
```csharp
// Load CarController script default values:
// Find all car prefabs, add AudioSource components for:
// - engineIdleClip → E36_Idle.ogg (or matching engine per car type)
// - engineHighClip → E36_High.ogg
// - brakeClip → Brakes.ogg
// - skidClip → AsphaltSkid.ogg
// - doorOpenClip → DoorOpen.ogg
// - exhaustClips → ExhaustFire1-4.ogg array

// For weapon prefabs:
// - shootClip → GunShot audio
// - hitClip → BodyHit.ogg

// For VehicleSongs component on all vehicles:
// - stations array → load all Azteca*.ogg + Cyberpunk*.ogg
```

### 5. `Assets/Editor/SheruSetupAll.cs`
Single entry point: "Sheru Bhai → Setup All (Full Run)"
Calls in order:
1. SheruAssetImporter.ImportAll()
2. SheruPrefabWirer.WireAll()
3. SheruAudioWirer.WireAudio()
4. SheruSceneBuilder.BuildScene()
5. AssetDatabase.SaveAssets()
6. AssetDatabase.Refresh()

---

## Important Notes

- Use `AssetDatabase.LoadAssetAtPath<T>()` to load assets
- Use `PrefabUtility.SavePrefabAsset()` after modifying prefabs
- Use `UnityEditor.EditorUtility.SetDirty()` before saving
- All paths relative to project root: `"Assets/Prefabs/AMG.prefab"` etc.
- For fields that are SerializeField private, use `SerializedObject` + `SerializedProperty` to set them
- AnimatorController loading: `AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/AnimatorController/NPCController.controller")`
- AudioClip loading: `AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/E36_Idle.ogg")`
- Mesh loading: `AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Mesh/Body1_0.asset")`

## First thing to do
Run this shell command to copy all ripped prefabs/controllers into the project:
```bash
cp -r /root/sheru_ripped/ExportedProject/Assets/GameObject/*.prefab /home/ubuntu/projects/sheru-bhai-ambani/Assets/Prefabs/ 2>/dev/null || true
cp -r /root/sheru_ripped/ExportedProject/Assets/GameObject/*.prefab.meta /home/ubuntu/projects/sheru-bhai-ambani/Assets/Prefabs/ 2>/dev/null || true
cp -r /root/sheru_ripped/ExportedProject/Assets/AnimatorController/*.controller /home/ubuntu/projects/sheru-bhai-ambani/Assets/AnimatorController/ 2>/dev/null || true
cp -r /root/sheru_ripped/ExportedProject/Assets/AnimatorController/*.meta /home/ubuntu/projects/sheru-bhai-ambani/Assets/AnimatorController/ 2>/dev/null || true
chown -R ubuntu:ubuntu /home/ubuntu/projects/sheru-bhai-ambani/
```

## Quality Gate
After writing all editor scripts, verify they compile:
```bash
HOME=/root /root/Unity/Hub/Editor/2023.3.0b10/Editor/Unity \
  -quit -batchmode -nographics \
  -projectPath /home/ubuntu/projects/sheru-bhai-ambani \
  -logFile /tmp/unity_wire_compile.log 2>&1
grep -E '^error|^Error|CompilerError' /tmp/unity_wire_compile.log | head -20
```

Fix ALL compile errors before finishing.

