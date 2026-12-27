using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using Akshat;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Builds Assets/Scenes/GameWorld.unity with lighting from level1.unity and sample content.</summary>
public static class SheruSceneBuilder
{
    const string ScenePath = "Assets/Scenes/GameWorld.unity";

    [MenuItem("Sheru Bhai/Build GameWorld Scene")]
    public static void BuildScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Lighting (values from level1.unity)
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.735f, 0.813f, 0.905f);
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.001f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = Color.white;
        RenderSettings.ambientEquatorColor = new Color(0.84f, 0.84f, 0.85f);
        RenderSettings.ambientGroundColor = new Color(0.28f, 0.27f, 0.25f);

        var sun = new GameObject("Directional Light");
        var sunLight = sun.AddComponent<Light>();
        sunLight.type = LightType.Directional;
        sunLight.intensity = 1f;
        sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var gm = new GameObject("GameManager");
        gm.AddComponent<GameManager>();
        gm.AddComponent<SceneLoader>();

        // Player
        var player = new GameObject("Player") { tag = "Untagged" };
        player.transform.position = new Vector3(0f, 1f, 0f);
        var cc = player.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = 0.3f; cc.center = new Vector3(0f, 0.9f, 0f);
        var ph = player.AddComponent<PlayerHealth>();
        player.AddComponent<MovePlayerToCarLocation>();
        var pc = player.AddComponent<PlayerController>();
        player.AddComponent<PlayerImpactCheck>();
        var anim = player.AddComponent<Animator>();
        anim.runtimeAnimatorController = SheruPrefabWirer.Ctrl("CT_Alex");

        // Camera rig
        var camRig = new GameObject("PlayerCamera") { tag = "MainCamera" };
        camRig.transform.position = new Vector3(0f, 3f, -6f);
        camRig.AddComponent<Camera>();
        camRig.AddComponent<AudioListener>();
        var camScript = camRig.AddComponent<PlayerCameraPos>();
        camScript.player = pc;

        // Managers
        var npcMgr = new GameObject("NPCManager");
        var nm = npcMgr.AddComponent<NPCManager>();
        nm.player = player.transform;
        nm.maxPeds = 20;
        nm.pedPrefabs = Load(SheruPrefabWirer.Pedestrians);
        nm.gangPrefabs = Load(SheruPrefabWirer.Bodyguards);
        nm.policePrefabs = Load(SheruPrefabWirer.Police);
        nm.animalPrefabs = Load(SheruPrefabWirer.Animals);
        nm.trafficVehiclePrefabs = Load(new[] { "AMG", "M3_E36", "Pickup", "Van", "Truck", "Jeep", "Coupe" });

        new GameObject("WantedSystem").AddComponent<WantedSystem>();
        var map = new GameObject("MapManager").AddComponent<MapManager>();
        map.player = player.transform;

        // Ground
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground";
        ground.transform.localScale = new Vector3(100f, 1f, 100f);
        var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Light Ground Paved.mat")
               ?? AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Grass.mat");
        if (mat != null) ground.GetComponent<Renderer>().sharedMaterial = mat;

        // Sample vehicles and NPCs
        var vehicles = new GameObject("Vehicles").transform;
        string[] sampleCars = { "AMG", "Police Sedan", "M3_E36", "Pickup" };
        for (int i = 0; i < sampleCars.Length; i++)
            Place(sampleCars[i], new Vector3(10f + i * 10f, 0.5f, 5f + i * 5f), vehicles);
        Place("Ducati Diavel", new Vector3(-8f, 0.5f, 6f), vehicles);

        var npcs = new GameObject("SampleNPCs").transform;
        string[] sampleNPCs = { "Old Man NPC", "School Person Casual Man", "Thief NPC" };
        for (int i = 0; i < sampleNPCs.Length; i++)
            Place(sampleNPCs[i], new Vector3(-5f + i * 3f, 0f, 10f), npcs);

        // HUD
        var hud = new GameObject("HUD");
        var canvas = hud.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        hud.AddComponent<UnityEngine.UI.CanvasScaler>();
        hud.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        hud.AddComponent<HUDController>();

        // WorldSetup builds its own player, NPC pool, map and HUD at runtime, which would
        // duplicate the objects above. It is added disabled; enable it and delete the
        // authored Player/Camera/managers/HUD to use the procedural bootstrap instead.
        var ws = new GameObject("WorldSetup").AddComponent<WorldSetup>();
        ws.enabled = false;

        Directory.CreateDirectory("Assets/Scenes");
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Debug.Log("[SheruSceneBuilder] Saved " + ScenePath);
    }

    static List<GameObject> Load(string[] names)
    {
        var l = new List<GameObject>();
        foreach (var n in names)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>(SheruPrefabWirer.PrefabDir + n + ".prefab");
            if (p != null) l.Add(p); else Debug.LogWarning("[SheruSceneBuilder] Missing prefab " + n);
        }
        return l;
    }

    static void Place(string prefab, Vector3 pos, Transform parent)
    {
        var p = AssetDatabase.LoadAssetAtPath<GameObject>(SheruPrefabWirer.PrefabDir + prefab + ".prefab");
        if (p == null) { Debug.LogWarning("[SheruSceneBuilder] Missing prefab " + prefab); return; }
        var go = (GameObject)PrefabUtility.InstantiatePrefab(p);
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
    }
}
