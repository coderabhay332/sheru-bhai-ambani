using Akshat;
using UnityEngine;

/// <summary>
/// Bootstraps the GameWorld scene entirely from code:
/// GameManager → input → world/town → player → camera → wanted system → NPC pool →
/// map streaming → vehicles → HUD, then wires HUD to PlayerHealth/WantedSystem events.
/// Any reference assigned in the inspector is used instead of the procedural fallback.
/// </summary>
[DefaultExecutionOrder(-500)]
public class WorldSetup : MonoBehaviour
{
    [Header("Optional scene references")]
    [Tooltip("Existing world root. If null, a procedural town is generated.")]
    public GameObject worldRoot;
    [Tooltip("Player spawn. Defaults to the world origin.")]
    public Transform spawnPoint;
    public GameObject gameManagerPrefab;

    [Header("Procedural world")]
    public int townChunksPerSide = 3;
    public float townChunkSize = 160f;
    public int townSeed = 1234;
    public bool spawnStartingVehicles = true;
    public bool createStuntPark = true;

    [Header("NPC caps")]
    public int maxPeds = 20;
    public int maxVehicles = 10;

    public PlayerController Player { get; private set; }
    public HUDController HUD { get; private set; }

    void Awake()
    {
        // 1. GameManager singleton
        if (GameManager.Instance == null)
        {
            if (gameManagerPrefab != null) Instantiate(gameManagerPrefab);
            else GameManager.EnsureInstance();
        }
        GameInput.Initialize();
        if (FindAnyObjectByType<GameInputFrameReset>() == null)
            new GameObject("GameInput").AddComponent<GameInputFrameReset>();

        EnsureLighting();

        // World
        if (worldRoot == null) worldRoot = GameObject.Find("World");
        if (worldRoot == null) worldRoot = PrimitiveFactory.CreateTown(townChunksPerSide, townChunkSize, townSeed);

        // 2. Player at world origin
        Vector3 spawn = spawnPoint != null ? spawnPoint.position : Vector3.zero;
        spawn = MapManager.SnapToWalkable(spawn, 5f) + Vector3.up * 0.1f;
        Player = SpawnPlayer(spawn, spawnPoint != null ? spawnPoint.rotation : Quaternion.identity);
        var respawn = new GameObject("RespawnPoint").transform;
        respawn.SetPositionAndRotation(spawn, Player.transform.rotation);
        Player.Health.respawnPoint = respawn;

        var camRig = new GameObject("CameraRig").AddComponent<PlayerCameraPos>();
        camRig.player = Player;

        // Wanted system
        var wanted = new GameObject("WantedSystem").AddComponent<WantedSystem>();
        wanted.SetPlayer(Player);

        // 3. NPC pool
        var npcMgr = new GameObject("NPCManager").AddComponent<NPCManager>();
        npcMgr.maxPeds = maxPeds;
        npcMgr.maxVehicles = maxVehicles;
        npcMgr.Initialize(Player.transform);

        // 4. Map streaming
        var map = new GameObject("MapManager").AddComponent<MapManager>();
        var chunks = worldRoot.transform.Find("Chunks");
        map.autoSectionRoot = chunks != null ? chunks : null;
        map.StartStreaming(Player.transform);

        // Vehicles
        var spawner = new GameObject("VehicleSpawner").AddComponent<UiCarSpawner>();
        spawner.player = Player.transform;
        if (spawnStartingVehicles)
        {
            spawner.SpawnSelectedCar();
            spawner.SpawnSelectedBike();
        }
        if (createStuntPark && worldRoot.transform.Find("Chunks") != null)
        {
            float half = townChunksPerSide * townChunkSize * 0.5f;
            var stunt = new GameObject("StuntPark").AddComponent<StuntCarSpawner>();
            stunt.transform.position = new Vector3(0f, 0f, half + 80f);
        }

        // 5. HUD
        var canvas = UIFactory.CreateCanvas("HUDCanvas", 10);
        var hudGo = new GameObject("HUD", typeof(RectTransform));
        hudGo.transform.SetParent(canvas.transform, false);
        HUD = hudGo.AddComponent<HUDController>();

        var modGo = new GameObject("ModScreen", typeof(RectTransform));
        modGo.transform.SetParent(canvas.transform, false);
        var mod = modGo.AddComponent<GameplayModScreen>();
        mod.mobileEnableDisable = HUD.mobileControls;
        HUD.modScreen = mod;

        HUD.Connect(Player, Player.Health, wanted);
    }

    PlayerController SpawnPlayer(Vector3 position, Quaternion rotation)
    {
        var gm = GameManager.Instance;
        var data = CharacterData.Load(gm != null ? gm.character : Character.FRANKLIN);
        GameObject prefab = gm != null ? gm.GetCharacterPrefab() : null;
        if (prefab == null && data.prefab != null) prefab = data.prefab;

        GameObject go;
        if (prefab != null)
        {
            go = Instantiate(prefab, position, rotation);
            go.name = "Player";
            // Make sure a prefab has everything the game needs.
            if (!go.TryGetComponent<CharacterController>(out var cc))
            {
                cc = go.AddComponent<CharacterController>();
                cc.height = 1.8f; cc.radius = 0.35f; cc.center = new Vector3(0f, 0.9f, 0f);
            }
            if (go.GetComponent<PlayerHealth>() == null) go.AddComponent<PlayerHealth>();
            if (go.GetComponent<MovePlayerToCarLocation>() == null) go.AddComponent<MovePlayerToCarLocation>();
            if (go.GetComponent<PlayerController>() == null) go.AddComponent<PlayerController>();
            if (go.GetComponent<PlayerImpactCheck>() == null) go.AddComponent<PlayerImpactCheck>();
            go.GetComponent<PlayerController>().ApplyCharacterData(data);
        }
        else
        {
            go = PrimitiveFactory.CreatePlayer(data);
            var cc = go.GetComponent<CharacterController>();
            cc.enabled = false;
            go.transform.SetPositionAndRotation(position, rotation);
            cc.enabled = true;
        }
        var pc = go.GetComponent<PlayerController>();
        pc.Health.SetSpawn(position);
        return pc;
    }

    static void EnsureLighting()
    {
        if (FindAnyObjectByType<Light>() == null)
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.color = new Color(1f, 0.95f, 0.85f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.65f, 0.7f, 0.8f);
        RenderSettings.ambientEquatorColor = new Color(0.55f, 0.5f, 0.45f);
        RenderSettings.ambientGroundColor = new Color(0.3f, 0.25f, 0.2f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.8f, 0.75f, 0.65f);
        RenderSettings.fogStartDistance = 120f;
        RenderSettings.fogEndDistance = 350f;
    }
}
